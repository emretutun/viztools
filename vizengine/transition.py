"""Director ve veri akışından geçiş çıkarımı. Motor veya dış veri kaynağı açmaz."""
from collections import Counter, defaultdict
from decimal import Decimal, InvalidOperation, ROUND_CEILING
import re


def aileler(directors):
    """Aynı dal ve adlandırma biçimini şart koş. Kısmi üçlülerden INTRA uydurma."""
    aday = defaultdict(lambda: defaultdict(list))
    yollar = Counter(d["name_path"].casefold() for d in directors)
    sorun, eslesen, engel = [], {}, set()
    for d in directors:
        ad = d["name"]
        ust = d["name_path"].rsplit("$", 1)[0]
        m = re.fullmatch(r"(dir_)?(in|intra|out)_(.+)", ad, re.I)
        son = re.fullmatch(r"(.+)_(in|out|intra)", ad, re.I)
        if m:
            bicim, isim, tur = "dir" if m[1] else "onek", m[3], m[2]
        elif son:
            bicim, isim, tur = "sonek", son[1], son[2]
        elif ust and ad.lower() in ("in", "intra", "out"):
            bicim, isim, tur = "alt", ust.rsplit("$", 1)[-1], ad
        else:
            continue
        aday[ust, bicim, isim.upper()][tur.lower()].append(d["name_path"])
    for (ust, bicim, kod), roller in aday.items():
        if bicim != "dir" and "intra" not in roller:
            continue
        if any(len(s) != 1 or yollar[s[0].casefold()] != 1 for s in roller.values()) or (
                bicim == "alt" and yollar[ust.casefold()] != 1):
            sorun.append(f"{ust or 'Kök'} / {kod} için director tekil değil. Eşleme yapılmadı.")
            engel.update(y for s in roller.values() for y in s)
            if bicim == "alt":
                engel.add(ust)
            continue
        if not {"in", "out"} <= roller.keys():
            sorun.append(f"{ust or 'Kök'} / {kod} için giriş veya çıkış eksik.")
            continue
        eslesen[roller["in"][0]] = {
            "kod": kod, "bicim": bicim, "ust_yol": ust, "giris": roller["in"][0],
            "cikis": roller["out"][0], "degisim": roller.get("intra", [None])[0]}
    return eslesen, sorun, engel


def kaynaklar(model, aile):
    """Scriptin metin kopyaladığı kaynak, animasyonun oynattığı sabit etiketten daha güçlü kanıt."""
    kanit = model.get("kanit", {})
    if kanit.get("eksik"):
        return set()
    return {x["kaynak"] for x in kanit.get("kopya", [])
            if x["director"] in (aile["giris"], aile["degisim"]) and x["tip"] == "geometry.text"}


def alanlari_bagla(gruplar, sor, sorun):
    # Farklı dallar ve ilgisiz INTRA'lar aynı metni paylaşmak zorunda değil.
    dallar = defaultdict(list)
    for g in gruplar:
        if g.get("degisim"):
            dallar[g["ust_yol"], g["kod"].upper().endswith("KJ")].append(g)
    for grup in dallar.values():
        tekil = {g["ust"]: g for g in grup if g["ust"] and not g["tekil_degil"] and not g["alt"]}
        for g in grup:
            if g["ust"] or not g["dir_kalip"] or g.get("alan_belirsiz"):
                continue
            secim = next(iter(tekil)) if len(tekil) == 1 and g["kod"].endswith("KJ") else ""
            if tekil:
                secim = sor("gecis_alani:" + g["giris"], g["etiket"],
                            "INTRA var. Aynı dalda hangi metin alanı ortak kullanılıyor?",
                            [("", "Bağlama")] + [(x, x) for x in tekil], secim)
            if not secim:
                sorun.append(g["giris"] + " için ortak yazı alanı doğrulanmadı.")
                continue
            kaynak = tekil[secim]
            g.update(sinif="tur", ust=secim, alt=None, metin_sayisi=1,
                     ornek_metin=kaynak["ornek_metin"], gorunur=kaynak["gorunur"], dayanak="ortak alan")


