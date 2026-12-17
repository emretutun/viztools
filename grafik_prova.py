"""Kayıtlı sahne modelleriyle bağımsız grafik provası. Ağ istemcisi derlemeye dahil edilmez."""
import argparse
import json
from pathlib import Path
import subprocess
import tempfile

from vizengine import grafik, kelebek
from vizengine.uretec import _cs, derle, GRAFIK_TASARIMLARI

KOK = Path(__file__).resolve().parent
SABLON = KOK / "sablon" / "winforms"


def oku(klasor):
    plan = dict(namespace="GrafikProva", grafikler=[], kelebekler=[])
    for p in sorted(klasor.rglob("*.json")):
        m = json.loads(p.read_text(encoding="utf-8-sig"))
        if not isinstance(m,dict) or not {"containers","directors","scene"} <= m.keys():
            continue
        ad = m["scene"]["name"]
        if p.parent.name.upper() == "KJ" and not ad.upper().startswith(("FLOT","CANLI_SKOR")):
            continue
        k = kelebek.kelebek_analiz(m)
        if k:
            plan["kelebekler"].append(k)
        else:
            plan["grafikler"].append(grafik.grafik_analiz(m))
    if not plan["grafikler"] and not plan["kelebekler"]:
        raise ValueError("Bu klasörde grafik taraması bulunamadı.")
    plan["grafikler"].sort(key=lambda g:g["klasor"]!="Spor Sahneler")
    return plan


def calistir(klasor, cikti=None):
    plan = oku(klasor)
    print(len(plan["grafikler"]), "grafik sahnesi,", len(plan["kelebekler"]), "kelebek", flush=True)
    with tempfile.TemporaryDirectory(prefix="viztools_grafik_") as tmp:
        root = Path(tmp)
        (root/"GrafikProva.csproj").write_text("""<Project Sdk="Microsoft.NET.Sdk">
<PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0-windows</TargetFramework>
<UseWindowsForms>true</UseWindowsForms><ImplicitUsings>enable</ImplicitUsings>
<Nullable>enable</Nullable><NuGetAudit>false</NuGetAudit></PropertyGroup></Project>""",encoding="utf8")
        for ad in ("GrafikTipleri","GrafikDuzen","VizrtExt","KelebekTipleri", *GRAFIK_TASARIMLARI,
                   *(t + ".Designer" for t in GRAFIK_TASARIMLARI)):
            veri = (SABLON/(ad+".cs")).read_text(encoding="utf-8-sig")
            (root/(ad+".cs")).write_text(veri.replace("__NS__",plan["namespace"]),encoding="utf8")
        (root/"G.cs").write_text(grafik.sahne_cs(plan,_cs),encoding="utf8")
        (root/"K.cs").write_text(kelebek.sahne_cs(plan,_cs),encoding="utf8")
        (root/"Program.cs").write_text((KOK/"sablon/GrafikProva.cs").read_text(encoding="utf8"),encoding="utf8")
        ok,msg=derle(str(root))
        if not ok:
            raise RuntimeError(msg)
        args=[]
        if cikti:
            cikti.mkdir(parents=True,exist_ok=True)
            args=[str(cikti.resolve())]
        subprocess.run([str(root/"bin/Debug/net8.0-windows/GrafikProva.exe"),*args],cwd=root,check=True)


if __name__ == "__main__":
    ap=argparse.ArgumentParser()
    ap.add_argument("klasor",type=Path)
    ap.add_argument("--dokum",type=Path)
    a=ap.parse_args()
    calistir(a.klasor,a.dokum)
