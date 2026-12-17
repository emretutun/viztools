"""
Sahne denetimi: bu sahne, reji uygulamasi tahmin yurutmeden uretilecek sekilde kurulmus mu?

Tasarimci icindir. Analizin tanidiklarini ozetler ve duzeltilmesi gerekenleri uc duzeyde listeler:
  hata   : bu haliyle uygulama eksik ya da yanlis cikar (okunamayan director, ana bant yok, cikisi olmayan grafik)
  uyari  : arac tahmin yurutuyor ya da bir sey yanlis yere gidebilir (tekil olmayan yazi alani, adindan anlasilmayan tur)
  bilgi  : bilinmesi iyi olur; bir sey yapmak gerekmez

Kurallarin kendisi: SAHNE_KURALLARI.md. Denetim sahneye hicbir sey gondermez; yalnizca taramayi okur.
"""
from __future__ import annotations

import re

from .analiz import GIRIS_ADLARI, CIKIS_ADLARI

_YAZILI_AD = r"(^|_)(KJ|ISIM|ISIMLIK|TELEFON|TEL|LOKASYON|KONUM|BANT|ALTBANT|TITR)(_|$)"
_GIRIS = r"(_IN|_GIRIS)$|^dir_in_"
_CIKIS = r"(_OUT|_CIKIS)$|^dir_out_"

_IPUCU = {
    "ana_bant": "Ana bandın director adlarında yalnızca TEK / CIFT / KJ geçsin (KJ_TEK + KJ_CIFT). Diğer bantlar ayırt edici bir "
                "ad taşısın (SARI_TEK + SARI_CIFT).",
    "bant_tek": "Bir bandın tek bir TEKLİ grafiği olsun; fazlasına ayırt edici bir ad verin.",
    "bant_cift": "Bir bandın tek bir ÇİFTLİ grafiği olsun; fazlasına ayırt edici bir ad verin.",
    "kaynak": "Adında LOKASYON / KONUM / YER / ETIKET geçen tek satırlık grafik kendi yazı kutusundan, ISIM / TELEFON geçen "
              "İSİMLER listesinden verilir. Hiçbiri geçmiyorsa araç KJ listesini varsayar.",
    "tur": "Alt bant olan grafik ana bantla aynı director grubunun altında dursun; isim / telefon gibi ayrı grafikler adında "
           "ISIM / TELEFON / KONUK taşısın.",
    "oge": "Bantla birlikte girip çıkan köşe etiketinin adı _KOSE ile bitsin ya da bağlı olduğu bandın adını taşısın.",
}


