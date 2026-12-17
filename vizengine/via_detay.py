"""VIZ3ARCH etiketlerinden salt okunur, deneysel inceleme. Script ve action çalıştırılmaz."""
from __future__ import annotations

import math
import re
import struct


def _tag(t):
    return b"\xfe" + t.to_bytes(2, "big")


def _bloklar(data, t):
    # Yalnızca kendi içinde aynı etiketi taşımayan kayıtlar için.
    ac, kapat = _tag(t), _tag(t ^ 0xffff)
    pos = 0
    while (i := data.find(ac, pos)) >= 0:
        j = data.find(kapat, i + 3)
        if j < 0:
            return
        yield data[i + 3:j]
        pos = j + 3


def _ilk(data, t):
    return next(_bloklar(data, t), b"")


def _str(raw):
    if len(raw) >= 2 and int.from_bytes(raw[:2], "little") == len(raw) - 2:
        return raw[2:].decode("utf-8", "replace")
    return None


def _sayi(raw, fmt):
    # Sayısal değerlerde FE baytı arşivde iki kez yazılabiliyor.
    if len(raw) > struct.calcsize(fmt):
        raw = raw.replace(b"\xfe\xfe", b"\xfe")
    if len(raw) != struct.calcsize(fmt):
        return None
    values = struct.unpack(fmt, raw)
    if not all(math.isfinite(x) for x in values):
        return None
    return values[0] if len(values) == 1 else list(values)


def _scriptler(data, hedef):
    for raw in _bloklar(data, 0x0702):
        kaynak = _str(raw)
        if kaynak and kaynak.strip():
            yield {**hedef, "source": kaynak,
                   "methods": re.findall(r"(?im)^[ \t]*(?:(?:public|private)\s+)?(?:sub|function)\s+(\w+)", kaynak)}


# 0623 plugin adı + 0624 parametre bloğu. Bir sonraki plugin ile birleştirme.
_PLUGIN = re.compile(rb"\xfe\x06\x23(.{2}[^\xfe]*)\xfe\xf9\xdc\xfe\x06\x24(.*?)\xfe\xf9\xdb", re.S)
_PARAM = re.compile(rb"\xfe\x06\x2e(.{2}[^\xfe]*)\xfe\xf9\xd1\xfe\x06\x31(.{4})\xfe\xf9\xce", re.S)


def _pluginler(data, hedef):
    for m in _PLUGIN.finditer(data):
        ad, body = _str(m[1]), m[2]
        if ad is None:
            continue
        params = []
        for p in _PARAM.finditer(body):
            isim = _str(p[1])
            if not isim:
                continue
            bilgi = {"name": isim, "type_code": int.from_bytes(p[2], "little")}
            i = p.end()
            if body[i:i+1] == b"\xfe":
                t = int.from_bytes(body[i+1:i+3], "big")
                if t in (0x625, 0x627, 0x629, 0x62a, 0x62c, 0x62d, 0x62f):
                    j = body.find(_tag(t ^ 0xffff), i + 3)
                    if j >= 0:
                        raw = body[i+3:j]
                        fmt = {0x625: "<?", 0x62a: "<f", 0x62d: "<i"}.get(t)
                        value = _sayi(raw, fmt) if fmt else _str(raw)
                        if value is not None:
                            bilgi["value"] = value
            params.append(bilgi)
        yield {**hedef, "name": ad or None, "parameters": params}


def _zaman(k):
    return {"name": _str(_ilk(k, 0x5bf)), "time_s": _sayi(_ilk(k, 0x5c6), "<d")}


def _anahtarlar(kanal):
    for t, fmt in ((0x5b9, "<f"), (0x5c4, "<f"), (0x5bd, "<i"), (0x5b3, "<?"),
                   (0x5c3, "<3f"), (0x5c2, "<3f")):
        for k in _bloklar(kanal, t):
            raw = _ilk(k, 0x5c7)
            if t in (0x5c3, 0x5c2):
                raw = _ilk(raw, 0x410 if t == 0x5c3 else 0x670)
            # Position için ham değer yol üzerindeki ilerleme olabilir, XYZ değildir.
            yield {**_zaman(k), "type_tag": f"{t:04x}", "value": _sayi(raw, fmt)}