def bant_ailesi(turler):
    """Birincil veri alanı dışındaki INTRA grupları bağımsız kumanda edilir."""
    aile = defaultdict(list)
    for t in turler:
        if t.get("degisim") and t["ust"] and not t["tekil_degil"]:
            aile[t["ust_yol"], t["ust"], t["alt"]].append(t)
    return max(aile.values(), key=lambda a: (len(a), any(x["kod"].endswith("KJ") for x in a)), default=[])


def sure_ms(deger):
    try:
        sn = Decimal(str(deger).strip().rstrip("."))
        if sn.is_finite() and 0 <= sn <= 60:
            return int((sn * 1000).to_integral_value(rounding=ROUND_CEILING))
    except InvalidOperation:
        pass
    return None


def sureleri_oku(cli, yollar, katman="MAIN_SCENE"):
    """Yalnız zaten açık sahneden, izin verilen director adlarıyla END_TIME oku."""
    if katman not in ("MAIN_SCENE", "FRONT_SCENE", "BACK_SCENE"):
        return {}
    sureler = {}
    for yol in sorted(set(yollar)):
        if not re.fullmatch(r"\$[^*\s\x00-\x1f]+", yol):
            continue
        hedef = yol[1:] if yol.lower().startswith("$dir_") and yol.count("$") == 1 else yol
        deger = cli.try_send(f"{katman}*STAGE*DIRECTOR*{hedef}*END_TIME GET")
        ms = sure_ms(deger)
        if ms is not None:
            sureler[yol] = ms
    return sureler


def incele(model, an, aile, sorun, sor):
    """Planın son halini (operatör seçimleri dahil) sahne kanıtlarıyla birleştir."""
    if not aile and not sorun:
        return
    tur = {t["giris"]: t for t in an["turler"]}
    bant = {b["tek"]: b for b in an["bantlar"]}
    eslik = {k["anahtar"]: k["giris"] for k in an["kulakciklar"]}
    eslesen = {g["giris"]: g for g in an["_gruplar"]}
    durumlar, hedefler = [], set()
    for yol, kayit in aile.items():
        t = tur.get(yol, {})
        g = eslesen.get(yol, {})
        b = bant.get(t.get("kod"))
        bagli = []
        if b:
            bagli.extend(o["giris"] for o in an["ogeler"] if o.get("bantla"))
            if b.get("kulakcik") in eslik:
                bagli.append(eslik[b["kulakcik"]])
        bagli.extend(t.get("ek_giris", []))
        baglar = an.get("reji", {}).get("akis", {}).get("iliskiler", {})
        for ana, ek in baglar.get("birlikte_ver", []):
            if ana == "ozel:" + t.get("kod", ""):
                bagli.extend(o["giris"] for o in an["ogeler"] if ek == "oge:" + o["anahtar"])
        hedefler.update(x for x in (yol, kayit["cikis"], kayit["degisim"]) if x)
        dayanak = g.get("dayanak", "ad eşleşmesi")
        if t.get("ust") and t.get("ust") != g.get("ust"):
            dayanak = "kayıtlı eşleme"
        durumlar.append({**kayit, "kod": t.get("kod", g.get("kod", kayit["kod"])),
                         "alan": t.get("ust"), "dayanak": dayanak, "bagli": bagli,
                         "bant": b is not None, "etkin": bool(t.get("degisim"))})
    an["transition"] = {"aileler": durumlar, "uyarilar": sorun, "hedefler": sorted(hedefler)}
    if not any(d["degisim"] for d in durumlar):
        an["sorular"].extend(sorun)
        return
    akis = an.setdefault("reji", {}).setdefault("akis", {})
    akis.setdefault("animasyon_kilidi", True)
    akis.setdefault("gecis_yonetimi", True)
    if an.get("oynatma") == "goster_devam":
        akis.setdefault("katman_yonetimi", True)
    for key, baslik in (("alan_uyumu", "Aynı alan ve tipleri kullanan bantlar arasında ayrıca OUT göndermeden geç"),
                        ("intra_geri", "Güncellemede INTRA konumunu okuyup önce geri sar"),
                        ("sahne_sifirla", "Boş katmana ilk VER öncesinde sahneyi başa sar ve başlat"),
                        ("son_grafikte_bosalt", "WinForms son AL sonrası yönettiği katmanı boşaltsın")):
        if key not in ("intra_geri", "alan_uyumu") and not akis.get("katman_yonetimi"):
            continue
        varsayilan = akis.get(key, key == "sahne_sifirla")
        akis[key] = sor("gecis:" + key, "Transition Logic", baslik + "?",
                        [("evet", "Evet"), ("hayir", "Hayır")], "evet" if varsayilan else "hayir") == "evet"
    sureler = {y: ms for y, ms in model.get("director_ms", {}).items() if y in hedefler}
    if sureler:
        akis["director_ms"] = {**sureler, **akis.get("director_ms", {})}
    # Girişin bir başka çıkışı doğrudan yürüttüğüne dair kanıt. Operatör onayı olmadan OUT atlanmaz.
    kanit = model.get("kanit", {})
    if not kanit.get("eksik"):
        cikislar = {r["cikis"]: r["giris"] for r in durumlar}
        for yeni, tetiklenen in kanit.get("cikis", {}).items():
            if yeni not in aile:
                continue
            for cikis in sorted(set(tetiklenen)):
                eski = cikislar.get(cikis)
                if not eski or eski == yeni:
                    continue
                sec = sor(f"ortuk:{eski}:{yeni}", yeni, f"Giriş {cikis} animasyonunu tetikliyor. "
                          "Önceki grafiği sahne mi kapatıyor?",
                          [("normal", "OUT gönder"), ("ortuk", "Sahne kapatıyor")], "normal")
                if sec == "ortuk" and [eski, yeni] not in akis.get("ortuk_cikis", []):
                    akis.setdefault("ortuk_cikis", []).append([eski, yeni])
    an["sorular"].extend(sorun)


