"""
Sahne analizi: tarama modelinden (template.build_scene_model / via.read_via) reji uygulamasi icin
TASLAK kumanda plani cikarir. Karar vermez, oneri yapar; belirsizlikler 'sorular' listesine yazilir.

Yontem
  1. Grafik grubu: alt director'lari arasinda bir giris (IN / GIRIS / START) ve bir cikis (OUT / CIKIS)
     olan director. Ornek: $KJ$TEK_KJ  ->  $KJ$TEK_KJ$IN, $KJ$TEK_KJ$OUT
  2. Grubun metin alanlari: grubun alt agacindaki director'larin animasyon uyguladigi container'lardan
     metni olanlar (tarama --details ile alinmis olmali). Baglanti ayni taramadaki ID ve adla
     dogrulanir. ID'siz eski taramalarda yalnizca tekil adlara guvenilir.
  3. Sinif:
       tur       : metin alani var ve gorunur (1 alan = tekli, 2+ = ciftli)
       kulakcik  : metin alanlari var ama kendisi ya da atasi gizli (Artist'te gozu kapali) -> bandin
                   ustune eklenen grafik; metin yazilmaz
       oge       : metin alani yok (logo, kapak, saat, metinsiz kulakcik ...) -> ayri VER/AL
  4. Bant onerisi: tur adlarindan TEK/CIFT/KJ ve sondaki rakamlar atilinca ayni kalan turler eslesir
     (TEK_KJ_YAS + CIFT_KJ_YAS -> YAS, AZ_SONRA_DSF2_TEKKJ + AZ_SONRA_DSF1_KJ -> AZ_SONRA_DSF).
     Tek basina kalan ciftli tur bant olur (tekli de ayni turu kullanir), tek basina kalan tekli tur
     kendi butonu olan 'ozel' tur olur (ISIMLIK, LOKASYON gibi).
"""
from __future__ import annotations

import json
import os
import re

from .gen_csharp import short_paths, _UNNAMED, tek_satir

GIRIS_ADLARI = {"IN", "GIRIS", "START", "VER"}
CIKIS_ADLARI = {"OUT", "CIKIS", "AL", "END"}
_TEMIZLE = {"TEK", "CIFT", "KJ", "TEKKJ", "CIFTKJ"}


def _anahtar(ad: str) -> str:
    """Tur adindan bant anahtari: TEK/CIFT/KJ ve rakam soneklerini at."""
    parcalar = []
    for p in ad.upper().split("_"):
        p = re.sub(r"(?<=[A-Z])\d+$", "", p)   # DSF1 -> DSF; tek basina sayi (4) kalir
        if p and p not in _TEMIZLE:
            parcalar.append(p)
    return "_".join(parcalar)


class AnimasyonHedefleri:
    """ID sadece bu taramada geçerli. .via okuyucusu yerel sıra numarası verir."""

    def __init__(self, containers: list[dict]):
        self.ada_gore: dict[str, list[dict]] = {}
        self.idye_gore: dict[int, list[dict]] = {}
        for c in containers:
            self.ada_gore.setdefault(c["name"], []).append(c)
            if c.get("id") is not None:
                self.idye_gore.setdefault(c["id"], []).append(c)

    def metinler(self, kapsam: list[dict], sorular: list[str] | None = None) -> list[dict]:
        bulunan = {}
        belirsiz = set()
        for d in kapsam:
            for a in d.get("animated", []):
                ad = a.get("container")
                if not ad:
                    continue
                kimlik = a.get("id")
                adaylar = (self.ada_gore.get(ad, []) if kimlik in (None, -1)
                           else self.idye_gore.get(kimlik, []))
                if len(adaylar) != 1 or adaylar[0]["name"] != ad:
                    if sorular is not None and ad not in belirsiz and any(
                            "text" in c for c in self.ada_gore.get(ad, [])):
                        sorular.append(f"{d['name_path']} → {ad} yazı alanı doğrulanamadı. "
                                       "Animasyon bağlantısı eşleştirmeye alınmadı.")
                        belirsiz.add(ad)
                    continue
                c = adaylar[0]
                if "text" in c:
                    bulunan[c["name_path"]] = c
        return list(bulunan.values())


def _etiket(ad: str) -> str:
    tr = {"CIFT": "ÇİFT", "SAG": "SAĞ", "DAKIKA": "DAKİKA", "GELISME": "GELİŞME", "ISIMLIK": "İSİMLİK", "ISIM": "İSİM",
          "BAGLANTI": "BAĞLANTI", "GORUNTULU": "GÖRÜNTÜLÜ", "BAGLANTISI": "BAĞLANTISI"}
    return " ".join(tr.get(p, p) for p in ad.upper().split("_") if p and p != "KJ") or ad


def _isim_alanlari(cons: list, director_yolu: str, telefon: bool, fotolu: bool = False) -> list:
    """
    Isim / telefon grafiginin yazi alanlari adindan bulunur (director yazi alanina animasyon uygulamiyorsa):
    ISIMLIK_KJ + TITR_KJ, TEL_ISIMLIK_KJ + TEL_TITR_KJ gibi. Ayni ust grupta, gorunur, adi en sade olan secilir.
    """
    kok = "$" + director_yolu.split("$")[1] + "$"

    def sec(anahtar):
        aday = []
        for c in cons:
            p = [x for x in re.split(r"[_\-]+", c["name"].upper()) if x]
            if "text" not in c or c.get("active") is False or not c["name_path"].startswith(kok):
                continue
            if not any(x.startswith(anahtar) for x in p) or {"LINK", "HK", "TEK"} & set(p):
                continue
            if bool({"FOTOLU", "FOTO"} & set(p)) != fotolu:   # fotografli grafigin alanlari FOTOLU_... adini tasir
                continue
            if not fotolu and ("TEL" in p or "TELEFON" in p) != telefon:
                continue
            aday.append((len(p), cons.index(c), c))
        return min(aday)[2] if aday else None

    isim, titr = sec("ISIM"), sec("TITR")
    return [x for x in (isim, titr) if x] if isim else []


def _edt_alani(cons: list, grup: str, gruplar: dict):
    """
    dir_in_X kalibinda X'in yazi alani: edt_txt_<ad>. X'in sonundaki "kj" atilir (spikerkj -> spiker). Sirayla: tam ad
    (edt_txt_spiker), X ile baslayan (whatsapp -> edt_txt_whatsapp_tel), X ile biten (yer -> edt_txt_haber_yer).
    Baska bir grubun tam adi olan alan o gruba aittir (canli, edt_txt_canli_yer'i almaz).
    """
    taban = lambda x: re.sub(r"_?kj$", "", x.lower())
    adaylar = [c for c in cons if c["name"].lower().startswith("edt_txt_")]
    from collections import Counter
    say = Counter(c["name"].lower() for c in adaylar)
    alanlar = {c["name"][8:].lower(): c for c in adaylar if say[c["name"].lower()] == 1}
    sahipli = {taban(x) for x in gruplar} & set(alanlar)
    b = taban(grup)
    if b in alanlar:
        return alanlar[b]
    for kural in (lambda n: n.startswith(b), lambda n: n.endswith("_" + b)):
        aday = [n for n in alanlar if kural(n) and n not in sahipli]
        if len(aday) == 1:
            return alanlar[aday[0]]
    return None


