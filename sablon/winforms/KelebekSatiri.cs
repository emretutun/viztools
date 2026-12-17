namespace __NS__
{
    public sealed partial class KelebekSatiri : UserControl
    {
        public KelebekSatiri()
        {
            InitializeComponent();
        }

        internal ComboBox Isim => isim;
        internal TextBox Titr => titr;

        internal void Hazirla(int no)
        {
            sira.Text = no + ".";
            isim.AccessibleName = $"{no}. pencere ismi";
            sil.Click += (_, _) => { isim.Text = ""; titr.Clear(); };
        }
    }
}
