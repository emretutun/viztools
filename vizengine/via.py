"""
Viz Artist arsiv dosyasi (.via, "VIZ3ARCH") okuyucu. SALT OKUNUR, dosyaya yazmaz.

Arsiv, ardisik nesnelerden olusur; her nesne  <u16 len><ad><u16 len><TIP>  basligi ile
baslar (TIP: SCENE, IMAGE, FONT, BASE_FONT, GEOM, MATERIAL ...). Bir arsivde onlarca
sahne olabilir; `list_scenes` ile listelenir, `read_via(path, scene=ad)` ile biri okunur.

Sahne verisi zlib bloklarinda, etiketli ic ice bir ikili bicimde durur:
  fe XX YY ... fe ~XX ~YY    (etiket, bit-tersi ile kapanir)
Bilinen etiketler (ornek dosyalardan cikarildi, resmi belge yok):
  07c4 container   0317 adi   0349 uuid   07c5 alt container listesi (07c4'un hemen ardindan kardes)
  0522 plugin tipi 0623 geometri/plugin adi  062e parametre adi
  042f director    0422 adi   0430 cocuk sayisi (sirali, director'dan sonra gelir)
  0301 container aktif mi (1 bayt)   056e yazi geometrisinin metni
  02b1 animasyon kanali adi (Position, progress ...)   02c0 kanali oynatan director'un sira yolu ("0/3/1":
  kok director'un 0. cocugunun 3. cocugunun 1. cocugu). Kanallar container blogunun icinde durur.
Boylece yazi alanlari, gorunurluk ve director -> container eslesmesi arsivden de cikar (canli taramadaki gibi).
Cikmayanlar: container'in engine kimligi (id), director'un Artist'te acik / kapali durumu.
"""
from __future__ import annotations

import datetime as _dt
import os
import re
import struct
import zlib

_STRING_TAGS = {0x0422, 0x0317, 0x0623, 0x062e, 0x0349, 0x0629, 0x062f, 0x113a,
                0x05e4, 0x0522, 0x0706, 0x1808, 0x06f2}
T_CONTAINER, T_CNAME, T_CUUID, T_CHILDREN = 0x07c4, 0x0317, 0x0349, 0x07c5
T_PLUGIN_NAME, T_PLUGIN_TYPE = 0x0623, 0x0522
T_DIRECTOR, T_DNAME, T_DCOUNT = 0x042f, 0x0422, 0x0430

_ENTRY = re.compile(
    rb"(?P<nl>[\x01-\x40])\x00(?P<name>[\x20-\x7e]{1,64}?)(?P<tl>[\x03-\x10])\x00(?P<type>[A-Z_]{3,16})")


class ViaError(RuntimeError):
    pass


# --------------------------------------------------------------- archive --
_SON_OKUNAN: tuple | None = None   # (yol, degisim zamani, boyut, veri): buyuk arsiv her sahne icin yeniden okunmasin


def _read(path: str) -> bytes:
    global _SON_OKUNAN
    st = os.stat(path)
    anahtar = (os.path.abspath(path), st.st_mtime, st.st_size)
    if _SON_OKUNAN and _SON_OKUNAN[:3] == anahtar:
        return _SON_OKUNAN[3]
    with open(path, "rb") as f:
        data = f.read()
    if not data.startswith(b"VIZ3ARCH"):
        raise ViaError("Bu bir Viz arsivi degil (VIZ3ARCH basligi yok).")
    _SON_OKUNAN = anahtar + (data,)
    _TUREV.clear()
    return data


_TUREV: dict = {}   # son okunan arsivden turetilenler (giris listesi, klasor kayitlari): her sahnede yeniden taranmasin


def _entries(data: bytes) -> list[tuple[int, str, str]]:
    if _SON_OKUNAN and _SON_OKUNAN[3] is data and "entries" in _TUREV:
        return _TUREV["entries"]
    out = []
    for m in _ENTRY.finditer(data):
        if len(m.group("name")) != m.group("nl")[0] or len(m.group("type")) != m.group("tl")[0]:
            continue
        out.append((m.start(), m.group("name").decode("latin-1"), m.group("type").decode()))
    if _SON_OKUNAN and _SON_OKUNAN[3] is data:
        _TUREV["entries"] = out
    return out


def list_scenes(path: str) -> list[str]:
    """Arsivdeki sahne adlari (arsiv sirasiyla)."""
    return [n for _, n, t in _entries(_read(path)) if t == "SCENE"]


