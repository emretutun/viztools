"""
Sahne denetimi (tasarimci icin): sahne, reji uygulamasi tahmin yurutmeden uretilecek sekilde kurulmus mu?

  python denetle.py scenes\\AD\\AD.json [baska.json ...]     kayitli taramayi denetle
  python denetle.py --via sahne.via [--scene AD]            .via arsivinden oku (engine gerekmez)

Sahneye ve engine'e hicbir sey gondermez. Kurallar: SAHNE_KURALLARI.md. Cikis kodu: hata varsa 1.
"""
import argparse
import json
import os
import sys

KOK = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, KOK)
from vizengine.analiz import analiz_et                    # noqa: E402
from vizengine.denetim import denetle, rapor_md           # noqa: E402


def main() -> int:
    ap = argparse.ArgumentParser(description="Sahneyi adlandirma kurallarina gore denetler")
    ap.add_argument("tarama", nargs="*", help="tarama JSON dosyalari")
    ap.add_argument("--via", help=".via arsivi")
    ap.add_argument("--scene", help=".via icindeki sahne adi")
    a = ap.parse_args()
    modeller = []
    for p in a.tarama:
        with open(p, encoding="utf-8") as f:
            modeller.append(json.load(f))
    if a.via:
        from vizengine.via import read_via
        modeller.append(read_via(a.via, a.scene))
    if not modeller:
        ap.error("bir tarama dosyasi ya da --via verin")
    hata = 0
    for m in modeller:
        d = denetle(m, analiz_et(m))
        print(rapor_md(d))
        hata += d["sayim"]["hata"]
    return 1 if hata else 0


if __name__ == "__main__":
    sys.exit(main())
