"""Arşiv kanıtı, öneriler ve sahneye özel operatör kararları. Ağ erişimi yok."""
from __future__ import annotations

from collections import Counter

from . import reji
from .davranis import davranis_analizi
from .via import read_via, verify_chunks


def arsiv_oku(path, scene=None, klasor=None):
    """Kaynak kodunu ve ham komutları tarama JSON'una taşımadan bağlantıları sakla."""
    m = read_via(path, scene, klasor, details=True)
    b = davranis_analizi(m)
    detay = m.pop("details")
    eksik = list(detay["warnings"])
    kontrol = verify_chunks(path, scene, klasor)
    if kontrol["bad_chunks"] or not kontrol["chunks"]:
        eksik.append("Arşiv parçalarının sağlaması doğrulanamadı.")
    k = {"gruplar": b["gruplar"], "ozet": b["ozet"], "sorun": [], "kopya": [],
         "kosul": [], "eksik": eksik, "gecis": [], "cikis": {}}
    for x in b["komutlar"]:
        if x["durum"] != "tekil":
            k["sorun"].append({"director": x["kaynak"], "hedef": x.get("hedef", x["kanal"]),
                               "durum": x["durum"], "action": x["action"]})
            continue
        if x["tur"] == "director" and x["islem"] == "CONTINUE" and x["zaman"] == 0:
            k["cikis"].setdefault(x["kaynak"], []).append(x["yollar"][0])
        for e in x.get("etkiler", []):
            if e["tur"] == "kopya" and len(e["yollar"]) == 1:
                k["kopya"].append({"director": x["kaynak"], "kaynak": e["yollar"][0],
                                   "hedef": x["yollar"][0], "tip": e["alan"], "zaman": x["zaman"]})
            elif e["tur"] == "zaman_kontrolu" and e["tekil"]:
                k["kosul"].append({"director": x["kaynak"], **e})
    # Ortak kaynakları kullanan iki veya daha fazla hedef ve çoklu olaylı geçiş.
    olay = Counter(e["director"] for e in detay["events"])
    for d, adet in olay.items():
        if adet < 2:
            continue
        kop = [x for x in k["kopya"] if x["director"] == d]
        for kaynak in sorted({x["kaynak"] for x in kop}):
            hedef = {x["hedef"] for x in kop if x["kaynak"] == kaynak}
            if len(hedef) >= 2:
                k["gecis"].append({"director": d, "kaynak": kaynak, "hedefler": sorted(hedef)})
    m["kanit"] = k
    return m


def _gerekce(t, profil):
    if profil == "satirli":
        return "Üst ve alt satırların ayrı girişleri var."
    if profil == "resimli":
        return "Görsel alanı " + t["resim"]["container"]
    if profil == "isim":
        return "Ad ve unvan için isim listesi seçilmiş."
    if profil.startswith("bant"):
        return "Bant eşlemesi ve " + ("iki metin alanı." if t.get("alt") else "tek metin alanı.")
    return "Bağımsız VER ve AL girişleri."