def analiz_et(model: dict, *, ogren: bool = True) -> dict:
    from . import transition
    dirs = [d for d in model["directors"] if re.search(r"[0-9A-Za-z]", d["name"])]
    cons = model["containers"]
    kisa = short_paths(cons)
    hedefler = AnimasyonHedefleri(cons)
    con_by_name = hedefler.ada_gore
    by_path = {c["name_path"]: c for c in cons}
    detay_var = any("text" in c or c.get("active") is not None for c in cons)

    # Iki desen: (a) X$IN + X$OUT alt director'lari, (b) kardes director'lar X + X_OUT (HT_SPOR tipi)
    adaylar_grup = []
    gecisler, sorun, engel = transition.aileler(dirs)
    dir_kalip = {x["kod"] for x in gecisler.values() if x["bicim"] == "dir"}
    yol = {d["name_path"]: d for d in dirs}
    for g in dirs:
        if g["name_path"] in engel:
            continue
        gecis = gecisler.get(g["name_path"])
        if gecis and gecis["bicim"] != "alt":
            ko = yol[gecis["cikis"]]
            intra = yol.get(gecis["degisim"])
            adaylar_grup.append((gecis["kod"], g, g, ko, [g, ko] + ([intra] if intra else []), []))
            continue
        if re.match(r"^dir_(in|out|intra)_", g["name"], re.I):
            continue
        alt = [d for d in dirs if d["name_path"].startswith(g["name_path"] + "$")]
        cocuk = [d for d in alt if d["name_path"].count("$") == g["name_path"].count("$") + 1]
        giris = next((d for d in cocuk if d["name"].upper() in GIRIS_ADLARI), None)
        cikis = next((d for d in cocuk if d["name"].upper() in CIKIS_ADLARI), None)
        if giris and cikis:
            adaylar_grup.append((g["name"], g, giris, cikis, [g] + alt, cocuk))
            continue
        # (c) kardes director'lar X_IN + X_OUT (TELEFON_FOTOLU_IN / TELEFON_FOTOLU_OUT gibi)
        mi = re.match(r"^(.+)_(IN|GIRIS)$", g["name"], re.I)
        if mi:
            ust_yol = g["name_path"].rsplit("$", 1)[0]
            ko = yol.get(f"{ust_yol}${mi.group(1)}_OUT") or yol.get(f"{ust_yol}${mi.group(1)}_CIKIS")
            if ko:
                ara = [d for d in dirs if d["name_path"].rsplit("$", 1)[0] == ust_yol
                       and d["name"].upper().startswith(mi.group(1).upper() + "_") and d not in (g, ko)]
                adaylar_grup.append((mi.group(1), g, g, ko, [g] + alt + [ko], ara))
                continue
        if g["name"].upper().endswith(("_OUT", "_CIKIS", "_OUT_ANIM", "_IN", "_GIRIS")) or g["name"].upper() in GIRIS_ADLARI | CIKIS_ADLARI:
            continue
        ust_yol = g["name_path"].rsplit("$", 1)[0]
        kardes_out = yol.get(f"{ust_yol}${g['name']}_OUT") or yol.get(f"{ust_yol}${g['name']}_CIKIS")
        if kardes_out:
            kardes_anim = yol.get(f"{ust_yol}${g['name']}_OUT_ANIM")
            adaylar_grup.append((g["name"], g, g, kardes_out,
                                 [g] + alt + [kardes_out] + ([kardes_anim] if kardes_anim else []), []))

    gruplar, sorular = [], []
    yanit = yanitlar(model["scene"]["name"]) if ogren else {}
    kararlar = []

    def karar(kimlik, konu, soru, secenekler, tahmin, guven="dusuk"):
        """Analizin tahmin yuruttugu nokta: rejinin yaniti (ogrenilen\\<sahne>.json, "yanitlar") varsa o, yoksa tahmin."""
        degerler = [d for d, _ in secenekler]
        deger = yanit.get(kimlik) if yanit.get(kimlik) in degerler else tahmin
        # guven "yuksek": tahmin adlandirma kuralindan (SAHNE_KURALLARI.md) gelir; sahne denetimi bunu uyari saymaz
        kararlar.append({"id": kimlik, "konu": konu, "soru": soru, "tahmin": tahmin, "secili": deger, "guven": guven,
                         "yanitlandi": yanit.get(kimlik) in degerler,
                         "secenekler": [{"deger": d, "etiket": e} for d, e in secenekler]})
        return deger
    for grup_adi, g, giris, cikis, kapsam, cocuk in adaylar_grup:
        anim_adlari = {a["container"] for d in kapsam for a in d.get("animated", []) if a.get("container")}
        metinler = hedefler.metinler(kapsam, sorular)
        # Adi metin alani gibi olanlar (TEXT, YAZI, SATIR, ISIM, TITLE...) varsa, digerleri sabit etikettir
        # (orn. "AZ SONRA" yazan Gotham-Bold); onlari disarida birak.
        anlamli = [c for c in metinler if re.search(r"TEXT|YAZI|SATIR|ISIM|TITLE|TITR|BASLIK|METIN", c["name"].upper())]
        if anlamli:
            metinler = anlamli
        # ust / alt sirasi: adinda UST/ALT gecene gore, yoksa agac sirasi
        metinler.sort(key=lambda c: (0 if "UST" in c["name"].upper() else 2 if "ALT" in c["name"].upper() else 1, cons.index(c)))
        # KJ komutları kısa yola yazıyor. Farklı ID'ler aynı adrese düşerse
        # alt satır üst satırı ezmesin. Tekil olmayan yol uyarısını koru.
        adresler = {}
        for c in metinler:
            adresler.setdefault(kisa.get(c["name_path"]) or c["name_path"], c)
        metinler = list(adresler.values())
        gizli = False
        for c in metinler:
            parcalar = c["name_path"].split("$")[1:]
            for i in range(1, len(parcalar)):
                ata = by_path.get("$" + "$".join(parcalar[:i]))
                if ata is not None and ata.get("active") is False and ata["name"] not in _UNNAMED:
                    gizli = True
        if not metinler and re.search(r"ISIM|TELEFON|(^|_)TEL(_|$)", grup_adi.upper()) and not re.search(r"FOTO|SONDK", grup_adi.upper()):
            metinler = _isim_alanlari(cons, g["name_path"], telefon=not re.search(r"ISIM", grup_adi.upper()))
        # Fotografli grafik (fotolu telefon / isim): adinda FOTO gecer ya da animasyonu foto maskesini oynatir.
        # Kendi VER / AL butonu ve resim secimi (GOZAT) olur; sahnede gizli dursa da kulakcik sayilmaz.
        fotolu = bool(re.search(r"FOTO|RESIM", grup_adi.upper()) or any("foto" in a.lower() for a in anim_adlari))
        if fotolu and len(metinler) < 2:
            bulunan = _isim_alanlari(cons, g["name_path"], telefon=True, fotolu=True)
            if bulunan:
                metinler = bulunan
        if fotolu and metinler:
            gizli = False
        # (d) kalibinda yazi alani adindan bulunur: dir_in_spikerkj -> edt_txt_spiker. Animasyonun oynattigi sabit
        # etiketler (CANLI yazisi gibi) yazi alani degildir.
        gorunur = []
        gecis = gecisler.get(giris["name_path"])
        klasik = bool(gecis and gecis["bicim"] == "dir")
        alan_belirsiz = False
        dayanak = "ad eşleşmesi"
        if gecis:
            kop = transition.kaynaklar(model, gecis)
            adaylar = [c for c in cons if c["name_path"] in kop]
            yazi = None
            if len(adaylar) == len(kop) == 1:
                yazi, dayanak = adaylar[0], "script kopyası"
            elif kop:
                alan_belirsiz = True
                sorun.append(giris["name_path"] + " için script kaynağı tekil değil.")
            elif klasik or not metinler:
                ad = "edt_txt_" + re.sub(r"_?kj$", "", grup_adi.lower())
                if sum(c["name"].lower() == ad for c in cons) > 1:
                    alan_belirsiz = True
                    sorun.append(giris["name_path"] + " için " + ad + " tekil değil.")
                else:
                    yazi = _edt_alani(cons, grup_adi, {x["kod"] for x in gecisler.values()})
            if not klasik and not kop and metinler:
                dayanak = "animasyon hedefi"
                gizli = False
        if gecis and (klasik or kop or yazi):
            metinler, gizli, fotolu = ([yazi] if yazi else []), False, False
            ust_c = by_path.get(yazi["name_path"].rsplit("$", 1)[0]) if yazi else None
            if ust_c is not None and re.fullmatch(r"sub_.*_group", ust_c["name"], re.I):
                gorunur = [ust_c["name_path"]]   # gizli yazi grubu: VER'den once gorunur yapilir
        uyari_metni = len(metinler) == 1 and re.fullmatch(
            r"\s*(?:BU\s+PROGRAMDA\s+)?[ÜU]R[ÜU]N\s+YERLE[ŞS]T[İI]RME(?:\s+BULUNMAKTADIR)?[.\s]*",
            metinler[0].get("text") or "", re.I)
        if re.search(r"URUN_YERLESTIRME", grup_adi.upper()) or uyari_metni:
            metinler = []   # yazisi sabit etiket: canli uygulamalar yazi gondermeden oynatir
        diger = [d["name"] for d in cocuk if d not in (giris, cikis)
                 and (not gecis or d["name_path"] != gecis["degisim"])]
        sinif = "oge" if not metinler else ("kulakcik" if gizli else "tur")
        if sinif == "kulakcik" and diger:
            sinif = "sayfali"   # gizli + yazili + ara animasyonlu: sayfa sayfa ilerleyen grafik (FLOT gibi)
        if any(x["kod"] == grup_adi for x in gruplar):
            ust_ad = g["name_path"].rsplit("$", 1)[0].rsplit("$", 1)[-1]
            on_ek = re.sub(r"^KJ_|_ALL$|_GROUP$", "", ust_ad.upper()) or ust_ad.upper()
            grup_adi = f"{on_ek}_{grup_adi}"
        alanlar = []
        belirsiz = False
        for i, m in enumerate(metinler[:2]):
            yol = kisa.get(m["name_path"]) or m["name_path"]
            if yol.startswith("!"):
                adaylar = [c for c in cons if kisa.get(c["name_path"]) == yol]
                secenek = [("", "Kararı ertele")]
                for c in adaylar:
                    tam = c["name_path"]
                    if sum(x["name_path"] == tam for x in adaylar) == 1:
                        secenek.append((tam, tam + " · " + tek_satir(c.get("text") or "")[:36]))
                secim = ""
                if len(secenek) > 1:
                    secim = karar(f"alan:{grup_adi}:{i}", _etiket(grup_adi),
                                  f"{i+1}. satırın kısa yolu birden fazla hedefe gidiyor. Hangi alan kullanılsın?",
                                  secenek, "")
                belirsiz |= not secim
                yol = secim or yol.lstrip("!")
            alanlar.append(yol)
        gruplar.append({
            "kod": grup_adi, "etiket": _etiket(grup_adi), "sinif": sinif,
            "ust_yol": g["name_path"].rsplit("$", 1)[0],
            "giris": giris["name_path"], "cikis": cikis["name_path"],
            "ust": alanlar[0] if alanlar else None,
            "alt": alanlar[1] if len(alanlar) > 1 else None,
            "metin_sayisi": len(metinler),
            "ornek_metin": [tek_satir(m.get("text", ""))[:40] for m in metinler],
            "diger_alt_director": diger,
            "fotolu": fotolu and bool(metinler),
            "dir_kalip": klasik, "degisim": gecis["degisim"] if gecis else None, "gorunur": gorunur,
            "alan_belirsiz": alan_belirsiz, "dayanak": dayanak,
            "kapsam": [d["name_path"] for d in kapsam],
            "tekil_degil": belirsiz,
        })
        if len(metinler) > 2 and sinif != "sayfali":
            sorular.append(f"{grup_adi}: {len(metinler)} yazı alanı var ({', '.join(m['name'] for m in metinler)}). "
                           "Uygulama yalnızca ilk ikisine yazar. Sayfalı bir grafikse (ROLL, DUA, FLOT gibi) üretici bunu "
                           "henüz desteklemiyor; listeden işaretini kaldırıp sonradan elle ekleyin.")
        if sinif == "sayfali":
            sorular.append(f"{grup_adi}: sayfalı grafik adayı ({', '.join(diger)}). "
                           "Geçiş ve kaynak alanları .via dosyasından eşleşirse Prova panelinde deneyebilirsiniz.")
        elif diger:
            sorular.append(f"{grup_adi}: giriş ve çıkış dışında başka animasyonlar da var ({', '.join(diger)}). "
                           "Uygulama bunları oynatmaz. Ayrı buton gerekiyorsa sonradan elle eklenir.")
        if belirsiz:
            sorular.append(f"{grup_adi}: kısa yazı yolu birden fazla hedefe gidiyor. Uygulama kararlarından tam yolu seçin "
                           "veya sahnede alana tekil bir ad verin.")

    # ---- cift yuvali grafikler: X_1 / X_2 ayni grafigin iki yuvasidir (metin degisirken biri cikar digeri girer).
    #      Uygulama tek yuva kullanir: en kucuk numarali kalir, digerleri plana alinmaz.
    aileler: dict[tuple[str, str], list[tuple[int, dict]]] = {}
    for t in gruplar:
        m = re.match(r"^(.*?)_(\d+)$", t["kod"])
        if m and not t.get("degisim"):
            aileler.setdefault((t["ust_yol"], m.group(1).upper()), []).append((int(m.group(2)), t))
    yuvali = []
    for (_, taban), uyeler in aileler.items():
        if len(uyeler) < 2 or len({(t["sinif"], t["alt"] is None) for _, t in uyeler}) != 1:
            continue
        uyeler.sort(key=lambda x: x[0])
        ana = uyeler[0][1]
        ana["ad"] = taban
        ana["etiket"] = _etiket(taban)
        ana["_yuvalar"] = [t for _, t in uyeler[1:] if t["ust"]]
        for _, t in uyeler[1:]:
            t["sinif"] = "yuva"
        yuvali.append(f"{taban} ({', '.join(t['kod'] for _, t in uyeler)})")
    if yuvali:
        sorular.append("Bu sahnede bazı grafikler iki yuvalı kurulmuş: " + "; ".join(yuvali) + ". "
                       "Yuva kullanımı reji ayarlarıyla değiştirilebilir.")

    # ---- ortak cikis: ayni yerde duran turlerin hepsini birden alan director (KJ_FULL_OUT, GENEL_KJ_OUT gibi).
    #      Canli uygulamalar KJ AL'da yuva cikislarini degil bunu oynatir; ayni cikisi paylasan turler arasinda
    #      (tekli <-> ciftli) gecis de cikis yapmadan dogrudan olur.
    ortaklar = []
    for d in dirs:
        if re.search(r"(^|_)(FULL|GENEL|TUM|HEPSI|ALL)(_KJ)?_(OUT|CIKIS)$", d["name"].upper()):
            ust_yol = d["name_path"].rsplit("$", 1)[0]
            # isim / telefon bandin yaninda durur ama kendi cikisiyla alinir; ortak cikis yalnizca bant satirlarinindir
            uyeler = [t for t in gruplar if t["ust_yol"] == ust_yol and t["sinif"] in ("tur", "yuva") and t["cikis"] != d["name_path"]
                      and not t.get("degisim") and not re.search(r"ISIM|TELEFON|(^|_)TEL(_|$)", t["kod"].upper())]
            if uyeler:
                for t in uyeler:
                    t["cikis"] = d["name_path"]
                ortaklar.append(f"{d['name']} ({', '.join(t.get('ad', t['kod']) for t in uyeler if t['sinif'] == 'tur')})")
    if ortaklar:
        sorular.append("Ortak çıkış bulundu: " + "; ".join(ortaklar) + ". KJ AL bu animasyonu oynatır. Bir şey yapmanız gerekmez.")

    transition.alanlari_bagla(gruplar, karar, sorun)

    # ---- sadelestirme: canli panellerde ayri buton OLMAYAN gruplar (REJI_KALIPLARI.md, "Panel sadelestirme") ----
    PLATFORM = r"INSTAGRAM|TWITTER|X|YOUTUBE|FACEBOOK|WHATSAPP|TIKTOK|TELEGRAM|TELEFON"
    sade = []
    girisler = {}
    for g in gruplar:
        ust_ad = g["giris"].rsplit("$", 2)[-2] if g["giris"].count("$") >= 2 else ""
        parcalar = g["kod"].split("_")
        yari = len(parcalar) // 2
        # (1) ayni director'u gosteren ikinci grup (TUM_YER_KOSE = YER_KOSE) ve adi iki kez yazilmis duz kopya (YER_KOSE_YER_KOSE)
        if g["sinif"] in ("tur", "oge") and (g["giris"] in girisler
                                               or (yari and parcalar[:yari] == parcalar[yari:] and any(x["kod"] == "_".join(parcalar[:yari]) for x in gruplar))):
            g["sinif"] = "kopya"
            sade.append(g["kod"])
            continue
        girisler.setdefault(g["giris"], g)
        # (2) sosyal medya hesaplari: SOSYAL_MEDYA grubunun altindaki platformlar
        if "$SOSYAL_MEDYA$" in g["giris"].upper() + "$" and re.fullmatch(PLATFORM, g["kod"].upper()):
            g["sosyal"] = True
    donusumlu = [g for g in gruplar if re.search(r"SOSYAL_MEDYA", g["kod"].upper()) and g["sinif"] == "oge"]
    for g in gruplar:
        if g["sinif"] != "oge":
            continue
        # (3) yazisi adindan bulunan tek satirlik grafik: instagram_text, x_text, tel_text, yer_text ...
        if not (g.get("sosyal") and donusumlu):
            adlar = [g["kod"].lower() + "_text", g["kod"].split("_")[0].lower() + "_text"] + (["tel_text"] if g["kod"].upper().startswith("TELEFON") else [])
            yazi = next((c for ad_ in adlar for c in con_by_name.get(ad_, []) if "text" in c), None)
            if yazi:
                g.update({"sinif": "tur", "ust": kisa.get(yazi["name_path"], "").lstrip("!") or yazi["name_path"], "alt": None,
                          "metin_sayisi": 1, "ornek_metin": [tek_satir(yazi.get("text", ""))[:40]]})
                continue
        # (4) donusumlu sosyal medya grubu varsa tek tek platformlar onun parcasidir; yazisi olmayan platform kullanilmaz
        if g.get("sosyal"):
            g["sinif"] = "parca"
            sade.append(g["kod"])
    if sade:
        sorular.append("Ayrı buton konmayan gruplar: " + ", ".join(sade) + ". Bunlar başka bir grafiğin kopyası ya da parçası "
                       "(canlı panellerde de ayrı butonları yok). Gerekirse listeden elle ekleyin.")

    # ---- bant onerisi ----
    ad = lambda t: t.get("ad", t["kod"])
    turler = [t for t in gruplar if t["sinif"] == "tur"]
    gruplu: dict[str, list[dict]] = {}
    for t in turler:
        gruplu.setdefault(_anahtar(ad(t)), []).append(t)
    bantlar, ozeller, yalniz_ciftli = [], [], []

    degisimli = transition.bant_ailesi(turler)
    if degisimli:
        ana = next((t for t in degisimli if re.fullmatch(r"(HABER|NORMAL|STANDART|TEK)?_?KJ", t["kod"])), degisimli[0])
        for t in degisimli:
            taban = re.sub(r"_?KJ$", "", t["kod"]) or t["kod"]
            t["etiket"] = _etiket(taban)
            bantlar.append({"anahtar": "" if t is ana else taban, "etiket": "NORMAL" if t is ana else _etiket(taban),
                            "tek": t["kod"], "cift": t["kod"]})
        degisim_kod = {t["kod"] for t in degisimli}
        for k_ in list(gruplu):
            gruplu[k_] = [x for x in gruplu[k_] if x["kod"] not in degisim_kod]
        sorular.append("INTRA içeren bantlarda aynı türün yeni metni değişim animasyonuyla verilir.")

    # Satir bazli bant (NTR HT sahnesi): ust ve alt satir ayri director'la girer (UST_KJ_DEGIS / ALT_KJ_DEGIS),
    # alt satir ayri alinir (ALT_KJ_OUT), ciftli = tekli + alt satir. Ayni yerdeki UST_x / ALT_x cifti tek banttir.
    satirli = set()
    for u in turler:
        if not re.search(r"(^|_)UST_", ad(u)) or u["alt"] is not None:
            continue
        alt_ad = re.sub(r"(^|_)UST_", r"\1ALT_", ad(u), count=1)
        a = next((t for t in turler if ad(t) == alt_ad and t["ust_yol"] == u["ust_yol"] and t["alt"] is None), None)
        if not a:
            continue
        cikislar = sorted((d for d in dirs if d["name_path"].rsplit("$", 1)[0] == u["ust_yol"]
                           and re.fullmatch(r"ALT_(\w+_)?(OUT|CIKIS)", d["name"].upper()) and "DEGIS" not in d["name"].upper()),
                          key=lambda d: len(d["name"]))
        if not cikislar:
            continue
        ilk = not bantlar
        yer = re.sub(r"^KJ_|_ALL$|_GROUP$", "", u["ust_yol"].rsplit("$", 1)[-1].upper())
        bantlar.append({"anahtar": "" if ilk else yer, "etiket": "NORMAL" if ilk else _etiket(yer), "tek": u["kod"], "cift": u["kod"],
                        "alt_satir": a["kod"], "alt_cikis": cikislar[0]["name_path"]})
        satirli |= {u["kod"], a["kod"]}
        u["etiket"], a["etiket"] = ("ÜST SATIR", "ALT SATIR") if ilk else (_etiket(yer) + " ÜST", _etiket(yer) + " ALT")
    if satirli:
        sorular.append("Bu sahnede alt bant satır satır kurulmuş: üst ve alt satır ayrı animasyonla giriyor. Uygulama TEKLİ'de üst "
                       "satırı, ÇİFTLİ'de üst satırın ardından alt satırı verir; yazı değişince yalnızca değişen satır döner. "
                       "Bir şey yapmanız gerekmez.")
        # bandin kendi parcalari (UST_KJ, ALT_KJ gibi yazisiz director'lar) ayri buton olmaz
        yerler = {t["ust_yol"] for t in turler if t["kod"] in satirli}
        for o in gruplar:
            if o["sinif"] == "oge" and o["ust_yol"] in yerler and re.fullmatch(r"(UST|ALT)_KJ|KJ", o["kod"].upper()):
                o["sinif"] = "bant_parcasi"
    for t in turler:
        if t["kod"] in satirli:
            gruplu[_anahtar(ad(t))] = [x for x in gruplu.get(_anahtar(ad(t)), []) if x["kod"] not in satirli]

    for anahtar, liste in gruplu.items():
        tekli = [t for t in liste if t["alt"] is None]
        ciftli = [t for t in liste if t["alt"] is not None]
        if tekli and ciftli:
            secim = {}
            for satir, adaylar_, soz in (("tek", tekli, "TEKLİ"), ("cift", ciftli, "ÇİFTLİ")):
                secim[satir] = adaylar_[0]["kod"]
                if len(adaylar_) > 1:
                    secim[satir] = karar(f"bant_{satir}:{anahtar}", (_etiket(anahtar) if anahtar else "NORMAL") + " bandı",
                                         f"Bu bandın {soz} grafiği hangisi? Sahnede birden fazla aday var.",
                                         [(t["kod"], t["kod"]) for t in adaylar_], adaylar_[0]["kod"])
            bantlar.append({"anahtar": anahtar, "etiket": _etiket(anahtar) if anahtar else "NORMAL",
                            "tek": secim["tek"], "cift": secim["cift"]})
        elif ciftli:
            yalniz_ciftli += ciftli
        else:
            for t in tekli:
                ozeller.append({"kod": t["kod"], "etiket": t["etiket"] + " VER"})
    # Tek basina kalan iki satirli tur: ana bantla ayni yerde duruyorsa banttir (SAG DSF, UZUN gibi),
    # baska yerde duruyorsa kendi butonu olan ayri grafiktir (isim + unvan, telefon gibi).
    normal = next((b for b in bantlar if b["anahtar"] == ""), None)
    normal_yeri = next((t["ust_yol"] for t in turler if normal and t["kod"] == normal["tek"]), None)
    for t in yalniz_ciftli:
        isim_gibi = t.get("fotolu") or re.search(r"ISIM|TELEFON|(^|_)TEL(_|$)|KONUK", t["kod"].upper())   # isim + unvan: bant degil
        bant_mi = not isim_gibi and (normal_yeri is None or t["ust_yol"] == normal_yeri)
        if not isim_gibi and normal is not None:   # tek bant oysa soru yok: o ana banttir
            bant_mi = karar(f"tur:{t['kod']}", t["etiket"], "İki satırlı bu grafik bir alt bant mı, yoksa kendi butonu olan ayrı bir grafik mi?",
                            [("bant", "Alt bant (TEKLİ / ÇİFTLİ ile verilir)"), ("ozel", "Ayrı grafik (kendi VER / AL butonu)")],
                            "bant" if bant_mi else "ozel", guven="yuksek") == "bant"
        if bant_mi:
            # Adi yalnizca TEK / CIFT / KJ'den olusan bant (KJ_TEK) ana banttir; ana bant zaten varsa kendi koduyla ayri bant olur
            anahtar_ = _anahtar(ad(t))
            if anahtar_ == "" and any(b["anahtar"] == "" for b in bantlar):
                anahtar_ = t["kod"]
            bantlar.append({"anahtar": anahtar_, "etiket": t["etiket"], "tek": t["kod"], "cift": t["kod"]})
        else:
            ozeller.append({"kod": t["kod"], "etiket": t["etiket"] + " VER"})
    # NORMAL bant basa
    bantlar.sort(key=lambda b: (b["anahtar"] != "", b["etiket"]))
    if len(bantlar) > 1:
        eski_ana = next((b for b in bantlar if b["anahtar"] == ""), None)
        secilen = karar("ana_bant", "Ana bant", "Her zaman kullanılan ana (NORMAL) bant hangisi? Program açılınca bu seçili gelir.",
                        [(b["tek"], f"{b['etiket']}  ({b['tek']})") for b in bantlar], (eski_ana or bantlar[0])["tek"],
                        guven="yuksek" if eski_ana and (_anahtar(eski_ana["tek"]) == "" or re.search(r"HABER|NORMAL|STANDART", eski_ana["tek"].upper())
                                                        or "STANDART" in next((t["giris"] for t in turler if t["kod"] == eski_ana["tek"]), "").upper()) else "dusuk")
        yeni_ana = next(b for b in bantlar if b["tek"] == secilen)
        if yeni_ana is not eski_ana:
            if eski_ana:
                eski_ana["anahtar"] = _anahtar(eski_ana["tek"]) or eski_ana["tek"]
                eski_ana["etiket"] = _etiket(eski_ana["anahtar"])
            yeni_ana["anahtar"], yeni_ana["etiket"] = "", "NORMAL"
            bantlar.sort(key=lambda b: (b["anahtar"] != "", b["etiket"]))
    if not any(b["anahtar"] == "" for b in bantlar):
        sorular.append("Ana KJ bandını bulamadım. Sağdaki listede BANT bölümünde, her zaman kullandığınız "
                       "normal bandın satırındaki \"ana bant\" seçeneğini işaretleyin.")

    tur_by_bant = {t["kod"]: t for t in turler if t.get("degisim")}
    # Kose etiketleri (SICAK, SON DAKIKA KOSE, OZEL HABER, SON DURUM ...) canli panellerde ayri buton degildir: bantla
    # birlikte girip cikan tek secimli KULAKCIK'tir. Adi bir bandin adiyla eslesen kose o banda baglanir: bant secilince
    # kendiliginden secilir (Gece Hatti: Son Dakika bandi + Son Dakika Kose).
    # (d) kalibinda logo, adi eslesen bandin kosesidir (ozelhaberlogo -> ozelhaberkj). Ana bandin logosu (haberlogo) her
    # bantla birlikte girer ve KJ AL ile birlikte cikar.
    def _nrm(s):
        return re.sub(r"(KJ|LOGO)$", "", re.sub(r"[^A-Z0-9]", "", s.upper()))
    for o in gruplar:
        if o["sinif"] != "oge" or not o.get("dir_kalip"):
            continue
        b = next((b for b in bantlar if tur_by_bant.get(b["tek"]) and _nrm(o["kod"]) == _nrm(b["tek"])), None)
        if b is None:
            continue
        if b["anahtar"] == "":
            o["bantla"] = True
        else:
            o["sinif"] = "kulakcik"
            b["kulakcik"] = _anahtar(o["kod"]) or o["kod"]

    ETIKET = r"^(KJ_)?(AZ_SONRA|SON_DAKIKA|SON_DURUM|SICAK(_(HABER|GELISME))?|OZEL_HABER|FLAS|BIRAZDAN)(_DSF)?(_\d+)?(_KOSE)?$"
    bant_anahtarlari = {b["anahtar"]: b for b in bantlar if b["anahtar"]}
    for o in gruplar:
        if o["sinif"] != "oge":
            continue
        ust_ad = o["giris"].rsplit("$", 2)[-2] if o["giris"].count("$") >= 2 else ""
        adaylar_ = [re.sub(r"_KOSE$", "", x.upper()) for x in (ust_ad, o["kod"]) if x]
        bagli = next((bant_anahtarlari[x] for x in adaylar_ if x in bant_anahtarlari), None)
        if bagli or re.match(ETIKET, o["kod"].upper()):
            o["sinif"] = "kulakcik"
            if bagli and not bagli.get("kulakcik"):
                bagli["kulakcik"] = _anahtar(o["kod"]) or o["kod"]

    bagli_kulakciklar = {b.get("kulakcik") for b in bantlar}
    for o in gruplar:
        if o["sinif"] not in ("oge", "kulakcik") or o.get("bantla") or (_anahtar(o["kod"]) or o["kod"]) in bagli_kulakciklar:
            continue   # banda bagli olanlar belli: soru yok
        o["sinif"] = karar(f"oge:{o['kod']}", o["etiket"], "Yazısı olmayan bu grafik nasıl kullanılıyor?",
                           [("oge", "Ayrı VER / AL butonu"), ("kulakcik", "Kulakçık: bantla birlikte girer çıkar"),
                            ("kullanilmaz", "Kullanılmıyor, buton koyma")], o["sinif"], guven="yuksek")

    kulakciklar = [{"anahtar": _anahtar(k["kod"]) or k["kod"], "etiket": _etiket(_anahtar(k["kod"]) or k["kod"]).replace("4 5G", "4.5G"),
                    "giris": k["giris"], "cikis": k["cikis"]}
                   for k in gruplar if k["sinif"] == "kulakcik"]
    ogeler = [dict({"anahtar": o["kod"].lower(), "etiket": o["etiket"], "giris": o["giris"], "cikis": o["cikis"]},
                   **({"bantla": True} if o.get("bantla") else {}))
              for o in gruplar if o["sinif"] == "oge"]
    if not detay_var:
        sorular.insert(0, "Tarama --details olmadan yapilmis: metin ve gorunurluk bilgisi yok, siniflandirma eksik olur. "
                          "vizscan.py --details ile yeniden tarayin.")
    kapali = [d["name_path"] for d in model["directors"] if d.get("open") is False and re.search(r"[0-9A-Za-z]", d["name"])]
    if kapali:
        sorular.insert(0, f"{len(kapali)} director Artist'te kapalı olduğu için içi okunamadı: " + ", ".join(kapali[:12])
                       + ("..." if len(kapali) > 12 else "") + ". Artist'te Stage panelinde bu dalları açıp sahneyi kaydedin, sonra yeniden tarayın.")

    # Ozel butonlar banttan bagimsizdir (KJ ekrandayken verilir, kendi AL'i vardir). Isim ve telefon ayni yeri
    # paylasir: biri girerken digeri cikar. Digerleri kendi alanindadir.
    ozel_kodlar = {o["kod"] for o in ozeller}

    def alan(t):
        if t["kod"] not in ozel_kodlar:
            return None
        k = t["kod"].upper()
        if t.get("sosyal"):
            return "sosyal"   # hesaplar ayni yeri ve tek AL'i paylasir: biri girerken digeri cikar
        return "isimlik" if re.search(r"ISIM|TELEFON|(^|_)TEL(_|$)", k) and "FOTO" not in k and not t.get("fotolu") else t["kod"].lower()

    # ---- canli uygulamalardan ogrenilen ayrintilar (REJI_KALIPLARI.md) ----
    tam_yol = {v.lstrip("!"): k for k, v in kisa.items() if v}

    def ayirac_bul(alt_yol):
        """Alt satirin yanindaki ayirac (isim / unvan arasindaki cizgi): alt satir bosken gizlenir."""
        if not alt_yol:
            return None
        tam = tam_yol.get(alt_yol, alt_yol)
        aday = [c for c in cons if re.fullmatch(r"AY[IR]R?A[CÇ]|AYRAC|AYIRICI|SEPARATOR|SEPERATOR|CIZGI", c["name"].upper())
                and c["name_path"].count("$") > 1 and tam.startswith(c["name_path"].rsplit("$", 1)[0] + "$")]
        return max(aday, key=lambda c: len(c["name_path"]))["name_path"] if aday else None

    def resim_bul(t):
        """Fotografli grafigin resim container'i (adindan): ..._IMAGE_SEC, FOTO, RESIM."""
        if not (t.get("fotolu") or re.search(r"FOTO|RESIM", t["kod"].upper())) or not t["ust"]:
            return None
        kok = "$" + tam_yol.get(t["ust"], t["ust"]).split("$")[1] + "$"
        aday = [c for c in cons if c["name_path"].startswith(kok) and "text" not in c
                and re.search(r"(FOTO|IMAGE|IMG|RESIM)\w*_(SEC|SELECT)$|^(FOTO|RESIM|IMAGE)$", c["name"].upper())]
        if not aday:
            return None
        k_ = kisa.get(aday[0]["name_path"], "")   # sag / sol kopyasi varsa ad tekil degildir: tam yol
        return aday[0]["name_path"] if not k_ or k_.startswith("!") else k_

    def tur_kaydi(t):
        k = {"kod": t["kod"], "etiket": t["etiket"], "giris": t["giris"], "cikis": t["cikis"], "ust": t["ust"], "alt": t["alt"]}
        if t.get("_yuvalar"):   # her yuvanin kendi cikisi da tutulur: AL'da hepsi oynatilir (hangi yuva ekrandaysa o cikar)
            k["yuvalar"] = [{"giris": y["giris"], "cikis": y["cikis"], "ust": y["ust"], "alt": y["alt"]} for y in t["_yuvalar"]]
            for y in k["yuvalar"]:
                if ayirac_bul(y["alt"]):
                    y["ayirac"] = ayirac_bul(y["alt"])
        if alan(t):
            k["alan"] = alan(t)
        if t.get("degisim"):
            k["degisim"] = t["degisim"]
        if t.get("gorunur"):
            k["gorunur"] = t["gorunur"]
        if ayirac_bul(t["alt"]):
            k["ayirac"] = ayirac_bul(t["alt"])
        if resim_bul(t):
            k["resim"] = {"container": resim_bul(t)}
        return k

    # Ozel turun metin kaynagi ve kisayolu. Canli uygulamalarda isim / telefon ayri bir ISIMLER listesinden
    # (isim + unvan), lokasyon gibi tek satirlik etiketler kendi kutusundan verilir; F3 isim, F2 telefon, F4 AL.
    tur_by_kod = {t["kod"]: t for t in turler}
    bos_tuslar = {"ISIM": "F3", "TEL": "F2"}
    for o in ozeller:
        k = o["kod"].upper()
        if tur_by_kod[o["kod"]].get("sosyal") or (tur_by_kod[o["kod"]].get("dir_kalip") and tur_by_kod[o["kod"]]["alt"] is None):
            o["kaynak"] = "kutu"   # hesap adi / yer / spiker: butonun ustundeki kutudan
            continue
        fotolu = bool(tur_by_kod[o["kod"]].get("fotolu")) or "FOTO" in k
        isim_gibi = fotolu or bool(re.search(r"ISIM|TELEFON|(^|_)TEL(_|$)|KONUK|TITR", k))
        if isim_gibi:
            o["kaynak"] = "isim"
        elif tur_by_kod[o["kod"]]["alt"] is None and re.search(r"LOKASYON|KONUM|SEHIR|CANLI|ETIKET|(^|_)YER(_|$)", k):
            o["kaynak"] = "kutu"
        if isim_gibi and not fotolu:
            for parca, tus in list(bos_tuslar.items()):
                if parca in k:
                    o["tus"] = tus
                    del bos_tuslar[parca]
                    if "F4" not in [x.get("al_tus") for x in ozeller]:
                        o["al_tus"] = "F4"
                    break
    for o in ozeller:
        if "kaynak" in o or tur_by_kod[o["kod"]]["alt"] is not None:
            continue   # adindan belli olanlar (isim, telefon, lokasyon ...) ve iki satirlilar sorulmaz
        secim = karar(f"kaynak:{o['kod']}", o["etiket"].removesuffix(" VER"), "Bu grafiğin yazısı nereden verilsin?",
                      [("liste", "KJ listesinde seçili satırdan"), ("kutu", "Butonun üstündeki kendi yazı kutusundan"),
                       ("isim", "İSİMLER listesinden")], "liste")
        if secim != "liste":
            o["kaynak"] = secim
    for t in turler:
        if t.get("fotolu") and resim_bul(t):
            sorular.append(f"{t['etiket']}: fotoğraflı grafik. Butonunun üstüne GÖZAT konur; seçilen resim yazıyla birlikte gönderilir. "
                           "Dosya adında boşluk olmamalı ve yol engine bilgisayarının görebildiği bir yol olmalı.")
    if any(o.get("kaynak") == "isim" for o in ozeller):
        sorular.append("İsim / telefon gibi grafiklerin yazısı ayrı bir İSİMLER listesinden (isim + ünvan) verilir; "
                       "lokasyon gibi tek satırlık etiketlerin kendi yazı kutusu olur. Bir şey yapmanız gerekmez.")

    # Yazili oge: adini tasiyan container'in altinda tek bir yazi alani varsa (yazili logo gibi) VER'de o da yazilir.
    for o in ogeler:
        kod = next((g["kod"] for g in gruplar if g["giris"] == o["giris"]), "")
        yazilar = [c for kap in con_by_name.get(kod, []) for c in cons
                   if "text" in c and c["name_path"].startswith(kap["name_path"] + "$")]
        # Yalnizca logo / etiket gibi adlarda; yazi alani da adindan secilir (logo_text; golge ve parlama kopyalari degil).
        adli = sorted([c for c in yazilar if re.search(r"TEXT|YAZI|METIN", c["name"].upper())
                       and re.search(r"LOGO|ETIKET|BASLIK", c["name"].upper())], key=lambda c: len(c["name"]))
        if not adli and re.search(r"LOGO|CORNER", kod.upper()):   # logo yazisi baska grupta: ayni ust grupta LOGO..TEXT adli alan
            kok = "$" + o["giris"].split("$")[1] + "$"
            adli = sorted([c for c in cons if "text" in c and c["name_path"].startswith(kok) and c.get("active") is not False
                           and {"LOGO", "TEXT"} <= set(c["name"].upper().split("_"))],
                          key=lambda c: (not c.get("text"), len(c["name"])))
        if adli and re.search(r"LOGO|ETIKET|BASLIK|CORNER", kod.upper()):
            o["metin"] = {"container": kisa.get(adli[0]["name_path"], "").lstrip("!") or adli[0]["name_path"]}
            o["kj_ile"] = False   # "KJ ile" kutusu gorunur, isaretsiz baslar

    sonuc = {
        "sahne": model["scene"]["name"],
        "turler": [tur_kaydi(t) for t in turler],
        "bantlar": bantlar,
        "kulakciklar": kulakciklar,
        "ozeller": ozeller,
        "ogeler": ogeler,
        "sorular": sorular,
        "kararlar": kararlar,
        "_gruplar": gruplar,
    }
    if dir_kalip:   # bu sahnelerde animasyon basa sarilip devam ettirilir (STAGE START, SHOW 0.0, CONTINUE)
        sonuc["oynatma"] = "goster_devam"
    if ogren:
        ogrenileni_uygula(sonuc)
        kararlar = sonuc["kararlar"]
    from .karar import karar_ver
    karar_ver(model, sonuc, karar, ogren=ogren)
    transition.incele(model, sonuc, gecisler, sorun, karar)
    return sonuc


