using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace __NS__;

// Tek kullanıcı işlemi boyunca aynı bağlantı. Hiçbir yazım otomatik tekrarlanmaz.
internal sealed class GecisKatmani : IDisposable
{
    private const string Kat = "RENDERER*MAIN_LAYER";
    private const string Dir = "STAGE*DIRECTOR*";
    private readonly TcpClient istemci = new();
    private readonly string sahne;
    private readonly List<string>? dokum;
    private readonly Func<int,Task> bekle;
    private readonly Func<string[],Task<string[]>>? taklit;
    private int sira;
    private string? nesne;
    private bool ilk;
    private string? yayin;
    private bool bos;
    public bool Bosaltildi { get; private set; }
    public GecisKatmani(string yol, List<string>? kayit, Func<int,Task> gecikme, bool bosKatman,
                         Func<string[],Task<string[]>>? test = null)
    {
        sahne = yol; dokum = kayit; bekle = gecikme; bos = bosKatman; taklit = test;
    }
    public void Dispose() => istemci.Dispose();

    private async Task<string[]> Paket(params string[] komut)
    {
        if (komut.Any(x => x.IndexOfAny(['\0','\r','\n']) >= 0))
            throw new InvalidDataException("Tek satırlık katman komutu gerekli.");
        if (dokum != null)
        {
            dokum.AddRange(komut);
            return komut.Select(x => x == Kat+" GET_OBJECT" ? (bos ? "" : sahne)
                : x == "MAIN_SCENE*LOCATION_PATH GET" ? sahne : x == "IS_ON_AIR GET" ? "0" : "").ToArray();
        }
        if (taklit != null) return await taklit(komut);
        using var sure = new CancellationTokenSource(TimeSpan.FromSeconds(4));
        var ct = sure.Token;
        if (sira == 0)
            await istemci.ConnectAsync(IPAddress.Loopback, 6100, ct);
        var ag = istemci.GetStream();
        var ilkNo = sira + 1;
        var paket = new StringBuilder();
        foreach (var x in komut) paket.Append(++sira).Append(' ').Append(x).Append('\0');
        await ag.WriteAsync(Encoding.UTF8.GetBytes(paket.ToString()),ct);
        var sonuc = new List<string>();
        var buf = new byte[8192];
        using var satir = new MemoryStream();
        while (sonuc.Count < komut.Length)
        {
            int n = await ag.ReadAsync(buf,ct);
            if (n == 0) throw new IOException("Engine bağlantısı kesildi.");
            for (int i=0; i<n; i++)
            {
                if (satir.Length > 1048576) throw new IOException("Beklenmeyen yanıt uzunluğu.");
                if (buf[i] != 0) { satir.WriteByte(buf[i]); continue; }
                var cevap = Encoding.UTF8.GetString(satir.ToArray()).Trim().Split(' ',2);
                satir.SetLength(0);
                if (sonuc.Count >= komut.Length || cevap[0] != (ilkNo + sonuc.Count).ToString(CultureInfo.InvariantCulture))
                    throw new IOException("Engine yanıt sırası bozuldu.");
                var deger = cevap.Length > 1 ? cevap[1].Trim() : "";
                if (deger.StartsWith("ERR",StringComparison.OrdinalIgnoreCase) ||
                    deger.StartsWith("FAIL",StringComparison.OrdinalIgnoreCase))
                {
                    if (!komut[sonuc.Count].EndsWith("*END_TIME GET")) throw new IOException(deger);
                    deger = "";
                }
                sonuc.Add(deger);
            }
        }
        if (satir.Length != 0) throw new IOException("Eksik Engine yanıtı.");
        return sonuc.ToArray();
    }

