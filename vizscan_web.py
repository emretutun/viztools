"""
viztools web arayuzu: yerel bir sunucu acar, tarayicida sayfayi gosterir.

  python vizscan_web.py            -> http://127.0.0.1:8765 (tarayici otomatik acilir)
  python vizscan_web.py --no-open  -> tarayiciyi acma

Yalnizca 127.0.0.1'i dinler ve yalnizca 127.0.0.1:6100'e (salt okunur) baglanir.
"""
import argparse
import glob
import json
import os
import sys
import threading
import webbrowser
from http.server import ThreadingHTTPServer, BaseHTTPRequestHandler
from urllib.parse import urlparse, parse_qs

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from vizengine import VizClient, VizCommandBlocked, VizError
from vizengine.template import build_scene_model, write_outputs, render_markdown
from vizengine.via import read_via, list_scenes, ViaError
from vizengine.gen_csharp import write_csharp
from vizengine.analiz import analiz_et, yanit_kaydet, rapor as analiz_raporu
from vizengine.denetim import denetle, rapor_md as denetim_raporu
from vizengine import proje as PROJE
from vizengine import uygulama as U
from vizengine.karar import arsiv_oku, plana_ekle
from vizengine.prova import prova
from vizengine.yerel_prova import YerelProva
from vizengine.kelebek import adaylar as kelebek_adaylari, via_ice_al as kelebek_via_ice_al

HERE = os.path.dirname(os.path.abspath(__file__))
WEB = os.path.join(HERE, "web")
SCENES_DIR = os.path.join(HERE, "scenes")
STATE_FILE = os.path.join(HERE, ".viztools_web.json")
PORT_ENGINE = 6100
OFFLINE = False
YEREL = False
yerel = YerelProva()

_lock = threading.Lock()
STATE = {"model": None, "paths": {}, "scanning": False, "progress": [0, 0], "error": None, "analiz": None}
IS = {"calisiyor": False, "satirlar": [], "ok": None, "hedef": None, "cozum": None}


def _load_state():
    try:
        with open(STATE_FILE, encoding="utf-8") as f:
            return json.load(f)
    except Exception:
        return {"recent": []}


def _save_state(st):
    try:
        with open(STATE_FILE, "w", encoding="utf-8") as f:
            json.dump(st, f, ensure_ascii=False, indent=1)
    except Exception:
        pass


def _remember(path, scene):
    st = _load_state()
    rec = [r for r in st.get("recent", []) if not (r["path"] == path and r.get("scene") == scene)]
    rec.insert(0, {"path": path, "scene": scene})
    st["recent"] = rec[:10]
    _save_state(st)


class _KaliciIstemci(VizClient):
    """
    viztools acik oldugu surece engine'e tek TCP baglantisi tutar; her sorguda yeniden baglanmaz
    (engine konsolunda JOINING / LEAVING SESSION satirlari birikmez). `with` blogundan cikinca kapanmaz;
    baglanti koparsa bir sonraki sorguda yeniden kurulur, viztools kapaninca kapatilir.
    """

    def __exit__(self, *_):
        pass

    def send(self, cmd):
        try:
            return super().send(cmd)
        except OSError:          # engine yeniden baslamis ya da baglanti dusmus: bir kez yeniden baglan
            self.close()
            return super().send(cmd)
        except VizError as e:
            if "baglanti kapandi" not in str(e):
                raise
            self.close()
            return super().send(cmd)


_ISTEMCI = None
_ISTEMCI_KILIT = threading.Lock()


def _cli():
    if OFFLINE or YEREL:
        raise OSError("Çevrimdışı prova modunda Engine bağlantısı kapalı.")
    global _ISTEMCI
    with _ISTEMCI_KILIT:
        if _ISTEMCI is None:
            _ISTEMCI = _KaliciIstemci("127.0.0.1", PORT_ENGINE)
        return _ISTEMCI


def _cli_kapat():
    with _ISTEMCI_KILIT:
        if _ISTEMCI is not None:
            _ISTEMCI.close()


