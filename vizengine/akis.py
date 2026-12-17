"""KJ planını ortak .NET komut motoruna hazırlar. Sahne dosyası kod olarak derlenmez."""
import atexit
import json
from pathlib import Path
import shutil
import subprocess
import tempfile
import threading

from .reji import kurallar

KOK = Path(__file__).resolve().parents[1]
_KILIT = threading.Lock()
_dll = None
_damga = None


def sayfa_dogrula(s, fon):
    """Dış hedefler KJ ağacında aranamaz. Biçim ve eşleme denetimi iki istemci için ortaktır."""
    hatalar = []
    dis = s.get("sahne", "")
    if not isinstance(dis, str) or dis and (not dis.startswith("/") or not dis.isprintable() or "*" in dis):
        hatalar.append("Geçersiz sayfa sahnesi")
    if s.get("motor", "reji") not in ("grafik", "reji"):
        hatalar.append("Geçersiz sayfa motoru")
    def yol(y):
        return isinstance(y, str) and y.startswith("$") and len(y) > 1 and y.isprintable() and "*" not in y
    if s.get("resim_grup") or s.get("metin_grup"):
        if not all(yol(s.get(k)) for k in ("resim_grup", "metin_grup")) or s.get("resim_grup") == s.get("metin_grup"):
            hatalar.append("Görsel ve metin için iki farklı grup gerekli")
    for a in s.get("fon_ayarlari", []):
        if not isinstance(a, dict) or not yol(a.get("yol")) or a.get("tip") not in ("image", "imageclip", "director"):
            hatalar.append("Geçersiz sayfa fon hedefi")
            continue
        v = a.get("degerler")
        if not isinstance(v, dict) or not v or any(
                (k != "*" and k not in fon.get("secenekler", []))
                or not isinstance(x, str) or not x or not x.isprintable()
                or (a["tip"] == "director" and x not in ("START", "REVERSE")) for k, x in v.items()):
            hatalar.append("Geçersiz sayfa fon eşlemesi")
    return hatalar


def dogrula(a):
    if not isinstance(a, dict):
        return ["reji.akis nesne olmalı"]
    hatalar = []
    for ad, v in a.items():
        if ad in ("kilit_ms", "bant_al_ms", "kestirme_ms", "cakisma_ms", "kulakcik_ms"):
            if type(v) is not int or not 0 <= v <= 60000:
                hatalar.append(ad + " 0–60000 arası tam sayı olmalı")
        elif ad in ("animasyon_kilidi", "logo_once", "gecis_yonetimi", "intra_geri",
                    "katman_yonetimi", "sahne_sifirla", "son_grafikte_bosalt", "alan_uyumu"):
            if type(v) is not bool:
                hatalar.append(ad + " true veya false olmalı")
        elif ad == "iliskiler":
            if not isinstance(v, dict):
                hatalar.append("iliskiler nesne olmalı")
                continue
            for tur, ciftler in v.items():
                if tur not in ("birlikte_ver", "birlikte_al", "gerekli", "cakisir", "dogrudan", "ortuk"):
                    hatalar.append("Bilinmeyen ilişki " + tur)
                if not isinstance(ciftler, list) or not all(isinstance(c, list) and len(c) == 2
                        and all(isinstance(y, str) and y for y in c) and c[0] != c[1] for c in ciftler):
                    hatalar.append(tur + " iki ayrı kart kimliği gerektirir")
        elif ad == "director_ms":
            if not isinstance(v, dict) or not all(isinstance(y, str) and y.startswith("$") and
                    y.isprintable() and "*" not in y and type(ms) is int and 0 <= ms <= 60000 for y, ms in v.items()):
                hatalar.append("director_ms için director yolu ve 0–60000 arası tam sayı gerekli")
        elif ad == "ortuk_cikis":
            if not isinstance(v, list) or not all(isinstance(c, list) and len(c) == 2 and c[0] != c[1]
                    and all(isinstance(y, str) and y.startswith("$") and y.isprintable() and "*" not in y
                            for y in c) for c in v):
                hatalar.append("ortuk_cikis farklı iki giriş director'ından oluşan çiftler içermeli")
        elif ad in ("f7", "tum", "bant_oncesi"):
            if not isinstance(v, list) or not all(isinstance(x, str) and x for x in v):
                hatalar.append(ad + " kart listesi olmalı")
        elif ad == "kartlar" and isinstance(v, dict):
            for kart, sec in v.items():
                if not isinstance(sec, dict):
                    hatalar.append(kart + " nesne olmalı")
                    continue
                for k, deger in sec.items():
                    ok = False
                    if k in ("ikinci_basista_al", "ilk_giris_once", "onceki_metni_yaz", "ayirac_once",
                             "resim_once", "yuva_hatirla", "tekrarda_fon", "tekrarda_ver", "ilk_cikis",
                             "geciste_ilk_cikis", "zorla_al", "ek_giris_once", "kendiliginden", "bant_logosu",
                             "cikissiz_yenile", "ek_cikis_once", "intra_geri"):
                        ok = type(deger) is bool
                    elif k == "zorunlu_alanlar":
                        ok = isinstance(deger, list) and all(type(i) is int and i >= 0 for i in deger)
                    elif k in ("sonra_ms", "gecis_ms", "yenileme_ms", "intra_once_ms"):
                        ok = type(deger) is int and 0 <= deger <= 60000
                    elif k == "renk":
                        ok = isinstance(deger, list) and len(deger) == 3 and all(
                            type(x) is int and 0 <= x <= 255 for x in deger)
                    elif k in ("renk_yollari", "temizle"):
                        ok = isinstance(deger, list) and all(isinstance(x, str) and x and x.isprintable() for x in deger)
                        if ok and k == "renk_yollari":
                            ok = all(x.startswith("$") and "*" not in x for x in deger)
                    elif k == "alt_cikis":
                        ok = isinstance(deger, str) and deger.startswith("$") and deger.isprintable() and "*" not in deger
                    if not ok:
                        hatalar.append(f"reji.akis.kartlar.{kart}.{k} geçersiz")
        elif ad == "kestirmeler" and isinstance(v, list):
            for x in v:
                if not isinstance(x, dict) or not all(isinstance(x.get(k), str) and x[k].strip()
                        and x[k].isprintable() for k in ("oge", "metin", "fon")):
                    hatalar.append("Kestirme için oge, metin ve fon gerekli")
        else:
            hatalar.append("Bilinmeyen veya hatalı reji.akis ayarı " + ad)
    return hatalar


