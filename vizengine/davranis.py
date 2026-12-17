"""Arşiv içi bağlantıları statik olarak incele. Plan, kullanıcı yanıtı ve Engine kullanmaz."""
from __future__ import annotations

from collections import Counter, defaultdict
import re

_DIRECTOR = re.compile(r"(?:THIS_SCENE\*STAGE\*DIRECTOR\*(\S+)|THIS_DIRECTOR)\s+(SHOW (?:START|[-.\d]+)|START|CONTINUE(?: REVERSE)?|STOP)", re.I)
_SCRIPT = re.compile(r"THIS_SCENE\*TREE\*([^*\s]+)\*SCRIPT\s+INVOKE\s+(\w+)", re.I)
_PLUGIN = re.compile(r"THIS_SCENE\*TREE\*([^*\s]+)\*FUNCTION\*(\w+)\*(\w+)\s+INVOKE", re.I)
_METHOD = re.compile(r"(?ims)^[ \t]*(?:(?:public|private)[ \t]+)?(sub|function)[ \t]+(\w+)[^\n]*\n(.*?)^[ \t]*end[ \t]+\1\b")
_COPY = re.compile(r'this\.(geometry\.text|texture\.image)\s*=\s*Scene\.FindContainer\("([^"]+)"\)\.\1', re.I)
_FIND = r'Stage\.FindDirector\("([^"]+)"\)'
_IF = re.compile(r'if\s+' + _FIND + r'\.time\s*=\s*0(?:\.0+)?\s+then\s+' +
                 _FIND + r'\.(\w+Animation)\(\)\s+else\s+' + _FIND + r'\.(\w+Animation)\(\)\s+end\s+if', re.I)
_LOOP = re.compile(r'(?ims)^[ \t]*for\s+(\w+)\s*=\s*(\d+)\s+to\s+(\d+)[ \t]*\r?\n(.*?)^[ \t]*next\b')


def _adaylar(ad, nesneler):
    """Tam yola veya tekil son eke göre adaylar. Birden çok eşleşmede karar verme."""
    yol = "$" + ad.lstrip("$")
    return [x for x in nesneler if x["name_path"].endswith(yol)]


def _dongu(m):
    # Yalnızca sabit sınırlı, tek sayaçlı ad birleştirmesi. Viz Script çalıştırılmaz.
    degisken, ilk, son, govde = m.groups()
    if not 0 <= int(son) - int(ilk) < 32 or re.search(r"(?im)^\s*for\b", govde):
        return m[0]
    ek = re.compile(r'"\s*&\s*' + re.escape(degisken) + r'\b(?:\s*&\s*("))?', re.I)
    return "\n".join(ek.sub(lambda x: str(i) + ('' if x[1] else '"'), govde)
                     for i in range(int(ilk), int(son) + 1))


def _etkiler(govde, model):
    satirlar = [s.strip() for s in govde.splitlines() if s.strip() and not s.lstrip().startswith("'")]
    for satir in satirlar:
        m = _COPY.fullmatch(satir)
        if m:
            aday = _adaylar(m[2], model["containers"])
            yield {"tur": "kopya", "alan": m[1], "kaynak": m[2],
                   "yollar": [x["name_path"] for x in aday]}
    for m in _IF.finditer(_LOOP.sub(_dongu, "\n".join(satirlar))):
        kontrol, hedef, sifir, diger, aksi = m.groups()
        if hedef != diger:
            continue
        yield {"tur": "zaman_kontrolu", "kontrol": kontrol, "hedef": hedef,
               "sifir": sifir, "aksi": aksi,
               "tekil": all(len(_adaylar(ad, model["directors"])) == 1 for ad in (kontrol, hedef))}
    for kalip, etki in [(r"\.FindKeyframeOfObject\([^)]*\)\.[\w.]+\s*=", "keyframe_yaz"),
                        (r"\.SetParameter\w*\(", "parametre_yaz")]:
        if any(re.search(kalip, s, re.I) for s in satirlar):
            yield {"tur": etki}