def _public_model(model):
    m = dict(model)
    m.pop("raw", None)
    return m


def _finish(model, source):
    jp, mp = write_outputs(model, SCENES_DIR)
    cp = write_csharp(model, SCENES_DIR)
    an = analiz_et(model)
    ap = os.path.join(os.path.dirname(jp), os.path.splitext(os.path.basename(jp))[0] + ".analiz.md")
    with open(ap, "w", encoding="utf-8") as f:
        f.write(analiz_raporu(an))
    dp = os.path.join(os.path.dirname(jp), os.path.splitext(os.path.basename(jp))[0] + ".denetim.md")
    with open(dp, "w", encoding="utf-8") as f:
        f.write(denetim_raporu(denetle(model, an)))
    with _lock:
        STATE["model"] = model
        STATE["analiz"] = an
        STATE["paths"] = {"md": mp, "json": jp, "cs": cp, "dir": os.path.dirname(mp), "analiz": ap, "denetim": dp,
                          "kurallar": os.path.join(os.path.dirname(os.path.abspath(__file__)), "SAHNE_KURALLARI.md")}
        STATE["scanning"] = False
        STATE["error"] = None


def _scan_async(layer, details):
    def prog(i, n):
        STATE["progress"] = [i, n]

    def work():
        try:
            with _cli() as c:
                model = build_scene_model(c, layer, details, progress=prog)
            _finish(model, "live")
        except Exception as e:  # noqa
            with _lock:
                STATE["scanning"] = False
                STATE["error"] = f"{e}"
    with _lock:
        STATE["scanning"] = True
        STATE["progress"] = [0, 0]
        STATE["error"] = None
    threading.Thread(target=work, daemon=True).start()


def _via_files():
    found = []
    folders = [os.path.join(HERE, "samples")]
    if not OFFLINE and not YEREL:
        folders.extend((os.path.expanduser("~/Desktop"), os.path.expanduser("~/Downloads")))
    for folder in folders:
        for p in glob.glob(os.path.join(folder, "*.via")):
            found.append({"path": p, "name": os.path.basename(p), "size": os.path.getsize(p)})
    seen, out = set(), []
    for f in found:
        if f["path"].lower() not in seen:
            seen.add(f["path"].lower())
            out.append(f)
    return out


def _sahne_yolu_hatirla(ad, yol):
    st = _load_state()
    st.setdefault("sahne_yollari", {})[ad] = yol
    _save_state(st)


def _uretim_async(plan, hedef, guncelle, arayuz):
    def work():
        try:
            ok, satirlar = U.uygula(plan, hedef, STATE["paths"]["json"], guncelle=guncelle, arayuz=arayuz)
            with _lock:
                IS["satirlar"] += satirlar
                IS["ok"] = ok
        except Exception as e:  # noqa
            with _lock:
                IS["satirlar"].append(f"HATA: {e}")
                IS["ok"] = False
        with _lock:
            IS["calisiyor"] = False
            IS["cozum"] = U.cozum_dosyasi(hedef)
    with _lock:
        IS.update({"calisiyor": True, "satirlar": [("Guncelleniyor: " if guncelle else "Uretiliyor: ") + hedef],
                   "ok": None, "hedef": hedef, "cozum": None})
    threading.Thread(target=work, daemon=True).start()


def _taramalar():
    out = []
    for p in glob.glob(os.path.join(SCENES_DIR, "*", "*.json")):
        ad = os.path.splitext(os.path.basename(p))[0]
        if os.path.basename(os.path.dirname(p)) == ad:
            out.append({"path": p, "name": ad, "zaman": os.path.getmtime(p)})
    return sorted(out, key=lambda x: -x["zaman"])