def karar_ver(model, an, sor, *, ogren=True):
    kanit = model.get("kanit", {})
    for ad in an.get("adaylar", []):
        grup, kod = ad.split(":", 1)
        alan, id_ = ("ozeller", "kod") if grup == "ozel" else ("ogeler", "anahtar")
        aday = next((x for x in an[alan] if x[id_] == kod), None)
        if aday and grup == "oge":
            # Panel adayına ikinci kez, çelişen bir "nasıl kullanılıyor" sorusu sorma.
            an["kararlar"][:] = [x for x in an["kararlar"] if x["id"].lower() != ad.lower()]
        if aday and sor("aday:" + ad, aday["etiket"], "Sahnede mevcut. Bu panelden yönetiliyor mu?",
                        [("hayir", "Panel dışında"), ("evet", "Panele ekle")], "hayir") == "hayir":
            an[alan].remove(aday)
            if grup == "ozel" and not any(kod in (b["tek"], b["cift"], b.get("alt_satir")) for b in an["bantlar"]):
                an["turler"] = [x for x in an["turler"] if x["kod"] != kod]
    # Eski taramalarda doğrulanmayan bağlantıları kesin kabul etme.
    gruplar = [] if kanit.get("eksik") else kanit.get("gruplar", [])
    sorunlu = {s["director"] for s in kanit.get("sorun", [])}
    profiller = reji.kurallar(an)
    rapor, secimler = [], {}
    for t in an["turler"]:
        kod = t["kod"]
        profil = profiller[kod][0]
        neden = [_gerekce(t, profil)]
        yuvalar = [t] + (t.get("yuvalar") or [])
        girisler = {y["giris"] for y in yuvalar}
        grup = next((g for g in gruplar if girisler <= set(g)), None)
        risk = bool((girisler | {t["cikis"]}) & sorunlu)
        ayar = {}
        if grup:
            neden.append(f"{len(grup)} giriş birbirini SHOW START ile başlangıca alıyor.")
        if len(yuvalar) > 1:
            tekil = len(girisler) == len(yuvalar) == len({y["ust"] for y in yuvalar})
            neden.append(f"{len(yuvalar)} yuva bulundu. Başlangıca alma, dönüşümlü kullanımın kanıtı değildir.")
            if not tekil:
                risk = True
                ayar["yuva_dondur"] = False
                neden.append("Aynı giriş veya metin yolu tekrarlanıyor. İlk yuva seçildi.")
            elif kanit:
                ayar["yuva_dondur"] = sor("yuva:" + kod, t["etiket"],
                    "Yeni içerikte hangi yuva kullanılsın? " + neden[-1],
                    [("donusum", "Sıradaki yuva"), ("sabit", "İlk yuva")],
                    "donusum" if grup or profil == "satirli" else "sabit") == "donusum"
        if any(y.get("ayirac") for y in yuvalar):
            ayar["ayiraci_yonet"] = True
            neden.append("Ayraç tanımlı. Alt satır boşsa gizlenir.")
        if t.get("degisim"):
            neden.append("Yenileme director'ı " + t["degisim"])
        if any(x["director"] == t["cikis"] for x in kanit.get("kosul", [])):
            neden.append("Çıkış scripti giriş zamanını kontrol ediyor.")
        if risk:
            neden.append("Bağlantılar tekil değil veya eksik. Prova önerilir.")
        if ayar and kanit:
            secimler[kod] = ayar
        rapor.append({"kod": kod, "profil": profil, "neden": neden, "kontrol": risk, "ayar": ayar})
    an["oneriler"] = rapor
    if secimler or an.get("akis") or an.get("reji_profili"):
        from pathlib import Path
        import re
        r = {}
        if ad := an.get("reji_profili"):
            if not re.fullmatch(r"[a-zA-Z0-9_-]+", ad):
                raise ValueError("Geçersiz reji profili")
            r = reji.oku(Path(__file__).resolve().parents[1] / f"reji.{ad}.json")
        if secimler:
            r["turler"] = {**secimler, **r.get("turler", {})}
        if an.get("akis"):
            ortak, ozel = r.get("akis", {}), an["akis"]
            r["akis"] = {**ortak, **ozel, "kartlar": {**ortak.get("kartlar", {}), **ozel.get("kartlar", {})}}
        an["reji"] = r
    if kanit:
        from .prova import _sayfa
        for g in an.get("_gruplar", []):
            if g["sinif"] != "sayfali":
                continue
            sayfa = _sayfa(model, g)
            if not sayfa:
                an["sorular"].append(g["kod"] + " için kaynak ve geçiş eşleşmesi doğrulanamadı.")
                continue
            gecis, alanlar = sayfa
            bag = an.get("sayfa_baglari", {}).get(g["kod"], {})
            hedef = bag.get("sahne", "")
            bilgi = f"Ayrı sahne {hedef}. Dış sahne yollarını doğrulayın. " if hedef else ""
            eklensin = sor("sayfa:" + g["kod"], g["etiket"],
                           bilgi + f"{g['giris']} → {gecis} → {g['cikis']} akışı bulundu. "
                           "Prova sonrası yeni uygulamaya sayfa kontrolleri eklensin mi?",
                           [("prova", "Yalnızca prova"), ("ekle", "Uygulamaya ekle")], "prova")
            veri = {"kod": g["kod"], "etiket": g["etiket"], "giris": g["giris"], "gecis": gecis,
                    "cikis": g["cikis"], "alanlar": [list(x) for x in alanlar], **bag}
            an.setdefault("_sayfalar", []).append(veri)
            if eklensin == "ekle":
                an.setdefault("sayfalar", []).append(veri)
        for x in kanit.get("eksik", []):
            an["sorular"].append("Eksik arşiv verisi — " + x)
        sorunlar = kanit.get("sorun", [])
        if len(sorunlar) > 10:
            an["sorular"].append(f"{len(sorunlar)} komut doğrulanamadı. İlk 10 kayıt gösteriliyor.")
        for x in sorunlar[:10]:
            an["sorular"].append(f"A{x['action']} · {x['director']} → {x['hedef']} ({x['durum']})")
        for x in kanit.get("gecis", []):
            an["sorular"].append(f"{x['director']} geçişinde {x['kaynak']} kaynağı birden fazla alana kopyalanıyor.")
    if ogren:
        from .ogrenme import oner
        oner(model, an)


def plana_ekle(plan, an):
    """Kullanıcı dosyası ve mevcut plan her zaman öneriden önce gelir."""
    if an.get("sayfalar"):
        plan.setdefault("sayfalar", an["sayfalar"])
    if "reji" in plan:
        return
    secim = an.get("reji", {}).get("turler", {})
    bulunan = {t["kod"]: dict(secim[t["kod"]]) for t in plan.get("turler", []) if t["kod"] in secim}
    r = {k: v for k, v in an.get("reji", {}).items() if k != "turler"}
    if bulunan:
        r["turler"] = bulunan
    if r:
        plan["reji"] = r