def _scene_slice(data: bytes, scene: str | None, klasor: str | None = None) -> tuple[str, bytes]:
    ents = _entries(data)
    scenes = [(i, o, n) for i, (o, n, t) in enumerate(ents) if t == "SCENE"]
    if scene is not None and klasor is not None:   # ayni adli sahneler farkli klasorlerde olabilir
        ofsetler = {o for o, n, k in _sahne_kayitlari(data) if n == scene and k.lower() == klasor.rstrip("/").lower()}
        secili = [x for x in scenes if x[1] in ofsetler]
        if not secili:
            raise ViaError(f"'{klasor}/{scene}' arsivde yok.")
        scenes = secili
    if not scenes:
        # tek nesneli eski bicim: tum dosya
        return os.path.basename("sahne"), data
    if scene is None:
        if len(scenes) > 1:
            raise ViaError("Arsivde birden fazla sahne var; scene= ile birini secin: "
                           + ", ".join(n for _, _, n in scenes))
        i, o, n = scenes[0]
    else:
        match = [s for s in scenes if s[2] == scene]
        if not match:
            raise ViaError(f"'{scene}' arsivde yok. Sahneler: " + ", ".join(n for _, _, n in scenes))
        i, o, n = match[0]
    end = ents[i + 1][0] if i + 1 < len(ents) else len(data)
    return n, data[o:end]


# ------------------------------------------------------------- low level --
_CHUNK = re.compile(rb"(?s)(.{4})(.{4})\x78[\x01\x5e\x9c\xda]")


def _desegment(sdata: bytes) -> tuple[bytes, int]:
    """
    Nesne verisi 51200 baytlik DILIMLERE bolunmustur; her dilimin basinda
        <u16 dilim sirasi><u32 dilim uzunlugu>
    vardir ve zlib parcalari bu dilim sinirlarini ortadan boler. Dilim basliklari
    soyulup surekli veri dondurulur. (ilk dilim basligi, ilk zlib parca basligindan
    6 bayt once bulunur.)  Donus: (surekli_veri, dilim_sayisi)
    """
    # Ilk GERCEK parcayi bul: dilimin basindaki kucuk resim verisi icinde sahte "78 01"
    # eslesmeleri olabilir; ancak basligi makul ve cozulup sağlamasi tutan ilk parca gecerlidir.
    pos = None
    for m in _CHUNK.finditer(sdata):
        if m.start() < 6:
            continue
        comp = struct.unpack("<I", m.group(1))[0]
        raw = struct.unpack("<I", m.group(2))[0]
        seg_len = struct.unpack_from("<I", sdata, m.start() - 4)[0]
        if not (2 < comp <= len(sdata)) or not (0 < raw <= 8 << 20) or not (0 < seg_len <= len(sdata)):
            continue
        try:
            d = zlib.decompressobj(-15)
            chunk = d.decompress(sdata[m.start() + 10:m.start() + 8 + comp])
            if len(d.unused_data) >= 4 and struct.unpack(">I", d.unused_data[:4])[0] == (zlib.adler32(chunk) & 0xFFFFFFFF):
                pos = m.start() - 6
                break
        except zlib.error:
            continue
    if pos is None:
        return sdata, 0
    out = bytearray()
    expect = struct.unpack_from("<H", sdata, pos)[0]   # dilim sirasi arsiv genelinde sayilabilir
    count = 0
    while pos + 6 <= len(sdata):
        idx = struct.unpack_from("<H", sdata, pos)[0]
        ln = struct.unpack_from("<I", sdata, pos + 2)[0]
        if idx != expect or ln == 0 or pos + 6 + ln > len(sdata):
            break
        out += sdata[pos + 6:pos + 6 + ln]
        pos += 6 + ln
        expect += 1
        count += 1
    return (bytes(out), count) if count else (sdata, 0)


