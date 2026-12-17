import json
import unittest
from pathlib import Path

from vizengine.analiz import analiz_et
from vizengine.grafik import grafik_analiz


def ornek():
    return {
        "scene": {"name": "ESLEME_TEST"},
        "containers": [
            {"id": 11, "name": "TEXT", "name_path": "$A$TEXT", "text": "Bir"},
            {"id": 22, "name": "TEXT", "name_path": "$B$TEXT", "text": "İki"},
        ],
        "directors": [
            {"name": "A_IN", "name_path": "$A_IN", "animated": [{"container": "TEXT", "id": 22}]},
            {"name": "A_OUT", "name_path": "$A_OUT", "animated": []},
        ],
    }


class AlanEslemeTest(unittest.TestCase):
    def kontrol(self, model, beklenen):
        an = analiz_et(model)
        grup = an["_gruplar"][0]
        grafik = grafik_analiz(model, an)["gruplar"][0]
        self.assertEqual([a["yol"] for a in grafik["alanlar"]], beklenen)
        self.assertEqual([y for y in (grup["ust"], grup["alt"]) if y], beklenen)
        return an

    def test_gercek_kj_tek_yalniz_kendi_satirlarini_alir(self):
        dosya = Path(__file__).resolve().parents[1] / "dogrulama" / "KJ_TUM_V10.tarama.json"
        model = json.loads(dosya.read_text(encoding="utf-8"))
        grup = next(g for g in grafik_analiz(model)["gruplar"] if g["ad"] == "KJ_TEK")
        self.assertEqual([a["yol"] for a in grup["alanlar"]],
                         ["$KJ_TEK$SATIR_1$TEXT1", "$KJ_TEK$SATIR_2$TEXT2"])

    def test_iki_farkli_id_ayni_kj_adresine_yazmaz(self):
        model = ornek()
        model["containers"][0]["name_path"] = "$A$noname$TEXT"
        model["containers"][1]["name_path"] = "$A$group$TEXT"
        model["directors"][1]["animated"] = [{"container": "TEXT", "id": 11}]
        grup = analiz_et(model)["_gruplar"][0]
        self.assertEqual(grup["ust"], "$A$TEXT")
        self.assertIsNone(grup["alt"])
        self.assertTrue(grup["tekil_degil"])

    def test_id_ve_ad_celisirse_baska_alana_yazmaz(self):
        model = ornek()
        model["containers"][1].update(name="TITLE", name_path="$B$TITLE")
        self.kontrol(model, [])

    def test_id_isim_benzerliginden_oncelikli(self):
        self.kontrol(ornek(), ["$B$TEXT"])

    def test_ayni_adli_iki_hedef_ve_tekrar_eden_baglanti(self):
        model = ornek()
        model["directors"][1]["animated"] = [
            {"container": "TEXT", "id": 22}, {"container": "TEXT", "id": 11}]
        self.kontrol(model, ["$A$TEXT", "$B$TEXT"])

    def test_metinsiz_hedef_baska_daldan_metin_almaz(self):
        model = ornek()
        del model["containers"][1]["text"]
        self.kontrol(model, [])

    def test_eski_taramada_tekil_ad(self):
        model = ornek()
        del model["directors"][0]["animated"][0]["id"]
        model["containers"].pop()
        self.kontrol(model, ["$TEXT"])

    def test_belirsiz_baglantida_rastgele_secim_yok(self):
        for kimlik in (None, -1, 999, 22):
            with self.subTest(kimlik=kimlik):
                model = ornek()
                model["directors"][0]["animated"][0]["id"] = kimlik
                if kimlik == 22:
                    model["containers"][0]["id"] = 22
                an = self.kontrol(model, [])
                self.assertTrue(any("TEXT" in s for s in an["sorular"]))
