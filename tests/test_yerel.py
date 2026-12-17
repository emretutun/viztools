"""Yerel prova testleri. TCP akışını taklit eder, gerçek Engine'e soket açmaz."""
from http.client import HTTPConnection
import json
from pathlib import Path
from threading import Thread
import unittest
from unittest.mock import patch

import vizscan_web as web
from vizengine import VizClient, VizCommandBlocked, VizError, analiz
from vizengine.karar import arsiv_oku
from vizengine.prova import prova
from vizengine.yerel_prova import YerelProva, _komut

VIA = Path(__file__).resolve().parents[1] / "samples/HT_SPOR_KJ_v5.via"


class SahteSoket:
    def __init__(self):
        self.ad = "HT_SPOR_KJ_v5"
        self.yol = "SCENE*HT_SPOR_2025/REJI/KJ/FLOT_V1"
        self.yayinda = "0"
        self.kayit = []
        self.hata = None

    def close(self):
        pass

    def settimeout(self, t):
        pass

    def sendall(self, data):
        assert data.endswith(b"\0") and data.count(b"\0") == 1
        i, cmd = data[:-1].decode().split(" ", 1)
        self.kayit.append(cmd)
        yanit = {"MAIN_SCENE*NAME GET": self.ad, "MAIN_SCENE*LOCATION_PATH GET": self.yol,
                 "IS_ON_AIR GET": self.yayinda}.get(cmd, "OK")
        if self.hata and self.hata in cmd:
            yanit = "ERROR test"
        self.yanit = f"{i} {yanit}\0".encode()

    def recv(self, sayi):
        return self.yanit


class Sinir(unittest.TestCase):
    def test_yalniz_ipv4(self):
        for host in ("localhost", "::1", "127.0.0.2", "192.168.0.1"):
            with self.assertRaises(VizCommandBlocked):
                VizClient(host)
        with self.assertRaises(VizCommandBlocked):
            VizClient().send("MAIN_SCENE*STAGE START")
        with self.assertRaises(VizCommandBlocked):
            VizClient().send("MAIN_SCENE*NAME GET\rSCENE LOAD x")

    def test_komut_siniri(self):
        for s in ["SCENE LOAD /A", "STAGE STOP", "TREE*$A*IMAGE SET //uzak/resim.png",
                  "TREE*$A*GEOM*TEXT SET a\0SCENE SAVE", "TREE*$A*SCRIPT SET a",
                  "TREE*$A*IMAGE SET IMAGE*/A", "[grafik] SCENE*/A*STAGE START"]:
            with self.assertRaises(ValueError):
                _komut(s, "")


