import json
from pathlib import Path
import unittest

from vizengine.grafik import grafik_analiz, sahne_cs
from vizengine.uretec import _cs


class GrafikDuzen(unittest.TestCase):
    def test_uzun_metin_ve_cok_satir(self):
        uzun = 'Birinci "satır"\r\n' + "İkinci satır " * 30
        model = dict(scene={"name":"Sunum"}, directors=[], containers=[
            dict(name=f"yazi_{i}", name_path=f"$yazi_{i}", active=True, id=i+1, text=uzun)
            for i in range(104)])
        g = grafik_analiz(model, {"_gruplar":[]})
        alanlar = g["gruplar"][0]["alanlar"]
        self.assertEqual(len(alanlar),104)
        self.assertEqual(alanlar[-1]["ornek"],uzun)
        cs = sahne_cs({"namespace":"Prova","grafikler":[g]},_cs)
        self.assertIn(json.dumps(uzun),cs)

    def test_ayri_hedef_ve_sayfa(self):
        model = dict(scene={"name":"Deneme"}, directors=[
            dict(name_path="$LISTE$"+d) for d in ("IN","OUT","page_2")],
            containers=[dict(name="baslik", name_path="$"+grup+"$baslik", text=grup, id=i)
                        for i,grup in enumerate(("LISTE","DIGER"))])
        an={"_gruplar":[dict(sinif="oge",kod="LISTE",giris="$LISTE$IN",cikis="$LISTE$OUT")]}
        grup=grafik_analiz(model,an)["gruplar"][0]
        self.assertEqual([a["ornek"] for a in grup["alanlar"]],["LISTE"])
        self.assertEqual(grup["sayfalar"],["$LISTE$page_2"])

    def test_saha_modeli(self):
        klasor=Path(__file__).resolve().parents[1]/"scenes/_proje/HT_SPOR_2025/REJI"
        jp=klasor/"GRAFIKLER/TAM_EKRAN_GRAFIKLER_v05.json"
        if not jp.exists():
            self.skipTest("Yerel grafik taraması yok")
        grafik=grafik_analiz(json.loads(jp.read_text(encoding="utf-8-sig")))
        gr={g["ad"]:g for g in grafik["gruplar"]}
        self.assertEqual(len(gr),22)
        self.assertEqual(len(gr["PUAN_DURUMU"]["alanlar"]),103)
        self.assertEqual(gr["PUAN_DURUMU"]["sayfalar"],["$PUAN_DURUMU$sayfa_2"])
        for kod in ("TAKIM_DIZILIS","TAKIM_DIZILIS_DIK"):
            self.assertEqual(len(gr[kod]["alanlar"]),24)
        self.assertEqual(gr["ILK_11"]["alanlar"],gr["ILK_11_YEDEKLER"]["alanlar"])
        self.assertEqual(len(gr["FOTOLU_ACIKLAMA"]["resimler"]),2)
        for g in gr.values():
            self.assertEqual(len(g["alanlar"]),len({a["yol"] for a in g["alanlar"]}))
