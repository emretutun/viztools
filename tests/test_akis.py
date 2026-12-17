"""Reji hareketleri ve geçici WinForms /dokum çıktısı. Gerçek bağlantı kullanılmaz."""
import json
from pathlib import Path
import re
import tempfile
import unittest
from unittest.mock import patch

import dogrula
from vizengine import analiz
from vizengine.karar import arsiv_oku
from vizengine.prova import prova

KOK = Path(__file__).resolve().parents[1]
AD = "HT_SPOR_KJ_v5"
VIA = KOK / "samples" / (AD + ".via")


def ver(kart, *alan, **ek):
    return dict(id=kart, islem="ver", deger=list(alan), **ek)


def bant(ust, alt="", **ek):
    return ver("bant:", ust, alt, **ek)


def al(kart):
    return dict(islem="al", id=kart)


def bekle(ms):
    return dict(islem="bekle", ms=ms)


class Genel(unittest.TestCase):
    def test_baska_sahne(self):
        reji = json.loads((KOK / "reji.haber.json").read_text(encoding="utf-8"))
        m = {"containers": [{"name_path": "$Alan 1"}, {"name_path": "$Alan 2"}],
             "directors": [{"name_path": "$Basla 1"}, {"name_path": "$Bitir"}]}
        tur = dict(kod="X", ust="$Alan 1", giris="$Basla 1", cikis="$Bitir")
        a = dict(sahne="Yeni", bantlar=[dict(anahtar="", etiket="Haber", tek="X", cift="Y")],
                 turler=[tur, dict(tur, kod="Y", alt="$Alan 2")], ozeller=[], ogeler=[],
                 kulakciklar=[], oneriler=[], reji=reji)
        p = prova(m, a)
        k = prova(m, a, [bant("Yeni", "satır")], p["surum"])["adimlar"][0]
        self.assertEqual(k[0], "STAGE*DIRECTOR*$Basla 1 START")
        self.assertEqual(k[2], "TREE*$Alan 2*GEOM*TEXT SET satır")
        self.assertEqual(sum("EMISSION" in x for x in k), 2)
        self.assertFalse(p["kestirmeler"])
        with self.assertRaises(ValueError):
            prova(m, a, reji={"akis":{"kartlar":{"bant":{"renk":[0, 0, 256]}}}})


