"""
Program klasorunden uygulama: bir .via arsivindeki program klasoru (orn. /HT_SPOR_2025/REJI) alt klasorleriyle
listelenir, rejinin sectigi sahneler okunur ve turlerine ayrilir:
  kj       : alt bant sahnesi: her program için bir KJ seçilir. Aynı KJ farklı programlarda kullanılabilir.
  kelebek  : GRAFIK penceresinin KELEBEK sekmesi
  grafik   : GRAFIK penceresinde, klasorunun adini tasiyan sekme (GRAFIKLER, CANLI MAC YAYIN ...)

Engine'e hicbir sey gonderilmez; her sey arsivden okunur. Okunan taramalar scenes\\_proje\\ altina yazilir.
"""
from __future__ import annotations

import json
import os
import re
from pathlib import Path

from .via import sahne_klasorleri, sahne_resmi
from .karar import arsiv_oku
from .analiz import analiz_et
from .kelebek import kelebek_analiz
from .grafik import grafik_analiz, klasor_etiketi

KOK = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
PROJE_DIR = os.path.join(KOK, "scenes", "_proje")


def arsiv_ozeti(via: str) -> dict:
    """{"kokler": [program klasorleri], "klasorler": {klasor yolu: [sahne adlari]}}. Kok: REJI ile biten klasor."""
    klasorler = sahne_klasorleri(via)
    kokler = []
    for yol in klasorler:
        parcalar = yol.split("/")
        for i, p in enumerate(parcalar):
            if p.upper() == "REJI":
                kok = "/".join(parcalar[:i + 1])
                if kok not in kokler:
                    kokler.append(kok)
    # gelistirme ve yedek klasorleri sona
    kokler.sort(key=lambda k: (bool(re.search(r"/_dev|/Viz_3x|backup", k, re.I)), k))
    if not kokler:   # REJI klasoru yok: sahne iceren en ust klasorler
        kokler = sorted({"/" + y.strip("/").split("/")[0] for y in klasorler if y.strip("/")})
    return {"kokler": kokler, "klasorler": klasorler}


def sahneleri_oku(via: str, secim: list[dict]) -> list[dict]:
    """secim: [{klasor, ad}]. Donus: her sahne icin {ad, klasor, yol, tur, sekme, ozet, tarama, kalem | hata}."""
    out = []
    for s in secim:
        klasor, ad = s["klasor"].rstrip("/"), s["ad"]
        kayit = {"ad": ad, "klasor": klasor, "yol": klasor + "/" + ad, "sekme": klasor_etiketi(klasor)}
        try:
            model = arsiv_oku(via, ad, klasor)
            d = os.path.join(PROJE_DIR, *[re.sub(r"[^A-Za-z0-9_.-]+", "_", p) for p in klasor.strip("/").split("/")])
            os.makedirs(d, exist_ok=True)
            jp = os.path.join(d, re.sub(r"[^A-Za-z0-9_.-]+", "_", ad) + ".json")
            with open(jp, "w", encoding="utf-8") as f:
                json.dump(model, f, ensure_ascii=False)
            kayit["tarama"] = jp
            jpg = sahne_resmi(via, ad, klasor)
            resim = None
            if jpg and len(jpg) >= 5000:   # daha kucugu duz siyah kare: gosterilecek bir sey yok
                resim = jp[:-5] + ".jpg"
                with open(resim, "wb") as f:
                    f.write(jpg)
                kayit["resim"] = resim
            _siniflandir(kayit, model, jp, resim)
        except Exception as e:   # okunamayan sahne digerlerini durdurmasin
            kayit.update(tur="hata", ozet=str(e)[:160])
        out.append(kayit)
    return out


