"""Kayıtlı program klasörlerinden tek bir geçici ve çevrimdışı reji uygulaması üretir."""
import argparse
import json
from pathlib import Path
import re
import subprocess
import tempfile

from vizengine.analiz import analiz_et
from vizengine.grafik import grafik_analiz
from vizengine.kelebek import kelebek_analiz
from vizengine.proje import PROJE_DIR
from vizengine.uretec import derle, uret
from vizengine.uygulama import taslak_plan


def prova_plani(klasor):
    """Her klasörün en yeni numaralı KJ sürümünü ve aynı üst gruptaki eklerini al."""
    kok = Path(klasor).resolve()
    if not kok.is_relative_to(Path(PROJE_DIR).resolve()):
        raise ValueError("Klasör scenes/_proje altında olmalı.")
    adaylar, ekler = {}, []
    for f in sorted(kok.rglob("*.json")):
        if not f.resolve().is_relative_to(kok):
            continue
        m = json.loads(f.read_text(encoding="utf-8-sig"))
        if not isinstance(m, dict) or not {"containers", "directors", "scene"} <= m.keys():
            continue
        ad, yol = m["scene"]["name"], m["scene"].get("path")
        if not yol:
            continue
        an = analiz_et(m)
        if re.search(r"(^|[_\-\s])KJ([_\-\s\d]|$)", ad, re.I):
            if an["bantlar"]:
                surum = re.search(r"[_\-]V(\d+)$", ad, re.I)
                oncelik = (int(surum[1]) if surum else 0, ad)
                if f.parent not in adaylar or oncelik > adaylar[f.parent][0]:
                    adaylar[f.parent] = (oncelik, f, m, an)
            else:
                print("KJ bandı bulunamadı, prova dışında:", ad)
            continue
        k = kelebek_analiz(m)
        tur, veri = ("kelebekler", k) if k else ("grafikler", grafik_analiz(m, an))
        if f.with_suffix(".jpg").exists():
            veri["resim"] = str(f.with_suffix(".jpg"))
        ekler.append((f, tur, veri))

    plan = None
    for d, (_, f, m, an) in sorted(adaylar.items(), key=lambda x: (len(x[0].parts), str(x[0]))):
        grup = next((p for p in [d, *d.parents] if p.name.upper() == "REJI"), kok)
        ad, sahne = m["scene"]["name"], m["scene"]["path"]
        profil = dict(ad=ad, sahne=sahne, tarama=str(f), grafikler=[], kelebekler=[])
        for kaynak, tur, veri in ekler:
            if not kaynak.is_relative_to(grup):
                continue
            # Başka bir programın yerel grafiğini ortak havuza katma.
            if any(kaynak.is_relative_to(p) and not d.is_relative_to(p) and p.name.upper() != "KJ"
                   for p in adaylar):
                continue
            profil[tur].append(dict(veri))
        if plan is None:
            plan = taslak_plan(m, an, "Reji Prova", sahne, tarama=str(f))
            plan.update(program_adi=ad, grafikler=profil["grafikler"], kelebekler=profil["kelebekler"], programlar=[])
        else:
            plan["programlar"].append(profil)
        print(ad, len(profil["grafikler"]), "grafik,", len(profil["kelebekler"]), "kelebek", flush=True)
    if not plan:
        raise ValueError("Önce Program klasörünü aç ile bir KJ arşivi okuyun.")
    return plan


def calistir(klasor, kontrol=False):
    plan = prova_plani(klasor)
    with tempfile.TemporaryDirectory(prefix="viztools_reji_") as tmp:
        root = Path(tmp)
        kaynak, hedef = root / "plan.json", root / "uygulama"
        kaynak.write_text(json.dumps(plan, ensure_ascii=False), encoding="utf8")
        uret(str(kaynak), str(hedef))
        ok, msg = derle(str(hedef))
        if not ok:
            raise RuntimeError(msg)
        ns = plan["namespace"]
        exe = hedef / ns / "bin/Debug/net8.0-windows" / (ns + ".exe")
        if not kontrol:
            subprocess.run([exe, "/prova"], cwd=root, check=True)
            return
        for i, p in enumerate([dict(ad=plan["program_adi"], sahne=plan["sahne"]), *plan["programlar"]]):
            dosya = root / f"prova{i}.txt"
            subprocess.run([exe, "/prova", "/program", p["ad"], "/dokum", dosya], cwd=root, check=True, timeout=90)
            metin = dosya.read_text(encoding="utf8")
            if "!! HATA" in metin or p["sahne"] not in metin.splitlines()[0]:
                raise RuntimeError(p["ad"] + " dökümü başarısız. " + metin[-600:])
            print("Kontrol tamamlandı", p["ad"], len(metin.splitlines()), "satır", flush=True)


if __name__ == "__main__":
    ap = argparse.ArgumentParser()
    ap.add_argument("klasor", nargs="?", type=Path, default=Path(PROJE_DIR))
    ap.add_argument("--kontrol", action="store_true")
    args = ap.parse_args()
    calistir(args.klasor, args.kontrol)
