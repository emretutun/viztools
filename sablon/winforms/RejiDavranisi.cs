namespace __NS__
{
    // Form, Engine ve sahne adlarından bağımsız kararlar. Sürelerin birimi milisaniye.
    public sealed record RejiDavranisi(string Profil)
    {
        public bool YuvaDondur { get; init; } = true;
        public bool TekrariAtla { get; init; } = true;
        public bool BosAlttaTekli { get; init; } = true;
        public bool AyiraciYonet { get; init; } = true;
        public bool ListeIlerlet { get; init; } = true;
        public int TiklamaMs { get; init; } = 600;
        public int? GecisMs { get; init; }
        public int YenilemeMs { get; init; } = 600;
        public int ResimMs { get; init; } = 250;
        public int SatirMs { get; init; } = 1000;

        public bool TekliyeDon(bool bant, bool cift, string alt) =>
            BosAlttaTekli && bant && cift && string.IsNullOrWhiteSpace(alt);

        public bool AyniIcerik(string ust, string alt, string? resim,
                                string eskiUst, string eskiAlt, string? eskiResim) =>
            TekrariAtla && ust == eskiUst && alt == eskiAlt && resim == eskiResim;

        public int SonrakiYuva(int onceki, int ekYuvaSayisi) =>
            YuvaDondur && onceki >= 0 && ekYuvaSayisi > 0 ? (onceki + 1) % (ekYuvaSayisi + 1) : 0;

        public bool? AyiracGorunur(string alt) =>
            AyiraciYonet ? !string.IsNullOrWhiteSpace(alt) : null;

        // null: çıkış komutu yok. Sıfır: çıkış gönder, beklemeden gir.
        public int? CikisBeklemesi(bool bant, bool ayniTur, bool ortakCikis, int ekYuvaSayisi, bool degisimVar)
        {
            if (!ayniTur)
                return ortakCikis ? null : GecisMs ?? (bant ? 700 : 400);
            if (bant || degisimVar || (YuvaDondur && ekYuvaSayisi > 0))
                return null;
            return YenilemeMs;
        }
    }
}
