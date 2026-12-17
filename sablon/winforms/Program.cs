namespace __NS__;

internal static partial class Program
{
    internal static int Secili { get; private set; }
    internal static int Sonraki = -1;

    [STAThread]
    static int Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        int Bul(string s) => Array.FindIndex(args, a => a.Equals(s, StringComparison.OrdinalIgnoreCase));
        int d = Bul("/dokum"), p = Bul("/program");
        bool prova = Bul("/prova") >= 0;
        if (d >= 0 && (d + 1 >= args.Length || args[d+1].StartsWith('/'))) return 2;
        if (p >= 0)
        {
            if (p + 1 >= args.Length) return 2;
            Secili = Array.FindIndex(Liste, x => x.Ad.Equals(args[p+1], StringComparison.OrdinalIgnoreCase));
            if (Secili < 0) return 2;
        }
        string kok = Path.Combine(AppContext.BaseDirectory, "ShowData");
        string? gecici = null;
        if (d >= 0 || prova)
        {
            if (d >= 0) VizrtExt.DokumDosyasi = Path.GetFullPath(args[d+1]);
            VizrtExt.Dokum = new List<string>();
            gecici = Directory.CreateTempSubdirectory("viztools_prova_").FullName;
        }

        try
        {
            do
            {
                Sonraki = -1;
                var profil = Liste[Secili];
                string veri = gecici ?? kok;
                if (Liste.Length > 1) veri = Path.Combine(veri, "Programlar", profil.Kod);
                Directory.CreateDirectory(veri);
                Directory.SetCurrentDirectory(veri);
                if (Liste.Length > 1 && d < 0)
                {
                    foreach (string ad in new[] { "setting", "IpList.txt", "DenyIPlist.txt" })
                    {
                        string kaynak = Path.Combine(kok, ad);
                        if (!prova && File.Exists(kaynak) && !File.Exists(ad)) File.Copy(kaynak, ad);
                    }
                    File.WriteAllText("kj_list.ornek.json", profil.Ornek);
                }
                else if (prova && d < 0 && File.Exists(Path.Combine(kok, "kj_list.ornek.json")))
                    File.Copy(Path.Combine(kok, "kj_list.ornek.json"), "kj_list.ornek.json", true);

                using var pencere = new Main();
                if (d >= 0)
                {
                    pencere.ShowInTaskbar = false;
                    pencere.Opacity = 0;
                    pencere.StartPosition = FormStartPosition.Manual;
                    pencere.Location = new Point(-32000, -32000);
                }
                Application.Run(pencere);
                if (Sonraki < 0) break;
                GrafikSayfasi.KatmandakiSahne = null;
                VizrtExt.StageSifirla();
                VizrtExt.TekSefer = null;
                Secili = Sonraki;
                VizrtExt.Dokum?.Clear();
            } while (true);
            return 0;
        }
        finally
        {
            Directory.SetCurrentDirectory(AppContext.BaseDirectory);
            if (gecici != null)
                try { Directory.Delete(gecici, true); } catch (IOException) { }
        }
    }
}