def _iliskiler(kartlar, akis):
    baglar = akis.get("iliskiler", {})
    for tur, ciftler in baglar.items():
        for a, b in ciftler:
            if a not in kartlar or b not in kartlar or any("sayfa" in kartlar[x] for x in (a,b)):
                raise ValueError(f"{tur} için KJ kartı bulunamadı ({a}, {b})")
            ayni = kartlar[a]["alan"] == kartlar[b]["alan"]
            if tur in ("birlikte_ver", "gerekli") and ayni:
                raise ValueError("Aynı alanı kullanan iki kart birlikte açılamaz.")
            if tur == "dogrudan" and not ayni:
                raise ValueError("Doğrudan geçiş aynı yayın alanında olmalı.")
            if tur in ("birlikte_ver","gerekli","dogrudan","ortuk") and any(
                    {a,b} == set(c) for c in baglar.get("cakisir", [])):
                raise ValueError("Çakışan kartlara çelişkili geçiş atandı.")
            if tur == "birlikte_ver" and kartlar[b]["alanlar"]:
                raise ValueError("Veri gerektiren eşlikçi için önce kartı verip gerekli ilişkisi kullanın.")
    for ad, k in kartlar.items():
        for t in (k["tip"], k.get("cift")):
            if t and any(i >= len(k["alanlar"]) for i in t["oz"].get("zorunlu_alanlar", [])):
                raise ValueError(ad + " zorunlu alan numarası geçersiz")
    # Birlikte kapatma çift yönlü olabilir. Yayın zincirinde döngüye izin verme.
    ziyaret, bitti = set(), set()
    def kontrol(ad):
        if ad in ziyaret:
            raise ValueError("Birlikte VER ilişkisi döngü içeriyor.")
        if ad in bitti:
            return
        ziyaret.add(ad)
        for a,b in baglar.get("birlikte_ver", []):
            if a == ad:
                kontrol(b)
        ziyaret.remove(ad)
        bitti.add(ad)
    for ad in kartlar:
        kontrol(ad)


