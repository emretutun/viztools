"""
Engine'siz dogrulama: uretilen uygulama her butonda engine'e NE GONDERIR?

Her sahne icin: kayitli taramadan uygulama uretilir ve derlenir, uygulama DOKUM MODUNDA ("/dokum") calistirilir
(hicbir engine'e baglanmaz, hicbir komut gondermez; sabit bir senaryoyu oynatip gonderecegi komutlari dosyaya yazar),
cikan dokum onayli kopyayla karsilastirilir. Fark varsa hangi butonda neyin degistigi gosterilir.

  python dogrula.py                      butun sahneleri dogrula (dogrulama\\ klasorundekiler)
  python dogrula.py HT_SPOR_KJ_v5        yalnizca o sahne
  python dogrula.py --ekle scenes\\X\\X.json   sahneyi dogrulamaya ekle (tarama kopyalanir, ilk dokum ONAYSIZ yazilir)
  python dogrula.py --onayla [AD ...]    simdiki dokumu onayli kopya yap (once farki okuyun!)

dogrulama\\<AD>.tarama.json : taramanin sadelestirilmis kopyasi (ham veri ve IP iceren yazilar cikarilir)
dogrulama\\<AD>.dokum.txt   : onayli dokum

Dokum uygulamanin ne GONDERDIGINI dogrular; sahnenin o komutla dogru gorundugunu degil. Onayli kopya, engine'de
denenmis ya da canli uygulamanin koduyla karsilastirilmis bir dokum olmalidir.
"""
import argparse
import difflib
import json
import os
import re
import shutil
import subprocess
import sys
import tempfile

KOK = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, KOK)
from vizengine.analiz import analiz_et                      # noqa: E402
from vizengine.uygulama import taslak_plan, uygula          # noqa: E402

KLASOR = os.path.join(KOK, "dogrulama")
_IP = re.compile(r"\b(?:\d{1,3}\.){3}\d{1,3}\b")
NS = "Dogrulama"


def sadelestir(model: dict) -> dict:
    """Taramadan yalnizca analiz ve uretimin kullandigi alanlar; IP iceren yazilar gizlenir (depoya girecek)."""
    def yazi(t):
        return "(gizlendi)" if isinstance(t, str) and _IP.search(t) else t
    cons = []
    for c in model["containers"]:
        k = {a: c[a] for a in ("name", "name_path", "path", "id", "depth", "active", "expanded") if a in c}
        if "text" in c:
            k["text"] = yazi(c["text"])
        cons.append(k)
    sahne = dict(model["scene"], scanned_at="-", source="dogrulama")   # tarih sabit: dokum her seferinde ayni ciksin
    return {"scene": sahne, "warnings": [], "containers": cons, "directors": model["directors"]}


def sahneler() -> list[str]:
    if not os.path.isdir(KLASOR):
        return []
    return sorted(f[:-len(".tarama.json")] for f in os.listdir(KLASOR) if f.endswith(".tarama.json"))


def dokum_al(ad: str) -> tuple[str | None, str]:
    """(dokum metni | None, hata / bilgi). Uygulamayi gecici klasore uretir, derler, dokum modunda calistirir."""
    with open(os.path.join(KLASOR, ad + ".tarama.json"), encoding="utf-8") as f:
        model = json.load(f)
    an = analiz_et(model)
    hedef = tempfile.mkdtemp(prefix="viztools_dogrula_")
    calisma = tempfile.mkdtemp(prefix="viztools_dogrula_plan_")   # uretim ara dosyalari dogrulama\ klasorune yazilmasin
    jp = os.path.join(calisma, ad + ".json")
    shutil.copyfile(os.path.join(KLASOR, ad + ".tarama.json"), jp)
    plan = taslak_plan(model, an, "Dogrulama", model["scene"].get("path") or "/DOGRULAMA/" + ad, "", NS, jp)
    try:
        try:
            ok, rapor = uygula(plan, hedef, jp, guncelle=False, arayuz=False, derle_=True)
        except Exception as e:   # plan sahneyle uyusmuyor vb.
            return None, "uretilemedi: " + str(e)
        if not ok:
            return None, "derlenemedi:\n" + "\n".join(rapor[-12:])
        exe = os.path.join(hedef, NS, "bin", "Debug", "net8.0-windows", NS + ".exe")
        cikti = os.path.join(hedef, "dokum.txt")
        try:
            subprocess.run([exe, "/dokum", cikti], timeout=180, check=False)
        except subprocess.TimeoutExpired:
            return None, "dokum modu 180 sn icinde bitmedi"
        if not os.path.exists(cikti):
            return None, "dokum dosyasi olusmadi"
        with open(cikti, encoding="utf-8") as f:
            return f.read().replace("\r\n", "\n"), ""
    finally:
        shutil.rmtree(hedef, ignore_errors=True)
        shutil.rmtree(calisma, ignore_errors=True)


def main() -> int:
    ap = argparse.ArgumentParser(description="Uretilen uygulamanin gonderdigi komutlari onayli dokumle karsilastirir")
    ap.add_argument("sahne", nargs="*", help="sahne adlari (verilmezse hepsi)")
    ap.add_argument("--ekle", metavar="TARAMA.json", help="sahneyi dogrulamaya ekle")
    ap.add_argument("--onayla", action="store_true", help="simdiki dokumu onayli kopya yap")
    a = ap.parse_args()
    os.makedirs(KLASOR, exist_ok=True)

    if a.ekle:
        with open(a.ekle, encoding="utf-8") as f:
            model = sadelestir(json.load(f))
        ad = model["scene"]["name"]
        with open(os.path.join(KLASOR, ad + ".tarama.json"), "w", encoding="utf-8") as f:
            json.dump(model, f, ensure_ascii=False)
        print(f"{ad}: tarama eklendi")
        a.sahne, a.onayla = [ad], True

    hata = 0
    for ad in a.sahne or sahneler():
        if ad not in sahneler():
            print(f"{ad}: dogrulama\\{ad}.tarama.json yok (once --ekle)")
            hata += 1
            continue
        yeni, mesaj = dokum_al(ad)
        if yeni is None:
            print(f"{ad}: HATA - {mesaj}")
            hata += 1
            continue
        onayli_yol = os.path.join(KLASOR, ad + ".dokum.txt")
        eski = open(onayli_yol, encoding="utf-8").read() if os.path.exists(onayli_yol) else None
        uyari = yeni.count("!! ")
        if a.onayla or eski is None:
            with open(onayli_yol, "w", encoding="utf-8", newline="\n") as f:
                f.write(yeni)
            print(f"{ad}: dokum {'onaylandi' if a.onayla else 'ilk kez yazildi (ONAYSIZ: okuyup dogrulayin)'}"
                  f"  ({yeni.count('== ')} adim, {len(yeni.splitlines())} satir" + (f", {uyari} UYARI" if uyari else "") + ")")
            continue
        if yeni == eski:
            print(f"{ad}: AYNI  ({yeni.count('== ')} adim)" + (f"  [{uyari} uyari]" if uyari else ""))
            continue
        hata += 1
        print(f"{ad}: FARK VAR")
        fark = list(difflib.unified_diff(eski.splitlines(), yeni.splitlines(), "onayli", "simdi", lineterm="", n=2))
        for satir in fark[:120]:
            print("   " + satir)
        if len(fark) > 120:
            print(f"   ... ({len(fark) - 120} satir daha)")
    return 1 if hata else 0


if __name__ == "__main__":
    sys.exit(main())