@unittest.skipUnless(VIA.is_file(), "Yerel arşiv yok")
class Haber(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.m = arsiv_oku(str(VIA))
        cls.m["scene"]["path"] = "/HT_SPOR_2025/REJI/KJ/" + AD
        with patch.object(analiz, "yanitlar", return_value={}):
            cls.a = analiz.analiz_et(cls.m)
        cls.p = prova(cls.m, cls.a)

    def oyna(self, *olay):
        return prova(self.m, self.a, olay, self.p["surum"])

    def test_f7_ve_bant_al(self):
        ac = [bant("A"), ver("oge:program_logo", "Spor"), ver("ozel:KJ_ISIM_1", "A", "B")]
        self.assertEqual({a["id"] for a in self.oyna(*ac, al("bant:"))["aktif"]},
                         {"oge:program_logo", "ozel:KJ_ISIM_1"})
        p = self.oyna(*ac, {"islem":"f7"})
        self.assertFalse(p["aktif"])
        self.assertEqual([x.split("$")[-1] for x in p["adimlar"][-1]],
                         ["KJ_FULL_OUT START", "PROGRAM_LOGO_OUT START",
                          "KJ_ISIM_1_OUT START", "KJ_ISIM_2_OUT START"])
        self.assertFalse(self.p["alt_cikis"])
        self.assertEqual(self.oyna(bant("A", "B"), {"islem":"alt"})["adimlar"][1], [])

    def test_kilitler(self):
        p = self.oyna(bant("A"), bant("B", ms=100), {"islem":"tum", "ms":100},
                      {"islem":"tum", "ms":1000}, {"islem":"tum", "ms":2000})
        _, erken, ilk, ikinci, bos = p["adimlar"]
        self.assertFalse(erken)
        self.assertIn("engellendi", p["notlar"][1])
        self.assertTrue(any("LOKASYON_OUT" in x for x in ilk))
        self.assertFalse(any("KJ_FULL_OUT" in x for x in ilk))
        self.assertEqual(len(ikinci), 1)
        self.assertIn("KJ_FULL_OUT", ikinci[0])
        self.assertEqual(len(bos), 7)
        self.assertFalse(p["aktif"])

    def test_urun(self):
        urun = ver("oge:yazi_sol")
        p = self.oyna(bant("A"), urun, bant("B", ms=2000), bekle(12000))
        _, ac, kapat, sonra = p["adimlar"]
        self.assertIn("KJ_FULL_OUT", ac[0])
        self.assertEqual(ac[1], "(300 ms bekle)")
        self.assertTrue(ac[2].endswith("$YAZI_SOL START"))
        self.assertEqual(kapat[:2], ["STAGE*DIRECTOR*$YAZI_SOL_OUT START", "(300 ms bekle)"])
        self.assertFalse(sonra)
        self.assertEqual([a["id"] for a in p["aktif"]], ["bant:"])
        p = self.oyna(urun, bekle(9999), bekle(1))
        self.assertFalse(p["adimlar"][1])
        self.assertEqual(p["adimlar"][2], kapat[:2])
        self.assertFalse(p["aktif"])
        self.assertTrue(self.oyna(dict(urun, oto=False), bekle(15000))["aktif"])

    def test_logo_lokasyon_kestirme(self):
        logo = ver("oge:program_logo", "Spor (PT)")
        konum = ver("ozel:LOKASYON", "Ankara")
        p = self.oyna(logo, logo, konum, ver("ozel:LOKASYON", "İstanbul"))
        ac, kapa, _, alinan = p["adimlar"]
        self.assertEqual(sum("EMISSION" in x for x in ac), 3)
        self.assertIn("TREE*$logo_text*GEOM*TEXT SET Spor", ac)
        self.assertEqual(kapa, ["STAGE*DIRECTOR*$PROGRAM_LOGO_OUT START"])
        self.assertEqual(alinan, ["STAGE*DIRECTOR*$LOKASYON_OUT START"])
        self.assertFalse(p["aktif"])
        k = dict(islem="kestirme", id="SON DURUM", deger=["A", ""])
        p = self.oyna(logo, k, k)
        self.assertEqual(p["fon"], "SD KIRMIZI")
        self.assertEqual(p["adimlar"][1][:2], kapa + ["(800 ms bekle)"])
        self.assertTrue(any("KJ_TEK_1 START" in x for x in p["adimlar"][1]))
        self.assertFalse(p["aktif"])

    def test_telefon(self):
        ad, tel, foto = "ozel:KJ_ISIM_1", "ozel:TELEFON_1", "ozel:TELEFON_FOTOLU"
        f = ver(foto, "Can", "Spor", "")
        p = self.oyna(ver(ad,"A","B"), al(ad), ver(ad,"C",""), ver(tel,"D","E"), al(tel), f, f)
        _, _, tekrar, gecis, kapat, _, yenile = p["adimlar"]
        self.assertTrue(tekrar[-1].endswith("$KJ_ISIM_2 START"))
        self.assertTrue(tekrar[0].endswith("ACTIVE SET 0"))
        self.assertEqual(gecis[:2], ["STAGE*DIRECTOR*$KJ_ISIM_1_OUT START", "(250 ms bekle)"])
        self.assertEqual(kapat, ["STAGE*DIRECTOR*$TELEFON_1_OUT START"])
        self.assertIn("FOTOLU_OUT", yenile[0])
        self.assertEqual(yenile[1], "(650 ms bekle)")
        self.assertIn("TEL_FOTO_BG", yenile[2])
        self.assertIn("telefon.png", yenile[3])
        self.assertIn("GEOM*TEXT", yenile[4])
        self.assertEqual(yenile[-2], "(250 ms bekle)")

    def test_fon_ve_yuva(self):
        self.assertEqual(len(self.p["fonlar"]), 8)
        p = self.oyna(*(bant("A", "B", fon=f) for f in self.p["fonlar"]))
        for i, (f, adim) in enumerate(zip(self.p["fonlar"], p["adimlar"])):
            self.assertIn("ALTBANT_IMG_CLIP", adim[2])
            self.assertIn("ALTBANT_BG", adim[3])
            self.assertEqual(adim[4].endswith("START REVERSE"), not f.startswith("DK "))
            if i:
                self.assertEqual(len(adim), 5)
        p = self.oyna(bant("A"), bant("B"), bant("C","D"), bant("E"))
        son = p["adimlar"][-1]
        self.assertIn("KJ_TEK_1_TEXT*GEOM*TEXT SET E", son[5])
        self.assertIn("KJ_TEK_2_TEXT*GEOM*TEXT SET C", son[6])
        self.assertTrue(son[7].endswith("$KJ_TEK_1 START"))

    def test_sayfa(self):
        sayfa = "sayfa:FLOT"
        ac = ver(sayfa, "Başlık", "1", "")
        p = self.oyna(ac, ver(sayfa,"Yeni", "2",""), al(sayfa))
        ilk, ikinci, son = p["adimlar"]
        self.assertTrue(all(x.startswith("[grafik] SCENE*/HT_SPOR_2025/REJI/KJ/FLOT_V1*") for x in ilk))
        self.assertTrue(any("FLOT_DVE_GROUP*ACTIVE SET 1" in x for x in ilk))
        self.assertFalse(any("IMAGE SET" in x for x in ilk))
        self.assertEqual(len(ikinci), 2)
        self.assertIn("FLOT_DVE_TEXT*GEOM*TEXT SET 2", ikinci[0])
        self.assertTrue(ikinci[1].endswith("$FLOT_GECIS CONTINUE"))
        self.assertTrue(son[0].endswith("$FLOT_OUT START"))
        resim = ver(sayfa, "A", "yok", "a.png", motor="reji")
        p = self.oyna(resim, bant("A"), {"islem":"tum"})
        self.assertIn('FLOT_IMAGE_SEC*IMAGE SET "a.png"', p["adimlar"][0][0])
        self.assertFalse(p["adimlar"][1])
        self.assertIn("başka", p["notlar"][1])
        self.assertEqual(len(p["adimlar"][-1]), 1)
        self.assertTrue(p["adimlar"][-1][0].startswith("[reji]"))
        self.assertFalse(self.oyna(bant("A"), resim)["adimlar"][1])
        self.assertEqual(len(self.oyna(bant("A"), ac)["aktif"]), 2)
        with self.assertRaises(ValueError):
            self.oyna(ac, resim)

    def test_adaylar(self):
        adaylar = {"oge:ht_spor_amerikada", "ozel:CANLI"}
        self.assertFalse(adaylar.intersection(x["id"] for x in self.p["kartlar"]))
        with patch.object(analiz, "yanitlar", return_value={"aday:"+ad:"evet" for ad in adaylar}):
            p = prova(self.m, analiz.analiz_et(self.m))
        self.assertTrue(adaylar.issubset(x["id"] for x in p["kartlar"]))

    def test_ayri_sayfa_fonu(self):
        sayfa = dict(self.a["_sayfalar"][0], fon_ayarlari=[
            dict(tip="imageclip", yol="$OrnekBG", degerler={"TEAL":"ornek.vbn"})])
        a = dict(self.a, _sayfalar=[sayfa])
        r = prova(self.m, a, [ver("sayfa:FLOT","Üst","A",""), ver("sayfa:FLOT","Üst","B","")],
                  prova(self.m, a)["surum"])
        ilk, gecis = r["adimlar"]
        self.assertIn("FLOT_V1*TREE*$OrnekBG*FUNCTION*imageClip*imageLoadFileName SET ornek.vbn", ilk[0])
        self.assertFalse(any("OrnekBG" in x for x in gecis))
        sayfa["resim_grup"] = sayfa["metin_grup"]
        with self.assertRaises(ValueError):
            prova(self.m, a)

    def test_bantla_logo(self):
        p = self.oyna(bant("A", birlikte={"oge:program_logo":"Haber (PT)"}), al("bant:"))
        self.assertEqual([(d["id"], d["deger"]) for d in p["aktif"]], [("oge:program_logo", ["Haber"])])

    def test_winforms_dokum(self):
        with tempfile.TemporaryDirectory() as d, patch.object(dogrula, "KLASOR", d), \
                patch.object(analiz, "yanitlar", return_value={"sayfa:FLOT":"ekle"}):
            Path(d, AD + ".tarama.json").write_text(json.dumps(self.m), encoding="utf-8")
            t, mesaj = dogrula.dokum_al(AD)
        self.assertTrue(t, mesaj)
        self.assertNotIn("!!", t)
        self.assertIn("== F7: CIKIS ==", t)
        self.assertIn("== ZAMANLAYICI: BANDA DON ==", t)
        self.assertIn("== KESTIRME: SON DURUM VER ==", t)
        self.assertIn("FLOT_V1*TREE*$FLOT_DVE_GROUP*ACTIVE SET 1", t)
        self.assertIn("FLOT_V1*STAGE*DIRECTOR*$FLOT_GECIS CONTINUE", t)
        self.assertIn("FLOT_V1*STAGE*DIRECTOR*$FLOT_OUT START", t)
        p = self.oyna(bant("UST 1"), bant("UST 2"), bant("UST 2","ALT 1"),
                      bant("UST 3","ALT 2"), bant("UST 3"), al("bant:"))
        for blok, adim in zip(t.split("== BANT ")[1:7], p["adimlar"], strict=True):
            satirlar = [x.strip().split("*", 2)[-1] if x.startswith("SCENE*")
                        else re.sub(r"\(bekle (\d+) ms\)", r"(\1 ms bekle)", x.strip())
                        for x in blok.splitlines() if x.startswith(("SCENE*", "    (bekle"))]
            self.assertEqual(satirlar, adim)