def rapor(sonuc, akis):
    if not sonuc:
        return []
    sureler = akis.get("director_ms", {})
    satir = ["", "## Transition Logic · director geçişleri", "",
             "İlk VER giriş, aynı grafikte yeni metin varsa INTRA, AL çıkış kullanır. "
             "Tür değişiminde önceki grafiğin çıkış süresi dikkate alınır.",
             "", "| Grafik | IN | INTRA | OUT | Yazı | Dayanak | Bağlı girişler | OUT süresi |",
             "|---|---|---|---|---|---|---|---|"]
    for d in sonuc["aileler"]:
        ms = sureler.get(d["cikis"])
        intra = d["degisim"] if d["etkin"] else ("Aday " + d["degisim"] if d["degisim"] else "-")
        satir.append(f"| {d['kod']} | {d['giris']} | {intra} | {d['cikis']} | {d['alan'] or '-'} | "
                     f"{d['dayanak']} | {', '.join(d['bagli']) or '-'} | {str(ms)+' ms' if ms is not None else 'bilinmiyor'} |")
    if any(d["bant"] and d["cikis"] not in sureler for d in sonuc["aileler"]):
        bekleme = akis.get("kartlar", {}).get("bant", {}).get("gecis_ms", 0 if akis.get("gecis_yonetimi") else 700)
        satir.extend(["", f"END_TIME yoksa bant değişiminde planın varsayılanı {bekleme} ms. "
                      "Tür veya kart için ayrıca süre seçilebilir."])
    satir.extend(["", "### Geçiş kararları", ""])
    for key, ad in (("alan_uyumu","Uyumlu bantlar arasında doğrudan geçiş"),
                    ("intra_geri","INTRA konumuna göre geri sarma"),
                    ("katman_yonetimi","WinForms katman kontrolü"),
                    ("sahne_sifirla","Boş katmanda sahne başlangıcı"),
                    ("son_grafikte_bosalt","Son AL ile katmanı boşaltma")):
        if key in akis:
            satir.append(f"- {ad} — " + ("açık" if akis[key] else "kapalı"))
    for tur,ciftler in akis.get("iliskiler", {}).items():
        for a,b in ciftler:
            satir.append(f"- {a} → {b} · {tur.replace('_',' ')}")
    for eski, yeni in akis.get("ortuk_cikis", []):
        satir.append(f"- {eski} → {yeni} geçişinde önceki grafiği sahne kapatır.")
    for secici, ayar in akis.get("kartlar", {}).items():
        if "intra_once_ms" in ayar:
            satir.append(f"- {secici} için INTRA oynatılır, {ayar['intra_once_ms']} ms sonra metin yazılır.")
    return satir + [""] + ["- " + s for s in sonuc["uyarilar"]]
