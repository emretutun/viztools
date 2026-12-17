import json
import unittest
from pathlib import Path
from unittest.mock import Mock, patch

from vizengine import akis, transition
from vizengine.analiz import analiz_et, rapor
from vizengine.prova import prova
from vizengine.yerel_prova import YerelProva, _Engine, VizError


def mini(paths, alanlar):
    def node(i,p):
        return dict(name=p.split("$")[-1], name_path=p, id=i, path=str(i), depth=p.count("$")-1)
    return dict(scene={"name":"Deneme"}, directors=[dict(node(i,p), animated=[]) for i,p in enumerate(paths,1)],
                containers=[dict(node(i,"$"+p), active=True, text="X") for i,p in enumerate(alanlar,1)])


def ver(kart, metin, **kw):
    return dict(islem="ver", id=kart, deger=[metin], **kw)


def dene(model, analiz, *olaylar, **kw):
    return prova(model, analiz, olaylar, prova(model, analiz)["surum"], **kw)


def direktorler(adim):
    return [x.split("*")[-1].split()[0] for x in adim if x.endswith(" CONTINUE")]


class GenelGecis(unittest.TestCase):
    def test_toplu_yanit_parcali_hata(self):
        c = _Engine()
        c._sock = Mock()
        c._sock.recv.side_effect = [b"1 O", b"K\0" + b"2 OK\0", b"3 OK\0" + b"4 ERROR hedef\0"]
        c.toplu(["A","B"])
        c._sock.sendall.assert_called_once_with(b"1 A\0" + b"2 B\0")
        with self.assertRaises(VizError):
            c.toplu(["C","D"])
        self.assertEqual(c._sock.sendall.call_count,2)

    def test_iliski_kurallari(self):
        yollar = [f"$dir_{t}_{x}" for x in ["score","clock","flag","team"] for t in ("in","out")]
        m = mini(yollar + ["$dir_intra_score"],["edt_txt_score","edt_txt_team"])
        a = analiz_et(m,ogren=False)
        bag = a["reji"]["akis"]["iliskiler"] = {
            "birlikte_ver":[["bant:","oge:flag"]],
            "birlikte_al":[["bant:","oge:flag"]],
            "gerekli":[["bant:","oge:clock"]],
            "cakisir":[["ozel:TEAM","oge:clock"],["ozel:TEAM","bant:"]]}
        with self.assertRaisesRegex(ValueError,"verilmeli"):
            dene(m,a,ver("bant:","X"))
        once = [dict(islem="ver",id="oge:clock"),ver("bant:","A")]
        r = dene(m,a,*once,ver("ozel:TEAM","B"),sureler={"$dir_out_score":820,"$dir_out_clock":1010})
        self.assertEqual(direktorler(r["adimlar"][1]),["dir_in_score","dir_in_flag"])
        self.assertEqual([s for s in r["adimlar"][2] if "bekle" in s],["(1010 ms bekle)"])
        self.assertEqual([x["id"] for x in r["aktif"]],["ozel:TEAM"])
        bag["birlikte_ver"] = [["oge:clock","oge:flag"],["oge:flag","oge:clock"]]
        with self.assertRaisesRegex(ValueError,"döngü"):
            prova(m,a)
        bag.clear()
        a["reji"]["akis"]["kartlar"] = {"ozel:TEAM":{"zorunlu_alanlar":[0]}}
        with self.assertRaisesRegex(ValueError,"alan gerekli"):
            dene(m,a,ver("ozel:TEAM"," "))

    def test_bagimsiz_alanlar_ve_dort_kalip(self):
        for kalip in ("$dir_{0}_{1}", "${0}_{1}", "${1}_{0}", "${1}${0}"):
            with self.subTest(kalip=kalip):
                yollar = [kalip.format(t, x) for x in ("score", "weather") for t in ("in","intra","out")]
                if kalip.endswith("${0}"):
                    yollar.extend(["$score","$weather"])
                m = mini(yollar, ["edt_txt_score", "edt_txt_weather"])
                a = analiz_et(m, ogren=False)
                d, e = a["transition"]["aileler"]
                self.assertEqual((d["alan"],e["alan"]), ("$edt_txt_score","$edt_txt_weather"))
                self.assertTrue(d["bant"] and d["etkin"] and e["etkin"] and not e["bant"])
                k = next(k["id"] for k in prova(m,a)["kartlar"] if k["id"].startswith("ozel:"))
                r = dene(m,a,ver("bant:","A"),ver(k,"B"),ver(k,"C"))
                self.assertIn(kalip.format("intra","weather").lstrip("$"), " ".join(r["adimlar"][2]))
                self.assertEqual(len(r["aktif"]),2)

    def test_eksik_ve_tekrarlanan_director(self):
        m = mini(["$a$dir_in_x","$b$dir_out_x","$a$dir_intra_x",
                  "$dir_in_y","$dir_in_Y","$dir_out_y"], [])
        aile, sorun, engel = transition.aileler(m["directors"])
        self.assertFalse(aile)
        self.assertIn("$dir_out_y",engel)
        self.assertTrue(sorun)

    def test_belirsiz_alanlar(self):
        yollar = [f"${dal}$dir_{r}_{x}kj" for dal,x in
                  [("a","ilk"),("a","iki"),("a","uc"),("b","dort")]
                  for r in ("in","intra","out")]
        m = mini(yollar, ["edt_txt_ilk","edt_txt_iki"])
        a = analiz_et(m,ogren=False)
        d = a["transition"]["aileler"]
        self.assertEqual([x["alan"] for x in d[2:]], [None,None])
        self.assertTrue(any(x["id"]=="gecis_alani:$a$dir_in_uckj" for x in a["kararlar"]))
        m["kanit"] = {"kopya":[dict(kaynak="$edt_txt_iki", director="$a$dir_intra_uckj", tip="geometry.text")]}
        a = analiz_et(m,ogren=False)
        self.assertEqual(a["transition"]["aileler"][2]["alan"],"$edt_txt_iki")

    def test_sureler(self):
        cli = Mock()
        cli.try_send.side_effect = ["1.3001", "nan", "-1", "61", None, "0"]
        self.assertEqual(transition.sureleri_oku(cli, ["$A","$A","$B","$C","$D","$E","$F","bad","$X*Y","$Z\n"]),
                         {"$A":1301,"$F":0})
        self.assertEqual(cli.try_send.call_count,6)
        self.assertTrue(all(x.args[0].endswith("*END_TIME GET") for x in cli.try_send.call_args_list))
        self.assertTrue(akis.dogrula({"director_ms":{"$A":-1}}))
        self.assertTrue(akis.dogrula({"ortuk_cikis":[["$A","$A"]]}))