def _siniflandir(kayit, model, jp, resim):
    ad = kayit["ad"]
    k = kelebek_analiz(model)
    an = analiz_et(model)
    if k:
        k["sahne"], k["tarama"] = kayit["yol"], jp
        if resim:
            k["resim"] = resim
        kayit.update(tur="kelebek", kalem=k, ozet=f"{k['adet']} pencere" + (" · " + k["bolum"] if k.get("bolum") else ""))
    else:
        # Alt bant (KJ) sahnesi: bandi olan ve ADINDA KJ gecen sahne (HT_SPOR_KJ_v5, 2026_HT_KJ_V02). KJ klasorundeki
        # diger sahneler (canli_skor, FLOT, secim bandi ...) grafiktir. Bandi olan her sahne "kj_aday"dir:
        # adinda KJ gecen sahne yoksa reji bunlardan birini ana panel secebilir.
        g = grafik_analiz(model, an)
        kayit["sekme"] = g["klasor"]
        g["tarama"] = jp
        if resim:
            g["resim"] = resim
        alan = sum(len(x["alanlar"]) for x in g["gruplar"])
        kayit.update(tur="grafik", kalem=g, ozet=f"{len(g['gruplar'])} grafik, {alan} yazı alanı", kj_aday=bool(an["bantlar"]),
                     kj_ozet=f"{len(an['bantlar'])} bant, {len(an['ozeller'])} özel buton, {len(an['ogeler'])} öğe")
        if an["bantlar"] and re.search(r"(^|[_\-\s])KJ([_\-\s\d]|$)", ad.upper()):
            kayit["tur"] = "kj"


def _dosyalar():
    """Ağ veya istemci dosya yolları almadan kaydedilmiş proje taramalarını listele."""
    kok = Path(PROJE_DIR).resolve()
    for f in sorted(kok.rglob("*.json")):
        if f.name.startswith("kumanda.") or not f.resolve().is_relative_to(kok):
            continue
        rel = f.relative_to(kok)
        if len(rel.parts) < 2:
            continue
        parcalar = rel.parts[:-1]
        son = next((i + 1 for i, p in enumerate(parcalar) if p.upper() == "REJI"), 1)
        yield "/".join(parcalar[:son]), rel.as_posix(), f


def kayitlar():
    gruplar = {}
    for grup, _, f in _dosyalar():
        oge = gruplar.setdefault(grup, {"grup": grup, "adet": 0, "zaman": 0})
        oge["adet"] += 1
        oge["zaman"] = max(oge["zaman"], f.stat().st_mtime)
    return sorted(gruplar.values(), key=lambda x: -x["zaman"])


def kelebek_taramalari():
    """Tek sahneyle başlayan uygulama için de kayıtlı proje taramalarını sun."""
    for grup, kimlik, dosya in _dosyalar():
        resim = dosya.with_suffix(".jpg")
        onizleme = str(resim) if resim.is_file() and resim.resolve().is_relative_to(Path(PROJE_DIR).resolve()) else None
        yield str(dosya), grup, "/" + kimlik[:-5], onizleme


def _model(f):
    m = json.loads(f.read_text(encoding="utf-8-sig"))
    if not isinstance(m, dict) or not {"scene", "containers", "directors"} <= m.keys():
        raise ValueError("Sahne taraması bulunamadı.")
    return m


def kayitli_model(kimlik):
    for _, k, f in _dosyalar():
        if k == kimlik:
            return _model(f)
    raise ValueError("Kayıtlı sahne bulunamadı.")


def kayitli_sahneler(grup):
    sonuc = []
    for ad, k, f in _dosyalar():
        if ad != grup:
            continue
        try:
            m = _model(f)
            yol = m["scene"].get("path") or "/" + k[:-5]
            klasor, isim = yol.rsplit("/", 1)
            kayit = dict(kimlik=k, klasor=klasor, ad=isim, yol=yol, sekme=klasor_etiketi(klasor), tarama=str(f))
            resim = f.with_suffix(".jpg")
            if resim.is_file() and resim.resolve().is_relative_to(Path(PROJE_DIR).resolve()):
                kayit["resim"] = str(resim)
            _siniflandir(kayit, m, str(f), kayit.get("resim"))
            if kayit.get("kalem"):
                kayit["kalem"]["sahne"] = yol
        except (KeyError, ValueError, OSError, TypeError) as e:
            kayit = dict(ad=f.stem, tur="hata", ozet=str(e)[:160])
        sonuc.append(kayit)
    if not sonuc:
        raise ValueError("Bu proje artık kayıtlı değil. Sayfayı yenileyin.")
    return sonuc
