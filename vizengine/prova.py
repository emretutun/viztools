"""Bellekte tekrar oynatılabilen reji provası. Çıktılar sadece gösterim içindir."""
from collections import Counter
import hashlib
import json

from .grafik import grafik_analiz
from .kelebek import kelebek_analiz
from .reji import kurallar


def _sayfa(model, grup):
    k = model.get("kanit", {})
    if k.get("eksik"):
        return
    kop = {x["kaynak"]: x["tip"] for x in k.get("kopya", [])
           if x["director"] == grup["giris"] and x["zaman"] == 0}
    gecis = {x["director"] for x in k.get("gecis", []) if x["kaynak"] in kop}
    if len(gecis) != 1:
        return
    d = gecis.pop()
    if set(kop) != {x["kaynak"] for x in k["gecis"] if x["director"] == d}:
        return
    alanlar = [("Başlık", grup["ust"], "GEOM*TEXT")] if grup.get("ust") else []
    for yol, tip in sorted(kop.items()):
        if tip not in ("geometry.text", "texture.image"):
            return
        alanlar.append((yol.split("$")[-1], yol, "IMAGE" if tip == "texture.image" else "GEOM*TEXT"))
    return d, alanlar


def _kartlar(model, an):
    tur = {t["kod"]: t for t in an["turler"]}
    kartlar = {}

    def ekle(kimlik, etiket, t, alan, **ek):
        kartlar[kimlik] = dict(etiket=etiket, tip=t, alan=alan, **ek)

    kel = kelebek_analiz(model) if model and not an["bantlar"] else None
    if kel and kel.get("giris") and kel.get("basa_cek"):
        yazilar = []
        for i, p in enumerate(kel["pencereler"], 1):
            yazilar.append((f"{i}. isim", p["isim"], "GEOM*TEXT"))
            if p.get("titr"):
                yazilar.append((f"{i}. unvan", p["titr"], "GEOM*TEXT"))
        for alan, etiket in (("aciklama_isim", "Açıklama sahibi"), ("aciklama_titr", "Açıklama ünvanı"),
                             ("yazi", "Açıklama metni"), ("foto", "Fotoğraf yolu")):
            if kel.get(alan):
                yazilar.append((etiket, kel[alan], "FUNCTION*ControlImage*input" if alan == "foto" else "GEOM*TEXT"))
        ekle("kelebek", kel["etiket"], {**kel, "cikis": kel["basa_cek"]}, "kelebek", yazilar=yazilar)
        return kartlar

    for b in an["bantlar"]:
        ekle("bant:" + b["anahtar"], b["etiket"] + " · Bant", tur[b["tek"]], "bant",
             kulakcik=b.get("kulakcik"), cift=tur[b["cift"]], satir=tur.get(b.get("alt_satir")), alt_cikis=b.get("alt_cikis"))
    for o in an["ozeller"]:
        t = tur[o["kod"]]
        ekle("ozel:" + o["kod"], t["etiket"], t, t.get("alan") or t["kod"].lower())
    for tur_ad, liste in (("oge", an["ogeler"]), ("kulakcik", an["kulakciklar"])):
        for o in liste:
            kimlik = tur_ad + ":" + o["anahtar"]
            ekle(kimlik, o["etiket"], o, kimlik if tur_ad == "oge" else tur_ad,
                 yazilar=[("Metin", o["metin"]["container"], "GEOM*TEXT")] if o.get("metin") else [])
    for s in an.get("_sayfalar", an.get("sayfalar", [])):
        kimlik = "sayfa:" + s.get("kod", s["etiket"])
        ekle(kimlik, s["etiket"] + " · Sayfalı", s, kimlik, gecis=s["gecis"],
             yazilar=s["alanlar"], sayfa={x: s[x] for x in
                 ("sahne", "motor", "resim_grup", "metin_grup", "fon_hedefleri", "fon_ayarlari") if x in s})
    if model and not an["bantlar"]:
        var = {k["tip"]["giris"] for k in kartlar.values()}
        for g in grafik_analiz(model, an)["gruplar"]:
            if g["giris"] in var or not g["giris"] or not g["cikis"]:
                continue
            kimlik = "grafik:" + g["ad"]
            ekle(kimlik, g["etiket"], g, kimlik,
                 yazilar=[(a["ad"], a["yol"], "GEOM*TEXT") for a in g["alanlar"]])
    return kartlar


