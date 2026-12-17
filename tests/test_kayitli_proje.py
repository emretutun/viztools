import json
from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch

from vizengine import kelebek, proje


class KayitliProjeTest(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.kok = Path(temp.name)
        d = patch.object(proje, "PROJE_DIR", str(self.kok))
        d.start()
        self.addCleanup(d.stop)
        self.dosya = self.kok / "Kanal/REJI/KJ/Ortak.json"
        self.dosya.parent.mkdir(parents=True)
        veri = {"scene": {"name": "Ortak", "path": "/Kanal/REJI/KJ/Ortak"},
                "containers": [], "directors": []}
        self.dosya.write_text(json.dumps(veri), encoding="utf8")
        self.dosya.with_name("kumanda.uretim.json").write_text("{}", encoding="utf8")

    def test_grup_kimlik_ve_gercek_yol(self):
        g, = proje.kayitlar()
        self.assertEqual(g["grup"], "Kanal/REJI")
        self.assertEqual(g["adet"], 1)
        s, = proje.kayitli_sahneler(g["grup"])
        self.assertEqual(s["yol"], "/Kanal/REJI/KJ/Ortak")
        self.assertEqual(proje.kayitli_model(s["kimlik"])["scene"]["name"], "Ortak")
        for yol in ("../Ortak.json", str(self.dosya), "Kanal/REJI/KJ/kumanda.uretim.json"):
            with self.assertRaises(ValueError):
                proje.kayitli_model(yol)

    def test_telefon_kelebek_tekil_ve_proje_taramalarinda(self):
        ad = "TELEFON_KELEBEK"
        veri = {"scene": {"name": ad}, "directors": [],
                "containers": [{"name": "foto", "name_path": "$foto", "depth": 0,
                                "plugins": ["ControlImage"]}]}
        for kanal in ("Kanal", "Baska"):
            f = self.kok / kanal / "REJI/Kelebek" / (ad + ".json")
            f.parent.mkdir(parents=True)
            f.write_text(json.dumps(veri), encoding="utf8")
        with tempfile.TemporaryDirectory() as tekil, patch.object(kelebek, "SCENES", tekil):
            def adaylar():
                return kelebek.adaylar(projeler=proje.kelebek_taramalari())
            sonuc = adaylar()
            self.assertEqual({k["kaynak"] for k in sonuc}, {"Kanal/REJI", "Baska/REJI"})
            for k in sonuc:
                self.assertEqual(k["sahne"], "/" + k["kaynak"] + "/Kelebek/" + ad)
                self.assertEqual(k["foto"], "$foto")
            veri["scene"]["path"] = sonuc[0]["sahne"]
            f = Path(tekil, ad, ad + ".json")
            f.parent.mkdir()
            f.write_text(json.dumps(veri), encoding="utf8")
            self.assertEqual(len(adaylar()), 2)

    def test_bozuk_sahne_diger_sahneleri_engellemez(self):
        self.dosya.with_name("Bozuk.json").write_text("{", encoding="utf8")
        sonuc = proje.kayitli_sahneler("Kanal/REJI")
        self.assertEqual(len(sonuc), 2)
        self.assertEqual(sum(x["tur"] == "hata" for x in sonuc), 1)
        with self.assertRaises(ValueError):
            proje.kayitli_sahneler("yok")