OGRENILEN = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "ogrenilen")


def _karar_dosyasi(sahne):
    # Arşivdeki sahne adı dosya yolu olarak yorumlanmamalı.
    if not sahne or re.search(r'[<>:"/\\|?*\x00-\x1f]', sahne) or sahne in (".", ".."):
        import hashlib
        sahne = "sahne_" + hashlib.sha256(sahne.encode()).hexdigest()
    return os.path.join(OGRENILEN, sahne + ".json")


def _ogrenilen_oku(sahne: str) -> dict:
    yol = _karar_dosyasi(sahne)
    if not os.path.exists(yol):
        return {}
    with open(yol, encoding="utf-8") as f:
        return json.load(f)


def yanitlar(sahne: str) -> dict:
    """Rejinin bu sahne icin verdigi yanitlar: {karar kimligi: deger}."""
    return _ogrenilen_oku(sahne).get("yanitlar") or {}


def yanit_kaydet(sahne: str, kimlik: str, deger) -> None:
    """Yaniti sahnenin dosyasina yazar (deger None: yanit silinir, arac yeniden tahmin eder)."""
    o = _ogrenilen_oku(sahne)
    y = dict(o.get("yanitlar") or {})
    if deger is None:
        y.pop(kimlik, None)
    else:
        y[kimlik] = deger
    if y:
        o["yanitlar"] = y
    else:
        o.pop("yanitlar", None)
    yol = _karar_dosyasi(sahne)
    if not o:
        if os.path.exists(yol):
            os.remove(yol)
        return
    os.makedirs(OGRENILEN, exist_ok=True)
    with open(yol, "w", encoding="utf-8") as f:
        json.dump(o, f, ensure_ascii=False, indent=2)


