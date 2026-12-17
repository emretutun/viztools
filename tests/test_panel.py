import json
import unittest
from itertools import combinations
from pathlib import Path
from unittest.mock import patch

from vizengine.analiz import analiz_et
from vizengine.uretec import onizleme
from vizengine.uygulama import taslak_plan


class PanelYerlesimi(unittest.TestCase):
    def test_sahneye_gore_tablo_ve_kumanda(self):
        klasor = Path(__file__).resolve().parents[1] / "dogrulama"
        for ad, cift in (("ShowHaber2016-2", False), ("2026_HT_KJ_V02", True), ("HT_SPOR_KJ_v5", True)):
            with self.subTest(ad=ad), patch("vizengine.analiz.yanitlar", return_value={}):
                model = json.loads((klasor / (ad + ".tarama.json")).read_text(encoding="utf-8-sig"))
                plan = taslak_plan(model, analiz_et(model), ad, "/TEST/" + ad)
                panel = onizleme(plan, model)
                self.assertEqual(panel["cift"], cift)
                self.assertEqual("ALT SATIR" in panel["sutunlar"], cift)
                self.assertTrue(panel["satirlar"])
                for satir in panel["satirlar"]:
                    self.assertEqual(len(satir), len(panel["sutunlar"]))
                bolgeler = ("bolumler", "liste", "degerler", "kumanda", "tumunu_al")
                for bolge in bolgeler:
                    b = panel[bolge]
                    self.assertLessEqual(b["x"] + b["w"], panel["pencere"]["w"])
                    self.assertLessEqual(b["y"] + b["h"], panel["pencere"]["h"])
                for a, b in combinations(bolgeler, 2):
                    x, y = panel[a], panel[b]
                    self.assertTrue(x["x"] + x["w"] <= y["x"] or y["x"] + y["w"] <= x["x"]
                                    or x["y"] + x["h"] <= y["y"] or y["y"] + y["h"] <= x["y"], (a, b))
