"""Taşınabilir reji kuralları. Profil seçimi yalnızca planın yapısına dayanır."""
from __future__ import annotations

import json


PROFILLER = ("satirli", "resimli", "bant_cift", "bant_tek", "bant_ortak", "isim", "ozel")
# Anahtar -> C# özelliği. Varsayılanlar RejiDavranisi.cs içinde tek yerde.
ALANLAR = {
    "yuva_dondur": "YuvaDondur",
    "tekrari_atla": "TekrariAtla",
    "bos_altta_tekli": "BosAlttaTekli",
    "ayiraci_yonet": "AyiraciYonet",
    "liste_ilerlet": "ListeIlerlet",
    "tiklama_ms": "TiklamaMs",
    "gecis_ms": "GecisMs",
    "yenileme_ms": "YenilemeMs",
    "resim_ms": "ResimMs",
    "satir_ms": "SatirMs",
}


def oku(dosya: str) -> dict:
    with open(dosya, encoding="utf-8-sig") as f:
        return json.load(f)


def _ayarlar(veri, yol):
    if not isinstance(veri, dict):
        return [f"{yol} bir JSON nesnesi olmalı"]
    hatalar = []
    for k, v in veri.items():
        if k not in ALANLAR:
            hatalar.append(f"{yol}.{k} bilinmeyen reji kuralı")
        elif k.endswith("_ms"):
            if type(v) is not int or not 0 <= v <= 60000:
                hatalar.append(f"{yol}.{k} 0 ile 60000 arasında tam sayı olmalı")
        elif type(v) is not bool:
            hatalar.append(f"{yol}.{k} true veya false olmalı")
    return hatalar


def dogrula(plan: dict) -> list[str]:
    r = plan.get("reji", {})
    if not isinstance(r, dict):
        return ["reji bir JSON nesnesi olmalı"]
    from .akis import dogrula as akis_dogrula
    hatalar = [f"reji.{k} bilinmeyen bölüm" for k in r if k not in ("varsayilan", "profiller", "turler", "akis")]
    hatalar += akis_dogrula(r.get("akis", {}))
    hatalar.extend(_ayarlar(r.get("varsayilan", {}), "reji.varsayilan"))
    for bolum, izinli in (("profiller", PROFILLER), ("turler", {t["kod"] for t in plan["turler"]})):
        grup = r.get(bolum, {})
        if not isinstance(grup, dict):
            hatalar.append(f"reji.{bolum} bir JSON nesnesi olmalı")
            continue
        for ad, ayar in grup.items():
            if ad not in izinli:
                hatalar.append(f"reji.{bolum}.{ad} tanımlı değil")
            hatalar.extend(_ayarlar(ayar, f"reji.{bolum}.{ad}"))
    return hatalar


def kurallar(plan: dict) -> dict:
    """Tür kodu -> (profil, birleştirilmiş ayarlar). Sahne yollarını ve planı değiştirmez."""
    hatalar = dogrula(plan)
    if hatalar:
        raise ValueError("\n".join(hatalar))
    r = plan.get("reji", {})
    tek, cift, satirli = set(), set(), set()
    for b in plan.get("bantlar", []):
        tek.add(b["tek"])
        cift.add(b["cift"])
        if b.get("alt_satir"):
            satirli.update((b["tek"], b["alt_satir"]))
    isim = {o["kod"] for o in plan.get("ozeller", []) if o.get("kaynak") == "isim"}
    sonuc = {}
    for t in plan["turler"]:
        kod = t["kod"]
        if kod in satirli:
            profil = "satirli"
        elif t.get("resim"):
            profil = "resimli"
        elif kod in tek and kod in cift and t.get("alt"):
            profil = "bant_ortak"
        elif kod in tek or kod in cift:
            profil = "bant_tek" if kod in tek else "bant_cift"
        else:
            profil = "isim" if kod in isim else "ozel"
        ayar = dict(r.get("varsayilan", {}))
        ayar.update(r.get("profiller", {}).get(profil, {}))
        ayar.update(r.get("turler", {}).get(kod, {}))
        sonuc[kod] = (profil, ayar)
    return sonuc


def csharp(profil: str, ayar: dict) -> str:
    # Buraya yalnızca doğrulanmış bool ve int değerler gelir.
    alanlar = [f'{ALANLAR[k]} = {str(v).lower()}' for k, v in ayar.items()]
    return f'new("{profil}")' + (" { " + ", ".join(alanlar) + " }" if alanlar else "")
