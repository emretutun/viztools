"""Yerel regresyon raporu. Engine, ağ, veritabanı ya da harici proje gerektirmez."""
import argparse
from collections import defaultdict
import json
from pathlib import Path

from vizengine.analiz import analiz_et
from vizengine.karar import arsiv_oku
from vizengine.ogrenme import KOK, etiketler, oner
from vizengine.prova import prova
from vizengine.via import list_scenes, ViaError


def roller(an):
    tip = {t["kod"]: t for t in an["turler"]}
    sonuc = defaultdict(set)

    def ekle(t, rol):
        for y in [t] + (t.get("yuvalar") or []):
            sonuc[y["giris"]].add(rol)

    for b in an["bantlar"]:
        for ad in ("tek", "cift", "alt_satir"):
            if b.get(ad):
                ekle(tip[b[ad]], "bant")
    for o in an["ozeller"]:
        ekle(tip[o["kod"]], "ozel")
    for anahtar, rol in (("ogeler", "oge"), ("kulakciklar", "kulakcik")):
        for o in an[anahtar]:
            ekle(o, rol)
    return sonuc


def prova_kontrol(m, a):
    p = prova(m, a)
    sorun = []
    for k in p["kartlar"]:
        adimlar = []
        for no in (1, 2, 2, 3):
            deger = ["" if no == 3 and ad == "Alt satır" else f"Örnek {no}" for ad in k["alanlar"]]
            adimlar.append({"islem": "ver", "id": k["id"], "deger": deger})
        adimlar.append({"islem": "tum"})
        try:
            r = prova(m, a, adimlar, p["surum"])
            if r["aktif"] or not r["adimlar"][0]:
                sorun.append(k["id"] + " — eksik işlem")
        except ValueError as e:
            sorun.append(k["id"] + " — " + str(e))
    return len(p["kartlar"]), sorun


def karsilastir(klasor=KOK):
    satirlar = []
    for p in sorted(klasor.glob("*.tarama.json")):
        m = json.loads(p.read_text(encoding="utf-8-sig"))
        a = analiz_et(m, ogren=False)
        oner(m, a)
        ref = etiketler(p.with_suffix("").with_suffix(".dokum.txt").read_text(encoding="utf-8-sig"))
        tahmin = roller(a)
        eksik = sorted(f"{y} ({rol})" for y, rol in ref.items() if rol not in tahmin.get(y, set()))
        fazla = sorted(set(tahmin) - ref.keys())
        model = [t for t in a["tahminler"] if t["giris"] in ref]
        dogru = sum(t["sinif"] == ref[t["giris"]] for t in model)
        adet, sorun = prova_kontrol(m, a)
        satirlar.append(dict(ad=a["sahne"], ref=len(ref), eksik=eksik, fazla=fazla,
                             model=len(model), dogru=dogru, kart=adet, sorun=sorun))
    return satirlar


def rapor(arsivler=()):
    satirlar = karsilastir()
    md = ["# Reji analizi karşılaştırması", "",
          "Sahneye ait kayıtlı kararlar kapalı. Yerel model aynı adlı ve aynı director ağacına sahip örnekleri kullanmaz.",
          "Referans, kayıtlı uygulama dökümlerindeki tek bir role bağlanan VER adımlarındaki START ve CONTINUE hedefleridir. "
          "OUT, CIKIS ve INTRA etiketleri hariç tutulur. Yardımcı animasyonlar da sayılabilir. "
          "Eşleşme için aynı director yolu ve rol gerekir. Ek girişler dökümde yoktur veya belirsizdir. "
          "Model sütunu yalnızca referansın bulunduğu önerileri kapsar.",
          "Prova her kartta giriş, güncelleme, tekrar, alt satır temizleme ve çıkışı çalıştırır. "
          "Bu sayılar görsel doğruluk veya canlı yayın başarı oranı değildir.", "",
          "| Sahne | Rol eşleşmesi | Ek giriş | Model doğru / öneri | Prova geçen / kart |",
          "|---|---:|---:|---:|---:|"]
    for r in satirlar:
        md.append(f"| {r['ad']} | {r['ref']-len(r['eksik'])}/{r['ref']} | {len(r['fazla'])} | "
                  f"{r['dogru']}/{r['model']} | {r['kart']-len(r['sorun'])}/{r['kart']} |")
    for r in satirlar:
        if any(r[k] for k in ("sorun", "eksik", "fazla")):
            md += ["", "### " + r["ad"], ""]
            for ad, k in (("Prova engeli", "sorun"), ("Eksik veya farklı rol", "eksik"), ("Ek giriş", "fazla")):
                if r[k]:
                    md.append("- " + ad + " — " + ", ".join(r[k]))
    for dosya in arsivler:
        md += ["", "## " + dosya.name, "",
               "Bu bölümde yerel kullanıcı tercihleri açık. Kart bulunmayan sahnelerde otomatik prova yok.", "",
               "| Sahne | Tek hedef / komut | Prova geçen / kart | İnceleme |", "|---|---:|---:|---|"]
        for sahne in list_scenes(str(dosya)):
            try:
                m = arsiv_oku(str(dosya), sahne)
                a = analiz_et(m)
                adet, sorun = prova_kontrol(m, a)
                o = m["kanit"]["ozet"]
                notlar = m["kanit"]["eksik"] + sorun
                md.append(f"| {sahne} | {o['durum'].get('tekil',0)}/{o['komut']} | "
                          f"{adet-len(sorun)}/{adet} | {', '.join(notlar)} |")
            except (ViaError, ValueError, OSError) as e:
                md.append(f"| {sahne} | — | — | {e} |")
    return "\n".join(md) + "\n"


if __name__ == "__main__":
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument("arsivler", nargs="*", type=Path)
    ap.add_argument("--rapor", type=Path)
    args = ap.parse_args()
    belge = rapor(args.arsivler)
    if args.rapor:
        args.rapor.parent.mkdir(parents=True, exist_ok=True)
        args.rapor.write_text(belge, encoding="utf-8")
    else:
        print(belge)
