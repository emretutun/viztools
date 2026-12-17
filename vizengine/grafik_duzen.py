"""Grafiklerin ortak alanları, grupları ve düzenleme biçimi. Sahne yolu veya kanal adına bağlı değildir."""
import re
from collections import Counter

from .gen_csharp import short_paths

_SPOR = re.compile(r"(?:^|_)(?:FIKSTUR|SKOR|SCOREBOARD|DIZILIS|ILK_11|PUAN_DURUMU|KADRO)(?:_|$)")


def telefon(model):
    return "TELEFON" in model["scene"]["name"].upper() and any(
        "ControlImage" in c.get("plugins", []) for c in model["containers"])


def tamamla(model, gruplar, alan, metin):
    cons = model["containers"]
    ad = model["scene"]["name"].upper()
    yollar = Counter(c["name_path"] for c in cons)
    dirs = Counter(d["name_path"] for d in model["directors"])
    metinler = [c for c in cons if metin(c) and yollar[c["name_path"]] == 1]
    kisa = short_paths(cons)
    kodlar = {g["ad"] for g in gruplar}
    sekme = None
    if telefon(model):
        sekme = "Pencere Telefon"
    elif any(_SPOR.search(k) for k in kodlar):
        sekme = "Spor Sahneler"
    elif "FLOT" in kodlar:
        sekme = "Flot"
    elif "PENCERE" in ad and dirs["$IN"] and dirs["$BASA_CEK"]:
        sekme = "Grafik Haber"
    elif "ACIKLAMA" in ad and dirs["$IN"] == dirs["$GENEL_OUT"] == 1:
        sekme = "Grafik Haber"
        gruplar.insert(0, dict(ad="ACIKLAMA", etiket="Açıklama", giris="$IN",
                               cikis="$GENEL_OUT", alanlar=[]))
    for g in gruplar:
        kod = g["ad"]
        giris = g["giris"]
        if not giris and dirs["$IN"] == dirs["$OUT"] == 1:
            g.update(giris="$IN", cikis="$OUT")
        if not giris and dirs["$TABLO_IN"] == 1:
            g["giris"] = "$TABLO_IN"
        if not giris and dirs["$IN"] == dirs["$BASA_CEK"] == 1 and not dirs["$OUT"]:
            g.update(giris="$IN", cikis="$BASA_CEK")
        if giris:
            ust = giris.rsplit("$", 1)[0]
            g["sayfalar"] = sorted([s for s,n in dirs.items() if n == 1 and
                                    re.fullmatch(re.escape(ust) + r"\$(?:sayfa|page)_?[2-9]\d*", s, re.I)], key=len)
        # İsimli kökteki statik metinler çoğu kez yalnızca üst grubun Active kanalına bağlıdır.
        kok = "$" + kod + "$"
        ek = []
        if kod.endswith("_YEDEKLER") and kod.removesuffix("_YEDEKLER") in kodlar:
            kok = "$" + kod.removesuffix("_YEDEKLER") + "$"
            g["ortak"] = kod.removesuffix("_YEDEKLER")
        if sekme == "Grafik Haber":
            if kod == "ACIKLAMA":
                ek = metinler
            elif "TITR" in kod:
                ek = [c for c in metinler if c["name"].lower().startswith("pen_")]
        elif kod in ("ISIMLIK", "GOL_BILGI") and not g["alanlar"]:
            ek = [c for c in metinler if c["name_path"].upper().startswith("$ISIMLIK_GOL$")
                  and ("_GOL_" if kod=="GOL_BILGI" else "_ISIMLIK_") in c["name"].upper()]
        elif not g["alanlar"] or kod in ("ALT_SCOREBOARD", "FLOT"):
            ek = [c for c in metinler if c["name_path"].upper().startswith(kok)]
            if not ek and sum(c["name"].upper()==kok.strip("$") for c in cons)==1:
                ek = [c for c in metinler if kok in c["name_path"].upper()]
            if mac := re.fullmatch(r"(MAC\d+)_(DEVRE\d+_UZATMA)",kod):
                ek = [c for c in metinler if c["name"].upper()==mac[2] and "$"+mac[1]+"_GROUP$" in c["name_path"].upper()]
            if not ek:
                ek = [c for c in metinler if c["name"].upper()==kod]
        # Doğrudan animasyon bağı varsa yalnızca doğrulanmış ID eşlemesini kullan.
        # İsim benzerliği, çelişen bir bağlantının yerine geçemez.
        bagli = g.pop("_hedefler", set())
        eski = {a["yol"] for a in g["alanlar"]}
        for c in ek:
            if c["name"] in bagli:
                continue
            aday = alan(c)
            if aday["yol"] not in eski:
                g["alanlar"].append(aday)
                eski.add(aday["yol"])
        for a in g["alanlar"]:
            mac = re.search(r"\$mac(\d+)_group\$",a["yol"],re.I)
            if mac:
                a["ad"]="MAC_"+mac[1]+"_"+a["ad"]
        if any(a["ad"].startswith("--") for a in g["alanlar"]):
            for a in g["alanlar"]:
                if a["ad"].startswith("--"):
                    a["ad"]=a["ad"].lstrip("-")+"_ALTERNATIF"
        # Logo ve fotoğraf birer dosya seçicisidir. Seçilmedikçe değer gönderilmez.
        g["resimler"] = []
        for c in cons:
            if not (c["name_path"].upper().startswith(kok) or sekme=="Pencere Telefon"):
                continue
            if "text" in c or yollar[c["name_path"]] != 1 or not re.search(
                    r"(?:^|_)(foto|photo|logo|image)$", c["name"], re.I):
                continue
            if "plugins" in c and not set(c["plugins"]) & {"Rectangle","ControlImage","ImageClip"}:
                continue
            hedef = kisa.get(c["name_path"])
            if hedef and hedef.startswith("$"):
                g["resimler"].append(dict(ad=c["name"].replace("_"," ").upper(), yol=hedef))
        if sekme=="Spor Sahneler":
            if re.search("ACIKLAMA|GUNDEM", kod):
                g["bolum"]="Açıklama"
            elif re.search("SKOR|SCOREBOARD|SAYAC|UZATMA|KART|GOL|DEGISIKLIK|ISIMLIK", kod):
                g["bolum"]="Canlı maç"
            elif re.search("DIZILIS|ILK_11|YEDEK|KADRO|ISTATISTIK", kod):
                g["bolum"]="Kadro ve diziliş"
            else:
                g["bolum"]="Fikstür ve puan"
    return sekme