    private async Task Kontrol(string? okunan = null)
    {
        string[] r = okunan == null ? await Paket(Kat+" GET_OBJECT", "MAIN_SCENE*LOCATION_PATH GET","IS_ON_AIR GET")
            : [okunan, .. await Paket("MAIN_SCENE*LOCATION_PATH GET","IS_ON_AIR GET")];
        string yol = r[1].StartsWith("SCENE*") ? r[1][6..] : r[1];
        if (string.IsNullOrWhiteSpace(r[0]) || (nesne != null && nesne != r[0]) ||
            !string.Equals(yol.Trim('/'),sahne.Trim('/'),StringComparison.OrdinalIgnoreCase) ||
            r[2] is not ("0" or "1") || (yayin != null && yayin != r[2]))
            throw new IOException("Katman, sahne yolu veya ON AIR durumu değişti.");
        nesne = r[0]; yayin = r[2];
    }
    private static int? Ms(string s) =>
        decimal.TryParse(s.TrimEnd('.'), NumberStyles.Float,CultureInfo.InvariantCulture,out var sn)
            && sn >= 0 && sn <= 60 ? (int)Math.Ceiling(sn * 1000) : null;

    public async Task Hazirla(RejiMotoru eski, RejiMotoru.Olay e, List<RejiMotoru.Adim> onizleme)
    {
        var oku = await Paket(Kat+" GET_OBJECT");
        ilk = eski.Aktif.Count == 0 && e.Islem == "ver";
        if (oku[0] is "" or "#0" or "0" or "-1")
        {
            if (!ilk) throw new IOException("Beklenen sahne açık değil.");
            await Paket("SCENE*" + sahne + " LOAD");
            await Paket(Kat+" SET_OBJECT SCENE*" + sahne);
            bos = false;
        }
        else nesne = oku[0];
        await Kontrol(nesne);
        string Ad(string yol) => eski.P.Oynatma == "goster_devam" ? yol.TrimStart('$') : yol;
        var yollar = onizleme.Where(a => a.Komut.StartsWith(Dir))
            .Select(a => a.Komut[Dir.Length..].Split(' ')[0]).Distinct().ToArray();
        if (yollar.Length > 0)
        {
            var sureler = await Paket(yollar.Select(y => $"{Kat}*{Dir}{Ad(y)}*END_TIME GET").ToArray());
            for (int i=0; i<yollar.Length; i++)
                if (Ms(sureler[i]) is int sure) eski.Olculen[yollar[i]] = sure;
        }
        if (eski.GeriYolu(e) is string geri)
        {
            string cevap = (await Paket($"{Kat}*{Dir}{Ad(geri)}*TIME GET"))[0];
            e.KonumMs = Ms(cevap) ?? (dokum != null ? 0 : throw new IOException("INTRA konumu okunamadı."));
        }
    }

    public async Task Gonder(RejiMotoru aday, List<RejiMotoru.Adim> adimlar)
    {
        var paket = new List<string>();
        bool basla = ilk && aday.P.Akis.SahneSifirla;
        async Task GonderPaket()
        {
            if (paket.Count == 0) return;
            await Kontrol();
            await Paket(paket.ToArray());
            paket.Clear();
        }
        if (basla) paket.Add(Kat+"*STAGE SHOW 0.0");
        foreach (var a in adimlar)
        {
            if (a.Ms > 0) { await GonderPaket(); await bekle(a.Ms); continue; }
            string cmd = a.Komut;
            if (cmd.StartsWith(Dir))
            {
                if (basla) { paket.Add(Kat+"*STAGE START"); basla = false; }
                if (aday.P.Oynatma == "goster_devam")
                {
                    cmd = Dir + cmd[Dir.Length..].TrimStart('$');
                    if (cmd.EndsWith(" START"))
                    {
                        paket.Add(Kat+"*"+cmd[..^6]+" SHOW 0.0");
                        cmd = cmd[..^6]+" CONTINUE";
                    }
                }
            }
            paket.Add(Kat+"*"+cmd);
        }
        await GonderPaket();
        if (aday.Aktif.Count == 0 && aday.P.Akis.SonGrafikteBosalt && adimlar.Any(a => a.Komut.StartsWith(Dir)))
        {
            int ms = adimlar.Where(a => a.Komut.StartsWith(Dir)).Select(a =>
                aday.Sure(a.Komut[Dir.Length..].Split(' ')[0])).DefaultIfEmpty().Max();
            if (ms > 0) await bekle(Math.Min(ms,5000));
            await Kontrol();
            await Paket(Kat+"*STAGE STOP");
            await Paket(Kat+" SET_OBJECT");
            Bosaltildi = true;
        }
    }
}