def plan_hazirla(p, kartlar=None):
    from .uretec import cakismalar
    from .prova import _kartlar, _alanlar
    kural = kurallar(p)
    akis = dict(p.get("reji", {}).get("akis", {}))
    if any(t.get("degisim") for t in p["turler"]):
        akis.setdefault("gecis_yonetimi", True)
        akis.setdefault("animasyon_kilidi", True)
        akis.setdefault("katman_yonetimi", p.get("oynatma") == "goster_devam")
    kartlar = _kartlar(None, p) if kartlar is None else kartlar

    def tip(t, ad):
        profil, k = kural.get(t.get("kod"), ("oge", {}))
        oz = {}
        if ad.startswith("ozel:") or (ad.startswith("oge:") and t.get("grup")):
            oz["zorla_al"] = True
        for secici in ("profil:" + profil, ad.split(":")[0], ad, "tur:" + t.get("kod", "")):
            oz.update(akis.get("kartlar", {}).get(secici, {}))
        for ms in ("gecis_ms", "yenileme_ms"):
            if ms in oz:
                k = {ms: oz[ms], **k}
        return {**{x: t[x] for x in ("kod", "giris", "cikis", "ust", "alt", "ayirac", "yuvalar",
                "degisim", "gorunur", "ek_giris", "ek_cikis", "resim", "bandi_al", "oto_al_sn", "bantla")
                if x in t and t[x] is not None},
                "kural": {"profil": profil, **k}, "oz": oz}

    sonuc = {}
    for ad, k in kartlar.items():
        if "sayfa" in k:
            hatalar = sayfa_dogrula(k["sayfa"], p.get("fon") or {})
            if hatalar:
                raise ValueError("\n".join(hatalar))
        s = {x: tip(k[x], ad) for x in ("tip", "cift", "satir") if k.get(x)}
        for x in ("alan", "etiket", "alt_cikis", "gecis", "sayfa", "kulakcik"):
            if k.get(x) is not None:
                s[x] = k[x]
        s["alanlar"] = _alanlar(k)
        s["yazilar"] = [list(a) for a in k.get("yazilar", [])]
        sonuc[ad] = s
    kisayol = [x for x in akis.get("kestirmeler", []) if "oge:" + x["oge"] in sonuc
               and len(sonuc["oge:" + x["oge"]]["yazilar"]) == 1
               and x["fon"] in p.get("fon", {}).get("secenekler", [])]
    _iliskiler(sonuc, akis)
    iliski = {ad: list(cs) for ad, cs in akis.get("iliskiler", {}).items()}
    imzalar, analiz = {}, []
    for ad, k in sonuc.items():
        t = k["tip"]
        if "sayfa" in k or "satir" in k or t.get("yuvalar") or (
                "cift" in k and k["cift"]["giris"] != t["giris"]):
            continue
        alan = {(t[x].casefold(), "GEOM*TEXT") for x in ("ust", "alt") if t.get(x)}
        alan.update((y.casefold(), tip) for _, y, tip in k["yazilar"])
        if t.get("resim"):
            alan.add((t["resim"]["container"].casefold(), "IMAGE"))
        if not alan:
            continue
        for diger, imza in imzalar.items():
            ortak = {a for a,_ in alan} & {a for a,_ in imza}
            if not ortak:
                continue
            uyumlu = alan == imza
            analiz.append(dict(kartlar=[diger, ad], ortak=sorted(ortak), uyumlu=uyumlu))
            if not akis.get("gecis_yonetimi"):
                continue
            if any(set(c) == {ad,diger} for c in iliski.get("cakisir", [])):
                continue
            if k["alan"] != sonuc[diger]["alan"]:
                iliski.setdefault("cakisir", []).append([ad, diger])
            elif uyumlu and akis.get("alan_uyumu"):
                iliski.setdefault("dogrudan", []).extend([[ad,diger],[diger,ad]])
        imzalar[ad] = alan
    akis["iliskiler"] = iliski
    _iliskiler(sonuc, akis)
    return {"kartlar": sonuc, "fon": p.get("fon") or {}, "oynatma": p.get("oynatma", "start"),
            "cakismalar": cakismalar(p), "alan_analizi": analiz,
            "akis": {**{k: v for k, v in akis.items() if k != "kartlar"}, "kestirmeler": kisayol}}


def _derle():
    """Sadece aracın sabit kaynakları. SDK paket deposu, ağ ve WinForms gerektirmez."""
    global _dll, _damga
    sablon = KOK / "sablon" / "winforms"
    kod = [sablon / "RejiMotoru.cs", sablon / "RejiDavranisi.cs", KOK / "sablon" / "ProvaKonsol.cs"]
    damga = tuple(x.stat().st_mtime_ns for x in kod)
    with _KILIT:
        if _dll and _dll.is_file() and _damga == damga:
            return _dll
        if not shutil.which("dotnet"):
            raise ValueError("KJ provası için .NET 8 SDK gerekli.")
        d = Path(tempfile.mkdtemp(prefix="viztools_prova_"))
        atexit.register(shutil.rmtree, d, ignore_errors=True)
        for x in kod:
            shutil.copyfile(x, d / x.name)
        (d / "NuGet.Config").write_text("<configuration><packageSources><clear/></packageSources></configuration>")
        (d / "Prova.csproj").write_text(
            '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType>'
            '<TargetFramework>net8.0</TargetFramework><ImplicitUsings>enable</ImplicitUsings>'
            '<Nullable>enable</Nullable><NuGetAudit>false</NuGetAudit></PropertyGroup></Project>')
        r = subprocess.run(["dotnet", "build", "Prova.csproj", "--configfile", "NuGet.Config", "-v:q"],
                           cwd=d, capture_output=True, timeout=90)
        if r.returncode:
            raise ValueError("Prova derlenemedi. " + (r.stdout+r.stderr).decode(errors="replace")[:1200])
        _dll, _damga = d / "bin/Debug/net8.0/Prova.dll", damga
        return _dll


def oynat(plan, olaylar):
    try:
        dll = _derle()
        r = subprocess.run(["dotnet", str(dll)], input=json.dumps({"plan": plan, "olaylar": olaylar}).encode(),
                           cwd=dll.parent, capture_output=True, timeout=15)
    except (OSError, subprocess.TimeoutExpired) as e:
        raise ValueError(f"Prova motoru başlatılamadı. {e}") from e
    if r.returncode:
        raise ValueError(r.stderr.decode(errors="replace")[:600])
    return json.loads(r.stdout)