def _zlib_blocks(data: bytes) -> list[bytes]:
    """
    Dilimleri soyulmus veri icinde parcalar arka arkaya gelir:
        <u32 sikistirilmis uzunluk><u32 acik uzunluk><zlib akisi (78 01 ...)><adler32>
    'sikistirilmis uzunluk' bu zlib basindan bir SONRAKI parcanin zlib basina kadar olan
    mesafedir (sonraki 8 baytlik baslik dahil). Her parca bagimsiz bir zlib akisidir ve
    adler32 sağlaması ile dogrulanir.
    """
    data, _ = _desegment(data)
    out = []
    pos = 0
    n = len(data)
    while True:
        m = _CHUNK.search(data, pos)
        if not m:
            break
        comp = struct.unpack("<I", m.group(1))[0]
        raw = struct.unpack("<I", m.group(2))[0]
        start = m.start() + 8
        if not (2 < comp <= n - start + 8) or not (0 < raw <= 8 << 20):
            pos = m.start() + 1
            continue
        body = data[start + 2:start + comp]
        try:
            d = zlib.decompressobj(-15)
            chunk = d.decompress(body)
        except zlib.error:
            pos = m.start() + 1
            continue
        trailer = d.unused_data[:4]
        adler_ok = len(trailer) == 4 and struct.unpack(">I", trailer)[0] == (zlib.adler32(chunk) & 0xFFFFFFFF)
        if not adler_ok and len(chunk) < min(raw, 64):
            pos = m.start() + 1
            continue
        out.append(chunk[:raw] if len(chunk) >= raw else chunk)
        pos = start + comp - 8
    return out


def verify_chunks(path: str, scene: str | None = None, klasor: str | None = None) -> dict:
    """Tani: parca sayisi, dilim sayisi ve sağlamasi tutmayan parcalar."""
    data = _read(path)
    _, sdata = _scene_slice(data, scene, klasor)
    cont, segs = _desegment(sdata)
    bad, total, pos, n = [], 0, 0, len(cont)
    while True:
        m = _CHUNK.search(cont, pos)
        if not m:
            break
        comp = struct.unpack("<I", m.group(1))[0]
        raw = struct.unpack("<I", m.group(2))[0]
        start = m.start() + 8
        if not (2 < comp <= n - start + 8) or not (0 < raw <= 8 << 20):
            pos = m.start() + 1
            continue
        try:
            d = zlib.decompressobj(-15)
            chunk = d.decompress(cont[start + 2:start + comp])
            ok = len(d.unused_data) >= 4 and struct.unpack(">I", d.unused_data[:4])[0] == (zlib.adler32(chunk) & 0xFFFFFFFF)
        except zlib.error:
            ok = False
        if not ok:
            bad.append(total)
        total += 1
        pos = start + comp - 8
    return {"segments": segs, "chunks": total, "bad_chunks": bad}


def _parse_tags(d: bytes) -> dict:
    root = {"tag": None, "children": [], "str": None}
    stack = [root]
    i, n = 0, len(d)
    while i < n:
        if d[i] == 0xFE and i + 2 < n:
            tag = (d[i + 1] << 8) | d[i + 2]
            comp = (((~d[i + 1]) & 0xFF) << 8) | ((~d[i + 2]) & 0xFF)
            for k in range(len(stack) - 1, 0, -1):
                if stack[k]["tag"] == comp:
                    del stack[k:]
                    break
            else:
                node = {"tag": tag, "children": [], "str": None}
                stack[-1]["children"].append(node)
                stack.append(node)
                i += 3
                if tag in _STRING_TAGS and i + 2 <= n:
                    ln = struct.unpack_from("<H", d, i)[0]
                    if 0 < ln < 4096 and i + 2 + ln <= n:
                        node["str"] = d[i + 2:i + 2 + ln].decode("utf-8", "replace")
                        i += 2 + ln
                continue
            i += 3
            continue
        i += 1
    return root


def _find_str(node, tag, depth=3):
    def rec(n, dd):
        for ch in n["children"]:
            if ch["tag"] == tag and ch["str"] is not None:
                return ch["str"]
            if dd > 0 and ch["tag"] != T_CHILDREN:
                r = rec(ch, dd - 1)
                if r:
                    return r
        return None
    return rec(node, depth)


# ------------------------------------------------------------ containers --
_CTOK = re.compile(
    rb"\xfe\x07\xc4|\xfe\xf8\x3b|\xfe\x07\xc5|\xfe\xf8\x3a|\xfe\x03\x17(..)|\xfe\x03\x49(..)|\xfe\x06\x23(..)"
    rb"|\xfe\x03\x01([\x00\x01])|\xfe\x05\x6e(..)|\xfe\x02\xb1(..)|\xfe\x02\xc0(..)",
    re.S)