def _komut(metin, kaynak, model, metotlar):
    if m := _DIRECTOR.fullmatch(metin):
        hedef = m[1] or kaynak
        adaylar = _adaylar(hedef, model["directors"])
        sonuc = {"tur": "director", "hedef": hedef, "islem": m[2].upper()}
    elif m := _SCRIPT.fullmatch(metin):
        adaylar = _adaylar(m[1], model["containers"])
        sonuc = {"tur": "script", "hedef": m[1], "islem": m[2]}
        if len(adaylar) == 1:
            bulunan = metotlar.get((adaylar[0]["id"], m[2].casefold()), [])
            if len(bulunan) != 1:
                return dict(sonuc, durum="metot belirsiz" if bulunan else "metot yok")
            sonuc["etkiler"] = bulunan[0]["etkiler"]
    elif m := _PLUGIN.fullmatch(metin):
        adaylar = _adaylar(m[1], model["containers"])
        sonuc = {"tur": "plugin", "hedef": m[1], "islem": f"{m[2]}.{m[3]}"}
        if len(adaylar) == 1 and m[2] not in adaylar[0]["plugins"]:
            return dict(sonuc, durum="plugin yok")
    else:
        return {"tur": "diger", "durum": "biçim tanınmadı"}
    return dict(sonuc, yollar=[x["name_path"] for x in adaylar],
                durum="tekil" if len(adaylar) == 1 else "birden fazla hedef" if adaylar else "hedef yok")


def _gruplar(komutlar):
    # Bir grubun tüm üyeleri diğer bütün üyeleri t=0 anında SHOW START ile sıfırlıyor mu?
    reset = defaultdict(set)
    for k in komutlar:
        if (k["tur"] == "director" and k["durum"] == "tekil" and
                k["islem"] == "SHOW START" and k["zaman"] == 0):
            reset[k["kaynak"]].add(k["yollar"][0])
    gruplar = set()
    for ad, hedefler in reset.items():
        grup = {ad} | {h for h in hedefler if h != ad and ad in reset.get(h, ())}
        if len(grup) > 1 and all(grup - {h} <= reset[h] for h in grup):
            gruplar.add(tuple(sorted(grup)))
    return [list(g) for g in sorted(gruplar)]


def davranis_analizi(model):
    detay = model["details"]
    metotlar = defaultdict(list)
    for s in detay["scripts"]:
        for m in _METHOD.finditer(s["source"]):
            metotlar[s.get("id"), m[2].casefold()].append(
                {"sahip": s.get("container", "SCENE"), "ad": m[2],
                 "etkiler": list(_etkiler(m[3], model))})

    komutlar = []
    for i, a in enumerate(detay["actions"], 1):
        # Tırnak içi noktalı virgülü ayrı bir komut sanma.
        ham = a["command"] or ""
        parcalar = [ham] if '"' in ham else ham.split(";")
        for parca in parcalar:
            if not parca.strip():
                continue
            k = _komut(parca.strip(), a["director"], model, metotlar)
            komutlar.append(dict(k, kaynak=a["director"], zaman=a["time_s"], kanal=a["channel"],
                                 action=i, metin=parca.strip()))

    cons = {c["id"]: c for c in model["containers"]}
    dizin = []
    for d in model["directors"]:
        yol = d["name_path"]
        kanallar = [t for t in detay["tracks"] if t["director"] == yol]
        alanlar = [cons[t["id"]]["name_path"] for t in kanallar if "text" in cons.get(t.get("id"), {})]
        dizin.append({"director": yol, "alt": d["sub_directors"], "metin": list(dict.fromkeys(alanlar)),
                      "kanallar": [{"hedef": t.get("container"), "ad": t["channel"],
                                    "anahtar_sayisi": len(t["keys"])} for t in kanallar],
                      "olaylar": [e for e in detay["events"] if e["director"] == yol]})
    return {"sahne": model["scene"]["name"], "directorlar": dizin, "gruplar": _gruplar(komutlar),
            "komutlar": komutlar, "metotlar": [m for ms in metotlar.values() for m in ms],
            "ozet": {"action": len(detay["actions"]), "komut": len(komutlar),
                     "script": len(detay["scripts"]), "kanal": len(detay["tracks"]),
                     "durum": dict(Counter(k["durum"] for k in komutlar))},
            "uyarilar": model["warnings"] + detay["warnings"]}


def _zaman(t):
    return "?" if t is None else f"{t:.4f}".rstrip("0").rstrip(".").replace(".", ",") + " sn"


def _kod(s):
    return chr(96) + str(s).replace(chr(96), "'").replace("\n", " ").replace("|", r"\|") + chr(96)


