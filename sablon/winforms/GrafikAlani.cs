namespace __NS__
{
    public sealed partial class GrafikAlani : UserControl
    {
        public GrafikAlani()
        {
            InitializeComponent();
        }

        internal TextBox Deger => deger;

        internal void Hazirla(string ad, bool uzun, bool madde)
        {
            etiket.Text = ad;
            Tag = uzun;
            if (!uzun) return;
            Height += madde ? 22 : 132;
            deger.Multiline = true;
            deger.AcceptsReturn = true;
            deger.ScrollBars = ScrollBars.Vertical;
            deger.Height = Height - deger.Top - 4;
            deger.TextChanged += (_, _) => etiket.Text = $"{ad}   ·   {deger.TextLength} karakter";
        }
    }
}