def _container_tree_stream(stream: bytes) -> list[dict]:
    """
    Container agacini yalnizca su etiketleri izleyerek kurar (ikili payload'daki rastgele
    baytlarin yanlis kapanis sayilmasini onlemek icin genel etiket agaci kullanilmaz):
      07c4 container ac / f83b kapa, 07c5 alt liste ac / f83a kapa,
      0317 ad, 0349 uuid, 0623 geometri/plugin adi.
    Alt liste (07c5) ait oldugu container'in hemen ardindan kardes olarak gelir.
    """
    counter = [0]
    roots: list[dict] = []
    lists = [{"nodes": roots, "owner": None, "parent_np": "", "parent_path": ""}]  # acik listeler
    open_c: list[dict] = []  # acik container'lar
    pos = 0
    while True:
        m = _CTOK.search(stream, pos)
        if not m:
            break
        tok = stream[m.start():m.start() + 3]
        pos = m.end()
        if tok == b"\xfe\x07\xc4":
            lst = lists[-1]
            k = len(lst["nodes"]) + 1
            counter[0] += 1
            path = f"{lst['parent_path']}/{k}" if lst["parent_path"] else str(k)
            node = {"path": path, "id": counter[0], "name": None, "uuid": None, "plugins": [],
                    "expanded": None, "active": None, "depth": path.count("/"),
                    "name_path": None, "children": [], "_pnp": lst["parent_np"], "_anim": [], "_kanal": None}
            lst["nodes"].append(node)
            open_c.append(node)
        elif tok == b"\xfe\xf8\x3b":
            if open_c:
                n = open_c.pop()
                if n["name"] is None:
                    n["name"] = f"container_{n['id']}"
                n["name_path"] = f"{n.pop('_pnp')}${n['name']}"
        elif tok == b"\xfe\x07\xc5":
            lst = lists[-1]
            owner = lst["nodes"][-1] if lst["nodes"] else None
            if owner is None:
                # sahibi olmayan liste (en ust kok listesi): ayni duzeyde devam et
                lists.append({"nodes": lst["nodes"], "owner": None, "parent_np": lst["parent_np"], "parent_path": lst["parent_path"]})
            else:
                np_ = owner["name_path"] or f"{owner.get('_pnp', '')}${owner['name'] or ''}"
                lists.append({"nodes": owner["children"], "owner": owner, "parent_np": np_, "parent_path": owner["path"]})
        elif tok == b"\xfe\xf8\x3a":
            if len(lists) > 1:
                lists.pop()
        elif m.group(4) is not None:
            if open_c and open_c[-1]["active"] is None and open_c[-1]["name"] is not None:
                open_c[-1]["active"] = m.group(4) == b"\x01"   # ilk 0301: container'in kendi aktifligi
        elif m.group(5) is not None or m.group(6) is not None or m.group(7) is not None:
            ln = struct.unpack("<H", m.group(5) or m.group(6) or m.group(7))[0]
            if ln > 4096 or not open_c:
                continue
            text = stream[pos:pos + ln].decode("utf-8", "replace")
            pos += ln
            cur = open_c[-1]
            if m.group(5) is not None:
                cur.setdefault("text", text)          # yazi geometrisi (bos metin de yazi alanidir)
            elif m.group(6) is not None:
                cur["_kanal"] = text                  # kanal adi; ardindan director yolu gelir
            elif re.fullmatch(r"\d+(/\d+)*", text):
                cur["_anim"].append((cur["_kanal"] or "", text))
        else:
            ln = struct.unpack("<H", m.group(1) or m.group(2) or m.group(3))[0]
            if not (0 < ln < 1024):
                continue
            text = stream[pos:pos + ln].decode("utf-8", "replace")
            pos += ln
            if not open_c:
                continue
            cur = open_c[-1]
            if m.group(1) is not None:
                if cur["name"] is None:
                    cur["name"] = text
            elif m.group(2) is not None:
                cur["uuid"] = cur["uuid"] or text
            else:
                cur["plugins"].append(text)
    # kapanmamis container'lari da tamamla
    for n in open_c:
        if n["name"] is None:
            n["name"] = f"container_{n['id']}"
        n["name_path"] = f"{n.pop('_pnp')}${n['name']}"
    return roots


