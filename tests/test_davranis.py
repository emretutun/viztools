from pathlib import Path
import unittest

from vizengine.davranis import davranis_analizi, davranis_raporu
from vizengine.via import read_via


ORNEK = Path(__file__).resolve().parents[1] / "samples" / "HT_SPOR_KJ_v5.via"


def ornek(komutlar):
    return {
        "scene": {"name": "TEST"}, "warnings": [],
        "directors": [{"name_path": "$" + ad, "sub_directors": []} for ad in ["A", "B", "C"]],
        "containers": [{"name_path": "$A$TEXT", "id": 1}, {"name_path": "$B$TEXT", "id": 2}],
        "details": {"warnings": [], "tracks": [], "events": [], "scripts": [], "actions": [
            {"director": "$" + ad, "time_s": t, "channel": "test", "command": cmd}
            for ad, t, cmd in komutlar]},
    }


class DavranisTest(unittest.TestCase):
    def test_grup_icin_karsilikli_ve_es_zamanli_reset_gerekir(self):
        prefix = "THIS_SCENE*STAGE*DIRECTOR*"
        m = ornek([("A", 0, prefix + "B SHOW START;" + prefix + "C SHOW START;"),
                   ("B", 0, prefix + "A SHOW START;"), ("C", 1, prefix + "A SHOW START")])
        b = davranis_analizi(m)
        self.assertEqual(b["gruplar"], [["$A", "$B"]])
        self.assertEqual(b["ozet"]["komut"], 4)

    def test_belirsiz_hedef_ve_pasif_gorunen_komut(self):
        m = ornek([("A", 0, "THIS_SCENE*TREE*$TEXT*SCRIPT INVOKE Test;XTHIS_DIRECTOR START;THIS_DIRECTOR START")])
        self.assertEqual([k["durum"] for k in davranis_analizi(m)["komutlar"]],
                         ["birden fazla hedef", "biçim tanınmadı", "tekil"])

    def test_yorum_satirini_ve_diger_metodu_kopya_saymaz(self):
        m = ornek([("A", 0, "THIS_SCENE*TREE*$A$TEXT*SCRIPT INVOKE Test")])
        m["details"]["scripts"] = [{"container": "$A$TEXT", "id": 1, "source": """
sub Test()
'this.geometry.text = Scene.FindContainer("A").geometry.text
this.geometry.text = Scene.FindContainer("B$TEXT").geometry.text
end sub
sub Other()
this.geometry.text = Scene.FindContainer("C").geometry.text
end sub"""}]
        etkiler = davranis_analizi(m)["komutlar"][0]["etkiler"]
        self.assertEqual([e["yollar"] for e in etkiler], [["$B$TEXT"]])

    @unittest.skipUnless(ORNEK.is_file(), "Yerel pilot arşiv yok")
    def test_pilot_yalnizca_arsiv(self):
        b = davranis_analizi(read_via(str(ORNEK), details=True))
        self.assertEqual(b["ozet"]["durum"], {"tekil": 144, "biçim tanınmadı": 2,
                                            "birden fazla hedef": 2, "hedef yok": 3})
        self.assertEqual([len(g) for g in b["gruplar"]], [4, 5])
        self.assertEqual(len(b["metotlar"]), 50)
        kontroller = [e for k in b["komutlar"] if k["kaynak"] == "$TELEFON_2_OUT"
                      for e in k.get("etkiler", [])]
        self.assertEqual([e["hedef"] for e in kontroller], ["TELEFON_1_OUT_ANIM", "TELEFON_2_OUT_ANIM"])
        self.assertTrue(all(e["tekil"] and e["aksi"] == "ContinueAnimation" for e in kontroller))
        kaynaklar = {e["kaynak"] for k in b["komutlar"] if k["kaynak"] == "$FLOT_GECIS"
                     for e in k.get("etkiler", [])}
        self.assertEqual(kaynaklar, {"FLOT_DVE_TEXT", "FLOT_IMAGE_SEC"})
        self.assertIn("out_reverse", davranis_raporu(b))