def _alanlar(k):
    if "yazilar" in k:
        return [a[0] for a in k["yazilar"]]
    t = k["tip"]
    alan = ["Üst satır"]
    if t.get("alt") or k.get("satir") or k.get("cift", {}).get("alt"):
        alan.append("Alt satır")
    if t.get("resim"):
        alan.append("Görsel yolu")
    return alan


def prova(model, an, olaylar=(), surum=None, reji=None, *, sureler=None):
    """İstemci yalnızca kart, işlem ve içerik seçer. Hedefler daima analizden gelir."""
    if not isinstance(olaylar, (tuple, list)) or len(olaylar) > 200:
        raise ValueError("En fazla 200 adım denenebilir. Provayı sıfırlayın.")
    kartlar = _kartlar(model, an)
    p = an if reji is None else {**an, "reji": reji}
    kur = kurallar(p)
    from .akis import plan_hazirla, oynat
    plan = plan_hazirla(p, kartlar)
    imza = json.dumps([an["sahne"], plan], sort_keys=True, ensure_ascii=False)
    rev = hashlib.sha256(imza.encode()).hexdigest()[:16]
    if olaylar and rev != surum:
        raise ValueError("Sahne veya ayarlar değişti. Provayı sıfırlayın.")
    if sureler:
        plan["akis"]["director_ms"] = {**plan["akis"].get("director_ms", {}), **sureler}
    yollar = Counter(d["name_path"] for d in model["directors"])
    cons = {}
    for c in model["containers"]:
        parca = c["name_path"].lstrip("$").split("$")
        cons.setdefault(parca[-1], []).append(parca)
    dogrulanan = set()
    aktif, komut, kayit = {}, [], []
    stage = False

    def baslat(yol, kip="START"):
        nonlocal stage
        if not yol or yollar[yol] != 1:
            raise ValueError(f"Director yok veya belirsiz — {yol}")
        if an.get("oynatma") == "goster_devam" and kip == "CONTINUE REVERSE":
            yol = yol.lstrip("$")
        if an.get("oynatma") == "goster_devam" and kip == "START":
            if not stage and plan["akis"].get("sahne_sifirla", True):
                komut.append("STAGE START")
                stage = True
            yol = yol.lstrip("$")
            komut.append(f"STAGE*DIRECTOR*{yol} SHOW 0.0")
            kip = "CONTINUE"
        komut.append(f"STAGE*DIRECTOR*{yol} {kip}")

    def yaz(yol, deger, alan="GEOM*TEXT"):
        if yol not in dogrulanan:
            # Viz'in kısa yolları aradaki seviyeleri atlayabilir (gen_csharp.short_paths).
            adlar = (yol or "").lstrip("$").split("$")
            def eslesir(tam):
                sirali = iter(tam)
                return all(ad in sirali for ad in adlar)
            if not yol or sum(map(eslesir, cons.get(adlar[-1], []))) != 1:
                raise ValueError(f"Container yok veya belirsiz — {yol}")
            dogrulanan.add(yol)
        komut.append(f"TREE*{yol}*{alan} SET {deger}")

    def bekle(ms):
        if ms:
            komut.append(f"({ms} ms bekle)")

    def kelebek(t, k, deger, eski):
        veri = {yol: v for (_, yol, _), v in zip(k["yazilar"], deger)}
        if t.get("yazi"):
            yaz(t["yazi"], "")
            if eski:
                baslat(t["yazi_gelis"], "SHOW 0")
        if not eski:
            baslat(t["basa_cek"])
            for yol in ([] if t.get("bolum") else t.get("gorunur", [])):
                # Kök group ile iç group'lar aynı adı taşıyabilir. Açık köke komut gerekmez.
                kok = [c for c in model["containers"] if c["name_path"] == yol]
                if len(kok) != 1 or kok[0].get("active") is not True:
                    yaz(yol, 1, "ACTIVE")
        if t.get("yazi"):
            for alan in ("aciklama_isim", "aciklama_titr"):
                if t.get(alan):
                    yaz(t[alan], veri[t[alan]])
            if not eski:
                baslat(t["giris"])
            bekle(100 if eski else 200)
            yaz(t["yazi"], veri[t["yazi"]])
            baslat(t["yazi_gelis"])
        isim = unvan = False
        for p in t["pencereler"]:
            dolu = bool(veri[p["isim"]].strip())
            isim |= dolu
            unvan |= dolu and bool(veri.get(p.get("titr"), "").strip())
            if p.get("gizle"):
                yaz(p["gizle"], int(dolu), "ACTIVE")
            yaz(p["isim"], veri[p["isim"]])
            if p.get("titr"):
                yaz(p["titr"], veri[p["titr"]] if dolu else "")
        if t.get("foto"):
            yaz(t["foto"], veri[t["foto"]], "FUNCTION*ControlImage*input")
        if not eski and not t.get("yazi"):
            if not t.get("foto"):
                bekle(300)
            baslat(t["giris"])
        once = eski.get("durum", 0) if eski else 0
        sonra = 0
        if isim and t.get("isim_in") and t.get("isim_out"):
            sonra = 2 if unvan and t.get("titr_in") and t.get("titr_out") else 1
        if once == 2 and sonra < 2:
            baslat(t["titr_out"])
            if not sonra:
                bekle(700)
        if once and not sonra:
            baslat(t["isim_out"])
        if not once and sonra:
            baslat(t["isim_in"])
            if sonra == 2:
                bekle(700)
        if once < 2 and sonra == 2:
            baslat(t["titr_in"])
        return sonra

    yazma = ("ver", "guncelle", "ver_guncelle")
    for o in olaylar:
        if not isinstance(o, dict) or o.get("islem") not in (*yazma, "al", "tum", "f7", "alt", "bekle", "kestirme"):
            raise ValueError("Geçersiz işlem.")
        if type(o.get("konum_ms", 0)) is not int or not 0 <= o.get("konum_ms", 0) <= 60000:
            raise ValueError("Geçersiz INTRA konumu.")
        if o["islem"] in ("guncelle", "ver_guncelle") and "kelebek" in kartlar:
            raise ValueError("Kelebekte ayrı veri güncelleme yok.")
        if type(o.get("ms", 0)) != int or not 0 <= o.get("ms", 0) <= 3600000:
            raise ValueError("Geçersiz zaman aralığı.")
        if o.get("motor", "reji") not in ("grafik", "reji") or o.get("mod", "metin") not in ("metin", "resim"):
            raise ValueError("Motor veya gösterim tipi hatalı.")
        if o["islem"] in (*yazma, "al") and (not isinstance(o.get("id"), str) or o["id"] not in kartlar):
            raise ValueError("Geçersiz kart.")
        if o["islem"] in (*yazma, "kestirme"):
            deger = o.get("deger", [])
            birlikte = o.get("birlikte", {})
            if not isinstance(birlikte, dict) or any(k not in kartlar or not k.startswith("oge:") for k in birlikte):
                raise ValueError("Geçersiz eşlikçi grafik.")
            if not isinstance(deger, list) or any(not isinstance(v, str) or len(v) > 512 or
                    not v.replace("\n", "").isprintable() for v in [*deger, *birlikte.values()]):
                raise ValueError("Alanları kontrol edin. Her alan en fazla 512 karakter olmalı.")
            if o["islem"] in yazma and len(deger) != len(_alanlar(kartlar[o["id"]])):
                raise ValueError("Alan sayısı hatalı.")

    ek = {}
    if "kelebek" in kartlar:
        k = kartlar["kelebek"]
        t = k["tip"]
        for o in olaylar:
            komut = []
            if o["islem"] == "ver":
                deger = o["deger"]
                eski = aktif.get("kelebek")
                if not eski or deger != eski["deger"]:
                    durum = kelebek(t, k, deger, eski)
                    aktif["kelebek"] = dict(id="kelebek", etiket=k["etiket"], deger=deger, yuva=0, durum=durum)
            elif o["islem"] in ("al", "tum") and aktif.pop("kelebek", None):
                baslat(t["cikis"])
            kayit.append(komut)
        acik = list(aktif.values())
    else:
        sonuc = oynat(plan, olaylar) if olaylar else {
            "adimlar": [], "aktif": [], "notlar": [], "fon": plan["fon"].get("varsayilan"), "zaman": 0}
        acik = sonuc["aktif"]
        ek = {k: sonuc[k] for k in ("fon", "notlar", "zaman")}
        for adim in sonuc["adimlar"]:
            komut = []
            for x in adim:
                cmd = x["komut"]
                if x["ms"]:
                    bekle(x["ms"])
                elif x["sahne"]:
                    komut.append(f'[{x["motor"]}] SCENE*{x["sahne"]}*{cmd}')
                elif cmd.startswith("STAGE*DIRECTOR*"):
                    kip = cmd.rsplit(" ", 2)[1:] if cmd.endswith(" REVERSE") else [cmd.rsplit(" ",1)[1]]
                    kip = " ".join(kip)
                    yol = cmd.removeprefix("STAGE*DIRECTOR*").removesuffix(" " + kip)
                    baslat(yol, kip)
                elif cmd.startswith("TREE*"):
                    yol, alan = cmd[5:].split("*", 1)
                    alan, deger = alan.split(" SET ", 1)
                    yaz(yol, deger, alan)
                else:
                    raise ValueError("Prova komutu tanınmadı.")
            kayit.append(komut)
    for k in kartlar.values():
        if "sayfa" in k:
            k["sayfa"]["tipler"] = ["baslik" if ad == "Başlık" else "resim" if tip == "IMAGE" else "metin"
                                   for ad, _, tip in k["yazilar"]]
    return {"sahne": an["sahne"], "surum": rev, "adimlar": kayit, "aktif": acik, **ek,
            "transition": an.get("transition"), "director_ms": plan["akis"].get("director_ms", {}),
            "ortuk_cikis": plan["akis"].get("ortuk_cikis", []),
            "iliskiler": plan["akis"]["iliskiler"], "alan_analizi": plan["alan_analizi"],
            "alt_cikis": any(yollar[k.get("alt_cikis") or k["cift"]["oz"].get("alt_cikis")] == 1
                             for k in plan["kartlar"].values() if "cift" in k),
            "fonlar": plan["fon"].get("secenekler", []), "kestirmeler": plan["akis"]["kestirmeler"],
            "kartlar": [{"id": i, "etiket": k["etiket"], "alanlar": _alanlar(k), "alan": k["alan"],
                         "giris": k["tip"]["giris"], "cikis": k["tip"]["cikis"],
                         "gecis": k.get("gecis"), "sayfa": k.get("sayfa"),
                         "oto": k["tip"].get("oto_al_sn"),
                         "gecis_ms": plan["kartlar"][i]["tip"]["kural"].get("gecis_ms",
                              0 if plan["akis"].get("gecis_yonetimi") else 700 if "cift" in k else 400),
                         "guncelle": bool(_alanlar(k)) and not k.get("satir") and not k.get("sayfa") and i != "kelebek",
                         "geri": k["tip"].get("degisim") if plan["kartlar"][i]["tip"]["oz"].get(
                             "intra_geri", plan["akis"].get("intra_geri")) else None,
                         "intra_once_ms": plan["kartlar"][i]["tip"]["oz"].get("intra_once_ms"),
                         "kendiliginden": plan["kartlar"][i]["tip"]["oz"].get("kendiliginden", False),
                         "kj_ile": k["tip"].get("kj_ile"),
                         "zorla_al": ("cift" in k or plan["kartlar"][i]["tip"]["oz"].get("zorla_al", False))
                                    and plan["oynatma"] != "goster_devam",
                         "ac_kapa": plan["kartlar"][i]["tip"]["oz"].get("ikinci_basista_al", False)}
                        for i, k in kartlar.items()],
            "oneriler": [{**o, "ayar": kur[o["kod"]][1]} for o in an["oneriler"]],
            "tahminler": an.get("tahminler", []), "kanit": model.get("kanit", {}).get("ozet", {})}
