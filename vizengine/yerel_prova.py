"""Yalnız web provası, açık MAIN_SCENE üzerinde çalışır. Sahne yüklemez veya kaydetmez."""
import re
import secrets
import threading
import time

from .client import VizClient, VizError
from .prova import prova
from .transition import sureleri_oku, sure_ms

_BEKLE = re.compile(r"\((\d+) ms bekle\)")
_DIRECTOR = re.compile(r"STAGE\*DIRECTOR\*[^*\x00-\x1f]+ (?:START(?: REVERSE)?|CONTINUE(?: REVERSE)?|SHOW 0\.0)")
_AGAC = re.compile(r"TREE\*\$[^*\x00-\x1f]+\*(GEOM\*TEXT|ACTIVE|IMAGE|MATERIAL\*EMISSION|"
                   r"FUNCTION\*imageClip\*imageLoadFileName) SET (.*)")
_OLAY = {"islem", "id", "deger", "fon", "birlikte", "oto", "mod"}
_ISLEMLER = {"ver", "guncelle", "ver_guncelle", "al", "alt", "f7", "tum", "bekle", "kestirme"}


def _komut(satir, dis):
    """Sadece motorun ürettiği dar komut kümesini açık katmana bağla."""
    if bekle := _BEKLE.fullmatch(satir):
        return int(bekle[1])
    if dis:
        onek = "[reji] SCENE*" + dis + "*"
        if not satir.startswith(onek):
            raise ValueError("Aynı işlemde iki ayrı sahneye komut gönderilemez.")
        satir = satir[len(onek):]
    if any(ord(c) < 32 or ord(c) == 127 for c in satir):
        raise ValueError("Yerel provada tek satırlık içerik kullanın.")
    if agac := _AGAC.fullmatch(satir):
        alan, deger = agac.groups()
        if alan == "ACTIVE" and deger not in ("0", "1"):
            raise ValueError("Görünürlük değeri geçersiz.")
        if alan == "MATERIAL*EMISSION" and not re.fullmatch(r"[0-9.]+ [0-9.]+ [0-9.]+", deger):
            raise ValueError("Geçersiz renk.")
        if alan in ("IMAGE", "FUNCTION*imageClip*imageLoadFileName"):
            yol = deger.removeprefix('"').removesuffix('"').replace("\\", "/")
            if not re.fullmatch(r'[A-Za-z]:/[^:*?"<>|]+', yol) or "//" in yol:
                raise ValueError("Görsel ve fon için C:/ veya D:/ gibi yerel bir dosya yolu gerekli.")
    elif satir != "STAGE START" and not _DIRECTOR.fullmatch(satir):
        raise ValueError("Bu komut yerel provaya uygun değil. Dış grafik için önce kendi sahnesini açın.")
    return "MAIN_SCENE*" + satir


class _Engine(VizClient):
    def __init__(self):
        super().__init__("127.0.0.1", 6100, timeout=3)

    def toplu(self, paket):
        """Bir bekleme aralığındaki doğrulanmış komutları tek yazımda gönder."""
        ilk = self._seq + 1
        self._seq += len(paket)
        veri = "".join(f"{i} {cmd}\0" for i, cmd in enumerate(paket, ilk))
        self._sock.sendall(veri.encode(self.encoding))
        tampon = bytearray()
        for i in range(ilk, self._seq + 1):
            while b"\0" not in tampon:
                parca = self._sock.recv(65536)
                if not parca or len(tampon) > 1048576:
                    raise VizError("Toplu yanıt eksik veya fazla uzun.")
                tampon.extend(parca)
            satir, _, tampon = tampon.partition(b"\0")
            no, _, mesaj = self._decode(bytes(satir)).partition(" ")
            if no.strip() != str(i) or mesaj.strip().upper().startswith(("ERR", "FAIL")):
                raise VizError(f"Toplu yanıt {i} doğrulanamadı. {mesaj[:180]}")
        if tampon:
            raise VizError("Beklenmeyen ek yanıt.")

    def durum(self, ad, yol):
        isim = self.send("MAIN_SCENE*NAME GET").strip()
        if not isim or isim == "?" or isim.casefold() != ad.casefold():
            raise VizError(f"Engine'de açık sahne {isim or 'yok'}. Beklenen sahne {ad}.")
        if yol:
            konum = self.send("MAIN_SCENE*LOCATION_PATH GET").strip().removeprefix("SCENE*")
            if konum.strip("/").casefold() != yol.strip("/").casefold():
                raise VizError(f"Engine'deki sahne yolu eşleşmedi. Beklenen yol {yol}.")
        durum = self.send("IS_ON_AIR GET").strip()
        if durum not in ("0", "1"):
            raise VizError("Engine'in ON AIR durumu okunamadı.")
        return durum == "1"


