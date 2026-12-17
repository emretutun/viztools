"""Çevrimdışı regresyonlar. HTTP denemesi yalnızca geçici bir loopback sunucusuna gider."""
from http.client import HTTPConnection
import json
from pathlib import Path
import tempfile
from threading import Thread
import unittest
from unittest.mock import patch

import vizscan_web as web
from vizengine import analiz
from vizengine.karar import arsiv_oku, plana_ekle
from vizengine.ogrenme import etiketler, oner
from vizengine.prova import prova

KOK = Path(__file__).resolve().parents[1]
PILOT = KOK / "samples/HT_SPOR_KJ_v5.via"


def tarama(ad):
    return json.loads((KOK / "dogrulama" / (ad + ".tarama.json")).read_text(encoding="utf-8-sig"))


def ver(kimlik, *deger):
    return dict(id=kimlik, islem="ver", deger=list(deger))


class Deneme(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.m = tarama("HT_SPOR_KJ_v5")
        cls.a = analiz.analiz_et(cls.m)

    def oyna(self, *olay, reji=None):
        p = prova(self.m, self.a, reji=reji)
        return prova(self.m, self.a, olay, p["surum"], reji)

    def test_bant(self):
        p = self.oyna(ver("bant:", "İlk", ""), ver("bant:", "İkinci", ""),
                      ver("bant:", "İkinci", ""), ver("bant:", "Çift", "alt"), {"islem": "tum"})
        k = p["adimlar"]
        self.assertTrue(k[0][0].endswith("$YAZI_SOL_OUT START"))
        self.assertEqual(k[0][1], "(300 ms bekle)")
        self.assertTrue(k[0][-3].endswith("$KJ_TEK_1 START"))
        self.assertIn("$KJ_TEK_1_TEXT", k[0][-2])
        self.assertIn("MATERIAL*EMISSION SET", k[0][-1])
        self.assertTrue(any("$KJ_TEK_1_TEXT*GEOM*TEXT SET İlk" in x for x in k[1]))
        self.assertTrue(any("$KJ_TEK_2_TEXT*GEOM*TEXT SET İkinci" in x for x in k[1]))
        self.assertEqual(k[2], ["STAGE*DIRECTOR*$YAZI_SOL_OUT START", "(300 ms bekle)"])
        self.assertTrue(any("TEXT_ALT" in x for x in k[3]))
        self.assertEqual(k[4][0], "STAGE*DIRECTOR*$ALTBANT_ALL$KJ_FULL_OUT START")
        self.assertIn("STAGE*DIRECTOR*$LOKASYON_OUT START", k[4])
        self.assertIn("STAGE*DIRECTOR*$TELEFON_1_OUT START", k[4])
        self.assertNotIn("STAGE*DIRECTOR*$TELEFON_2_OUT START", k[4])
        self.assertFalse(p["aktif"])

    def test_sabit(self):
        p = self.oyna(ver("bant:", "İlk", ""), ver("bant:", "İkinci", ""),
                      reji={"varsayilan": {"yuva_dondur": False}})
        self.assertIn("$KJ_TEK_1_TEXT", p["adimlar"][1][-2])

    def test_ayirac_ve_alan_degistirme(self):
        r = self.oyna(ver("ozel:KJ_ISIM_1", "Ali", "Sunucu"),
                      ver("ozel:KJ_ISIM_1", "Ali", ""),
                      ver("ozel:TELEFON_1", "Veli", "Konuk"))
        ilk, tekrar, son = r["adimlar"]
        self.assertTrue(any("ACTIVE SET 1" in x for x in ilk))
        self.assertTrue(any("ACTIVE SET 0" in x for x in tekrar))
        self.assertEqual(son[:2], ["STAGE*DIRECTOR*$KJ_ISIM_1_OUT START", "(250 ms bekle)"])
        self.assertIn("ACTIVE SET", son[2])
        self.assertEqual(len(r["aktif"]), 1)

    def test_dogrulama(self):
        for o in (ver("yok"), ver("bant:", "x"), ver("bant:", "\r\n", ""), ver("bant:", "", "")):
            with self.assertRaises(ValueError):
                self.oyna(o)
        with self.assertRaises(ValueError):
            prova(self.m, self.a, [{"islem": "tum"}], "eski")
        with self.assertRaises(ValueError):
            self.oyna(reji={"varsayilan": {"gecis_ms": -1}})

    def test_satirli(self):
        m = tarama("2026_HT_KJ_V02")
        a = analiz.analiz_et(m)
        r = prova(m, a, [ver("bant:", "üst", "a"), ver("bant:", "üst", "b"),
                         ver("bant:", "yeni", "")], prova(m, a)["surum"])
        ilk, alt, son = r["adimlar"]
        self.assertIn("(1000 ms bekle)", ilk)
        self.assertFalse(any("UST_KJ" in x for x in alt))
        self.assertIn("ALT_KJ_OUT", next(x for x in son if x.startswith("STAGE*")))
        self.assertIn("(1000 ms bekle)", son)

    def test_belirsiz_alan_ve_secim(self):
        m = tarama("CUMARTESI_SURPRIZI_V2")
        a = analiz.analiz_et(m)
        soru = next(k for k in a["kararlar"] if k["id"] == "alan:ISIMLIK:0")
        sec = soru["secenekler"][1]["deger"]
        olay = [ver("ozel:ISIMLIK", "Örnek")]
        with self.assertRaisesRegex(ValueError, "belirsiz"):
            prova(m, a, olay, prova(m, a)["surum"])
        with patch.object(analiz, "yanitlar", return_value={soru["id"]: sec}):
            a = analiz.analiz_et(m)
        r = prova(m, a, olay, prova(m, a)["surum"])
        self.assertIn(sec, r["adimlar"][0][0])

    def test_kor_analiz(self):
        with patch.object(analiz, "_ogrenilen_oku", side_effect=AssertionError):
            a = analiz.analiz_et(self.m, ogren=False)
            oner(self.m, a)
        self.assertNotIn(a["sahne"], [s for t in a["tahminler"] for s in t["kaynak"]])
        self.assertFalse(any(k["yanitlandi"] for k in a["kararlar"]))

    def test_etiket(self):
        r = etiketler("== BANT NORMAL: TEKLI ==\nx*STAGE*DIRECTOR*$TEK_OUT START\n"
                      "x*STAGE*DIRECTOR*$TEK START\nx*STAGE*DIRECTOR*$dir_intra_x CONTINUE")
        self.assertEqual(r, {"$TEK": "bant"})

    def test_plan_kullanici_onceligi(self):
        plan = {"turler": [{"kod": "x"}], "reji": {}}
        a = {"reji": {"turler": {"x": {"yuva_dondur": False}, "y": {}}}}
        plana_ekle(plan, a)
        self.assertEqual(plan["reji"], {})
        del plan["reji"]
        plana_ekle(plan, a)
        self.assertEqual(plan["reji"], {"turler": {"x": {"yuva_dondur": False}}})

    @unittest.skipUnless((KOK / "samples/ht2026.via").is_file(), "Yerel arşiv yok")
    def test_kelebek(self):
        m = arsiv_oku(str(KOK / "samples/ht2026.via"), "2LI_KELEBEK")
        a = analiz.analiz_et(m)
        olay = [ver("kelebek", "A", "B", "C", "D"), ver("kelebek", "A", "", "C", ""), {"islem":"tum"}]
        r = prova(m, a, olay, prova(m, a)["surum"])
        ilk, sonra, son = r["adimlar"]
        self.assertIn("STAGE*DIRECTOR*$ISIM_TITRI_IN START", ilk)
        self.assertIn("STAGE*DIRECTOR*$ISIM_TITRI_OUT START", sonra)
        self.assertEqual(son, ["STAGE*DIRECTOR*$BASA_CEK START"])


@unittest.skipUnless(PILOT.is_file(), "Yerel arşiv yok")
class WebProva(unittest.TestCase):
    def test_sahneden_provaya(self):
        with tempfile.TemporaryDirectory() as d, patch.multiple(web, OFFLINE=True, STATE=web.STATE.copy(),
                STATE_FILE=d + "/web.json", SCENES_DIR=d + "/sahneler"), \
                patch.object(analiz, "OGRENILEN", d + "/ogrenilen"), \
                patch.object(web, "_cli", side_effect=AssertionError) as engine, \
                web._TekSunucu(("127.0.0.1", 0), web.Handler) as srv:
            thread = Thread(target=srv.serve_forever, daemon=True)
            thread.start()

            def api(path, body=None, status=200):
                c = HTTPConnection(*srv.server_address, timeout=15)
                try:
                    c.request("GET" if body is None else "POST", path,
                              None if body is None else json.dumps(body))
                    r = c.getresponse()
                    veri = r.read().decode()
                    self.assertEqual(r.status, status, veri[:300])
                    return json.loads(veri) if path.startswith("/api") else veri
                finally:
                    c.close()
            try:
                self.assertIn('id="prova"', api("/"))
                self.assertIn("provaAc", api("/prova.js"))
                self.assertTrue(api("/api/status")["offline"])
                api("/api/scan", {}, 403)
                api("/api/send", {}, 403)
                api("/api/via/load", {"path": str(PILOT)})
                m = api("/api/model")["model"]
                self.assertNotIn("details", m)
                self.assertEqual(m["kanit"]["ozet"]["komut"], 151)
                self.assertEqual(len(m["kanit"]["sorun"]), 7)
                k = api("/api/uygulama/analiz")
                self.assertTrue(k["oneriler"])
                self.assertNotIn("sayfalar", web.STATE["analiz"])
                api("/api/uygulama/yanit", {"id":"sayfa:FLOT", "deger":"ekle"})
                plan = {}
                plana_ekle(plan, web.STATE["analiz"])
                self.assertEqual(plan["sayfalar"][0]["gecis"], "$FLOT_GECIS")
                p = api("/api/prova", {})
                olay = [ver("sayfa:FLOT", "Başlık", "Sayfa 1", "a.png"),
                        ver("sayfa:FLOT", "Başlık", "Sayfa 2", "b.png"), {"islem": "tum"}]
                r = api("/api/prova", {"olaylar": olay, "surum":p["surum"]})
                ilk, ikinci, son = r["adimlar"]
                self.assertTrue(ilk[-1].endswith("$FLOT_IN START"))
                self.assertTrue(ikinci[-1].endswith("$FLOT_GECIS CONTINUE"))
                self.assertTrue(any(x.endswith("$FLOT_OUT START") for x in son))
                # Kayıtlı eşlemeler kapalıyken arşivdeki yerel sayfa kullanılır.
                self.assertIn("FLOT_IMAGE_SEC*IMAGE SET a.png", ilk[0])
                self.assertFalse(any("SCENE*" in x for x in ilk))
                self.assertTrue(any("FLOT_DVE_TEXT*GEOM*TEXT SET Sayfa 2" in x for x in ikinci))
                soru = next(k for k in k["kararlar"] if k["id"] == "yuva:KJ_TEK_1")
                cevap = api("/api/uygulama/yanit", {"id": soru["id"], "deger": "sabit"})
                self.assertTrue(any(k["yanitlandi"] for k in cevap["kararlar"]))
                api("/api/prova", {"olaylar":olay, "surum":p["surum"]}, 400)
                diger = PILOT.parent / "seperator.via"
                if diger.is_file():
                    api("/api/via/load", {"path":str(diger)})
                    self.assertNotEqual(api("/api/prova", {})["surum"], p["surum"])
                    api("/api/prova", {"olaylar":olay, "surum":p["surum"]}, 400)
                engine.assert_not_called()
            finally:
                srv.shutdown()
                thread.join()