def ogrenileni_uygula(an: dict) -> None:
    """
    Sahneden okunamayan, canli uygulamadan ogrenilmis ayarlari analize isler: ogrenilen/<sahne adi>.json.
    Bicim: {"fon": {...}, "turler" | "ozeller" | "ogeler" | "bantlar": {anahtar: {alan: deger | null (sil)}},
            "cikar": {grup: [anahtar]}, "ekle": {grup: [kalem]}}
    """
    o = {k: v for k, v in _ogrenilen_oku(an["sahne"]).items() if k not in ("yanitlar", "aciklama")}
    if not o:
        return
    an["_ogrenilen_var"] = True   # buton adlari canli panelden: plan onarilirken eski etiketler bunlarin onune gecmez
    # ogrenilen ayarin zaten belirledigi grafikler sorulmaz
    belli = {k.lower() for g in ("ogeler", "kulakciklar", "ozeller", "turler") for k in list(o.get(g, {})) + list(o.get("cikar", {}).get(g, []))}
    belli |= {x.get("anahtar", x.get("kod", "")).lower() for g in ("ogeler", "kulakciklar", "ozeller") for x in o.get("ekle", {}).get(g, [])}
    an["kararlar"] = [k for k in an["kararlar"] if k["yanitlandi"] or k["id"].split(":", 1)[-1].lower() not in belli
                      or k["id"].split(":")[0] not in ("oge", "kaynak", "tur")]
    for grup, anahtar in (("turler", "kod"), ("ozeller", "kod"), ("ogeler", "anahtar"), ("bantlar", "anahtar"), ("kulakciklar", "anahtar")):
        cikar = set(o.get("cikar", {}).get(grup, []))
        an[grup] = [x for x in an[grup] if x[anahtar] not in cikar]
        for x in an[grup]:
            for k, v in (o.get(grup, {}).get(x[anahtar]) or {}).items():
                if v is None:
                    x.pop(k, None)
                else:
                    x[k] = v
        # Analiz geliştikçe daha önce elle eklenen kalemler de keşfedilebilir.
        # Kullanıcının buton adı, süre ve diğer özel seçimlerini koru.
        ek = {x[anahtar]: x for x in o.get("ekle", {}).get(grup, [])}
        an[grup] = [x for x in an[grup] if x[anahtar] not in ek] + list(ek.values())
    if o.get("fon"):
        an["fon"] = o["fon"]
    for ad in ("akis", "adaylar", "sayfa_baglari", "reji_profili"):
        if ad in o:
            an[ad] = o[ad]
    if o.get("oynatma"):
        an["oynatma"] = o["oynatma"]
    if o.get("kelebek_ayar"):   # kelebeklerin katmani / arka plan klibi (ayni programin kelebek sahneleri icin)
        an["kelebek_ayar"] = o["kelebek_ayar"]
    an["sorular"].append(f"Bu sahne için canlı uygulamadan öğrenilmiş ayarlar uygulandı (ogrenilen\\{an['sahne']}.json): "
                         "zemin (FON) seçenekleri, logo yazısı, buton adları. Bir şey yapmanız gerekmez.")


