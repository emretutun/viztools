"""Yerel k-en yakın komşu modeli. Örnekler yalnızca kayıtlı komut dökümlerinden etiketlenir."""
from collections import Counter, defaultdict
from functools import lru_cache
import json
import math
from pathlib import Path
import re

KOK = Path(__file__).resolve().parents[1] / "dogrulama"


def etiketler(dokum):
    # Girişleri arşivdeki gruplarla kesiştiriyoruz. SET ve çıkış komutları sınıf belirlemez.
    oylar = defaultdict(set)
    sinif = None
    for satir in dokum.splitlines():
        if satir.startswith("=="):
            m = re.match(r"== (BANT|OZEL|OGE|KULAKCIK) .*?: (TEKLI|CIFTLI|VER)\b", satir)
            sinif = m[1].lower() if m else None
        elif sinif:
            m = re.search(r"\*STAGE\*DIRECTOR\*([^ ]+) (START|CONTINUE)$", satir)
            if m and not re.search(r"(?:^|[$_])(OUT|CIKIS|INTRA)(?:$|_)", m[1].split("$")[-1], re.I):
                oylar["$" + m[1].lstrip("$")].add(sinif)
    return {k: next(iter(v)) for k, v in oylar.items() if len(v) == 1}


def _ozellik(g):
    kelimeler = re.findall(r"[^\W\d_]+", g["kod"].upper())
    x = {"ad/" + s: 2 for s in kelimeler}
    x.update({"satir/" + str(min(3, g["metin_sayisi"])): 2,
              "derinlik/" + str(g["giris"].count("$")): 1})
    for alan in ("fotolu", "degisim", "_yuvalar", "diger_alt_director"):
        if g.get(alan):
            x[alan] = 2
    for alan in ("ust", "alt"):
        if g.get(alan):
            for s in re.findall(r"[^\W\d_]+", g[alan].split("$")[-1].upper()):
                x["alan/" + s] = 1
    norm = math.sqrt(sum(v*v for v in x.values()))
    return {k: v/norm for k, v in x.items()}


def _imza(model):
    return tuple(sorted(d["name_path"] for d in model["directors"]))


@lru_cache(maxsize=16)
def _ornekler(yol, damga, dokum_damga):
    from .analiz import analiz_et
    m = json.loads(yol.read_text(encoding="utf-8-sig"))
    ref = etiketler(yol.with_suffix("").with_suffix(".dokum.txt").read_text(encoding="utf-8-sig"))
    an = analiz_et(m, ogren=False)
    return _imza(m), [(_ozellik(g), ref[g["giris"]]) for g in an["_gruplar"] if g["giris"] in ref]


def oner(model, an):
    # Bir sahne en fazla bir oy verir. Aynı ad veya birebir aynı director ağacı dışarıda.
    imza = _imza(model)
    adaylar = []
    for yol in sorted(KOK.glob("*.tarama.json")):
        ad = yol.name.removesuffix(".tarama.json")
        if ad.casefold() == an["sahne"].casefold():
            continue
        try:
            ref = KOK / (ad + ".dokum.txt")
            kaynak, ornek = _ornekler(yol, yol.stat().st_mtime_ns, ref.stat().st_mtime_ns)
        except (OSError, ValueError, KeyError, TypeError):
            continue
        if kaynak != imza and ornek:
            adaylar.append((ad, ornek))
    an["tahminler"] = []
    for g in an["_gruplar"]:
        if g["sinif"] in ("kopya", "yuva"):
            continue
        x = _ozellik(g)
        komsu = []
        for ad, veri in adaylar:
            skor, sinif = max((sum(v*y.get(k, 0) for k, v in x.items()), s) for y, s in veri)
            if skor >= 0.62:
                komsu.append((skor, sinif, ad))
        ilk = sorted(komsu, reverse=True)[:3]
        if not ilk:
            continue
        etiket, destek = Counter(s for _, s, _ in ilk).most_common(1)[0]
        if destek < 2:
            continue
        tahmin = {"kod": g["kod"], "giris": g["giris"], "sinif": etiket, "destek": destek,
                  "komsu": len(ilk), "kaynak": [ad for _, s, ad in ilk if s == etiket]}
        an["tahminler"].append(tahmin)
        for k in an["kararlar"]:
            if k["id"] in ("tur:" + g["kod"], "oge:" + g["kod"]) and not k["yanitlandi"]:
                if etiket in {s["deger"] for s in k["secenekler"]}:
                    k["model"] = tahmin
                    if etiket != k["secili"]:
                        k["guven"] = "dusuk"
