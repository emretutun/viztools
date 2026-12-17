namespace __NS__
{
    /// <summary>
    /// GRAFIK penceresi: ana penceredeki GRAFIK butonuyla acilir, ikinci motorda (GRAFIK-1) calisir.
    /// Sekmeler sahnelerin Graphic Hub klasorlerine goredir: KELEBEK (kelebek sahneleri varsa) ve her grafik klasoru
    /// icin bir sekme (GRAFIKLER, CANLI MAC YAYIN ...). Yalnizca uygulamada tanimli olanlar gorunur.
    /// Gorunum canli reji uygulamalarindaki Grafik penceresinden alindi: kalin yazi, yesil baslik seritli kartlar,
    /// cizgisiz zebra listeler, VER yesil / yayindayken kirmizi, AL gumus, SIFIRLA sari, pencere odaktayken kirmizi cerceve.
    /// Bu pencere KJ motoruna dokunmaz.
    /// </summary>
    public sealed partial class GrafikForm : Form
    {
        internal static readonly Font Yazi = new("Microsoft Sans Serif", 9.75F, FontStyle.Bold);
        internal static readonly Font Buyuk = new("Microsoft Sans Serif", 12F, FontStyle.Bold);

        private readonly System.Windows.Forms.Timer saat = new() { Interval = 1000 };
        private readonly Vizrt viz = null!;
        private readonly KelebekForm? kelebek;
        private readonly List<GrafikSayfasi> sayfalar = new();

        public GrafikForm()
        {
            InitializeComponent();
        }

        public GrafikForm(Vizrt grafikMotoru, Action<string, string> logla) : this()
        {
            viz = grafikMotoru;
            var cerceve = new[] { kenar0, kenar1, kenar2, kenar3 };
            var adlar = new List<string>();
            if (KelebekTipleri.Tumu.Count > 0) adlar.Add("Kelebek");
            adlar.AddRange(GrafikTipleri.Tumu.Select(g => g.Klasor).Distinct());
            var kisayollar = KelebekTipleri.Tumu.Select(k => k.Bolum).Where(b => b.Length > 0).Except(adlar).ToList();
            sekmeler.DrawMode = TabDrawMode.OwnerDrawFixed;
            sekmeler.DrawItem += SekmeCiz;

            if (KelebekTipleri.Tumu.Count > 0)
            {
                kelebek = new KelebekForm(grafikMotoru, logla) { TopLevel = false, FormBorderStyle = FormBorderStyle.None, Dock = DockStyle.Fill };
                var sayfa = new TabPage("Kelebek") { Size = kelebek.Size, BackColor = kelebek.BackColor, AutoScroll = true, Tag = "" };
                sayfa.Controls.Add(kelebek);
                sekmeler.TabPages.Add(sayfa);
                kelebek.Show();
            }
            // klasor sirasi: uygulamadaki (kumanda.json) sirayla
            foreach (var klasor in GrafikTipleri.Tumu.Select(g => g.Klasor).Distinct().ToList())
            {
                var s = new GrafikSayfasi(grafikMotoru, logla, GrafikTipleri.Tumu.Where(g => g.Klasor == klasor).ToList(), sayfalar) { Dock = DockStyle.Fill };
                // Küçük varsayılan TabPage boyutu sağa sabitlenen kontrolleri kaydırmasın.
                var sayfa = new TabPage(klasor) { Size = s.Size, UseVisualStyleBackColor = true };
                sayfa.Controls.Add(s);
                sekmeler.TabPages.Add(sayfa);
                sayfalar.Add(s);
            }

            if (kelebek != null && kisayollar.Count > 0)
            {
                // Kısayollar aynı formu kullanır. Yayın durumu ve girilen veriler ortaktır.
                foreach (string bolum in kisayollar)
                    sekmeler.TabPages.Add(new TabPage(bolum) { Size = kelebek.Size, BackColor = kelebek.BackColor, AutoScroll = true, Tag = bolum });
                sekmeler.SelectedIndexChanged += (_, _) =>
                {
                    if (sekmeler.SelectedTab is not { Tag: string bolum } hedef) return;
                    hedef.Controls.Add(kelebek);
                    kelebek.Filtrele(bolum);
                };
            }
            if (GrafikTipleri.Tumu.Count>0) sekmeler.SelectedIndex = kelebek!=null ? 1 : 0;
            lblMotor.BringToFront();
            Activated += (s, e) => { foreach (var p in cerceve) p.BackColor = Color.FromArgb(23,45,64); };
            Deactivate += (s, e) => { foreach (var p in cerceve) p.BackColor = Color.Gray; };
            saat.Tick += (s, e) => MotorDurumu();
            saat.Start();
            Disposed += (_, _) => saat.Dispose();
            MotorDurumu();

            FormClosing += (s, e) =>
            {
                Kaydet();
                if (VizrtExt.Dokum == null && e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; Hide(); }   // yayindaki grafigin durumu kaybolmasin
            };
        }

        private void MotorDurumu()
        {
            bool bagli = viz != null && viz.isConnected;
            if(VizrtExt.Dokum!=null) { lblMotor.Text="PROVA"; lblMotor.BackColor=Color.DarkSlateBlue; return; }
            lblMotor.BackColor = bagli ? Color.LimeGreen : Color.Maroon;
            lblMotor.ForeColor = bagli ? Color.Black : Color.White;
        }

        /// <summary>Secili sekme beyaz / siyah, digerleri acik gri / koyu gri, ince gri cerceve.</summary>
        private void SekmeCiz(object? sender, DrawItemEventArgs e)
        {
            bool secili = e.Index == sekmeler.SelectedIndex;
            var r = sekmeler.GetTabRect(e.Index);
            using (var zemin = new SolidBrush(secili ? Color.White : Color.LightGray)) e.Graphics.FillRectangle(zemin, r);
            e.Graphics.DrawRectangle(Pens.Gray, r.X, r.Y, r.Width - 1, r.Height - 1);
            TextRenderer.DrawText(e.Graphics, sekmeler.TabPages[e.Index].Text, Buyuk, r, secili ? Color.Black : Color.DimGray,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        public void Kaydet()
        {
            kelebek?.Kaydet();
            foreach (var s in sayfalar) s.Kaydet();
        }

        /// <summary>Ana penceredeki GRAFIK-1 SIFIRLA sonrasi: komut gondermeden durumu temizler.</summary>
        public void DurumuSifirla()
        {
            kelebek?.DurumuSifirla();
            GrafikSayfasi.KatmandakiSahne = null;
            foreach (var s in sayfalar) s.DurumuSifirla();
        }

        /// <summary>Dokum senaryosu: her sahnenin ilk grafiklerini verip alir.</summary>
        public async Task DokumAsync(Action<string> baslik)
        {
            foreach (var s in sayfalar) await s.DokumAsync(baslik);
            if (kelebek != null) await kelebek.DokumAsync(baslik);
        }

        /// <summary>Dokum modu: pencerenin her sekmesinin goruntusunu PNG olarak yazar (ekranda gosterilmez, hicbir yere baglanmaz).</summary>
        public void GoruntuleriYaz(string onEk)
        {
            StartPosition = FormStartPosition.Manual;
            Location = new Point(-32000, -32000);
            ShowInTaskbar = false;
            Show();
            for (int i = 0; i < sekmeler.TabPages.Count; i++)
            {
                sekmeler.SelectedIndex = i;
                Application.DoEvents();
                using var bmp = new Bitmap(Width, Height);
                DrawToBitmap(bmp, new Rectangle(0, 0, Width, Height));
                bmp.Save(onEk + ".grafik-" + (i + 1) + ".png", System.Drawing.Imaging.ImageFormat.Png);
            }
            Hide();
        }
    }

}