# ------------------------------------------------------------- directors --
def _directors(d: bytes) -> list[dict]:
    """Ham baytlardan 0422 (ad) ve 0430 (cocuk sayisi) sirasini okuyup hiyerarsi kurar."""
    seq = []
    for m in re.finditer(rb"\xfe\x04\x22(..)|\xfe\x04\x30(....)", d, re.S):
        if m.group(1) is not None:
            ln = struct.unpack("<H", m.group(1))[0]
            if 0 < ln < 256:
                seq.append(("name", d[m.end():m.end() + ln].decode("utf-8", "replace")))
        else:
            seq.append(("count", struct.unpack("<I", m.group(2))[0]))
    out = []
    it = iter(seq)

    def parse(parent_path, parent_name, sira=None):
        kind, name = next(it)
        while kind != "name":
            kind, name = next(it)
        shown = "Default" if name == "$root" else name
        name_path = f"{parent_path}${shown}" if parent_path else f"${shown}"
        node = {"name": shown, "name_path": name_path, "id": -1, "stage_path": "", "open": None,
                "parent": parent_name, "sub_directors": [], "animated": [], "fields": [], "_sira": sira}
        out.append(node)
        kind, cnt = next(it)
        if kind != "count" or cnt > 10000:
            return node
        child_parent = "" if (shown == "Default" and parent_path == "") else name_path
        for k in range(cnt):
            child = parse(child_parent, shown, str(k) if sira is None else f"{sira}/{k}")
            node["sub_directors"].append(child["name"])
        return node

    try:
        while True:
            parse("", None)
    except StopIteration:
        pass
    # Engine'in STAGE GET listesinde kok ("$root"/Default) yer almaz; ayni gorunum icin dusur.
    return [d for d in out if not (d["name_path"] == "$Default" and d["parent"] is None)]


# ------------------------------------------------------------------ main --
def read_via(path: str, scene: str | None = None, klasor: str | None = None, *, details: bool = False) -> dict:
    """klasor: Graphic Hub klasoru. details=True ile yerel inceleme icin script kaynaklari da okunur."""
    data = _read(path)
    scene_name, sdata = _scene_slice(data, scene, klasor)
    blocks = _zlib_blocks(sdata)
    if not blocks:
        raise ViaError(f"'{scene_name}' icin cozulebilir sahne blogu bulunamadi.")

    ext_files = sorted(set(
        s.decode("latin-1") for s in
        re.findall(rb"[A-Za-z]:/[\x20-\x7e]+?\.(?:avi|mov|mp4|mxf|png|jpg|tga|wav)", sdata)))

    # Sahne verisi ~51 KB'lik parcalara bolunup her parca ayri sikistirilmis;
    # parcalar sirayla birlestirilince tek bir etiket akisi olusur.
    stream = b"".join(blocks)
    roots = _container_tree_stream(stream) if b"\xfe\x07\xc4" in stream else []
    directors = _directors(stream) if b"\xfe\x04\x22" in stream else []

    def flat(nodes):
        for n in nodes:
            yield n
            yield from flat(n["children"])
    containers = list(flat(roots))

    # Kanallar container bloklarinda durur: director'un "animated" listesine tasinir (canli taramadaki bicim)
    sirali = {d["_sira"]: d for d in directors if d.get("_sira") is not None}
    extra = {}
    if details:
        from .via_detay import incele
        extra["details"] = incele(stream, containers, directors, sirali)
    for c in containers:
        kanallar: dict[str, list[str]] = {}
        for kanal, yol in c.pop("_anim", []):
            kanallar.setdefault(yol, [])
            if kanal and kanal not in kanallar[yol]:
                kanallar[yol].append(kanal)
        c.pop("_kanal", None)
        for yol, adlar in kanallar.items():
            if yol in sirali:
                sirali[yol]["animated"].append({"container": c["name"], "id": c["id"], "open": True, "channels": adlar})
    for d in directors:
        d.pop("_sira", None)
    detay = any("text" in c for c in containers)

    def strip(n):
        return {k: v for k, v in n.items() if k not in ("children", "_anim", "_kanal")} | {"children": [strip(c) for c in n["children"]]}

    return {
        "scene": {
            "name": scene_name, "layer": "MAIN_SCENE", "on_air": False,
            **({"path": klasor.rstrip("/") + "/" + scene_name} if klasor else {}),
            "source": f"VIA dosyasi: {os.path.basename(path)}",
            "scanned_at": _dt.datetime.now().isoformat(timespec="seconds"),
            "container_count": len(containers), "director_count": len(directors),
        },
        "warnings": ([] if detay else [
            "Bu sahne .via dosyasindan okundu ve yazi alani bulunamadi; tam bilgi icin sahneyi Artist'te acip canli tarayin.",
        ]) + ([f"Dis dosya referanslari: {', '.join(ext_files)}"] if ext_files else []),
        **extra,
        "tree": [strip(r) for r in roots],
        "containers": [{k: v for k, v in c.items() if k != "children"} for c in containers],
        "directors": directors,
        "raw": {"tree": "", "stage": "", "director_list": " ".join(d["name"] for d in directors)},
    }


