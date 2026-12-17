import copy
import json
from pathlib import Path
import shutil
import subprocess
import tempfile
import unittest

from vizengine import reji, uretec
from vizengine.uygulama import kalici_alanlar


KOK = Path(__file__).resolve().parents[1]


def ornek():
    return {"bantlar": [{"tek": "A", "cift": "B"}, {"tek": "C", "cift": "C"},
                        {"tek": "D", "cift": "D", "alt_satir": "E"}],
            "turler": [{"kod": "A"}, {"kod": "B", "alt": "$ALT"}, {"kod": "C", "alt": "$SATIR"},
                       {"kod": "D"}, {"kod": "E"}, {"kod": "F"}, {"kod": "G", "resim": {"container": "$X"}},
                       {"kod": "H"}],
            "ozeller": [{"kod": "F", "kaynak": "isim"}, {"kod": "G", "kaynak": "isim"}]}


class KuralTest(unittest.TestCase):
    def test_koddan_bagimsiz_profiller(self):
        p = ornek()
        p["reji"] = reji.oku(KOK / "reji.ornek.json")
        eski = copy.deepcopy(p)
        sonuc = reji.kurallar(p)
        self.assertEqual([pr for pr, _ in sonuc.values()],
                         ["bant_tek", "bant_cift", "bant_ortak", "satirli", "satirli", "isim", "resimli", "ozel"])
        self.assertEqual(eski, p)
        self.assertFalse(sonuc["B"][1]["yuva_dondur"])
        self.assertNotIn("yuva_dondur", sonuc["C"][1])

    def test_oncelik_ve_guncelleme(self):
        p = ornek()
        eski = {"reji": {"varsayilan": {"gecis_ms": 100}, "profiller": {"isim": {"gecis_ms": 200}},
                         "turler": {"F": {"gecis_ms": 0, "ayiraci_yonet": False}}}}
        kalici_alanlar(p, eski)
        sonuc = reji.kurallar(p)
        self.assertEqual(sonuc["F"][1], {"gecis_ms": 0, "ayiraci_yonet": False})
        self.assertEqual(sonuc["H"][1]["gecis_ms"], 100)
        p["reji"] = {}
        kalici_alanlar(p, eski)
        self.assertEqual(reji.kurallar(p)["F"][1], {})

    def test_gecersiz_ayarlar(self):
        for r in [None, {"yanlis": {}}, {"profiller": {"yok": {}}}, {"turler": {"SILINDI": {}}},
                  {"varsayilan": {"yuva_dondur": 1}}, {"varsayilan": {"rastgele": False}},
                  *({"varsayilan": {"gecis_ms": x}} for x in (True, -1, 60001, 0.3, "100"))]:
            with self.subTest(r=r), self.assertRaises(ValueError):
                reji.kurallar(dict(ornek(), reji=r))

    def test_tum_kayitli_sahnelerde_uretim(self):
        from vizengine.analiz import analiz_et
        from vizengine.uygulama import taslak_plan
        yollar = list((KOK / "dogrulama").glob("*.tarama.json"))
        self.assertTrue(yollar)
        for yol in yollar:
            with self.subTest(yol=yol.name):
                m = json.loads(yol.read_text(encoding="utf-8"))
                p = taslak_plan(m, analiz_et(m), "Test", "/" + m["scene"]["name"])
                p["reji"] = reji.oku(KOK / "reji.ornek.json")
                cs = uretec.sahne_cs(p, m)
                self.assertEqual(cs.count("Davranis = new("), len(p["turler"]))
                self.assertIn("TiklamaMs = 600", cs)

    def test_surumu_yukseltirken_ozel_dosyalari_koru(self):
        with tempfile.TemporaryDirectory() as temp:
            klasor = Path(temp)
            (klasor / "Main.Kj.cs").write_text("// viztools-sablon: 14")
            (klasor / "Main.Kj.cs.yedek").write_text("ilk")
            (klasor / "VizrtExt.cs").write_text("ozel")
            p = {"namespace": "Test", "uygulama": "Test", "sahne": "/Demo"}
            uretec.sablonu_yenile(temp, p)
            self.assertEqual((klasor / "Main.Kj.cs.yedek").read_text(), "ilk")
            self.assertIn("14", (klasor / "Main.Kj.cs.1.yedek").read_text())
            self.assertEqual((klasor / "VizrtExt.cs").read_text(), "ozel")
            self.assertTrue((klasor / "RejiDavranisi.cs").exists())
            self.assertFalse(uretec.sablonu_yenile(temp, p))

    @unittest.skipUnless(shutil.which("dotnet"), ".NET SDK yok")
    def test_kararlar_form_ve_engine_olmadan(self):
        with tempfile.TemporaryDirectory() as temp:
            dizin = Path(temp)
            shutil.copyfile(KOK / "sablon/winforms/RejiDavranisi.cs", dizin / "RejiDavranisi.cs")
            (dizin / "Test.csproj").write_text(
                '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType>'
                '<TargetFramework>net8.0</TargetFramework><Nullable>enable</Nullable>'
                '<NuGetAudit>false</NuGetAudit></PropertyGroup></Project>')
            (dizin / "Program.cs").write_text("""
using __NS__;
void Kontrol(bool ok) { if (!ok) throw new System.Exception("Reji"); }
var r = new RejiDavranisi("isim");
Kontrol(r.SonrakiYuva(-1, 1) == 0 && r.SonrakiYuva(0, 1) == 1 && r.SonrakiYuva(1, 1) == 0);
Kontrol(r.AyiracGorunur(" ") == false && r.AyiracGorunur("X") == true);
Kontrol(r.TekliyeDon(true, true, "") && !r.TekliyeDon(false, true, ""));
Kontrol(r.AyniIcerik("a", "b", null, "a", "b", null));
Kontrol(!r.AyniIcerik("a", "b", "1", "a", "b", "2"));
Kontrol(r.CikisBeklemesi(false, false, true, 0, false) == null);
Kontrol(r.CikisBeklemesi(false, true, false, 0, true) == null);
Kontrol(r.CikisBeklemesi(false, true, false, 1, false) == null);
var sabit = r with { YuvaDondur = false, AyiraciYonet = false, GecisMs = 0, YenilemeMs = 650 };
Kontrol(sabit.SonrakiYuva(0, 1) == 0 && sabit.AyiracGorunur("X") == null);
Kontrol(sabit.CikisBeklemesi(false, false, false, 0, false) == 0);
Kontrol(sabit.CikisBeklemesi(false, true, false, 1, false) == 650);
""", encoding="utf-8")
            run = subprocess.run(["dotnet", "run", "--project", "Test.csproj"], cwd=temp,
                                 capture_output=True, timeout=90)
            self.assertEqual(run.returncode, 0, (run.stdout + run.stderr).decode(errors="replace"))