class KayitliSahne(unittest.TestCase):
    def setUp(self):
        # Sahnenin öğrenilmiş eşlemelerini koru, yerel Sorular yanıtlarını testlere taşıma.
        yanitlar = patch("vizengine.analiz.yanitlar", return_value={})
        yanitlar.start()
        self.addCleanup(yanitlar.stop)
        dosya = Path(__file__).resolve().parents[1]/"dogrulama"/"ShowHaber2016-2.tarama.json"
        self.m = json.loads(dosya.read_text(encoding="utf-8-sig"))
        self.a = analiz_et(self.m)

    def test_analiz_ve_sira(self):
        d = self.a["transition"]["aileler"]
        self.assertEqual(len(d),24)
        self.assertEqual(sum(x["etkin"] for x in d),5)
        self.assertEqual({x["alan"] for x in d if x["etkin"]},{"$edt_txt_haber"})
        self.assertIn("Transition Logic",rapor(self.a))
        r = dene(self.m,self.a,ver("bant:","A"),ver("bant:","B"),ver("bant:SONDAKIKA","C"))
        ilk, degis, yeni = r["adimlar"]
        self.assertIn("STAGE START",ilk)
        self.assertNotIn("STAGE START",degis+yeni)
        self.assertEqual(direktorler(degis),["dir_intra_haberkj"])
        self.assertIn("TEXT SET B",degis[0])
        self.assertFalse(any("bekle" in x for x in yeni))
        self.assertIn("TEXT SET C", yeni[2])
        self.assertEqual(direktorler(yeni),["dir_out_haberkj","dir_in_sondakikakj","dir_in_sondakikalogo"])

    def test_olculen_sure_ve_kilit(self):
        self.m["director_ms"] = {"$dir_out_haberkj":1325}
        r = dene(self.m,analiz_et(self.m),ver("bant:","A"),ver("bant:","B",ms=850),
                 ver("bant:SONDAKIKA","C",ms=400),sureler={"$dir_in_haberkj":650,"$dir_in_haberlogo":1200})
        self.assertEqual(r["adimlar"][1],[])
        self.assertIn("350 ms",r["notlar"][1])
        self.assertEqual(r["adimlar"][2][2],"(1325 ms bekle)")

    def test_veri_ve_otomatik_secim(self):
        bantlar = [k for k in prova(self.m,self.a)["kartlar"] if k["id"].startswith("bant:")]
        self.assertEqual(len(bantlar),5)
        self.assertTrue(all(k["guncelle"] for k in bantlar))
        veri = dict(islem="guncelle",id="bant:",deger=["C"])
        with self.assertRaisesRegex(ValueError,"açık değil"):
            dene(self.m,self.a,veri)
        oto = dict(veri,islem="ver_guncelle",deger=["B"])
        r = dene(self.m,self.a,oto,oto,veri)
        self.assertIn("dir_in_haberkj",direktorler(r["adimlar"][0]))
        for adim in r["adimlar"][1:]:
            self.assertTrue(adim and all(cmd.startswith("TREE*") for cmd in adim))
        self.assertEqual(r["aktif"][0]["deger"],["C"])

    def test_uyum_ve_bes_saniye_siniri(self):
        olay = [ver("bant:","A"),ver("bant:SONDAKIKA","B")]
        r = dene(self.m,self.a,*olay,sureler={"$dir_out_haberkj":6800})
        self.assertIn("(5000 ms bekle)",r["adimlar"][1])
        self.assertEqual(sum(x["uyumlu"] for x in r["alan_analizi"]),10)
        self.a["reji"]["akis"]["alan_uyumu"]=True
        yeni = dene(self.m,self.a,*olay)["adimlar"][1]
        self.assertNotIn("dir_out_haberkj",direktorler(yeni))
        self.assertIn("dir_in_sondakikakj",direktorler(yeni))

    def test_geri_sarma(self):
        self.a["reji"]["akis"]["intra_geri"]=True
        _,b,c = dene(self.m,self.a,ver("bant:","A"),ver("bant:","B",konum_ms=750),
            ver("bant:","C",konum_ms=0))["adimlar"]
        self.assertEqual(b[:2],["STAGE*DIRECTOR*dir_intra_haberkj CONTINUE REVERSE","(750 ms bekle)"])
        self.assertIn("TEXT SET B",b[2])
        self.assertEqual(direktorler(b),["dir_in_haberkj"])
        self.assertNotIn("REVERSE"," ".join(c))

    def test_yerel_geri_sarma_sunucu_konumu(self):
        self.a["reji"]["akis"]["intra_geri"]=True
        y = YerelProva()
        with patch("vizengine.yerel_prova._Engine") as motor, patch("vizengine.yerel_prova.time.sleep") as uyku:
            c = motor.return_value.__enter__.return_value
            c.durum.return_value = True
            c.try_send.return_value = None
            c.send.return_value = "0.845"
            r = y.uygula(self.m,self.a,dict(islem="kontrol",kart="bant:",surum=prova(self.m,self.a)["surum"]))
            def olay(i,x):
                return y.uygula(self.m,self.a,dict(islem="adim",anahtar=r["anahtar"],sira=i,olay=x))
            olay(0,ver("bant:","A"))
            with self.assertRaises(ValueError):
                olay(1,ver("bant:","B",konum_ms=550))
            y.son -= 2
            olay(1,ver("bant:","B"))
            c.send.assert_called_once_with("MAIN_SCENE*STAGE*DIRECTOR*dir_intra_haberkj*TIME GET")
            uyku.assert_called_once_with(0.845)
            c._istek.assert_called_once_with("MAIN_SCENE*STAGE*DIRECTOR*dir_intra_haberkj CONTINUE REVERSE",kesin=True)
            self.assertEqual(c.toplu.call_count,2)

    def test_yerel_kontrol_yalniz_sure_sorgular(self):
        oturum = YerelProva()
        surum = prova(self.m, self.a)["surum"]
        with patch("vizengine.yerel_prova._Engine") as motor:
            istemci = motor.return_value.__enter__.return_value
            istemci.durum.return_value = True
            istemci.try_send.side_effect = lambda s: "1.435." if s.endswith("*dir_out_haberkj*END_TIME GET") else None
            sonuc = oturum.uygula(self.m, self.a, dict(islem="kontrol",kart="bant:",surum=surum))
            self.assertEqual(sonuc["director_ms"],{"$dir_out_haberkj":1435})
            self.assertEqual(istemci.durum.call_count,2)
            self.assertEqual(istemci.try_send.call_count,53)
            istemci._istek.assert_not_called()

    def test_ortuk_cikis_yonlu_ve_onayli(self):
        self.m["kanit"]={"cikis":{"$dir_in_sondakikakj":["$dir_out_haberkj"]}}
        olaylar = [ver("bant:","A"),ver("bant:SONDAKIKA","B"),ver("bant:","C")]
        a = analiz_et(self.m)
        self.assertFalse(a["reji"]["akis"].get("ortuk_cikis"))
        with patch("vizengine.analiz.yanitlar",return_value={"ortuk:$dir_in_haberkj:$dir_in_sondakikakj":"ortuk"}):
            a = analiz_et(self.m)
        _, ileri, geri = dene(self.m,a,*olaylar)["adimlar"]
        self.assertNotIn("dir_out_haberkj",direktorler(ileri))
        self.assertNotIn("bekle"," ".join(ileri))
        self.assertIn("dir_out_sondakikakj",direktorler(geri))

    def test_intra_once(self):
        self.a["reji"]["akis"]["kartlar"]["bant"]["intra_once_ms"]=120
        adim = dene(self.m,self.a,ver("bant:","A"),ver("bant:","B"))["adimlar"][1]
        self.assertIn("dir_intra_haberkj CONTINUE",adim[1])
        self.assertEqual(adim[2],"(120 ms bekle)")
        self.assertIn("TEXT SET B",adim[3])

    def test_eslik_edenler(self):
        ilk, degis, yer, tekrar, al = dene(self.m,self.a,ver("bant:SONDAKIKA","A"),
            ver("bant:OZELHABER","B"),ver("ozel:CANLI_YERKJ","C"),ver("ozel:CANLI_YERKJ","D"),{"islem":"tum"})["adimlar"]
        self.assertEqual(direktorler(ilk)[-2:],["dir_in_haberlogo","dir_in_sondakikalogo"])
        self.assertEqual(direktorler(degis)[-2:],["dir_out_sondakikalogo","dir_in_ozelhaberlogo"])
        self.assertNotIn("(400 ms bekle)",degis)
        self.assertEqual(direktorler(yer),["dir_in_canli","dir_in_canli_yerkj"])
        self.assertEqual(direktorler(tekrar),["dir_in_canli_yerkj"])
        self.assertEqual(direktorler(al).count("dir_out_canli"),1)
        self.assertEqual(direktorler(al)[-2:],["dir_out_canli","dir_out_canli_yerkj"])

    def test_kendiliginden_biten_grafik(self):
        r = dene(self.m,self.a,ver("bant:","A"),ver("ozel:AZSONRAKJ","B"),dict(islem="bekle",ms=1101),
                 sureler={"$dir_in_azsonrakj":1100})
        self.assertEqual(r["adimlar"][-1],[])
        self.assertEqual({k["id"] for k in r["aktif"]},{"bant:","oge:haberlogo"})
