namespace __NS__
{
    /// <summary>Grafigin bir yazi alani: container yolu ve sahnedeki ornek metni.</summary>
    public sealed record GrafikAlan(string Ad, string Yol, string Ornek);

    /// <summary>
    /// Sahnedeki bir grafik: giris + cikis director'u ve yazi alanlari. Girisi olmayan grup sahnenin tamamidir:
    /// VER sahneyi katmana koyup animasyonu bastan oynatir, AL katmani bosaltir.
    /// </summary>
    public sealed record GrafikGrup(string Ad, string Etiket, string? Giris, string? Cikis, IReadOnlyList<GrafikAlan> Alanlar)
    {
        public string Bolum { get; init; } = "";
        public string Ortak { get; init; } = Ad;
        public string[] Sayfalar { get; init; } = [];
        public GrafikAlan[] Resimler { get; init; } = [];
        public override string ToString() => Etiket;
    }

    /// <summary>Genel grafik sahnesi (tam ekran grafikler, skorbord, canli mac ...). Klasor: GRAFIK penceresindeki sekme adi.</summary>
    public sealed record GrafikSahne(string Anahtar, string Etiket, string Sahne, string Klasor, IReadOnlyList<GrafikGrup> Gruplar)
    {
        /// <summary>Sahnenin onizleme resmi (uygulama klasorune gore yol: ShowData\onizleme\...); yoksa null.</summary>
        public string? Resim { get; init; }
        public override string ToString() => Etiket;
    }

    /// <summary>Sahneye ait veriler GrafikTipleri.Sahne.cs'tedir (uretici yazar): Tumu, Katman.</summary>
    public static partial class GrafikTipleri
    {
        /// <summary>Katman adi: "MAIN" ya da "BACK" -> RENDERER*MAIN_LAYER / MAIN_SCENE.</summary>
        public static string KatmanAdi => string.Equals(Katman, "BACK", StringComparison.OrdinalIgnoreCase) ? "BACK" : "MAIN";
    }
}