class YerelProva:
    """Tek kullanıcı ve tek açık sahne. İstemci geçmiş veya ham komut gönderemez."""
    def __init__(self):
        self.kilit = threading.Lock()
        self.anahtar = None
        self.model = None

    def kapat(self):
        self.anahtar = self.model = None
        self.olaylar = []
        self.dokum = []

    def uygula(self, model, analiz, veri):
        with self.kilit:
            islem = veri.get("islem")
            if islem == "kontrol":
                if set(veri) - {"islem", "surum", "kart"}:
                    raise ValueError("Engine adresi ve portu sabittir.")
                p = prova(model, analiz)
                if p["surum"] != veri.get("surum"):
                    raise ValueError("Prova planı değişti. Sahneyi yeniden açın.")
                kart = next((k for k in p["kartlar"] if k["id"] == veri.get("kart")), None)
                if not kart:
                    raise ValueError("Önce kontrol edilecek kartı seçin.")
                dis = (kart.get("sayfa") or {}).get("sahne", "")
                yol = dis or model["scene"].get("path") or ""
                ad = dis.rsplit("/", 1)[-1] if dis else p["sahne"]
                with _Engine() as c:
                    yayinda = c.durum(ad, yol)
                    tl = p.get("transition") or {}
                    sureler = {}
                    if not dis and any(d["degisim"] for d in tl.get("aileler", [])):
                        sureler = sureleri_oku(c, tl["hedefler"])
                        if c.durum(ad, yol) != yayinda:
                            raise VizError("Süreler okunurken ON AIR durumu değişti.")
                self.sureler = sureler
                self.gecis = bool(tl and not dis)
                self.geri = {k["id"]: k["geri"] for k in p["kartlar"] if k.get("geri")}
                self.aktif = set()
                self.model, self.surum = model, p["surum"]
                self.yol, self.ad, self.dis = yol, ad, dis
                self.yayinda = yayinda
                self.anahtar = secrets.token_urlsafe(24)
                self.olaylar = []
                self.dokum = []
                self.son = time.monotonic()
                return dict(anahtar=self.anahtar, ad=ad, yayinda=yayinda, dis=dis, director_ms=sureler)
            if (not self.anahtar or self.anahtar != veri.get("anahtar") or model is not self.model):
                raise VizError("Yerel prova oturumu değişti. Engine'i tekrar kontrol edin.")
            if islem == "kapat":
                self.kapat()
                return {"ok": True}
            if (islem != "adim" or set(veri) != {"islem", "anahtar", "sira", "olay"}
                    or veri["sira"] != len(self.olaylar)):
                raise VizError("İşlem sırası geçersiz. Önceki adım yeniden gönderilmedi.")
            o = veri["olay"]
            if not isinstance(o, dict) or set(o) - _OLAY or o.get("islem") not in _ISLEMLER:
                raise ValueError("Yalnızca prova kartları kullanılabilir.")
            if self.dis:
                if o["islem"] not in ("ver", "al"):
                    raise ValueError("Dış sahnede yalnız VER ve AL kullanılabilir.")
                o = {**o, "motor": "reji"}
            # Sadece sunucu saati geçerlidir. Önceki adımlar hafızada yeniden hesaplanır.
            o = {**o, "ms": max(0, int((time.monotonic() - self.son) * 1000))}
            if len(self.olaylar) >= 200 or o["ms"] > 3600000:
                self.kapat()
                raise VizError("Prova süresi veya adım sınırı doldu. Engine'i yeniden kontrol edin.")
            if self.gecis and o["islem"] == "ver" and o.get("id") in self.aktif and o["id"] in self.geri:
                yol = self.geri[o["id"]]
                if not re.fullmatch(r"\$[^*\s\x00-\x1f]+", yol):
                    raise ValueError("INTRA yolu geçersiz.")
                hedef = yol.lstrip("$") if analiz.get("oynatma") == "goster_devam" else yol
                try:
                    with _Engine() as c:
                        if c.durum(self.ad, self.yol) != self.yayinda:
                            raise VizError("ON AIR durumu değişti.")
                        konum = sure_ms(c.send(f"MAIN_SCENE*STAGE*DIRECTOR*{hedef}*TIME GET"))
                        if konum is None:
                            raise VizError("INTRA konumu okunamadı.")
                        o["konum_ms"] = konum
                except (VizError, OSError):
                    self.kapat()
                    raise
            p = prova(model, analiz, [*self.olaylar, o], self.surum, sureler=self.sureler)
            if o["islem"] in ("ver", "guncelle", "ver_guncelle", "al"):
                kart = next(k for k in p["kartlar"] if k["id"] == o["id"])
                if ((kart.get("sayfa") or {}).get("sahne") or "") != self.dis:
                    raise ValueError("Farklı sahne için simülasyona dönüp hedefi tekrar kontrol edin.")
            # Önce adımın tamamını doğrula. Sadece son adımı bir kez gönder.
            komutlar = [_komut(x, self.dis) for x in p["adimlar"][-1]]
            if sum(x for x in komutlar if isinstance(x, int)) > 15000:
                raise ValueError("Yerel prova adımında en fazla 15 saniye beklenebilir.")
            adet = 0
            try:
                if komutlar:
                    with _Engine() as c:
                        paket = []
                        for komut in [*komutlar, 0]:
                            if isinstance(komut, str):
                                paket.append(komut)
                                continue
                            if paket:
                                if c.durum(self.ad, self.yol) != self.yayinda:
                                    raise VizError("ON AIR durumu değişti.")
                                if self.gecis and len(paket) > 1:
                                    c.toplu(paket)
                                    adet += len(paket)
                                else:
                                    for cmd in paket:
                                        c._istek(cmd, kesin=True)
                                        adet += 1
                                paket.clear()
                            if komut:
                                time.sleep(komut / 1000)
            except (VizError, OSError) as e:
                self.kapat()
                raise VizError(f"İşlem durdu. {adet} komut yanıtlandı. Son komut uygulanmış olabilir. "
                               f"Görüntüyü kontrol edin. {e}") from e
            self.son = time.monotonic()
            self.olaylar.append(o)
            self.aktif = {x["id"] for x in p["aktif"]}
            self.dokum.append([x if isinstance(x, str) else f"({x} ms bekle)" for x in komutlar])
            p["adimlar"] = list(self.dokum)
            p["yerel"] = {"olay": o, "adet": adet}
            return p
