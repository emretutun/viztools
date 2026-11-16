namespace __NS__
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();

            // DOKUM MODU: "<uygulama>.exe /dokum cikti.txt". Engine'e baglanmaz, hicbir komut gondermez; sabit bir senaryoyu
            // oynatip her butonun gonderecegi komutlari dosyaya yazar ve kapanir. Kullanicinin verisine dokunmamak icin
            // bos bir gecici klasorde calisir (kj_list.json, isimler.json, LOG oraya yazilir).
            string[] arg = Environment.GetCommandLineArgs();
            int d = Array.FindIndex(arg, a => a.Equals("/dokum", StringComparison.OrdinalIgnoreCase));
            if (d >= 0 && d + 1 < arg.Length)
            {
                VizrtExt.DokumDosyasi = Path.GetFullPath(arg[d + 1]);
                VizrtExt.Dokum = new List<string>();
                string gecici = Path.Combine(Path.GetTempPath(), "viztools_dokum_" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(gecici);
                Directory.SetCurrentDirectory(gecici);
                var pencere = new Main { ShowInTaskbar = false, Opacity = 0, StartPosition = FormStartPosition.Manual, Location = new Point(-32000, -32000) };
                Application.Run(pencere);
                try { Directory.SetCurrentDirectory(Path.GetTempPath()); Directory.Delete(gecici, true); } catch { }
                return;
            }

            // Tum veri/ayar dosyalari (scenes.txt, setting, IpList.txt, DenyIPlist.txt, kj_list.json, LOG)
            // exe yanindaki ShowData klasorunden okunur.
            string showData = Path.Combine(AppContext.BaseDirectory, "ShowData");
            Directory.CreateDirectory(showData);
            Directory.SetCurrentDirectory(showData);

            Application.Run(new Main());
        }
    }
}
