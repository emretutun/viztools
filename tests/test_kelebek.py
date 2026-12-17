"""Tekli ve çoklu pencereler için çevrimdışı sınıflandırma ve komut testleri."""
import json
from pathlib import Path
import unittest

from vizengine.analiz import analiz_et
from vizengine.kelebek import kelebek_analiz
from vizengine.proje import kayitli_sahneler
from vizengine.prova import prova


def model(ad, *alanlar):
    return dict(scene=dict(name=ad, path="/DENEME/" + ad),
                containers=[dict(name=a, name_path="$" + a, depth=0,
                                 plugins=["ControlImage"] if a == "resim" else []) for a in alanlar],
                directors=[dict(name=d, name_path="$" + d) for d in ("IN", "BASA_CEK", "YAZI_GELIS")])


class KelebekTest(unittest.TestCase):
    def test_aciklama_ve_pencere_ayri(self):
        for adet in (1, 2):
            alanlar = [f"pen_{alan}_text_{i+1}" for i in range(adet) for alan in ("isim", "titre")]
            k = kelebek_analiz(model("STUDYO", "aciklama_isim_text_1", "aciklama_titre_text_1", "yazi", *alanlar))
            self.assertEqual(k["adet"], adet)
            self.assertEqual(k["pencereler"][-1]["isim"], f"$pen_isim_text_{adet}")
            self.assertEqual(k["pencereler"][-1]["titr"], f"$pen_titre_text_{adet}")
            self.assertEqual(k["aciklama_isim"], "$aciklama_isim_text_1")
            self.assertEqual(k["aciklama_titr"], "$aciklama_titre_text_1")
            self.assertEqual(k["yazi_gelis"], "$YAZI_GELIS")

    def test_telefon(self):
        k = kelebek_analiz(model("KELEBEK_TELEFON", "isim", "unvan", "resim"))
        self.assertEqual(k["adet"], 1)
        self.assertEqual(k["pencereler"][0]["titr"], "$unvan")
        self.assertEqual(k["foto"], "$resim")

    def test_yazisiz(self):
        k = kelebek_analiz(model("TEKLI_DENEME_PENCERE"))
        self.assertEqual((k["adet"], k["pencereler"]), (1, []))

    def test_baska_sahneleri_ayir(self):
        for ad in ("KJ_DENEME", "TICKER"):
            self.assertIsNone(kelebek_analiz(model(ad, "pen_isim_text_1", "pen_isim_text_2")))
        self.assertIsNone(kelebek_analiz(model("ALTYAZI", "isim", "unvan")))
        self.assertIsNone(kelebek_analiz(model("BASLIK", "isim_1")))
        self.assertIsNone(kelebek_analiz(model("TEKLI_KART")))

    @unittest.skipUnless(Path("scenes/_proje/HT_SPOR_2025/REJI/KELEBEKLER/CANLI_ACIKLAMA.json").is_file(),
                         "Yerel kelebek taraması yok")
    def test_kayitli_proje_ve_komutlar(self):
        sahneler = {s["ad"]: s for s in kayitli_sahneler("HT_SPOR_2025/REJI") if s["tur"] == "kelebek"}
        for ad, adet in (("CANLI_ACIKLAMA", 1), ("CANLI_ACIKLAMA_IKILI_PEN", 2),
                         ("TEKLI_KUTU_PENCERE", 1), ("TELEFON_KELEBEK", 1)):
            with self.subTest(ad=ad):
                s = sahneler[ad]
                self.assertEqual(s["kalem"]["adet"], adet)
                m = json.loads(Path(s["tarama"]).read_text(encoding="utf-8-sig"))
                a = analiz_et(m)
                p = prova(m, a)
                alanlar = p["kartlar"][0]["alanlar"]
                ver = dict(islem="ver", id="kelebek", deger=alanlar)
                ilk, son = prova(m, a, [ver, dict(islem="tum")], p["surum"])["adimlar"]
                self.assertIn("STAGE*DIRECTOR*$IN START", ilk)
                self.assertEqual(son, ["STAGE*DIRECTOR*$BASA_CEK START"])
                if ad.startswith("CANLI"):
                    self.assertIn("TREE*$aciklama_isim_text_1*GEOM*TEXT SET Açıklama sahibi", ilk)
                    self.assertIn(f"TREE*$pen_isim_text_{adet}*GEOM*TEXT SET {adet}. isim", ilk)
                    self.assertIn("STAGE*DIRECTOR*$YAZI_GELIS START", ilk)
                elif ad.startswith("TELEFON"):
                    self.assertIn("TREE*$foto*FUNCTION*ControlImage*input SET Fotoğraf yolu", ilk)
                else:
                    self.assertEqual(alanlar, [])