# ---------------------------------------------------------------- klasorler --
# Arsivin sonunda Graphic Hub klasor tablosu durur. Klasor kaydi:
#   06 00 <uuid 16> <ust klasor uuid 16> <bayrak 1> <u16 len> <ad> 0f 27 ...
# Dosya (sahne, resim ...) kaydi:
#   05 00 <uuid 16> <klasor uuid 16> 00 <u16 len> <ad> <klasor uuid 16>
_KLASOR = re.compile(rb"\x06\x00(.{16})(.{16})[\x00\x01](.)\x00([\x20-\x7e]{1,80}?)\x0f\x27", re.S)
_DOSYA = re.compile(rb"\x05\x00(.{16})(.{16})\x00(.)\x00([\x20-\x7e]{1,100})", re.S)


def _sahne_kayitlari(data: bytes) -> list[tuple[int, str, str]]:
    """[(sahne girisinin ofseti, ad, klasor yolu)]: her sahne girisinin hemen ardindan dosya kaydi gelir."""
    if _SON_OKUNAN and _SON_OKUNAN[3] is data and "kayitlar" in _TUREV:
        return _TUREV["kayitlar"]
    klasor = {}
    for m in _KLASOR.finditer(data):
        if len(m.group(4)) == m.group(3)[0]:
            klasor[m.group(1)] = (m.group(4).decode("latin-1"), m.group(2))

    def yol(u, derinlik=0):
        if u not in klasor or derinlik > 30:
            return ""
        ad, ust = klasor[u]
        return yol(ust, derinlik + 1) + "/" + ad

    girisler = sorted((o, n) for o, n, t in _entries(data) if t == "SCENE")
    kayitlar = []
    for m in _DOSYA.finditer(data):
        n = m.group(3)[0]
        ad = m.group(4)[:n]
        if len(ad) == n and data[m.start(4) + n:m.start(4) + n + 16] == m.group(2):
            kayitlar.append((m.start(), ad.decode("latin-1"), yol(m.group(2))))
    out, k = [], 0
    for o, n in girisler:
        while k < len(kayitlar) and kayitlar[k][0] < o:
            k += 1
        j = k
        while j < len(kayitlar) and kayitlar[j][0] - o < 4096:   # giris basliginin icinde
            if kayitlar[j][1] == n and (o, n, kayitlar[j][2]) not in out:
                out.append((o, n, kayitlar[j][2]))   # ayni sahne birden fazla klasorde gorunebilir (baglanti)
            j += 1
    if _SON_OKUNAN and _SON_OKUNAN[3] is data:
        _TUREV["kayitlar"] = out
    return out


def sahne_klasorleri(path: str) -> dict[str, list[str]]:
    """Arsivdeki sahnelerin Graphic Hub klasorleri: {"/PROGRAM/REJI/KJ": [sahne adi, ...]} (klasor yoluna gore sirali)."""
    out: dict[str, list[str]] = {}
    for _, ad, klasor in _sahne_kayitlari(_read(path)):
        if ad not in out.setdefault(klasor, []):
            out[klasor].append(ad)
    return dict(sorted(out.items()))


# ---------------------------------------------------------------- onizleme resmi --
# Graphic Hub her sahnenin kayitli kucuk resimlerini arsive de koyar: IconSmall (64x64) ve IconLarge (640x360), JPEG.
#   "IconLarge" ... 04 00 "JPEG" <u32 boy> <u16 en> <u16 yukseklik> fe 00 05 <u32 boy> <jpeg>
def sahne_resmi(path: str, scene: str, klasor: str | None = None) -> bytes | None:
    """Sahnenin arsivdeki onizleme resmi (JPEG baytlari); yoksa None."""
    data = _read(path)
    _, sdata = _scene_slice(data, scene, klasor)
    for ad in (b"IconLarge", b"IconSmall"):
        i = sdata.find(ad)
        if i == -1:
            continue
        j = sdata.find(b"\x04\x00JPEG", i, i + 200)
        if j == -1:
            continue
        k = sdata.find(b"\xfe\x00\x05", j, j + 40)
        if k == -1:
            continue
        boy = struct.unpack_from("<I", sdata, k + 3)[0]
        jpg = sdata[k + 7:k + 7 + boy]
        if jpg.startswith(b"\xff\xd8") and len(jpg) == boy:
            return jpg
    return None
