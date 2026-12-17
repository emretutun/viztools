using System.Globalization;
using System.Text.Json;

namespace __NS__;

// Bu sınıf yalnızca komut ve bekleme adımları hesaplar. Saat ve bağlantı çağırana ait.
internal sealed class RejiMotoru
{
    internal static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };
    internal record Resim(string Container, string? Varsayilan);
    internal record Kestirme(string Oge, string Metin, string Fon);
    internal record FonAyar(string Hedef, string Tip, string Yol, Dictionary<string, string> Degerler);
    internal class Fon
    {
        public string Varsayilan { get; set; } = "";
        public string[] Secenekler { get; set; } = [];
        public FonAyar[] Ayarlar { get; set; } = [];
    }
    internal class Akis
    {
        public int KilitMs { get; set; }
        public bool AnimasyonKilidi { get; set; }
        public bool LogoOnce { get; set; }
        public bool GecisYonetimi { get; set; }
        public bool KatmanYonetimi { get; set; }
        public bool SahneSifirla { get; set; } = true;
        public bool SonGrafikteBosalt { get; set; }
        public bool IntraGeri { get; set; }
        public Dictionary<string,string[][]> Iliskiler { get; set; } = new();
        public Dictionary<string,int> DirectorMs { get; set; } = new();
        public string[][] OrtukCikis { get; set; } = [];
        public int BantAlMs { get; set; } = 300;
        public int KestirmeMs { get; set; } = 800;
        public int CakismaMs { get; set; } = 500;
        public int KulakcikMs { get; set; } = 400;
        public string[] BantOncesi { get; set; } = [];
        public string[] F7 { get; set; } = [];
        public string[]? Tum { get; set; }
        public Kestirme[] Kestirmeler { get; set; } = [];
    }
    internal class Tercih
    {
        public bool IkinciBasistaAl { get; set; }
        public bool IlkGirisOnce { get; set; }
        public bool OncekiMetniYaz { get; set; }
        public bool AyiracOnce { get; set; }
        public bool ResimOnce { get; set; }
        public bool YuvaHatirla { get; set; }
        public bool TekrardaFon { get; set; }
        public bool TekrardaVer { get; set; }
        public bool IlkCikis { get; set; }
        public bool GecisteIlkCikis { get; set; }
        public bool ZorlaAl { get; set; }
        public bool EkGirisOnce { get; set; }
        public bool EkCikisOnce { get; set; }
        public bool? IntraGeri { get; set; }
        public int[] ZorunluAlanlar { get; set; } = [];
        public bool Kendiliginden { get; set; }
        public bool BantLogosu { get; set; }
        public bool CikissizYenile { get; set; }
        public int? IntraOnceMs { get; set; }
        public int SonraMs { get; set; }
        public int[] Renk { get; set; } = [];
        public string[] RenkYollari { get; set; } = [];
        public string[] Temizle { get; set; } = [];
        public string? AltCikis { get; set; }
    }
    internal class Yuva
    {
        public string Giris { get; set; } = "";
        public string? Cikis { get; set; }
        public string? Ust { get; set; }
        public string? Alt { get; set; }
        public string? Ayirac { get; set; }
    }
    internal class Tip : Yuva
    {
        public string Kod { get; set; } = "";
        public Yuva[] Yuvalar { get; set; } = [];
        public string[] Gorunur { get; set; } = [];
        public string[] EkGiris { get; set; } = [];
        public string[] EkCikis { get; set; } = [];
        public string? Degisim { get; set; }
        public Resim? Resim { get; set; }
        public int OtoAlSn { get; set; }
        public bool BandiAl { get; set; }
        public bool Bantla { get; set; }
        public RejiDavranisi Kural { get; set; } = new("ozel");
        public Tercih Oz { get; set; } = new();
        public Yuva Sec(int i) => i == 0 ? this : Yuvalar[i-1];
        public int Sonraki(int once) => Kural.SonrakiYuva(once, Yuvalar.Length);
    }
    internal class Sayfa
    {
        public string Sahne { get; set; } = "";
        public string Motor { get; set; } = "reji";
        public string? ResimGrup { get; set; }
        public string? MetinGrup { get; set; }
        public string[] FonHedefleri { get; set; } = [];
        public FonAyar[] FonAyarlari { get; set; } = [];
    }
    internal class Kart
    {
        public string Alan { get; set; } = "";
        public string Etiket { get; set; } = "";
        public string[] Alanlar { get; set; } = [];
        public string[][] Yazilar { get; set; } = [];
        public Tip Tip { get; set; } = new();
        public Tip? Cift { get; set; }
        public Tip? Satir { get; set; }
        public string? AltCikis { get; set; }
        public string? Gecis { get; set; }
        public string? Kulakcik { get; set; }
        public Sayfa? Sayfa { get; set; }
    }
    internal class Plan
    {
        public Dictionary<string,Kart> Kartlar { get; set; } = new();
        public Fon Fon { get; set; } = new();
        public Akis Akis { get; set; } = new();
        public string Oynatma { get; set; } = "start";
        public string[][] Cakismalar { get; set; } = [];
    }
    internal class Olay
    {
        public string Islem { get; set; } = "ver";
        public string Id { get; set; } = "";
        public string[] Deger { get; set; } = [];
        public string? Fon { get; set; }
        public string? Kulakcik { get; set; }
        public string? Motor { get; set; }
        public string? Mod { get; set; }
        public bool? Cift { get; set; }
        public bool Oto { get; set; } = true;
        public int? Ms { get; set; }
        public int? KonumMs { get; set; }
        public Dictionary<string,string> Birlikte { get; set; } = new();
    }
    internal record Durum(string Id, string Etiket, string Tur, string Kod, string[] Deger,
        int Yuva = 0, int AltYuva = -1, long? Bitis = null, string? Motor = null, string? Mod = null);
    internal record Adim(string Komut, int Ms = 0, string Motor = "reji", string Sahne = "");
    public readonly Plan P;
    public readonly Dictionary<string,Durum> Aktif = new();
    public string SeciliFon { get; private set; }
    public string Not { get; private set; } = "";
    private readonly Dictionary<string,int> hafiza = new();
    private readonly Dictionary<string,long> son = new();
    private readonly List<Adim> liste = new();
    private long simdi;
    private long mesgulSonu;
    private bool toplu;
    private string motor = "reji", sahne = "";
    private Akis A => P.Akis;
    private Dictionary<string,Kart> K => P.Kartlar;
    private bool Zorla => P.Oynatma != "goster_devam";

    public RejiMotoru(Plan plan)
    {
        P = plan;
        SeciliFon = P.Fon.Varsayilan;
    }
    public static RejiMotoru Oku(string json) => new(JsonSerializer.Deserialize<Plan>(json, Json)!);
    // Komutlar gönderilemezse WinForms önceki durumu ve zamanlayıcıları korur.
    public RejiMotoru Kopya()
    {
        var m = new RejiMotoru(P) { SeciliFon = SeciliFon, mesgulSonu = mesgulSonu };
        foreach (var (k,v) in Aktif) m.Aktif[k] = v;
        foreach (var (k,v) in son) m.son[k] = v;
        foreach (var (k,v) in hafiza) m.hafiza[k] = v;
        return m;
    }
    private void Ekle(string cmd) => liste.Add(new(cmd, 0, motor, sahne));
    private void Bekle(int ms) { if (ms > 0) liste.Add(new("", ms)); }
    public readonly Dictionary<string,int> Olculen = new();
    private bool Olcum(string yol, out int ms) => Olculen.TryGetValue(yol, out ms) || A.DirectorMs.TryGetValue(yol, out ms);
    public int Sure(string? yol, int yedek = 0) =>
        yol != null && Olcum(yol, out var ms)
        ? (A.GecisYonetimi ? Math.Min(5000, ms) : ms) : yedek;
    private IEnumerable<string> Bag(string ad, string id) =>
        A.Iliskiler.GetValueOrDefault(ad, []).Where(x => x[0] == id).Select(x => x[1]);
    private bool Acik(string id) => Aktif.GetValueOrDefault(K[id].Alan)?.Id == id;
    private static void AlanKontrol(Tip t, string[] veri)
    {
        foreach (var i in t.Oz.ZorunluAlanlar)
            if (string.IsNullOrWhiteSpace(veri[i])) throw new ArgumentException($"{i+1}. alan gerekli.");
    }
    private void Gerekenler(string id)
    {
        foreach (var x in Bag("gerekli", id))
            if (!Acik(x)) throw new ArgumentException($"Önce {K[x].Etiket} verilmeli.");
    }
    public string? GeriYolu(Olay e)
    {
        if (e.Islem != "ver" || !Acik(e.Id)) return null;
        var t = TipBul(Aktif[K[e.Id].Alan]);
        return (t.Oz.IntraGeri ?? A.IntraGeri) ? t.Degisim : null;
    }
    private void Bas(string? y, string kip = "START")
    {
        if (string.IsNullOrEmpty(y)) return;
        string cmd = $"STAGE*DIRECTOR*{y} {kip}";
        if (toplu && liste.Contains(new Adim(cmd, 0, motor, sahne))) return;
        if (A.AnimasyonKilidi && sahne.Length == 0 && Olcum(y, out _))
            mesgulSonu = Math.Max(mesgulSonu, simdi + liste.Sum(x => x.Ms) + Sure(y));
        Ekle(cmd);
    }
    private void Yaz(string? y, string v, string tip = "GEOM*TEXT")
    {
        if (!string.IsNullOrEmpty(y)) Ekle($"TREE*{y}*{tip} SET {v}");
    }
    private void Ac(string? y, bool ac) => Yaz(y, ac ? "1" : "0", "ACTIVE");
    private void Renklendir(Tercih oz, params string?[] yollar)
    {
        if (oz.Renk.Length != 3) return;
        var rgb = string.Join(" ", oz.Renk.Select(x => (x / 255.0).ToString(CultureInfo.InvariantCulture)));
        foreach (var yol in (oz.RenkYollari.Length > 0 ? oz.RenkYollari : yollar).Distinct())
            Yaz(yol, rgb, "MATERIAL*EMISSION");
    }
    private void FonVer(params string[] hedefler) =>
        FonUygula(P.Fon.Ayarlar.Where(f => hedefler.Contains(f.Hedef, StringComparer.OrdinalIgnoreCase)));
    private void FonUygula(IEnumerable<FonAyar> ayarlar)
    {
        foreach (var f in ayarlar)
        {
            if (!f.Degerler.TryGetValue(SeciliFon, out string? v) && !f.Degerler.TryGetValue("*", out v)) continue;
            switch (f.Tip)
            {
                case "imageclip": Yaz(f.Yol, v, "FUNCTION*imageClip*imageLoadFileName"); break;
                case "image": Yaz(f.Yol, v, "IMAGE"); break;
                case "director": Bas(f.Yol, v == "REVERSE" ? "START REVERSE" : "START"); break;
            }
        }
    }
    private Tip TipBul(Durum d)
    {
        var k = K[d.Id];
        return k.Cift?.Giris == d.Tur ? k.Cift : k.Tip;
    }
    private void Cikis(Tip t, bool gecis = false)
    {
        if (t.Oz.EkCikisOnce) foreach (var x in t.EkCikis.Distinct()) if (x != t.Cikis) Bas(x);
        Bas(t.Cikis);
        if (!t.Oz.IlkCikis && !(gecis && t.Oz.GecisteIlkCikis))
            foreach (var x in t.Yuvalar.Select(y => y.Cikis).Concat(t.Oz.EkCikisOnce ? [] : t.EkCikis).Distinct())
                if (x != t.Cikis) Bas(x);
        Bekle(t.Oz.SonraMs);
    }
    private void Al(string alan, bool gecis = false, bool ortuk = false)
    {
        if (!Aktif.Remove(alan, out var d)) return;
        var k = K[d.Id];
        if (k.Sayfa != null) { motor = d.Motor!; sahne = k.Sayfa.Sahne; }
        var tip = TipBul(d);
        void BagliAl()
        {
            foreach (string bagli in Bag("birlikte_al",d.Id))
                if (Acik(bagli)) Al(K[bagli].Alan);
        }
        if (tip.Oz.EkCikisOnce) BagliAl();
        if (!ortuk) Cikis(tip, gecis);
        motor = "reji"; sahne = "";
        if (!tip.Oz.EkCikisOnce) BagliAl();
        if (alan == "bant")
        {
            foreach (var t in K.Values.Where(k => k.Cift != null)) hafiza.Remove(t.Tip.Kod);
            if (!A.LogoOnce) Al("kulakcik");
            foreach (var x in K.Values.Where(x => x.Tip.Bantla)) Al(x.Alan);
            if (A.LogoOnce) Al("kulakcik");
        }
    }
    private string? AnaBant => K.ContainsKey("bant:") ? "bant:" : K.Keys.FirstOrDefault(x => x.StartsWith("bant:"));
    private string? Coz(string id) => id == "bant" ? AnaBant : K.ContainsKey(id) ? id : null;
    private void Kapat(string ad, bool zorla, bool gecis = false)
    {
        if (Coz(ad) is not string id) return;
        Kart k = K[id];
        if (Aktif.ContainsKey(k.Alan)) Al(k.Alan, gecis);
        else if (zorla && Zorla && k.Sayfa == null) Cikis(k.Tip, gecis);
    }
    private bool Kilitli(string alan, int ms, bool kaydet = true)
    {
        if (son.TryGetValue(alan, out long once) && simdi - once < ms) return true;
        if (kaydet) son[alan] = simdi;
        return false;
    }
    private void TumunuAl()
    {
        toplu = true;
        bool disSahne = BaskaSahne("reji", "");
        var islenen = new HashSet<string>();
        var kilitler = new Dictionary<string,bool>();
        foreach (string ad in A.Tum ?? ["bant"])
        {
            if (Coz(ad) is not string id) continue;
            var k = K[id];
            if (disSahne || k.Sayfa != null) continue;
            islenen.Add(k.Alan);
            if (!kilitler.TryGetValue(k.Alan, out var kilit))
                kilitler[k.Alan] = kilit = Kilitli(k.Alan, A.KilitMs);
            if (kilit) { Not = "Son basış kilidindeki alan atlandı: " + k.Etiket; continue; }
            // Aynı alanı paylaşan farklı türler için zorunlu çıkışları ayrı işle.
            if (A.Tum != null && ad != "bant" && Zorla)
            {
                if (Aktif.GetValueOrDefault(k.Alan)?.Id == id) Al(k.Alan);
                else Cikis(k.Tip);
            }
            else Kapat(id, true);
        }
        foreach (string alan in Aktif.Keys.ToArray())
            if (!islenen.Contains(alan) && !Kilitli(alan, A.KilitMs)) Al(alan);
        if (!disSahne && A.Tum == null && Zorla)
            foreach (var (id,k) in K)
                if (k.Tip.Kural.Profil is "isim" or "resimli" || id.StartsWith("oge:") && k.Yazilar.Length > 0)
                    Cikis(k.Tip);
    }
    private void Satirli(Kart k, Tip t, Durum? once, Durum yeni, string ust, string alt, bool cift)
    {
        var altTip = k.Satir!;
        int altNo = once?.AltYuva ?? -1;
        bool tekrar = once != null && once.Deger.SequenceEqual(yeni.Deger);
        bool degis = once == null || tekrar || once.Deger[0] != ust;
        if (!cift && altNo >= 0)
        {
            Bas(k.AltCikis);
            if (degis) Bekle(t.Kural.SatirMs);
        }
        int u = degis ? t.Sonraki(once?.Yuva ?? -1) : once!.Yuva;
        if (degis) { Yaz(t.Sec(u).Ust, ust); Bas(t.Sec(u).Giris); }
        if (once == null)
        {
            Bas(k.AltCikis);
            for (int i=0; i<=altTip.Yuvalar.Length; i++) Yaz(altTip.Sec(i).Ust, "");
            if (cift) Bekle(t.Kural.SatirMs);
        }
        if (!cift) altNo = -1;
        else if (altNo < 0 || tekrar || once!.Deger[1] != alt)
        {
            altNo = altTip.Sonraki(altNo);
            Yaz(altTip.Sec(altNo).Ust, alt);
            Bas(altTip.Sec(altNo).Giris);
        }
        Aktif[k.Alan] = yeni with { Yuva = u, AltYuva = altNo };
    }

    private void Metin(Kart k, Tip t, Durum? eski, Durum yeni, bool cift, int? konum)
    {
        bool bant = k.Cift != null;
        var oz = t.Oz;
        var v = yeni.Deger;
        string ust = v[0], alt = k.Alanlar.Contains("Alt satır") ? v[1] : "";
        string resim = t.Resim == null ? "" : v[^1];
        bool ayni = eski != null && ((eski.Tur == t.Giris && eski.Id == yeni.Id) ||
            (t.Degisim != null && t.Degisim == TipBul(eski).Degisim && Bag("dogrudan", eski.Id).Contains(yeni.Id)));
        bool tekrar = ayni && v.SequenceEqual(eski!.Deger);
        string hedef = bant ? "altbant" : k.Alan;
        if (tekrar && t.Kural.TekrariAtla && !oz.TekrardaVer)
        {
            if (oz.TekrardaFon) FonVer(hedef, t.Kod);
            return;
        }
        if (eski != null && !(ayni && oz.CikissizYenile) && !Bag("dogrudan", eski.Id).Contains(yeni.Id))
        {
            var onceki = TipBul(eski);
            var bekle = t.Kural.CikisBeklemesi(bant, ayni, t.Cikis == onceki.Cikis,
                t.Yuvalar.Length, t.Degisim != null);
            if (bekle.HasValue)
            {
                Cikis(onceki, !ayni);
                Bekle(Sure(onceki.Cikis, A.GecisYonetimi && !ayni ? t.Kural.GecisMs ?? 0 : bekle.Value));
            }
        }
        FonVer(hedef, t.Kod);
        if (k.Satir != null)
        {
            Satirli(k, t, ayni ? eski : null, yeni, ust, alt, cift);
            return;
        }
        bool gecis = ayni && t.Degisim != null && (t.Resim == null || eski!.Deger[^1] == resim);
        if (gecis && (oz.IntraGeri ?? A.IntraGeri))
        {
            if (konum is > 0)
            {
                Ekle($"STAGE*DIRECTOR*{t.Degisim} CONTINUE REVERSE");
                Bekle(Math.Min(konum.Value, 5000));
            }
            gecis = false;
        }
        bool donus = bant && oz.OncekiMetniYaz && eski != null && eski.Deger[0] != ust && t.Yuvalar.Length > 0;
        int once = ayni ? eski!.Yuva : -1;
        if (once == -1 && (oz.YuvaHatirla || donus)) once = hafiza.GetValueOrDefault(t.Kod, donus ? 0 : -1);
        int no = t.Sonraki(once);
        hafiza[t.Kod] = no;
        var y = t.Sec(no);
        bool erken = gecis && oz.IntraOnceMs.HasValue;
        if (erken) { Bas(t.Degisim); Bekle(oz.IntraOnceMs.GetValueOrDefault()); }
        bool basOnce = oz.IlkGirisOnce && !donus && !gecis;
        if (basOnce) Bas(y.Giris);
        if (oz.ResimOnce && resim.Length > 0) Yaz(t.Resim!.Container, resim, "IMAGE");
        void Ayirac() { if (t.Kural.AyiracGorunur(alt) is bool g) Ac(y.Ayirac, g); }
        if (oz.AyiracOnce) Ayirac();
        var renk = new List<string?>();
        if (donus && once >= 0 && once != no)
        {
            foreach (int i in new[]{once, no}.Order())
            {
                Yaz(t.Sec(i).Ust, i == no ? ust : eski!.Deger[0]);
                renk.Add(t.Sec(i).Ust);
            }
        }
        else { Yaz(y.Ust, ust); renk.Add(y.Ust); }
        if (y.Alt != null) { Yaz(y.Alt, alt); renk.Add(y.Alt); }
        if (!oz.AyiracOnce) Ayirac();
        foreach (string yol in t.Gorunur) Ac(yol, true);
        if (t.Resim != null && resim.Length > 0 && !gecis)
        {
            if (!oz.ResimOnce) Yaz(t.Resim.Container, resim, "IMAGE");
            Bekle(t.Kural.ResimMs);
        }
        if (!gecis && oz.EkGirisOnce)
        {
            foreach (string x in Bag("birlikte_ver",yeni.Id))
                if (!Acik(x)) Ver(new() { Id=x },true);
            foreach (var yol in t.EkGiris) Bas(yol);
        }
        if (!basOnce && !erken) Bas(gecis ? t.Degisim : y.Giris);
        Renklendir(oz, renk.ToArray());
        if (!gecis && !oz.EkGirisOnce) foreach (var yol in t.EkGiris) Bas(yol);
        long? bitis = oz.Kendiliginden && Olcum(y.Giris, out var omur) && omur > 0
            ? simdi + liste.Sum(x => x.Ms) + omur : null;
        Aktif[k.Alan] = yeni with { Yuva = no, Bitis = bitis };
    }

    private void SayfaVer(Kart k, Durum yeni, Durum? eski, Olay e)
    {
        var s = k.Sayfa!;
        motor = e.Motor ?? s.Motor;
        sahne = s.Sahne;
        bool dallan = s.ResimGrup != null && s.MetinGrup != null;
        string mod = e.Mod ?? (dallan && string.IsNullOrWhiteSpace(yeni.Deger[^1]) ? "metin" : "resim");
        if (eski != null && (eski.Motor != motor || eski.Mod != mod))
            throw new ArgumentException("Motor veya gösterim tipini değiştirmeden önce grafiği alın.");
        if (dallan)
            for (int i = 0; i < k.Yazilar.Length; i++)
            {
                var a = k.Yazilar[i];
                if (a[0] == "Başlık" && eski != null) yeni.Deger[i] = eski.Deger[i];
                else if (a[0] != "Başlık" && (a[2] == "IMAGE") != (mod == "resim")) yeni.Deger[i] = "";
            }
        if (eski != null && yeni.Deger.SequenceEqual(eski.Deger)) return;
        if (eski == null)
        {
            FonVer(s.FonHedefleri);
            FonUygula(s.FonAyarlari);
        }
        for (int i = k.Yazilar.Length-1; i >= 0; i--)
        {
            string[] a = k.Yazilar[i];
            bool resim = a[2] == "IMAGE", baslik = a[0] == "Başlık";
            if (dallan && (baslik ? eski != null : resim != (mod == "resim"))) continue;
            string deger = yeni.Deger[i];
            if (!baslik && (resim || dallan) && string.IsNullOrWhiteSpace(deger))
                throw new ArgumentException("Seçilen gösterim için içerik gerekli.");
            if (resim && deger.Contains('"')) throw new ArgumentException("Görsel yoluna tırnak eklemeyin.");
            Yaz(a[1], resim && (dallan || deger.Contains(' ')) ? "\"" + deger + "\"" : deger, a[2]);
        }
        if (eski == null)
        {
            if (dallan)
            {
                Ac(mod == "resim" ? s.ResimGrup : s.MetinGrup, true);
                Ac(mod == "resim" ? s.MetinGrup : s.ResimGrup, false);
            }
            Bas(k.Tip.Giris);
        }
        else Bas(k.Gecis, "CONTINUE");
        Aktif[k.Alan] = yeni with { Motor = motor, Mod = mod };
        motor = "reji"; sahne = "";
    }

    private bool KestirmeAcik(Durum d) => A.Kestirmeler.Any(x => "oge:" + x.Oge == d.Id &&
        d.Deger.FirstOrDefault() == x.Metin);
    private void Cakisma(string ad, string idYeni)
    {
        int ilk = liste.Count;
        bool alindi = false;
        int bekleme = 0;
        foreach (var c in P.Cakismalar.Concat(A.Iliskiler.GetValueOrDefault("cakisir", []))
            .Where(c => c.Contains(ad) || c.Contains(idYeni)))
        {
            var diger = c.First(x => x != ad && x != idYeni);
            if (Coz(diger) is not string id || !Aktif.TryGetValue(K[id].Alan, out var d)) continue;
            if (diger != "bant" && d.Id != id) continue;
            var cikis = TipBul(d).Cikis;
            bekleme = Math.Max(bekleme, Sure(cikis, A.GecisYonetimi ? 0 : A.CakismaMs));
            Al(K[id].Alan); alindi = true;
        }
        if (alindi)
        {
            if (A.GecisYonetimi)
                foreach (var a in liste.Skip(ilk).Where(x => x.Komut.StartsWith("STAGE*DIRECTOR*")))
                    bekleme = Math.Max(bekleme, Sure(a.Komut["STAGE*DIRECTOR*".Length..].Split(' ')[0]));
            Bekle(bekleme);
        }
    }
    private void Ver(Olay e, bool otomatik = false)
    {
        Gerekenler(e.Id);
        var once = liste.Count;
        VerTek(e, otomatik);
        if (liste.Count == once || !Acik(e.Id)) return;
        foreach (string x in Bag("birlikte_ver", e.Id))
            if (!Acik(x)) Ver(new() { Id = x }, true);
        if (!Acik(e.Id)) throw new ArgumentException("Eşlikçi grafik ana kartla çakışıyor.");
        Gerekenler(e.Id);
    }
    private void VerTek(Olay e, bool otomatik)
    {
        var k = K[e.Id];
        var v = e.Deger;
        if (v.Length != k.Alanlar.Length) throw new ArgumentException("Alan sayısı hatalı.");
        bool bant = k.Cift != null;
        bool cift = bant && (e.Cift ?? (v.Length > 1 && (!string.IsNullOrWhiteSpace(v[1]) || !k.Cift!.Kural.BosAlttaTekli)));
        var t = cift ? k.Cift! : k.Tip;
        var oz = t.Oz;
        Aktif.TryGetValue(k.Alan, out var eski);
        AlanKontrol(t,v);
        bool metin = bant || e.Id.StartsWith("ozel:");
        if (t.Resim != null && string.IsNullOrWhiteSpace(v[^1]))
            v[^1] = t.Resim.Varsayilan ?? "";
        if (!otomatik && Kilitli(k.Alan, A.KilitMs > 0 ? A.KilitMs : metin ? t.Kural.TiklamaMs : 0))
        { Not = "Hızlı basış engellendi."; return; }
        if (eski?.Id == e.Id && oz.IkinciBasistaAl && !otomatik)
        {
            if (KestirmeAcik(eski)) Al("bant");
            Al(k.Alan);
            return;
        }
        var yeni = new Durum(e.Id, k.Etiket, t.Giris, t.Kod, v);
        if (metin && string.IsNullOrWhiteSpace(v[0])) throw new ArgumentException("Üst satır gerekli.");
        if (k.Sayfa != null) { SayfaVer(k, yeni, eski, e); return; }
        // Giriş scripti önceki grafiği zaten alıyorsa aynı çıkışı ikinci kez tetikleme.
        foreach (var (alan,d) in Aktif.Where(x =>
                A.OrtukCikis.Any(c => c[1] == t.Giris && x.Value.Tur == c[0]) ||
                Bag("ortuk",x.Value.Id).Contains(e.Id)).ToArray())
            {
                if (alan == k.Alan) { Aktif.Remove(alan); eski = null; }
                else Al(alan, ortuk: true);
            }
        if (bant)
            foreach (string x in A.BantOncesi) Kapat(x, true);
        if (t.BandiAl && Aktif.ContainsKey("bant")) { Al("bant"); Bekle(A.BantAlMs); }
        Cakisma(bant ? "bant" : e.Id, e.Id);
        eski = Aktif.GetValueOrDefault(k.Alan);
        if (metin)
        {
            Metin(k, t, eski, yeni, cift, e.KonumMs);
            if (oz.BantLogosu || (bant && A.LogoOnce))
                foreach (var (id,o) in K.Where(p => p.Key.StartsWith("oge:") && p.Value.Tip.Bantla))
                    if (!Aktif.ContainsKey(o.Alan) && o.Alanlar.Length == 0) Ver(new() { Id = id }, true);
            if (!bant) return;
            string kul = "kulakcik:" + (e.Kulakcik ?? k.Kulakcik ?? "");
            if (Aktif.TryGetValue("kulakcik", out var acik) && acik.Id != kul)
            {
                Al("kulakcik");
                if (K.ContainsKey(kul)) Bekle(A.KulakcikMs);
            }
            if (!Aktif.ContainsKey("kulakcik") && K.ContainsKey(kul)) Ver(new() { Id = kul }, true);
            foreach (var (id,o) in K.Where(p => p.Key.StartsWith("oge:")))
                if (!Aktif.ContainsKey(o.Alan) && (o.Tip.Bantla || e.Birlikte.ContainsKey(id)))
                    Ver(new() { Id = id, Deger = o.Yazilar.Length == 0 ? [] : [e.Birlikte.GetValueOrDefault(id,"")] }, true);
            return;
        }
        if (eski != null && eski.Id != e.Id) { Al(k.Alan); Bekle(A.KulakcikMs); }
        FonVer(e.Id.Split(':',2)[1]);
        Renklendir(oz);
        for (int i=0; i<v.Length; i++)
        {
            foreach (var ifade in oz.Temizle) v[i] = v[i].Replace(ifade, "").Trim();
            if (!string.IsNullOrWhiteSpace(v[i])) Yaz(k.Yazilar[i][1], v[i], k.Yazilar[i][2]);
        }
        foreach (var yol in t.Gorunur) Ac(yol,true);
        Bas(t.Giris);
        Aktif[k.Alan] = yeni with { Bitis = e.Oto && t.OtoAlSn > 0 ?
            simdi + liste.Sum(x => x.Ms) + t.OtoAlSn*1000L : null };
    }

    private void Guncelle(Olay e)
    {
        var k = K[e.Id];
        if (!Acik(e.Id)) throw new ArgumentException("Güncellenecek kart açık değil.");
        if (k.Sayfa != null || k.Satir != null || k.Alanlar.Length == 0 || e.Deger.Length != k.Alanlar.Length)
            throw new ArgumentException("Bu kart için yalnız veri güncellemesi kullanılamıyor.");
        Gerekenler(e.Id);
        var d = Aktif[k.Alan];
        var t = TipBul(d);
        var y = t.Sec(d.Yuva);
        var v = e.Deger;
        AlanKontrol(t,v);
        if (k.Yazilar.Length > 0)
        {
            for (int i=0; i<v.Length; i++)
            {
                foreach (var ifade in t.Oz.Temizle) v[i] = v[i].Replace(ifade,"").Trim();
                Yaz(k.Yazilar[i][1],v[i],k.Yazilar[i][2]);
            }
        }
        else
        {
            if (string.IsNullOrWhiteSpace(v[0])) throw new ArgumentException("Üst satır gerekli.");
            if (k.Alanlar.Contains("Alt satır") && y.Alt == null && !string.IsNullOrWhiteSpace(v[1]))
                throw new ArgumentException("Satır türünü değiştirmek için VER kullanın.");
            Yaz(y.Ust, v[0]);
            if (y.Alt != null)
            {
                Yaz(y.Alt, v[1]);
                if (t.Kural.AyiracGorunur(v[1]) is bool g) Ac(y.Ayirac,g);
            }
            if (t.Resim != null && v[^1].Length > 0) Yaz(t.Resim.Container, v[^1], "IMAGE");
        }
        foreach (var yol in t.Gorunur) Ac(yol,true);
        Aktif[k.Alan] = d with { Deger = v };
    }

    private void Kisayol(Olay e)
    {
        var x = A.Kestirmeler.FirstOrDefault(x => x.Metin == e.Id) ?? throw new ArgumentException("Kestirme yok.");
        string id = "oge:" + x.Oge;
        var alan = K[id].Alan;
        if (Kilitli(alan,A.KilitMs)) { Not = "Hızlı basış engellendi."; return; }
        if (Aktif.TryGetValue(alan,out var eski))
        {
            if (eski.Deger.FirstOrDefault() == x.Metin) { Al("bant"); Al(alan); return; }
            Al(alan); Bekle(A.KestirmeMs);
        }
        SeciliFon = x.Fon;
        if (Aktif.TryGetValue("bant", out var b)) FonVer("altbant",b.Kod);
        Ver(new() { Id = id, Deger = [x.Metin] },true);
        if (b == null && AnaBant is string bant && e.Deger.Length > 0 && !string.IsNullOrWhiteSpace(e.Deger[0]))
            Ver(new() { Id = bant, Deger = e.Deger },true);
    }

    private bool BaskaSahne(string kanal, string yol) => Aktif.Values.Any(d =>
        (d.Motor ?? "reji") == kanal && (K[d.Id].Sayfa?.Sahne ?? "") != yol);

    public List<Adim> Calistir(Olay e, long zaman)
    {
        liste.Clear(); toplu = false; simdi = zaman; Not = ""; motor = "reji"; sahne = "";
        foreach (var (alan,d) in Aktif.ToArray())
            if (d.Bitis <= simdi) Al(alan, ortuk: TipBul(d).Oz.Kendiliginden);
        if (e.Islem != "bekle" && simdi < mesgulSonu)
        {
            Not = $"Animasyon devam ediyor. {mesgulSonu - simdi} ms kaldı.";
            return liste;
        }
        if (e.Islem == "ver_guncelle") e.Islem = Acik(e.Id) ? "guncelle" : "ver";
        if (e.Islem is "ver" or "guncelle" or "al" or "kestirme" or "f7" or "alt")
        {
            var kart = e.Islem is "ver" or "guncelle" or "al" ? K[e.Id] : null;
            var sayfa = kart?.Sayfa;
            var kanal = sayfa == null ? "reji" : e.Islem == "al"
                ? Aktif.GetValueOrDefault(kart!.Alan)?.Motor ?? sayfa.Motor : e.Motor ?? sayfa.Motor;
            if (BaskaSahne(kanal, sayfa?.Sahne ?? ""))
            {
                Not = "Bu motorda başka bir sahne açık. Önce açık grafikleri alın.";
                return liste;
            }
        }
        if (e.Fon != null && P.Fon.Secenekler.Contains(e.Fon)) SeciliFon = e.Fon;
        switch (e.Islem)
        {
            case "bekle": break;
            case "kestirme": Kisayol(e); break;
            case "ver": Ver(e); break;
            case "guncelle": Guncelle(e); break;
            case "al":
                var k = K[e.Id];
                if (Kilitli(k.Alan,A.KilitMs)) { Not = "Hızlı basış engellendi."; break; }
                if (Aktif.TryGetValue(k.Alan,out var eski) && KestirmeAcik(eski)) Al("bant");
                if (eski == null && Zorla && A.Tum == null && e.Id.StartsWith("ozel:") && k.Tip.Oz.ZorlaAl)
                {
                    toplu = true;
                    foreach (var (id, kart) in K)
                        if (id.StartsWith("ozel:") && kart.Alan == k.Alan) Cikis(kart.Tip);
                    break;
                }
                Kapat(e.Id, k.Cift != null || k.Tip.Oz.ZorlaAl);
                break;
            case "f7":
                if (Kilitli("bant",A.KilitMs)) { Not = "Hızlı basış engellendi."; break; }
                Kapat("bant",true);
                foreach (var x in A.F7) Kapat(x,false);
                break;
            case "alt":
                if (Aktif.TryGetValue("bant",out var d) && d.Deger.Length > 1 && d.Deger[1].Length > 0 &&
                    (K[d.Id].AltCikis ?? TipBul(d).Oz.AltCikis) is string yol)
                {
                    Bas(yol);
                    Aktif["bant"] = d with { Deger = [d.Deger[0], ""], AltYuva = -1 };
                }
                else Not = "Doğrulanmış alt satır çıkışı veya açık çiftli bant yok.";
                break;
            case "tum":
                TumunuAl();
                break;
            default: throw new ArgumentException("İşlem tanınmadı.");
        }
        return liste;
    }
}
