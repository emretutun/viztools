import struct
import unittest
from pathlib import Path

from vizengine.via import read_via
from vizengine.via_detay import incele
from via_incele import ozet


def tag(t, data):
    return b"\xfe" + t.to_bytes(2, "big") + data + b"\xfe" + (t ^ 65535).to_bytes(2, "big")


def metin(t, text):
    raw = text.encode()
    return tag(t, struct.pack("<H", len(raw)) + raw)


DIRECTOR = {"name": "GIRIS", "name_path": "$GIRIS", "_sira": "0"}
ORNEK = Path(__file__).resolve().parents[1] / "samples" / "HT_SPOR_KJ_v5.via"


class ViaDetayTest(unittest.TestCase):
    def test_script_ve_plugin_sahibi(self):
        script = "'sub Kapali()\nsub Ölç()\nend sub"
        param = metin(0x62e, "field_id") + tag(0x631, struct.pack("<i", 8)) + metin(0x62f, "baslik")
        body = (metin(0x317, "METIN") + metin(0x702, script) + metin(0x623, "ControlText")
                + tag(0x624, param))
        stream = tag(0x7c4, body) + metin(0x702, "sub OnInit()\nend sub")
        out = incele(stream, [{"name": "METIN", "id": 1, "name_path": "$METIN"}], [], {})
        self.assertEqual(out["warnings"], [])
        self.assertEqual(out["scripts"][0]["methods"], ["Ölç"])
        self.assertEqual(out["scripts"][0]["source"], script)
        self.assertEqual(out["scripts"][1]["scope"], "scene")
        self.assertEqual(out["plugins"][0]["container"], "$METIN")
        self.assertEqual(out["plugins"][0]["parameters"][0]["value"], "baslik")

    def test_zaman_kanal_ve_action(self):
        zaman = metin(0x5bf, "pause") + tag(0x5c6, struct.pack("<d", 0.8))
        olay = tag(0x5b7, zaman + tag(0x5c7, struct.pack("<i", 3)))
        action = tag(0x2cb, metin(0x2b1, "action") + tag(0x5b0, zaman + metin(0x212, "TEST")))
        director = tag(0x42f, metin(0x422, "GIRIS") + action + olay)
        key = tag(0x5b9, zaman + tag(0x5c7, struct.pack("<f", 50.0)))
        track = tag(0x2a0, metin(0x2b1, "Alpha") + key + metin(0x2c0, "0"))
        out = incele(director + track, [], [DIRECTOR], {"0": DIRECTOR})
        self.assertEqual(out["warnings"], [])
        self.assertEqual(out["tracks"][0]["keys"][0]["value"], 50.0)
        self.assertEqual(out["tracks"][0]["director"], "$GIRIS")
        self.assertEqual(out["actions"][0]["command"], "TEST")
        self.assertEqual(out["events"][0]["name"], "pause")
        self.assertEqual(out["events"][0]["time_s"], 0.8)

    def test_eksik_director_ve_kacis_bayti(self):
        raw = bytes.fromhex("feffffffffffff3f")
        key = tag(0x5b3, tag(0x5c6, b"\xfe" + raw) + tag(0x5c7, b"\x00"))
        out = incele(tag(0x2a0, key + metin(0x2c0, "3")), [], [], {})
        self.assertTrue(out["warnings"])
        self.assertIsNone(out["tracks"][0]["director"])
        self.assertEqual(out["tracks"][0]["keys"][0]["time_s"], struct.unpack("<d", raw)[0])

    @unittest.skipUnless(ORNEK.is_file(), "Yerel örnek arşiv yok")
    def test_ht_spor_istege_bagli_detay(self):
        model = read_via(str(ORNEK), details=True)
        summary = ozet(model)
        self.assertEqual(summary["container_script"], 20)
        self.assertEqual(summary["action"], 74)
        self.assertEqual(summary["keyframe"], 298)
        self.assertEqual(summary["uyarilar"], [])
        a = model.pop("details")
        self.assertTrue(any(x["director"] == "$ALTBANT_ALL$KJ_TEK_1" and
                            "SCRIPT INVOKE KeyframeUpdate" in x["command"] for x in a["actions"]))
        normal = read_via(str(ORNEK))
        for m in (model, normal):
            m["scene"].pop("scanned_at")
        self.assertEqual(model, normal)
