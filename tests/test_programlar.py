import json
from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch

from vizengine import uygulama, uretec
from vizengine.analiz import analiz_et
from vizengine.programlar import programlari_oku, birlestir, katalog_cs


class ProgramTest(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.kok = Path(temp.name)
        once = patch.object(uygulama, "SCENES", str(self.kok))
        once.start()
        self.addCleanup(once.stop)
        self.m = json.loads((Path(__file__).resolve().parents[1] / "dogrulama/HT_SPOR_KJ_v5.tarama.json").read_text(encoding="utf-8-sig"))
        self.m["scene"].update(name="ORTAK_KJ", path="/KANAL/REJI/ORTAK_KJ")
        self.yol = self.kok / "ortak.json"
        self.yol.write_text(json.dumps(self.m), encoding="utf8")
        self.p = uygulama.taslak_plan(self.m, analiz_et(self.m), "Deneme", self.m["scene"]["path"], tarama=str(self.yol))
        self.p.update(program_adi="Gündüz", programlar=[dict(ad="Akşam", sahne=self.p["sahne"], tarama=str(self.yol))])

    def test_ayni_kj_farkli_program_ve_siralama(self):
        self.p["programlar"][0]["kelebekler"] = [dict(anahtar="iki", etiket="İki", akis="duz", sahne="/P/iki")]
        liste = programlari_oku(self.p, self.m)
        self.assertNotEqual(liste[0][1], liste[1][1])
        self.assertFalse(liste[0][2].get("kelebekler"))
        self.assertEqual(liste[1][2]["kelebekler"][0]["sahne"], "/P/iki")
        kod = katalog_cs(liste)
        self.assertIn("case 1:", kod)
        self.assertIn("btn_tek_ver = new Button()", kod)
        cs = [uretec.sahne_cs(p, m) for _, _, p, m in liste]
        self.assertIn("1 => P1.MotorPlani", birlestir(cs, "KjTipleri"))
        self.assertEqual(birlestir(cs[:1], "KjTipleri"), cs[0])
        self.p["program_adi"], self.p["programlar"][0]["ad"] = "Akşam", "Gündüz"
        self.assertEqual(liste[1][1], programlari_oku(self.p, self.m)[0][1])

    def test_designer_yeniden_uretimde_elle_yapilan_degisiklikleri_korur(self):
        hedef = self.kok / "cikti"
        plan = self.kok / "kumanda.json"
        proje = hedef / self.p["namespace"]
        plan.write_text(json.dumps(self.p), encoding="utf8")
        uretec.uret(str(plan), str(hedef))
        ana = proje / "Main.Designer.cs"
        self.p["yazilar"] = {"btn_tek_ver": "Yeni yayın"}
        plan.write_text(json.dumps(self.p), encoding="utf8")
        uretec.uret(str(plan), str(hedef), guncelle=True, arayuz=True)
        self.assertIn('btn_tek_ver.Text = "Yeni yayın";', ana.read_text(encoding="utf-8-sig"))
        tasarimlar = {}
        for ad in ("Main", *uretec.GRAFIK_TASARIMLARI):
            kod = (proje / (ad + ".cs")).read_text(encoding="utf-8-sig")
            self.assertIn(f"public {ad}()", kod)
            self.assertIn("InitializeComponent();", kod)
            dosya = proje / (ad + ".Designer.cs")
            metin = dosya.read_text(encoding="utf-8-sig")
            self.assertIn("private void InitializeComponent()", metin)
            dosya.write_text(metin.replace("new Point(", "new Point( ", 1), encoding="utf-8-sig")
            tasarimlar[dosya] = dosya.read_bytes()
        self.p["yazilar"]["btn_tek_ver"] = "Başka bir düzen"
        plan.write_text(json.dumps(self.p), encoding="utf8")
        for arayuz in (False, True):
            rapor = uretec.uret(str(plan), str(hedef), guncelle=True, arayuz=arayuz)
            if arayuz:
                self.assertIn("Main.Designer.cs korundu", " ".join(rapor))
            for dosya, eski in tasarimlar.items():
                self.assertEqual(dosya.read_bytes(), eski, dosya.name)

    def test_gecersiz_girdi_hedefe_dokunmaz(self):
        kayit = self.p["programlar"][0]
        hedef = self.kok / "uygulama"
        plan = self.kok / "kumanda.json"
        for fark in (dict(ad=" GÜNDÜZ "), dict(ad=" "), dict(tarama=str(self.kok.parent / "x.json")),
                     dict(tarama=str(self.kok / "yok.json")), dict(sahne="/BASKA/ORTAK_KJ"),
                     dict(grafikler=[{"sahne": "/Eksik"}])):
            with self.subTest(fark=fark):
                self.p["programlar"] = [dict(kayit, **fark)]
                plan.write_text(json.dumps(self.p), encoding="utf8")
                with self.assertRaises(uretec.UretimHatasi):
                    uretec.uret(str(plan), str(hedef))
                self.assertFalse(hedef.exists())

    def test_guncellemede_secim_korunur_ve_bos_liste_kaldirir(self):
        p = {}
        uygulama.kalici_alanlar(p, self.p)
        self.assertEqual(p["programlar"], self.p["programlar"])
        self.assertEqual(p["program_adi"], "Gündüz")
        p = {"programlar": []}
        uygulama.kalici_alanlar(p, self.p)
        self.assertEqual(p["programlar"], [])
