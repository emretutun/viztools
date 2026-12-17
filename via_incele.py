"""Yerel .via incelemesi. Engine bağlantısı kurmaz ve komut çalıştırmaz."""
import argparse
import json
import sys
from collections import Counter

from vizengine.via import ViaError, list_scenes, read_via
from vizengine.davranis import davranis_analizi, davranis_raporu


def ozet(model):
    a = model["details"]
    params = [p for plugin in a["plugins"] for p in plugin["parameters"]]
    return {
        "sahne": model["scene"]["name"],
        "container": len(model["containers"]), "director": len(model["directors"]),
        "sahne_script": sum(s["scope"] == "scene" for s in a["scripts"]),
        "container_script": sum(s["scope"] == "container" for s in a["scripts"]),
        "kanal": len(a["tracks"]), "keyframe": sum(len(t["keys"]) for t in a["tracks"]),
        "action": len(a["actions"]), "olay": len(a["events"]),
        "parametre": len(params), "okunan_deger": sum("value" in p for p in params),
        "kontroller": dict(Counter(p["name"] for p in a["plugins"] if (p["name"] or "").startswith("Control"))),
        "uyarilar": model["warnings"] + a["warnings"],
    }


def main():
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument("dosya")
    ap.add_argument("--scene", help="Sahne adı. Verilmezse tüm sahnelerin özeti çıkar.")
    ap.add_argument("--klasor", help="Aynı adlı sahneleri ayırmak için Graphic Hub klasörü")
    grup = ap.add_mutually_exclusive_group()
    grup.add_argument("--director", help="Tam director yolu veya tekil adı. Ham action metinleri gösterilir.")
    grup.add_argument("--detay", action="store_true", help="Kaynak kodu ve özel bilgiler içerebilen ham detay JSON'u")
    grup.add_argument("--davranis", choices=["md", "json"], help="Sahne içindeki komut ve script bağlantılarını incele")
    args = ap.parse_args()
    if args.klasor and not args.scene:
        ap.error("--klasor ile --scene gerekli")
    try:
        tumu = list_scenes(args.dosya)
        adlar = [args.scene] if args.scene else tumu or [None]
        if (args.detay or args.director or args.davranis) and len(adlar) != 1:
            ap.error("Birden çok sahne var. --scene ile birini seçin.")
        if not args.klasor and any(tumu.count(ad) > 1 for ad in adlar):
            ap.error("Aynı adlı sahneler var. --scene ve --klasor ile birini seçin.")
        for ad in adlar:
            model = read_via(args.dosya, ad, args.klasor, details=True)
            a = model["details"]
            sonuc = ozet(model)
            if args.director:
                adaylar = [d for d in model["directors"] if args.director in (d["name_path"], d["name"])]
                if len(adaylar) != 1:
                    ap.error("Director bulunamadı veya adı tekil değil. Tam yolunu girin.")
                yol = adaylar[0]["name_path"]
                sonuc = {"sahne": ad, "director": yol, "uyarilar": sonuc["uyarilar"],
                         **{k: [x for x in a[k] if x["director"] == yol] for k in ("actions", "events", "tracks")}}
            elif args.detay:
                sonuc = {"ozet": sonuc, "details": a}
            elif args.davranis:
                sonuc = davranis_analizi(model)
                if args.davranis == "md":
                    print(davranis_raporu(sonuc))
                    continue
            print(json.dumps(sonuc, ensure_ascii=False, indent=2 if len(adlar) == 1 else None, allow_nan=False))
    except (OSError, ViaError) as e:
        ap.error(str(e))


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    main()