def denetle(model: dict, an: dict) -> dict:
    bulgular: list[dict] = []

    def ekle(duzey, konu, mesaj, cozum=""):
        bulgular.append({"duzey": duzey, "konu": konu, "mesaj": mesaj, "cozum": cozum})

    cons = model["containers"]
    dirs = [d for d in model["directors"] if re.search(r"[0-9A-Za-z]", d["name"])]
    gruplar = an.get("_gruplar", [])

    # ---- okunabilirlik
    if not any("text" in c or c.get("active") is not None for c in cons):
        ekle("hata", "Tarama", "Tarama yazı ve görünürlük bilgisi olmadan yapılmış; grafiklerin yazı alanları bulunamaz.",
             "Sahneyi \"text ve aktiflik\" işaretliyken yeniden tarayın.")
    kapali = [d["name_path"] for d in dirs if d.get("open") is False]
    if kapali:
        ekle("hata", "Kapalı director'lar",
             f"{len(kapali)} director Artist'te kapalı kaydedildiği için içi okunamadı: " + ", ".join(kapali[:10]) + ("…" if len(kapali) > 10 else ""),
             "Artist'te Stage panelinde bu dalları açın, sahneyi kaydedin, yeniden tarayın.")

    # ---- bant
    if not an["bantlar"]:
        ekle("hata", "Alt bant", "Sahnede alt bant bulunamadı: TEKLİ / ÇİFTLİ KJ VER butonlarının vereceği grafik yok.",
             "Bandın giriş ve çıkış director'larını kurala göre adlandırın: KJ_TEK + KJ_TEK_OUT, KJ_CIFT + KJ_CIFT_OUT "
             "(ya da KJ_TEK$IN + KJ_TEK$OUT).")
    elif not any(b["anahtar"] == "" for b in an["bantlar"]):
        ekle("hata", "Ana bant", "Hangi bandın ana (NORMAL) bant olduğu anlaşılamadı.", _IPUCU["ana_bant"])

    # ---- gruplar
    for g in gruplar:
        ad = g["kod"]
        if g.get("tekil_degil"):
            ekle("uyari", ad, "Yazı alanının adı sahnede birden fazla yerde geçiyor; uygulama ilk bulduğuna yazar, yanlış yere gidebilir.",
                 "Uygulama → Sorular bölümünde tam yolu seçin veya yazı alanlarına tekil adlar verin.")
        if g["metin_sayisi"] > 2 and g["sinif"] != "sayfali":
            ekle("uyari", ad, f"{g['metin_sayisi']} yazı alanı var; uygulama yalnızca ilk ikisine (üst ve alt satır) yazar.",
                 "Standart bantta yalnızca değişecek iki yazıyı animasyona bağlayın.")
        if g["sinif"] == "sayfali":
            if any(k["id"] == "sayfa:" + ad for k in an.get("kararlar", [])):
                ekle("bilgi", ad, "Sayfa geçişi ve veri kaynakları eşleşti.",
                     "Prova ile kontrol edin. Yeni uygulamaya eklemek için Uygulama → Sorular bölümünü kullanın.")
            else:
                ekle("uyari", ad, "Sayfa geçişi ve veri kaynakları doğrulanamadı.",
                     "Ayrıntılı .via dosyasındaki giriş, geçiş ve kaynak alanlarını kontrol edin.")
        elif g["diger_alt_director"] and g["sinif"] in ("tur", "oge", "kulakcik"):
            ekle("bilgi", ad, "Giriş ve çıkış dışında başka animasyonlar da var (" + ", ".join(g["diger_alt_director"]) + "); uygulama bunları oynatmaz.")
        if g["sinif"] == "oge" and re.search(_YAZILI_AD, ad.upper()) and not g.get("dir_kalip"):
            ekle("uyari", ad, "Adına göre yazılı bir grafik ama yazı alanı bulunamadı; yazısız grafik (yalnızca VER / AL) sayıldı.",
                 "Giriş director'ı yazı container'ına animasyon uygulamalı ya da yazı container'ı kurala göre adlandırılmalı "
                 "(ISIMLIK_KJ + TITR_KJ, <ad>_text).")
        if g["sinif"] == "kulakcik" and g.get("ust"):
            ekle("bilgi", ad, "Yazı alanı var ama kendisi ya da üst grubu sahnede gizli; bandın üstüne eklenen kulakçık sayıldı, yazı gönderilmez.")
        if re.search(r"[^\x21-\x7e]", g["giris"] + g["cikis"]):
            ekle("uyari", ad, "Director adında boşluk ya da Türkçe karakter var; engine komutlarında sorun çıkarabilir.",
                 "Director adlarında yalnızca A-Z, 0-9 ve alt çizgi kullanın.")
    tur_by_kod = {t["kod"]: t for t in an["turler"]}
    for g in gruplar:
        if g["sinif"] == "tur" and g.get("fotolu") and g["kod"] in tur_by_kod and not tur_by_kod[g["kod"]].get("resim"):
            ekle("uyari", g["kod"], "Fotoğraflı grafik ama resim container'ı bulunamadı; uygulamada GÖZAT çıkmaz.",
                 "Resmin konduğu container'ın adı FOTO, RESIM ya da ..._IMAGE_SEC olsun.")
    for b in an["bantlar"]:
        for satir in ("ust", "alt"):
            y = (tur_by_kod.get(b["cift"]) or {}).get(satir)
            if y and re.search(r"[^\x21-\x7e]", y):
                ekle("uyari", b["etiket"] + " bandı", "Yazı container'ının adında boşluk ya da Türkçe karakter var.",
                     "Container adlarında yalnızca A-Z, 0-9 ve alt çizgi kullanın.")

    # ---- hicbir grafige baglanamayan director'lar
    kapsanan = {p for g in gruplar for p in g.get("kapsam", [])}
    kapsanan |= {t["cikis"] for t in an["turler"]} | {b.get("alt_cikis") for b in an["bantlar"]} | {t.get("degisim") for t in an["turler"]}
    yollar = [d["name_path"] for d in dirs]
    satirli = {b["tek"] for b in an["bantlar"] if b.get("alt_satir")}
    satirli_yerler = {g["ust_yol"] for g in gruplar if g["kod"] in satirli}
    yetim = []
    for d in dirs:
        y = d["name_path"]
        if y in kapsanan or any(x.startswith(y + "$") for x in yollar):   # klasor gibi duran ust director degil
            continue
        if d.get("open") is False:
            continue
        ust = y.rsplit("$", 1)[0]
        ad = d["name"]
        if ust in satirli_yerler:   # satir bazli bandin kendi parcalari (KJ_IN, UST_KJ_OUT ...): eksik degil
            yetim.append(ad)
        elif re.search(_GIRIS, ad, re.I) or (ad.upper() in GIRIS_ADLARI and ust):
            ekle("uyari", ad, f"Giriş director'ı var ama eşleşen çıkış bulunamadı ({y}); grafik uygulamaya alınmadı.",
                 "Aynı yerde, aynı adla biten bir çıkış director'ı olsun: X_IN + X_OUT, X + X_OUT, X$IN + X$OUT.")
        elif re.search(_CIKIS, ad, re.I) or ad.upper() in CIKIS_ADLARI:
            ekle("uyari", ad, f"Çıkış director'ı var ama eşleşen giriş bulunamadı ({y}).",
                 "Girişin adı çıkışla eşleşmeli: X + X_OUT, X_IN + X_OUT, X$IN + X$OUT.")
        else:
            yetim.append(ad)
    if yetim:
        ekle("bilgi", "Kullanılmayan director'lar",
             f"{len(yetim)} director hiçbir grafiğe bağlanamadı, uygulamada butonu olmaz: " + ", ".join(yetim[:14]) + ("…" if len(yetim) > 14 else ""),
             "Bunlar buton olacaksa bir çıkış director'ı ekleyin (X + X_OUT). Yardımcı animasyonlarsa bir şey yapmayın.")

    # ---- aracin adindan anlayamayip tahmin yuruttugu noktalar
    for k in an.get("kararlar", []):
        if k["yanitlandi"] or k.get("guven") == "yuksek":
            continue
        secili = next(s["etiket"] for s in k["secenekler"] if s["deger"] == k["secili"])
        ekle("uyari", k["konu"], f"Araç adından anlayamadı, tahmin yürüttü: \"{secili}\". ({k['soru']})",
             _IPUCU.get(k["id"].split(":")[0], "") + " Reji bunu Sorular sekmesinden de yanıtlayabilir.")

    sade = [g["kod"] for g in gruplar if g["sinif"] in ("kopya", "parca", "bant_parcasi", "yuva")]
    sayim = {d: sum(1 for b in bulgular if b["duzey"] == d) for d in ("hata", "uyari", "bilgi")}
    sonuc = "eksik" if sayim["hata"] else "tahminli" if sayim["uyari"] else "hazir"
    sirasi = {"hata": 0, "uyari": 1, "bilgi": 2}
    bulgular.sort(key=lambda b: sirasi[b["duzey"]])
    return {
        "sahne": an["sahne"], "sonuc": sonuc, "sayim": sayim, "bulgular": bulgular,
        "taninan": {
            "bantlar": [{"etiket": b["etiket"], "tek": b["tek"], "cift": b["cift"]} for b in an["bantlar"]],
            "kulakciklar": [k["etiket"] for k in an["kulakciklar"]],
            "ozeller": [o["etiket"] for o in an["ozeller"]],
            "ogeler": [o["etiket"] for o in an["ogeler"]],
            "ayri_buton_olmayan": sade,
        },
    }


