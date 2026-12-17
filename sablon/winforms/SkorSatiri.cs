namespace __NS__
{
    public sealed partial class SkorSatiri : UserControl
    {
        public SkorSatiri()
        {
            InitializeComponent();
        }

        internal TextBox Deger => deger;

        internal void Hazirla(string ad, bool sayisal)
        {
            etiket.Text = ad;
            artir.Visible = azalt.Visible = sayisal;
            if (!sayisal) deger.Width = artir.Right - deger.Left;
            artir.Click += (_, _) => Degistir(1);
            azalt.Click += (_, _) => Degistir(-1);
        }

        private void Degistir(int fark)
        {
            if (int.TryParse(deger.Text, out int sayi))
                deger.Text = Math.Clamp((long)sayi + fark, 0, 999).ToString();
        }
    }
}