def incele(stream, containers, directors, sirali):
    scripts, plugins, tracks, actions, events, warnings = [], [], [], [], [], []
    sonuc = {"scripts": scripts, "plugins": plugins, "tracks": tracks,
             "actions": actions, "events": events, "warnings": warnings}

    def tara(body, hedef):
        scripts.extend(_scriptler(body, hedef))
        plugins.extend(_pluginler(body, hedef))
        for kanal in _bloklar(body, 0x2a0):
            yol = _str(_ilk(kanal, 0x2c0))
            d = sirali.get(yol)
            if not d:
                warnings.append(f"{hedef.get('container', 'Sahne')} için director bulunamadı: {yol}")
            tracks.append({**hedef, "director": d["name_path"] if d else None, "index_path": yol,
                           "channel": _str(_ilk(kanal, 0x2b1)),
                           "offset_raw": _sayi(_ilk(kanal, 0x2a4), "<d"),
                           "keys": list(_anahtarlar(kanal))})

    # Container dışı kayıtları ayrı ele al. Kapanmayan kapsama sahne scripti atama.
    pos = 0
    for c in containers:
        i = stream.find(_tag(0x7c4), pos)
        j = stream.find(_tag(0xf83b), i + 3)
        if i < 0 or j < 0:
            warnings.append("Container sınırı eksik, inceleme kısmi.")
            return sonuc
        tara(stream[pos:i], {"scope": "scene"})
        body = stream[i+3:j]
        pos = j + 3
        if _str(_ilk(body, 0x317)) not in (c["name"], "", None):
            warnings.append(f"Container adı uyuşmuyor: {c['path']}")
            continue
        tara(body, {"scope": "container", "container": c["name_path"], "id": c["id"]})
    if _tag(0x7c4) not in stream[pos:]:
        tara(stream[pos:], {"scope": "scene"})
    else:
        warnings.append("Eşleşmemiş container kayıtları var.")

    it = iter(directors)
    for i, body in enumerate(_bloklar(stream, 0x42f)):
        ad = _str(_ilk(body, 0x422))
        if i == 0 and ad == "$root":
            hedef = {"director": "$root", "index_path": None}
        else:
            d = next(it, None)
            if not d or d["name"] != ad:
                warnings.append("Director sırası doğrulanamadı, kalan eylemler atlandı.")
                break
            hedef = {"director": d["name_path"], "index_path": d["_sira"]}
        for kanal in _bloklar(body, 0x2cb):
            for k in _bloklar(kanal, 0x5b0):
                actions.append({**hedef, **_zaman(k), "channel": _str(_ilk(kanal, 0x2b1)),
                                "command": _str(_ilk(k, 0x212))})
        for k in _bloklar(body, 0x5b7):
            events.append({**hedef, **_zaman(k), "type_code": _sayi(_ilk(k, 0x5c7), "<i"),
                           "duration_raw": _sayi(_ilk(k, 0x5d2), "<d")})

    zamanlar = actions + events + [k for t in tracks for k in t["keys"]]
    for t, n, ad in [(0x5c6, len(zamanlar), "zaman"), (0x212, len(actions), "action"),
                     (0x2c0, len(tracks), "kanal"), (0x62e, sum(len(p["parameters"]) for p in plugins), "parametre"),
                     (0x702, len(scripts), "script")]:
        beklenen = sum(1 for x in _bloklar(stream, t) if t != 0x702 or x != b"\0\0")
        if n != beklenen:
            warnings.append(f"{ad}: {beklenen} kayıttan {n} eşleştirildi.")
    if any(x["time_s"] is None for x in zamanlar) or any(a["command"] is None for a in actions):
        warnings.append("Bazı zaman veya komut değerleri okunamadı.")
    return sonuc
