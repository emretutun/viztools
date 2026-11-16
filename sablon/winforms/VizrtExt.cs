namespace __NS__
{
    /// <summary>
    /// VizScenes sabitleri ('$' ile baslayan tam yollar) icin komut yardimcilari.
    /// Vizrt.cs NTR Show'dan oldugu gibi kopyalandi; ona dokunmamak icin eklenti olarak duruyor.
    /// </summary>
    public static class VizrtExt
    {
        /// <summary>
        /// true: dir_in / dir_out kalibindaki sahne (Show Haber). Canli uygulamanin gonderdigi bicim kullanilir:
        ///  - adresleme katman uzerinden: RENDERER*MAIN_LAYER*TREE*$ad, RENDERER*MAIN_LAYER*STAGE*DIRECTOR*ad ($ yok)
        ///  - sahne yuklenince stage basa sarilir (STAGE SHOW 0.0)
        ///  - STAGE START sahne yuklendikten sonra BIR KEZ gonderilir (dongu animasyonlari bundan sonra doner)
        ///  - her animasyon basa sarilip devam ettirilir: DIRECTOR*x SHOW 0.0, DIRECTOR*x CONTINUE
        /// Yalnizca KatmanSahnesi (KJ sahnesi) icin gecerlidir; kelebek gibi baska sahneler SCENE*yol ile adreslenir.
        /// Not: RENDERER*MAIN_LAYER komutlari Artist duzenleme modunda reddedilir; Artist On Air olmalidir.
        /// </summary>
        public static bool GosterDevam { get; set; }

        /// <summary>
        /// DOKUM MODU (uygulama "/dokum cikti.txt" ile acilinca): null degilse uygulama hicbir engine'e baglanmaz;
        /// gonderilecek her komut aga degil bu listeye yazilir. viztools'un dogrula.py'si bununla "her buton ne
        /// gonderir" dokumunu cikarir ve onayli kopyayla karsilastirir.
        /// </summary>
        public static List<string>? Dokum { get; set; }
        public static string DokumDosyasi { get; set; } = "";

        /// <summary>Doluyken ayni director bir kez baslatilir (TUMUNU AL: ayni cikis iki kez gonderilmesin).</summary>
        public static HashSet<string>? TekSefer { get; set; }
        public static string KatmanSahnesi { get; set; } = "";
        private static bool stageBasladi;

        private static bool Katmanda(string scene) => GosterDevam && scene == KatmanSahnesi;
        private static string Kok(string scene) => Katmanda(scene) ? "RENDERER*MAIN_LAYER" : "SCENE*" + scene;

        /// <summary>Sahne ana katmana kondugunda: stage basa sarilir, STAGE START yeniden gerekecek.</summary>
        public static void KatmaniBasaSar(this Vizrt viz)
        {
            viz.Send("RENDERER*MAIN_LAYER*STAGE SHOW 0.0");
            stageBasladi = false;
        }

        /// <summary>SIFIRLA sonrasi: STAGE START bir sonraki animasyonda yeniden gonderilir.</summary>
        public static void StageSifirla() => stageBasladi = false;

        public static void SetTextPath(this Vizrt viz, string scene, string containerPath, string text)
            => viz.Send(Kok(scene) + "*TREE*" + containerPath + "*GEOM*TEXT SET " + text);

        public static void SetActivePath(this Vizrt viz, string scene, string containerPath, bool active)
            => viz.Send(Kok(scene) + "*TREE*" + containerPath + "*ACTIVE SET " + (active ? "1" : "0"));

        public static void SetImagePath(this Vizrt viz, string scene, string containerPath, string imagePath)
            => viz.Send(Kok(scene) + "*TREE*" + containerPath + "*IMAGE SET \"" + imagePath + "\"");

        /// <summary>Resim dosyasi (canli uygulamalardaki gibi tirnaksiz; dosya adinda bosluk olmamali).</summary>
        public static void SetImageFile(this Vizrt viz, string scene, string containerPath, string dosya)
            => viz.Send(Kok(scene) + "*TREE*" + containerPath + "*IMAGE SET " + dosya);

        public static void SetImageClipFile(this Vizrt viz, string scene, string containerPath, string dosya)
            => viz.Send(Kok(scene) + "*TREE*" + containerPath + "*FUNCTION*imageClip*imageLoadFileName SET " + dosya);

        /// <summary>Arka plan klibi (kelebek BG$softclip).</summary>
        public static void SetSoftClipFile(this Vizrt viz, string scene, string containerPath, string dosya)
            => viz.Send(Kok(scene) + "*TREE*" + containerPath + "*FUNCTION*SoftClip*clipFile SET " + dosya);

        public static void StartReverse(this Vizrt viz, string scene, string directorPath)
            => viz.Send("SCENE*" + scene + "*STAGE*DIRECTOR*" + directorPath + " START REVERSE");

        /// <summary>Director'u (tam yol, orn. "$KJ$TEK_KJ$IN") baslatir.</summary>
        public static void Start(this Vizrt viz, string scene, string directorPath)
        {
            if (TekSefer != null && !TekSefer.Add(directorPath)) return;
            if (!Katmanda(scene))
            {
                viz.Send("SCENE*" + scene + "*STAGE*DIRECTOR*" + directorPath + " START");
                return;
            }
            string d = "RENDERER*MAIN_LAYER*STAGE*DIRECTOR*" + directorPath.TrimStart('$');
            if (!stageBasladi)
            {
                viz.Send("RENDERER*MAIN_LAYER*STAGE START");
                stageBasladi = true;
            }
            viz.Send(d + " SHOW 0.0");
            viz.Send(d + " CONTINUE");
        }
    }
}