def rapor(a: dict) -> str:
    L = [f"# Sahne analizi: {a['sahne']}", ""]
    L.append(f"{len(a['turler'])} metinli tür, {len(a['bantlar'])} bant, {len(a['kulakciklar'])} kulakçık, "
             f"{len(a['ozeller'])} özel tür, {len(a['ogeler'])} metinsiz grafik.")
    L += ["", "## Bantlar (TEKLİ / ÇİFTLİ)", "", "| Bant | Tekli | Çiftli |", "|---|---|---|"]
    L += [f"| {b['etiket']} | {b['tek']} | {b['cift']} |" for b in a["bantlar"]]
    L += ["", "## Kulakçıklar (bandın üstüne eklenir, metin yazılmaz)", ""]
    L += [f"- {k['etiket']}: `{k['giris']}`" for k in a["kulakciklar"]] or ["- yok"]
    L += ["", "## Özel türler (kendi VER butonu, tek satır)", ""]
    L += [f"- {o['etiket']} ({o['kod']})" for o in a["ozeller"]] or ["- yok"]
    L += ["", "## Metinsiz grafikler (ayrı VER/AL)", ""]
    L += [f"- {o['etiket']}: `{o['giris']}`" for o in a["ogeler"]] or ["- yok"]
    L += ["", "## Gruplar (ham)", "", "| Grup | Sınıf | Üst | Alt | Örnek metin |", "|---|---|---|---|---|"]
    L += [f"| {g['kod']} | {g['sinif']} | `{g['ust'] or '-'}` | `{g['alt'] or '-'}` | {' / '.join(g['ornek_metin'])} |" for g in a["_gruplar"]]
    from . import transition
    L += transition.rapor(a.get("transition"), a.get("reji", {}).get("akis", {}))
    L += ["", "## Reji profilleri", ""]
    for t in a.get("oneriler", []):
        L.append(f"- {t['kod']} · {t['profil']} — " + " ".join(t["neden"]))
    L += ["", "## Diğer sahnelerden yerel model önerileri", ""]
    for t in a.get("tahminler", []):
        L.append(f"- {t['kod']} · {t['sinif']} ({t['destek']}/{t['komsu']} benzer sahne) " + ", ".join(t["kaynak"]))
    L += ["", "## Kararlar (aracin tahmini; rejiye sorulur, yanit sahneyle saklanir)", ""]
    for k in a.get("kararlar", []):
        L.append(f"- `{k['id']}` {k['konu']}: {k['soru']}  " + " | ".join(
            ("**" + s["etiket"] + "**" if s["deger"] == k["secili"] else s["etiket"]) + f" (`{s['deger']}`)" for s in k["secenekler"])
            + ("  — reji yanıtladı" if k["yanitlandi"] else "  — tahmin"))
    L += ["", "## Sorular (rejiye sorulacak)", ""]
    L += [f"{i}. {s}" for i, s in enumerate(a["sorular"], 1)] or ["- yok"]
    return "\n".join(L) + "\n"