class Handler(BaseHTTPRequestHandler):
    def log_message(self, *a):  # sessiz
        pass

    # ---- yardimcilar
    def _json(self, obj, code=200):
        body = json.dumps(obj, ensure_ascii=False).encode("utf-8")
        self.send_response(code)
        self.send_header("Content-Type", "application/json; charset=utf-8")
        self.send_header("Content-Length", str(len(body)))
        self.end_headers()
        self.wfile.write(body)

    def _file(self, name, ctype):
        try:
            with open(os.path.join(WEB, name), "rb") as f:
                body = f.read()
        except OSError:
            self.send_error(404)
            return
        self.send_response(200)
        self.send_header("Content-Type", ctype)
        self.send_header("Content-Length", str(len(body)))
        self.send_header("Cache-Control", "no-store")
        self.send_header("X-Frame-Options", "DENY")
        self.end_headers()
        self.wfile.write(body)

    def _body(self):
        n = int(self.headers.get("Content-Length") or 0)
        return json.loads(self.rfile.read(n) or b"{}") if n else {}

    # ---- GET
    def do_GET(self):
        u = urlparse(self.path)
        q = parse_qs(u.query)
        if u.path in ("/", "/index.html"):
            return self._file("index.html", "text/html; charset=utf-8")
        if u.path == "/app.js":
            return self._file("app.js", "application/javascript; charset=utf-8")
        if u.path == "/uyg.js":
            return self._file("uyg.js", "application/javascript; charset=utf-8")
        if u.path == "/prova.js":
            return self._file("prova.js", "application/javascript; charset=utf-8")
        if u.path == "/style.css":
            return self._file("style.css", "text/css; charset=utf-8")
        if u.path == "/api/proje/kayitlar":
            return self._json({"projeler": PROJE.kayitlar()})
        if u.path == "/api/status":
            info = {"engine": False, "layers": {}, "on_air": None, "eski": _kod_damgasi() > BASLANGIC_DAMGASI + 1}
            info["offline"] = OFFLINE
            info["yerel"] = YEREL and not OFFLINE
            if not OFFLINE and not YEREL:
                try:
                    with _cli() as c:
                        info["engine"] = True
                        info["on_air"] = c.try_send("IS_ON_AIR GET")
                        info["layers"]["MAIN_SCENE"] = c.try_send("MAIN_SCENE*NAME GET")
                except (OSError, VizError):
                    info["engine"] = False
                    _cli_kapat()
            with _lock:
                info.update({"scanning": STATE["scanning"], "progress": STATE["progress"], "error": STATE["error"],
                             "loaded": STATE["model"]["scene"] if STATE["model"] else None, "paths": STATE["paths"]})
            info["recent"] = _load_state().get("recent", [])
            info["via_files"] = _via_files()
            info["taramalar"] = _taramalar()
            return self._json(info)
        if u.path == "/api/model":
            with _lock:
                m = STATE["model"]
            return self._json({"model": _public_model(m) if m else None, "paths": STATE["paths"]})
        if u.path == "/api/via/scenes":
            path = (q.get("path") or [""])[0]
            try:
                return self._json({"scenes": list_scenes(path)})
            except (ViaError, OSError) as e:
                return self._json({"error": str(e)}, 400)
        if u.path == "/api/vizscript":
            with _lock:
                m = STATE["model"]
            if not m:
                return self._json({"error": "sahne yuklu degil"}, 400)
            md = render_markdown(m)
            vb = md.split("```vb")[1].split("```")[0].strip() if "```vb" in md else ""
            return self._json({"text": vb})
        if u.path == "/api/uygulama/analiz":
            with _lock:
                m, an = STATE["model"], STATE["analiz"]
            if not m:
                return self._json({"error": "sahne yuklu degil"}, 400)
            ad = m["scene"]["name"]
            return self._json({
                "sahne_adi": ad,
                "sahne_yolu": m["scene"].get("path") or _load_state().get("sahne_yollari", {}).get(ad, ""),
                "yol_engineden": bool(m["scene"].get("path")),
                "liste": U.kalemler(m, an),
                "kelebek_adaylari": [k for k in kelebek_adaylari(projeler=PROJE.kelebek_taramalari()) if k["anahtar"] != ad],
                "via_files": _via_files(),
                "sorular": an["sorular"],
                "kararlar": an.get("kararlar", []),
                "oneriler": an.get("oneriler", []), "tahminler": an.get("tahminler", []),
                "uygulamalar": [] if OFFLINE or YEREL else U.mevcut_uygulamalar(),
                "repos": U.REPOS})
        if u.path == "/api/proje/resim":   # arsivden cikarilmis sahne onizleme resmi (yalnizca scenes\ altindaki .jpg)
            yol = os.path.abspath((q.get("yol") or [""])[0])
            if not yol.lower().endswith(".jpg") or os.path.commonpath([yol, os.path.abspath(SCENES_DIR)]) != os.path.abspath(SCENES_DIR) or not os.path.exists(yol):
                return self.send_error(404)
            with open(yol, "rb") as f:
                body = f.read()
            self.send_response(200)
            self.send_header("Content-Type", "image/jpeg")
            self.send_header("Content-Length", str(len(body)))
            self.end_headers()
            self.wfile.write(body)
            return
        if u.path == "/api/denetim":   # tasarimci icin: sahne adlandirma kurallarina uyuyor mu
            with _lock:
                m, an = STATE["model"], STATE["analiz"]
            if not m:
                return self._json({"error": "sahne yuklu degil"}, 400)
            d = denetle(m, an)
            dp = STATE["paths"].get("denetim")
            if dp:   # sorular yanitlandikca rapor da guncel kalsin
                with open(dp, "w", encoding="utf-8") as f:
                    f.write(denetim_raporu(d))
            return self._json(d)
        if u.path == "/api/uygulama/durum":
            with _lock:
                return self._json(dict(IS))
        if u.path == "/api/uygulama/ac":
            what, hedef = (q.get("what") or [""])[0], (q.get("hedef") or [""])[0]
            yol = U.cozum_dosyasi(hedef) if what == "cozum" else hedef
            if yol and os.path.exists(yol):
                os.startfile(yol)
                return self._json({"ok": True})
            return self._json({"error": "bulunamadi"}, 400)
        if u.path == "/api/open":
            what = (q.get("what") or [""])[0]
            p = STATE["paths"].get(what)
            if p and os.path.exists(p):
                os.startfile(p)
                return self._json({"ok": True})
            return self._json({"error": "dosya yok"}, 400)
        self.send_error(404)

    # ---- POST
    def do_POST(self):
        u = urlparse(self.path)
        if u.path == "/api/yerel":
            host = f"127.0.0.1:{self.server.server_port}"
            if (OFFLINE or not YEREL or self.client_address[0] != "127.0.0.1"
                    or self.headers.get("Host") != host or self.headers.get("Origin") != "http://" + host
                    or self.headers.get_content_type() != "application/json"):
                return self._json({"error": "Yerel gönderim yalnız prova.bat ile açılan panelden kullanılabilir."}, 403)
        try:
            data = self._body()
            if not isinstance(data, dict):
                raise ValueError
        except ValueError:
            return self._json({"error": "Geçerli bir JSON nesnesi gerekli."}, 400)
        if (OFFLINE or YEREL) and u.path in ("/api/scan", "/api/send"):
            return self._json({"error": "Çevrimdışı prova modunda Engine bağlantısı kapalı."}, 403)
        if u.path in ("/api/prova", "/api/yerel"):
            with _lock:
                m, an = STATE["model"], STATE["analiz"]
            if not m or not an:
                return self._json({"error": "Önce bir sahne yükleyin."}, 400)
            try:
                if u.path == "/api/yerel":
                    return self._json(yerel.uygula(m, an, data))
                return self._json(prova(m, an, data.get("olaylar", []), data.get("surum"), data.get("reji")))
            except VizError as e:
                return self._json({"error": str(e), "durdu": True}, 409)
            except OSError as e:
                return self._json({"error": f"127.0.0.1:6100 yanıt vermedi. Viz Engine'i kontrol edin. {e}",
                                   "durdu": True}, 503)
            except (TypeError, ValueError, KeyError) as e:
                return self._json({"error": str(e)}, 400)
        if u.path == "/api/scan":
            if STATE["scanning"]:
                return self._json({"error": "tarama suruyor"}, 409)
            _scan_async(data.get("layer", "MAIN_SCENE"), bool(data.get("details", True)))
            return self._json({"ok": True})
        if u.path == "/api/via/load":
            path, scene = data.get("path", ""), data.get("scene") or None
            try:
                scenes = list_scenes(path)
                if len(scenes) > 1 and not scene:
                    return self._json({"choose": scenes})
                model = arsiv_oku(path, scene)
            except (ViaError, OSError) as e:
                return self._json({"error": str(e)}, 400)
            _finish(model, "via")
            _remember(path, scene)
            return self._json({"ok": True, "scene": model["scene"]})
        if u.path == "/api/proje/arsiv":   # program klasorunden uygulama: arsivdeki klasorler ve sahneleri (engine gerekmez)
            try:
                return self._json(PROJE.arsiv_ozeti(data.get("path", "")))
            except (ViaError, OSError) as e:
                return self._json({"error": str(e)}, 400)
        if u.path == "/api/proje/oku":     # secilen sahneleri oku ve turlerine ayir (kj / kelebek / grafik)
            try:
                return self._json({"sahneler": PROJE.sahneleri_oku(data.get("path", ""), data.get("sahneler") or [])})
            except (ViaError, OSError) as e:
                return self._json({"error": str(e)}, 400)
        if u.path == "/api/proje/kayit":
            try:
                return self._json({"sahneler": PROJE.kayitli_sahneler(data.get("grup"))})
            except (OSError, ValueError) as e:
                return self._json({"error": str(e)}, 400)
        if u.path == "/api/proje/kj":      # projenin KJ sahnesini yukle (klasorune gore: ayni adli sahneler olabilir)
            try:
                if data.get("kimlik"):
                    model = PROJE.kayitli_model(data["kimlik"])
                else:
                    model = arsiv_oku(data.get("path", ""), data.get("ad"), data.get("klasor"))
            except (ViaError, OSError, ValueError) as e:
                return self._json({"error": str(e)}, 400)
            _finish(model, "via")
            return self._json({"ok": True, "scene": model["scene"]})
        if u.path == "/api/uygulama/yanit":   # rejinin yaniti sahneyle saklanir (ogrenilen\<sahne>.json), analiz yenilenir
            with _lock:
                m, an = STATE["model"], STATE.get("analiz") or {}
            if not m:
                return self._json({"error": "sahne yuklu degil"}, 400)
            k = next((x for x in an.get("kararlar", []) if x["id"] == data.get("id")), None)
            deger = data.get("deger")
            if k is None or (deger is not None and deger not in [s["deger"] for s in k["secenekler"]]):
                return self._json({"error": "bu soru ya da secenek artik yok; sahneyi yeniden yukleyin"}, 400)
            yanit_kaydet(m["scene"]["name"], k["id"], deger)
            an = analiz_et(m)
            with _lock:
                STATE["analiz"] = an
                ap = STATE["paths"].get("analiz")
                dp = STATE["paths"].get("denetim")
            if ap:
                with open(ap, "w", encoding="utf-8") as f:
                    f.write(analiz_raporu(an))
            if dp:
                with open(dp, "w", encoding="utf-8") as f:
                    f.write(denetim_raporu(denetle(m, an)))
            return self._json({"liste": U.kalemler(m, an), "sorular": an["sorular"], "kararlar": an.get("kararlar", []),
                               "oneriler": an["oneriler"], "tahminler": an["tahminler"]})
        if u.path == "/api/uygulama/hedef":
            ad = data.get("ad", "")
            temel = hedef = U.varsayilan_hedef(ad)
            sira = 1
            while os.path.exists(hedef):
                sira += 1
                hedef = f"{temel}_{sira}"
            return self._json({"hedef": hedef, "namespace": U.namespace_yap(ad)})
        if u.path == "/api/uygulama/onizleme":   # uygulama uretilmeden panelin yerlesimi
            with _lock:
                m, an = STATE["model"], STATE.get("analiz") or {}
            if not m:
                return self._json({"error": "sahne yuklu degil"}, 400)
            plan = data.get("plan") or {}
            for k in ("bantlar", "kulakciklar", "ozeller", "ogeler", "turler"):
                plan.setdefault(k, [])
            if an.get("fon") and "fon" not in plan:
                plan["fon"] = an["fon"]
            try:
                return self._json(U.onizleme(plan, m))
            except Exception as e:   # onizleme hicbir zaman uretimi engellemez
                return self._json({"error": "onizleme hesaplanamadi: " + str(e)}, 400)
        if u.path == "/api/kelebek/via":   # arsivdeki butun kelebek sahnelerini topluca tara (engine gerekmez)
            yol = data.get("path", "")
            if not yol.lower().endswith(".via") or not os.path.isfile(yol):
                return self._json({"error": ".via dosyasi bulunamadi"}, 400)
            try:
                klasor = str(data.get("klasor", "")).strip()
                if not klasor.startswith("/"):
                    return self._json({"error": "Once bu arsivdeki kelebeklerin Graphic Hub klasorunu yazin (Kelebek klasoru kutusu). "
                                                "Ayni adli sahne baska programlarda da oldugu icin yol arsivle birlikte kaydedilir."}, 400)
                alinan, hatali = kelebek_via_ice_al(yol, klasor)
            except (ViaError, OSError) as e:
                return self._json({"error": str(e)}, 400)
            with _lock:
                ad = STATE["model"]["scene"]["name"] if STATE["model"] else ""
            return self._json({"alinan": alinan, "hatali": hatali,
                               "kelebek_adaylari": [k for k in kelebek_adaylari(projeler=PROJE.kelebek_taramalari()) if k["anahtar"] != ad]})
        if u.path == "/api/uygulama/kontrol":
            with _lock:
                m, an = STATE["model"], STATE["analiz"]
            eski = U.plan_oku(data.get("hedef", ""))
            if not m or not eski:
                return self._json({"error": "sahne yuklu degil ya da klasor viztools uygulamasi degil"}, 400)
            return self._json({"plan": {k: v for k, v in eski.items() if k not in U.PLAN_ALANLARI},
                               "liste": U.kalemler(m, an, eski)})
        if u.path == "/api/uygulama/uret":
            if IS["calisiyor"]:
                return self._json({"error": "uretim suruyor"}, 409)
            with _lock:
                m = STATE["model"]
            plan, hedef, guncelle = data.get("plan") or {}, os.path.abspath(data.get("hedef") or "."), bool(data.get("guncelle"))
            if not m:
                return self._json({"error": "sahne yuklu degil"}, 400)
            for alan in ("uygulama", "namespace", "sahne"):
                if not str(plan.get(alan, "")).strip():
                    return self._json({"error": f"'{alan}' bos"}, 400)
            if guncelle and not U.plan_oku(hedef):
                return self._json({"error": "Bu klasor viztools ile uretilmis bir uygulama degil (kumanda.json yok)"}, 400)
            if not guncelle and os.path.isdir(hedef) and os.listdir(hedef):
                return self._json({"error": "Hedef klasor bos degil. Mevcut uygulamayi guncellemek icin 'Mevcut uygulama'yi secin."}, 400)
            eski_plan = U.plan_oku(hedef) if guncelle else None
            with _lock:
                an = STATE.get("analiz")
            U.kalici_alanlar(plan, eski_plan, m)
            if eski_plan and an and data.get("reji_yenile") is True:
                plan.pop("reji", None)
                plan.pop("sayfalar", None)
                plana_ekle(plan, an)
            elif not eski_plan and an:
                plana_ekle(plan, an)
            with _lock:
                an_fon = (STATE.get("analiz") or {}).get("fon")
            if an_fon and "fon" not in plan:   # sahne icin ogrenilmis FON tablosu (ogrenilen/<sahne>.json)
                plan["fon"] = an_fon
            with _lock:
                an_kel = (STATE.get("analiz") or {}).get("kelebek_ayar")
            if an_kel and "kelebek_ayar" not in plan:
                plan["kelebek_ayar"] = an_kel
            with _lock:
                an_oyn = (STATE.get("analiz") or {}).get("oynatma")
            if an_oyn and "oynatma" not in plan:
                plan["oynatma"] = an_oyn
            if eski_plan and an:
                U.plani_tazele(plan, an, eski_plan)
            plan["surum"] = U.PLAN_SURUMU
            hatalar = U.dogrula(plan, m)
            if hatalar:
                return self._json({"error": "Plan sahneyle uyusmuyor: " + "; ".join(hatalar[:6])}, 400)
            _sahne_yolu_hatirla(m["scene"]["name"], plan["sahne"])
            eski = U.plan_oku(hedef) if guncelle else None
            if eski:
                plan["namespace"] = eski["namespace"]   # proje klasoru namespace adini tasir; degismez
            arayuz = bool(eski) and (bool(data.get("arayuz")) or U.kontrol_farki(eski, plan))
            _uretim_async(plan, hedef, guncelle, arayuz)
            return self._json({"ok": True})
        if u.path == "/api/tarama/load":
            path = os.path.abspath(data.get("path", ""))
            if os.path.dirname(os.path.dirname(path)) != os.path.abspath(SCENES_DIR):
                return self._json({"error": "yalnizca scenes klasorundeki taramalar"}, 400)
            try:
                with open(path, encoding="utf-8") as f:
                    model = json.load(f)
            except (OSError, ValueError) as e:
                return self._json({"error": str(e)}, 400)
            _finish(model, "tarama")
            return self._json({"ok": True, "scene": model["scene"]})
        if u.path == "/api/send":
            try:
                with _cli() as c:
                    return self._json({"result": c.send(data.get("command", "")) or "(bos cevap)"})
            except VizCommandBlocked as e:
                return self._json({"error": f"Reddedildi (salt okunur): {e}"}, 400)
            except VizError as e:
                return self._json({"error": f"Engine hatasi: {e}"}, 400)
            except OSError as e:
                return self._json({"error": f"Baglanti yok: {e}"}, 400)
        self.send_error(404)