@unittest.skipUnless(VIA.is_file(), "Yerel arşiv gerekli")
class Yerel(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.m = arsiv_oku(str(VIA))
        with patch.object(analiz, "yanitlar", return_value={}):
            cls.a = analiz.analiz_et(cls.m)
        cls.surum = prova(cls.m, cls.a)["surum"]

    def setUp(self):
        self.s = SahteSoket()
        self.y = YerelProva()
        def baglan(adres, timeout):
            self.assertEqual(adres, ("127.0.0.1", 6100))
            return self.s
        p = patch("vizengine.client.socket.create_connection", side_effect=baglan)
        self.baglanti = p.start()
        self.addCleanup(p.stop)

    def kontrol(self, kart="bant:", **ek):
        r = self.y.uygula(self.m, self.a, dict(islem="kontrol", kart=kart, surum=self.surum, **ek))
        self.anahtar = r["anahtar"]
        return r

    def adim(self, sira, **olay):
        return self.y.uygula(self.m, self.a, dict(islem="adim", anahtar=self.anahtar, sira=sira, olay=olay))

    def test_sira_ve_tekrar(self):
        self.kontrol()
        self.assertTrue(all(x.endswith(" GET") for x in self.s.kayit))
        with patch("vizengine.yerel_prova.time.sleep") as bekle:
            r = self.adim(0, islem="ver", id="bant:", deger=["Örnek", ""])
            bekle.assert_called_once_with(0.3)
        self.assertEqual(r["yerel"]["adet"], 7)
        self.assertIn("MAIN_SCENE*TREE*$KJ_TEK_1_TEXT*GEOM*TEXT SET Örnek", self.s.kayit)
        self.assertTrue(all(x.startswith("MAIN_SCENE*") for x in self.s.kayit if not x.endswith(" GET")))
        n = len(self.s.kayit)
        with self.assertRaises(VizError):
            self.adim(0, islem="tum")
        self.assertEqual(n, len(self.s.kayit))
        self.adim(1, islem="ver", id="ozel:LOKASYON", deger=["Ankara"])
        self.assertFalse(any("KJ_TEK" in x for x in self.s.kayit[n:]))

    def test_hedef_ve_ham_komut(self):
        with self.assertRaises(ValueError):
            self.kontrol(host="10.0.0.1")
        self.baglanti.assert_not_called()
        self.kontrol()
        self.s.kayit.clear()
        for ek in ({"command":"SCENE SAVE"}, {"ms":2000}, {"motor":"grafik"}, {"port":6101}):
            with self.assertRaises(ValueError):
                self.adim(0, islem="tum", **ek)
        with self.assertRaises(ValueError):
            self.adim(0, islem="ver", id="sayfa:FLOT", deger=["A","B",""])
        self.assertFalse(self.s.kayit)

    def test_sahne_degisti(self):
        self.kontrol()
        self.s.ad = "BASKA"
        with self.assertRaises(VizError):
            self.adim(0, islem="tum")
        self.assertTrue(all(x.endswith(" GET") for x in self.s.kayit))
        self.assertIsNone(self.y.anahtar)

    def test_on_air_degisti(self):
        self.kontrol()
        self.s.yayinda = "1"
        with self.assertRaises(VizError):
            self.adim(0, islem="tum")
        self.assertTrue(all(x.endswith(" GET") for x in self.s.kayit))

    def test_engine_hatasi(self):
        self.kontrol()
        self.s.hata = "PROGRAM_LOGO_OUT"
        with self.assertRaisesRegex(VizError, "1 komut"):
            self.adim(0, islem="tum")
        self.assertTrue(self.s.kayit[-1].endswith("PROGRAM_LOGO_OUT START"))
        self.assertIsNone(self.y.anahtar)

    def test_sayfa(self):
        self.s.ad = "FLOT_V1"
        self.kontrol("sayfa:FLOT")
        self.adim(0, islem="ver", id="sayfa:FLOT", deger=["Başlık", "Metin", ""], mod="metin")
        self.assertIn("MAIN_SCENE*STAGE*DIRECTOR*$FLOT_IN START", self.s.kayit)
        self.assertFalse(any("LOAD" in x or "SCENE*/" in x for x in self.s.kayit))


class YerelHttp(unittest.TestCase):
    def test_kip_ve_kaynak(self):
        with web._TekSunucu(("127.0.0.1", 0), web.Handler) as srv, \
                patch.multiple(web, OFFLINE=False, YEREL=True, STATE=dict(web.STATE, model={"x":1}, analiz={"x":1})), \
                patch.object(web.yerel, "uygula", return_value={"ok":True}) as uygula:
            t = Thread(target=srv.serve_forever, daemon=True)
            t.start()
            adres = f"http://127.0.0.1:{srv.server_port}"
            def api(origin, yol="/api/yerel"):
                c = HTTPConnection(*srv.server_address, timeout=3)
                try:
                    c.request("POST", yol, json.dumps({}), {"Origin":origin, "Content-Type":"application/json"})
                    return c.getresponse().status
                finally:
                    c.close()
            try:
                self.assertEqual(api("http://example.invalid"), 403)
                self.assertEqual(api(adres, "/api/send"), 403)
                with patch.object(web, "OFFLINE", True):
                    self.assertEqual(api(adres), 403)
                with patch.object(web, "YEREL", False):
                    self.assertEqual(api(adres), 403)
                uygula.assert_not_called()
                self.assertEqual(api(adres), 200)
                uygula.assert_called_once()
            finally:
                srv.shutdown()
                t.join()