def _etki(e):
    if e["tur"] == "zaman_kontrolu":
        uyari = "" if e["tekil"] else " (hedefler doğrulanamadı)"
        return (f"{_kod(e['kontrol'])} zamanı sıfırsa {_kod(e['hedef'])} için {_kod(e['sifir'])}, "
                f"diğer durumda {_kod(e['aksi'])}{uyari}")
    if e["tur"] == "kopya":
        uyari = "" if len(e["yollar"]) == 1 else " (kaynak doğrulanamadı)"
        return f"{_kod(e['kaynak'])} üzerinden {_kod(e['alan'])} kopyası{uyari}"
    return {"keyframe_yaz": "Keyframe değerini değiştirir",
            "parametre_yaz": "Plugin parametresini değiştirir"}[e["tur"]]


def davranis_raporu(b):
    o = b["ozet"]
    satir = [f"# {b['sahne']} · Sahne davranışları", "",
             "Yalnızca arşiv verisi kullanıldı. Komutlar çalıştırılmadı. Süreler yerel zaman çizelgesine ait. "
             "Aynı zamandaki kayıtların yürütme sırası ve yayın sonucu ayrıca doğrulanmalı.", "",
             f"{len(b['directorlar'])} director, {o['kanal']} kanal, {o['script']} script ve "
             f"{len(b['metotlar'])} metot tanımı bulundu. {o['action']} Action kaydındaki "
             f"{o['komut']} komut parçasının {o['durum'].get('tekil', 0)} tanesi tek hedefle eşleşti. "
             "Bu ölçüm reji otomasyonunun başarı oranını göstermez.", ""]
    satir.extend(f"- Okuma uyarısı — {x}" for x in b["uyarilar"])
    satir.extend(["", "## Birbirini başlangıca alan gruplar", "",
                  "Her üye sıfırıncı saniyede diğer üyelerin tamamına SHOW START gönderiyor. "
                  "Operatörün hangi sırayla seçim yaptığı arşivden çıkarılamaz.", ""])
    for grup in b["gruplar"]:
        satir.append("- " + ", ".join(_kod(x) for x in grup))
    satir.extend(["", "## Kontrol gerektiren komutlar", ""])
    for k in b["komutlar"]:
        if k["durum"] != "tekil":
            satir.append(f"- A{k['action']} · {_kod(k['kaynak'])} · {k['durum']} · {_kod(k['metin'])}")
            satir.extend("  - " + _kod(yol) for yol in k.get("yollar", []))
    satir.extend(["", "## Scriptlerden çıkarılan ilişkiler", "",
                  "Yalnızca tanınan kod kalıpları listelenir. Bir atamanın varlığı her çağrıda gerçekleştiğini kanıtlamaz.", ""])
    for m in b["metotlar"]:
        if m["etkiler"]:
            satir.append(f"- {_kod(m['sahip'].split('$')[-1])} → {_kod(m['ad'])}")
            satir.extend("  - " + _etki(e) for e in m["etkiler"])
    satir.extend(["", "## Director dökümü", "",
                  "Alt director’lar ayrı listelenir. Hareketli metinlerin bir kısmı sabit etiket veya script çıktısı olabilir. "
                  "A numaraları arşivdeki Action kayıtlarını gösterir.", ""])
    for d in b["directorlar"]:
        satir.extend(["### " + _kod(d["director"]), ""])
        if d["alt"]:
            satir.append("- Alt director’lar — " + ", ".join(_kod(x) for x in d["alt"]))
        if d["metin"]:
            satir.append("- Animasyonlu metin — " + ", ".join(_kod(x.split("$")[-1]) for x in d["metin"]))
        if d["kanallar"]:
            satir.append("- Kanal sayısı — " + str(len(d["kanallar"])))
        akis = []
        for e in d["olaylar"]:
            akis.append((e["time_s"], f"Olay kodu {e['type_code']} · ham süre {e['duration_raw']}"))
        for k in b["komutlar"]:
            if k["kaynak"] != d["director"]:
                continue
            bilgi = (_kod(k["hedef"]) + " → " + _kod(k["islem"]) if k["durum"] == "tekil"
                     else _kod(k["metin"]) + " · " + k["durum"])
            akis.append((k["zaman"], f"A{k['action']} · {bilgi}"))
        for t, bilgi in sorted(akis, key=lambda x: x[0] if x[0] is not None else float("inf")):
            satir.append(f"- {_zaman(t)} · {bilgi}")
        if satir[-1] == "":
            satir.append("Doğrudan bağlı kanal, olay veya komut bulunamadı.")
        satir.append("")
    return "\n".join(satir)