SONUC_YAZISI = {
    "hazir": "HAZIR: araç bu sahneyi tahmin yürütmeden tanıyor.",
    "tahminli": "ÇALIŞIR, AMA TAHMİN VAR: uygulama üretilir; uyarılar düzeltilirse reji soru yanıtlamak zorunda kalmaz.",
    "eksik": "EKSİK: hatalar düzeltilmeden uygulama eksik ya da yanlış çıkar.",
}


def rapor_md(d: dict) -> str:
    t = d["taninan"]
    L = [f"# Sahne denetimi: {d['sahne']}", "", SONUC_YAZISI[d["sonuc"]], "",
         f"{d['sayim']['hata']} hata, {d['sayim']['uyari']} uyarı, {d['sayim']['bilgi']} bilgi. Kurallar: SAHNE_KURALLARI.md", "",
         "## Aracın tanıdıkları", ""]
    L += [f"- Bant {b['etiket']}: tekli `{b['tek']}`, çiftli `{b['cift']}`" for b in t["bantlar"]] or ["- Bant: yok"]
    L.append("- Kulakçıklar: " + (", ".join(t["kulakciklar"]) or "yok"))
    L.append("- Kendi butonu olan yazılı grafikler: " + (", ".join(t["ozeller"]) or "yok"))
    L.append("- Yazısız grafikler (VER / AL): " + (", ".join(t["ogeler"]) or "yok"))
    if t["ayri_buton_olmayan"]:
        L.append("- Ayrı buton olmayanlar (kopya, parça, ikinci yuva): " + ", ".join(t["ayri_buton_olmayan"]))
    for duzey, baslik in (("hata", "Hatalar"), ("uyari", "Uyarılar"), ("bilgi", "Bilgi")):
        secili = [b for b in d["bulgular"] if b["duzey"] == duzey]
        if not secili:
            continue
        L += ["", f"## {baslik}", ""]
        for b in secili:
            L.append(f"- **{b['konu']}**: {b['mesaj']}" + (f"  \n  Çözüm: {b['cozum']}" if b["cozum"] else ""))
    return "\n".join(L) + "\n"