def _kod_damgasi() -> float:
    """viztools kaynak dosyalarinin en son degisme zamani (sunucu acikken kod guncellendi mi diye bakilir)."""
    dosyalar = glob.glob(os.path.join(HERE, "*.py")) + glob.glob(os.path.join(HERE, "vizengine", "*.py"))
    return max((os.path.getmtime(p) for p in dosyalar), default=0.0)


BASLANGIC_DAMGASI = _kod_damgasi()


class _TekSunucu(ThreadingHTTPServer):
    allow_reuse_address = False   # ikinci bir viztools ayni kapiyi acamasin (tarayici eskisine baglanmasin)


def main():
    global OFFLINE, YEREL
    ap = argparse.ArgumentParser()
    kip = ap.add_mutually_exclusive_group()
    kip.add_argument("--offline", action="store_true", help="Engine bağlantısını ve otomatik sorgulamayı kapat")
    kip.add_argument("--yerel-prova", action="store_true", help="Prova panelinden yalnız 127.0.0.1:6100 üzerinde dene")
    ap.add_argument("--port", type=int, default=8765)
    ap.add_argument("--no-open", action="store_true")
    a = ap.parse_args()
    OFFLINE = a.offline
    YEREL = a.yerel_prova
    try:
        srv = _TekSunucu(("127.0.0.1", a.port), Handler)
    except OSError:
        print(f"viztools zaten acik (127.0.0.1:{a.port}). Onceki viztools penceresini kapatin, sonra yeniden acin.")
        print("Eski pencere kod guncellemelerini gormez; bu yuzden ikinci pencere acilmiyor.")
        input("Kapatmak icin Enter...")
        return
    url = f"http://127.0.0.1:{a.port}/"
    print("viztools web:", url, "(kapatmak icin Ctrl+C)")
    if not a.no_open:
        threading.Timer(0.6, lambda: webbrowser.open(url)).start()
    try:
        srv.serve_forever()
    except KeyboardInterrupt:
        pass
    finally:
        _cli_kapat()   # viztools kapaninca engine baglantisi da kapanir


if __name__ == "__main__":
    main()
