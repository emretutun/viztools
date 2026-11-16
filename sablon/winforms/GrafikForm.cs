using System.Text.Json;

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
    public sealed class GrafikForm : Form
    {
        internal static readonly Font Yazi = new("Microsoft Sans Serif", 9.75F, FontStyle.Bold);
        internal static readonly Font Buyuk = new("Microsoft Sans Serif", 12F, FontStyle.Bold);

        private readonly TabControl sekmeler = new() { Font = Buyuk, DrawMode = TabDrawMode.OwnerDrawFixed, SizeMode = TabSizeMode.Fixed, Padding = new Point(14, 5) };
        private readonly Panel[] cerceve = { new(), new(), new(), new() };
        private readonly Label lblMotor = new() { Text = "GR-1", TextAlign = ContentAlignment.MiddleCenter, ForeColor = Color.White, BackColor = Color.Maroon, Font = new Font("Microsoft Sans Serif", 9F, FontStyle.Bold), Size = new Size(58, 26) };
        private readonly System.Windows.Forms.Timer saat = new() { Interval = 1000 };
        private readonly Vizrt viz;
        private readonly KelebekForm? kelebek;
        private readonly List<GrafikSayfasi> sayfalar = new();

        public GrafikForm(Vizrt grafikMotoru, Action<string, string> logla)
        {
            viz = grafikMotoru;
            Text = "Grafik";
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(1500, 760);
            MinimumSize = new Size(1100, 600);
            BackColor = SystemColors.Control;

            var adlar = new List<string>();
            if (KelebekTipleri.Tumu.Count > 0) adlar.Add("Kelebek");
            adlar.AddRange(GrafikTipleri.Tumu.Select(g => g.Klasor).Distinct());
            int genislik = adlar.Count == 0 ? 160 : adlar.Max(a => TextRenderer.MeasureText(a, Buyuk).Width) + 34;
            sekmeler.ItemSize = new Size(Math.Max(130, genislik), 30);
            sekmeler.DrawItem += SekmeCiz;
            Controls.Add(sekmeler);

            if (KelebekTipleri.Tumu.Count > 0)
            {
                kelebek = new KelebekForm(grafikMotoru, logla) { TopLevel = false, FormBorderStyle = FormBorderStyle.None, Dock = DockStyle.Fill };
                var sayfa = new TabPage("Kelebek") { BackColor = kelebek.BackColor, AutoScroll = true };
                sayfa.Controls.Add(kelebek);
                sekmeler.TabPages.Add(sayfa);
                kelebek.Show();
            }
            // klasor sirasi: uygulamadaki (kumanda.json) sirayla
            foreach (var klasor in GrafikTipleri.Tumu.Select(g => g.Klasor).Distinct().ToList())
            {
                var s = new GrafikSayfasi(grafikMotoru, logla, GrafikTipleri.Tumu.Where(g => g.Klasor == klasor).ToList(), sayfalar) { Dock = DockStyle.Fill };
                var sayfa = new TabPage(klasor) { UseVisualStyleBackColor = true };
                sayfa.Controls.Add(s);
                sekmeler.TabPages.Add(sayfa);
                sayfalar.Add(s);
            }

            foreach (var p in cerceve) { p.BackColor = Color.Red; Controls.Add(p); p.BringToFront(); }
            Controls.Add(lblMotor);
            lblMotor.BringToFront();
            Resize += (s, e) => Yerles();
            Activated += (s, e) => { foreach (var p in cerceve) p.BackColor = Color.Red; };
            Deactivate += (s, e) => { foreach (var p in cerceve) p.BackColor = Color.Gray; };
            saat.Tick += (s, e) => MotorDurumu();
            saat.Start();
            Yerles();
            MotorDurumu();

            FormClosing += (s, e) =>
            {
                Kaydet();
                if (e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; Hide(); }   // yayindaki grafigin durumu kaybolmasin
            };
        }

        /// <summary>Pencere odaktayken kirmizi, degilken gri 5 px cerceve; sekmeler cercevenin icinde.</summary>
        private void Yerles()
        {
            int w = ClientSize.Width, h = ClientSize.Height;
            cerceve[0].SetBounds(0, 0, w, 5);
            cerceve[1].SetBounds(0, h - 5, w, 5);
            cerceve[2].SetBounds(0, 0, 5, h);
            cerceve[3].SetBounds(w - 5, 0, 5, h);
            sekmeler.SetBounds(7, 10, w - 14, h - 17);
            lblMotor.Location = new Point(w - 5 - 8 - lblMotor.Width, 11);
        }

        private void MotorDurumu()
        {
            bool bagli = viz != null && viz.isConnected;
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

    /// <summary>
    /// Bir klasorun sayfasi. Solda sahneler ve sahnenin grafikleri (zebra liste), ortada secili grafigin yazi alanlari
    /// (etiket + kutu), sagda sahnenin onizleme resmi, yayin durumu ve VER / AL / GUNCELLE / SIFIRLA.
    /// </summary>
    public sealed class GrafikSayfasi : UserControl
    {
        private const int GirisBeklemeMs = 300;      // sahne katmana konduktan sonra giris oncesi
        private const int DegisimBeklemeMs = 500;    // ayni katmanda baska grafik alindiktan sonra
        private const int TiklamaEngeliMs = 800;
        private const string VeriDosyasi = "grafik_data.json";
        private static readonly Color YayinZemin = Color.Red, YayinYazi = Color.White, HazirZemin = Color.LimeGreen, HazirYazi = Color.Black;

        /// <summary>GRAFIK-1 motorunda grafik katmaninda duran sahne (butun sayfalar icin ortak).</summary>
        public static string? KatmandakiSahne;

        private readonly Vizrt viz;
        private readonly Action<string, string> log;
        private readonly List<GrafikSayfasi> kardesler;
        private readonly List<GrafikSahne> sahneler;

        private readonly Label basSahne = Serit("SAHNELER"), basGrafik = Serit("GRAFİKLER"), basYazi = Serit("YAZILAR"), basOnizleme = Serit("ÖNİZLEME");
        private readonly DataGridView dgvSahne = Liste(), dgvGrafik = Liste();
        private readonly Panel pnlYazi = new() { BorderStyle = BorderStyle.FixedSingle, BackColor = Color.White, AutoScroll = true };
        private readonly Panel pnlResim = new() { BorderStyle = BorderStyle.FixedSingle, BackColor = Color.MistyRose };
        private readonly PictureBox resim = new() { SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.Black, Dock = DockStyle.Fill };
        private readonly Label lblYayinBas = new() { Text = "YAYINDAKİ:", Font = GrafikForm.Yazi, AutoSize = true };
        private readonly Label lblYayin = new() { Text = "-", Font = new Font("Microsoft Sans Serif", 14.25F, FontStyle.Bold), ForeColor = Color.FromArgb(192, 0, 0), BackColor = Color.Yellow, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };
        private readonly Label lblBilgi = new() { Font = new Font("Microsoft Sans Serif", 8.25F), ForeColor = Color.DimGray, AutoEllipsis = true };
        private readonly Button btnVer = Dugme("VER", Color.LimeGreen), btnAl = Dugme("AL", Color.Silver), btnGuncelle = Dugme("GÜNCELLE", Color.LimeGreen),
            btnOrnek = Dugme("SAHNEDEKİ YAZILAR", Color.Silver), btnSifirla = Dugme("SIFIRLA", Color.Yellow);
        private readonly List<(GrafikAlan Alan, TextBox Kutu)> kutular = new();

        private GrafikSahne? seciliSahne;
        private GrafikGrup? seciliGrup;
        private (GrafikSahne Sahne, GrafikGrup Grup)? yayinda;
        private bool mesgul, dolduruluyor;
        private DateTime sonTik = DateTime.MinValue;
        private Dictionary<string, string> veriler = new();   // "sahne|grup|alan" -> deger

        public GrafikSayfasi(Vizrt grafikMotoru, Action<string, string> logla, List<GrafikSahne> sahneListesi, List<GrafikSayfasi> butunSayfalar)
        {
            viz = grafikMotoru;
            log = logla;
            kardesler = butunSayfalar;
            sahneler = sahneListesi;
            BackColor = Color.White;
            Size = new Size(1480, 700);   // yerlesim Yerles() ile hesaplanir

            btnVer.Font = btnAl.Font = new Font("Candara", 14F, FontStyle.Bold);
            btnOrnek.Font = new Font("Microsoft Sans Serif", 8.25F, FontStyle.Bold);
            btnSifirla.Font = new Font("Microsoft Sans Serif", 8.25F, FontStyle.Bold);
            btnVer.Click += async (s, e) => await VerAsync();
            btnAl.Click += (s, e) => Al("AL");
            btnGuncelle.Click += (s, e) => Guncelle();
            btnOrnek.Click += (s, e) => OrnekleriYukle();
            btnSifirla.Click += (s, e) => Sifirla();
            pnlResim.Controls.Add(resim);

            dgvSahne.SelectionChanged += (s, e) => { if (!dolduruluyor) SahneSec(dgvSahne.CurrentRow?.Tag as GrafikSahne); };
            dgvGrafik.SelectionChanged += (s, e) => { if (!dolduruluyor) GrupSec(dgvGrafik.CurrentRow?.Tag as GrafikGrup); };

            Controls.AddRange(new Control[] { basSahne, dgvSahne, basGrafik, dgvGrafik, basYazi, pnlYazi, basOnizleme, pnlResim,
                lblYayinBas, lblYayin, lblBilgi, btnVer, btnAl, btnGuncelle, btnOrnek, btnSifirla });

            VerileriOku();
            dolduruluyor = true;
            foreach (var s in sahneler) dgvSahne.Rows[dgvSahne.Rows.Add(s.Etiket)].Tag = s;
            dolduruluyor = false;
            Resize += (s, e) => Yerles();
            SahneSec(sahneler.FirstOrDefault());
            Yerles();
        }

        // ------------------------------------------------------------------ gorunum parcalari
        /// <summary>Kart basligi: 24 px yesil serit, beyaz kalin yazi (canli uygulamalardaki bolum basligi).</summary>
        private static Label Serit(string metin) => new()
        {
            Text = metin, BackColor = Color.SeaGreen, ForeColor = Color.White, Font = GrafikForm.Yazi,
            TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(3, 0, 0, 0), AutoEllipsis = true,
        };

        /// <summary>Tek sutunlu secim listesi: basliksiz, cizgisiz, zebra (AliceBlue / LightYellow), 12 kalin.</summary>
        private static DataGridView Liste()
        {
            var g = new DataGridView
            {
                ColumnHeadersVisible = false, RowHeadersVisible = false, CellBorderStyle = DataGridViewCellBorderStyle.None,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false, ReadOnly = true,
                AllowUserToAddRows = false, AllowUserToDeleteRows = false, AllowUserToResizeRows = false,
                ScrollBars = ScrollBars.Vertical, BackgroundColor = Color.AliceBlue, BorderStyle = BorderStyle.FixedSingle,
                Font = GrafikForm.Buyuk,
            };
            g.RowTemplate.Height = 30;
            g.RowsDefaultCellStyle.BackColor = Color.AliceBlue;
            g.AlternatingRowsDefaultCellStyle.BackColor = Color.LightYellow;
            g.Columns.Add(new DataGridViewTextBoxColumn { AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });
            return g;
        }

        private static Button Dugme(string metin, Color renk) => new()
        {
            Text = metin, BackColor = renk, ForeColor = Color.Black, FlatStyle = FlatStyle.Flat, Font = GrafikForm.Buyuk, UseVisualStyleBackColor = false,
        };

        /// <summary>Sol: sahneler + grafikler (300). Sag: onizleme, yayin durumu, butonlar (384). Orta: yazilar.</summary>
        private void Yerles()
        {
            const int k = 6, sol = 300, sag = 384, serit = 24;
            int w = Math.Max(900, ClientSize.Width), h = Math.Max(420, ClientSize.Height);
            int y = k;
            bool cokSahne = sahneler.Count > 1;
            basSahne.Visible = dgvSahne.Visible = cokSahne;
            if (cokSahne)
            {
                int sh = Math.Min(sahneler.Count * 30 + 3, 153);
                basSahne.SetBounds(k, y, sol, serit);
                dgvSahne.SetBounds(k, y + serit, sol, sh);
                y += serit + sh + k;
            }
            basGrafik.SetBounds(k, y, sol, serit);
            dgvGrafik.SetBounds(k, y + serit, sol, h - y - serit - k);

            int sx = w - sag - k;                       // sag sutun
            bool resimVar = resim.Image != null;
            int ry = k;
            basOnizleme.Visible = pnlResim.Visible = resimVar;
            if (resimVar)
            {
                basOnizleme.SetBounds(sx, ry, sag, serit);
                pnlResim.SetBounds(sx, ry + serit, sag, sag * 9 / 16);
                ry += serit + sag * 9 / 16 + k + 2;
            }
            lblYayinBas.Location = new Point(sx, ry + 2);
            lblYayin.SetBounds(sx, ry + 22, sag, 32);
            ry += 62;
            int yari = (sag - k) / 2;
            btnVer.SetBounds(sx, ry, yari, 46);
            btnAl.SetBounds(sx + yari + k, ry, yari, 46);
            btnGuncelle.SetBounds(sx, ry + 52, yari, 34);
            btnOrnek.SetBounds(sx + yari + k, ry + 52, yari, 34);
            btnSifirla.SetBounds(sx + yari + k, ry + 100, yari, 26);
            lblBilgi.SetBounds(sx, ry + 134, sag, 34);

            int ox = k + sol + k;                       // orta sutun
            basYazi.SetBounds(ox, k, sx - ox - k, serit);
            pnlYazi.SetBounds(ox, k + serit, sx - ox - k, h - serit - 2 * k);
            KutulariDiz();
        }

        /// <summary>Yazi alanlari: solda saga yasli etiket, yaninda kutu. Alan cok ve yer genisse iki sutun.</summary>
        private void KutulariDiz()
        {
            pnlYazi.SuspendLayout();
            pnlYazi.AutoScrollPosition = Point.Empty;
            int genislik = pnlYazi.ClientSize.Width - 22;
            int sutun = kutular.Count > 12 && genislik > 640 ? 2 : 1;
            int sw = genislik / sutun, etiket = Math.Min(250, sw * 2 / 5), satir = 32;
            int satirSayisi = (kutular.Count + sutun - 1) / sutun;
            for (int i = 0; i < kutular.Count; i++)
            {
                int s = i / Math.Max(1, satirSayisi), r = i % Math.Max(1, satirSayisi);
                int x = 6 + s * sw, y = 8 + r * satir;
                if (kutular[i].Kutu.Tag is Label l) l.SetBounds(x, y + 3, etiket - 6, 22);
                kutular[i].Kutu.SetBounds(x + etiket, y, sw - etiket - 10, 26);
            }
            pnlYazi.ResumeLayout();
        }

        // ------------------------------------------------------------------ secim
        private static string Anahtar(GrafikSahne s, GrafikGrup g, GrafikAlan a) => s.Anahtar + "|" + g.Ad + "|" + a.Yol;
        private static string Layer => "RENDERER*" + GrafikTipleri.KatmanAdi + "_LAYER";
        private static string Stage => GrafikTipleri.KatmanAdi + "_SCENE*STAGE";

        private void SahneSec(GrafikSahne? s)
        {
            KutulariSakla();
            seciliSahne = s;
            dolduruluyor = true;
            dgvGrafik.Rows.Clear();
            if (s != null) foreach (var g in s.Gruplar) dgvGrafik.Rows[dgvGrafik.Rows.Add(g.Etiket)].Tag = g;
            dolduruluyor = false;
            resim.Image?.Dispose();
            resim.Image = null;
            try
            {
                string yol = s?.Resim == null ? "" : Path.Combine(AppContext.BaseDirectory, s.Resim);
                if (yol.Length > 0 && File.Exists(yol)) using (var ham = Image.FromFile(yol)) resim.Image = new Bitmap(ham);
            }
            catch (Exception ex) { log("GRAFİK", "önizleme resmi okunamadı: " + ex.Message); }
            GrupSec(s?.Gruplar.FirstOrDefault());
            Yerles();
        }

        private void GrupSec(GrafikGrup? g)
        {
            KutulariSakla();
            seciliGrup = g;
            foreach (var (_, kutu) in kutular) { (kutu.Tag as Label)?.Dispose(); kutu.Dispose(); }
            kutular.Clear();
            pnlYazi.Controls.Clear();
            if (seciliSahne is { } s && g != null)
            {
                foreach (var a in g.Alanlar)
                {
                    var l = new Label { Text = a.Ad.Replace('_', ' ').ToUpperInvariant(), Font = GrafikForm.Yazi, TextAlign = ContentAlignment.MiddleRight, AutoEllipsis = true };
                    var t = new TextBox { Font = GrafikForm.Buyuk, Text = veriler.TryGetValue(Anahtar(s, g, a), out var v) ? v : a.Ornek, Tag = l };
                    kutular.Add((a, t));
                    pnlYazi.Controls.Add(l);
                    pnlYazi.Controls.Add(t);
                }
                if (g.Alanlar.Count == 0)
                    pnlYazi.Controls.Add(new Label { Text = "Bu grafikte yazı alanı yok. VER ile girer, AL ile çıkar.", Font = GrafikForm.Yazi, ForeColor = Color.DimGray, AutoSize = true, Location = new Point(10, 12) });
                basYazi.Text = "YAZILAR  ·  " + g.Etiket;
                lblBilgi.Text = s.Sahne;
            }
            else { basYazi.Text = "YAZILAR"; lblBilgi.Text = ""; }
            KutulariDiz();
            DurumuYaz();
        }

        /// <summary>Kutulardaki degerleri bellege alir (sahne / grafik degisirken ve gondermeden once).</summary>
        private void KutulariSakla()
        {
            if (seciliSahne is not { } s || seciliGrup is not { } g) return;
            foreach (var (a, kutu) in kutular) veriler[Anahtar(s, g, a)] = kutu.Text;
        }

        private void OrnekleriYukle()
        {
            foreach (var (a, kutu) in kutular) kutu.Text = a.Ornek;
            KutulariSakla();
        }

        private void DurumuYaz()
        {
            lblYayin.Text = yayinda is { } y ? " " + y.Sahne.Etiket + "  ›  " + y.Grup.Etiket : " -";
            bool ayni = yayinda is { } z && z.Sahne == seciliSahne && z.Grup == seciliGrup;
            btnVer.BackColor = ayni ? YayinZemin : HazirZemin;
            btnVer.ForeColor = ayni ? YayinYazi : HazirYazi;
            btnGuncelle.Enabled = btnOrnek.Enabled = kutular.Count > 0;
            // yayindaki grafigin satiri kirmizi
            foreach (DataGridViewRow r in dgvGrafik.Rows)
            {
                bool yayin = yayinda is { } q && q.Sahne == seciliSahne && q.Grup == r.Tag as GrafikGrup;
                r.DefaultCellStyle.BackColor = yayin ? Color.Red : Color.Empty;
                r.DefaultCellStyle.ForeColor = yayin ? Color.White : Color.Empty;
                r.DefaultCellStyle.SelectionBackColor = yayin ? Color.DarkRed : Color.Empty;
            }
        }

        private bool Bagli()
        {
            if (viz != null && viz.isConnected) return true;
            MessageBox.Show(this, "GRAFİK-1 motoruna bağlı değil. Ana pencerede GRAFİK-1'e bağlanın.", "Grafik");
            return false;
        }

        private bool HizliTik()
        {
            if ((DateTime.Now - sonTik).TotalMilliseconds < TiklamaEngeliMs) return true;
            sonTik = DateTime.Now;
            return false;
        }

        // ------------------------------------------------------------------ komutlar
        private void YazilariGonder(GrafikSahne s, GrafikGrup g)
        {
            KutulariSakla();
            foreach (var a in g.Alanlar)
                viz.SetTextPath(s.Sahne, a.Yol, veriler.TryGetValue(Anahtar(s, g, a), out var v) ? v : a.Ornek);
        }

        /// <summary>VER: yayindaki grafik seciliyse yazilari animasyonsuz yeniler; degilse (once ayni katmandaki alinir) girer.</summary>
        private async Task VerAsync(bool dokum = false)
        {
            var s = seciliSahne;
            var g = seciliGrup;
            if (s == null || g == null) { MessageBox.Show(this, "Listeden bir grafik seçin.", "Grafik"); return; }
            if (mesgul || (!dokum && HizliTik()) || !Bagli()) return;
            if (yayinda is { } y && y.Sahne == s && y.Grup == g) { Guncelle(); return; }
            mesgul = true;
            try
            {
                bool alindi = false;
                foreach (var kardes in kardesler.Where(x => x.yayinda != null).ToList())
                {
                    kardes.Al("değişim");
                    alindi = true;
                }
                if (alindi) await Bekle(DegisimBeklemeMs);

                bool yeniSahne = KatmandakiSahne != s.Sahne;
                if (yeniSahne)
                {
                    viz.Send(Layer + " SET_OBJECT SCENE*" + s.Sahne);
                    KatmandakiSahne = s.Sahne;
                }
                YazilariGonder(s, g);
                if (yeniSahne) await Bekle(GirisBeklemeMs);
                if (g.Giris != null) viz.Start(s.Sahne, g.Giris);
                else
                {
                    viz.Send(Stage + " TO_START");
                    viz.Send(Stage + " START");
                }
                yayinda = (s, g);
                log("GRAFİK VERİLDİ", s.Etiket + " › " + g.Etiket);
            }
            finally
            {
                mesgul = false;
                DurumuYaz();
            }
        }

        /// <summary>AL duruma bakmadan gonderir: kayitta grafik yoksa secili grafige gore alir.</summary>
        public void Al(string neden)
        {
            var s = yayinda?.Sahne ?? seciliSahne;
            var g = yayinda?.Grup ?? seciliGrup;
            if (s == null || g == null || !Bagli()) return;
            if (g.Cikis != null) viz.Start(s.Sahne, g.Cikis);
            else
            {
                viz.Send(Stage + " TO_START");
                viz.Send(Layer + " SET_OBJECT");
                KatmandakiSahne = null;
            }
            log("GRAFİK ALINDI", s.Etiket + " › " + g.Etiket + " (" + neden + ")");
            yayinda = null;
            DurumuYaz();
        }

        private void Guncelle()
        {
            var s = yayinda?.Sahne ?? seciliSahne;
            var g = yayinda?.Grup ?? seciliGrup;
            if (s == null || g == null || !Bagli()) return;
            if (yayinda != null && (s != seciliSahne || g != seciliGrup))
            {
                MessageBox.Show(this, "Yayındaki grafik: " + g.Etiket + ". Yazılarını güncellemek için listeden onu seçin.", "Grafik");
                return;
            }
            YazilariGonder(s, g);
            log("GRAFİK GÜNCELLENDİ", s.Etiket + " › " + g.Etiket);
        }

        /// <summary>SIFIRLA: onay alir, grafik katmanini bosaltir ve bu penceredeki yayin kayitlarini temizler.</summary>
        private void Sifirla()
        {
            if (!Bagli()) return;
            if (MessageBox.Show(this, "Grafik katmanı boşaltılacak. Yayındaki grafik kesilerek çıkar. Emin misiniz?", "SIFIRLA",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            viz.Send(Layer + " SET_OBJECT");
            KatmandakiSahne = null;
            foreach (var kardes in kardesler) kardes.DurumuSifirla();
            log("GRAFİK SIFIRLANDI", "");
        }

        public void DurumuSifirla()
        {
            yayinda = null;
            DurumuYaz();
        }

        /// <summary>Dokum modunda beklemeler yazilir, gercekte beklenmez.</summary>
        private static Task Bekle(int ms)
        {
            if (VizrtExt.Dokum == null) return Task.Delay(ms);
            VizrtExt.Dokum.Add("    (bekle " + ms + " ms)");
            return Task.CompletedTask;
        }

        /// <summary>Dokum senaryosu: her sahnenin ilk iki grafigi verilir, yazi degistirilip guncellenir, alinir.</summary>
        public async Task DokumAsync(Action<string> baslik)
        {
            foreach (var s in sahneler)
            {
                SahneSec(s);
                foreach (var g in s.Gruplar.Take(2))
                {
                    GrupSec(g);
                    string ad = "GRAFIK " + s.Klasor + " / " + s.Etiket + " / " + g.Etiket;
                    baslik(ad + ": VER"); await VerAsync(dokum: true);
                    if (kutular.Count > 0)
                    {
                        kutular[0].Kutu.Text = "YENI YAZI";
                        baslik(ad + ": YAZILARI GUNCELLE"); Guncelle();
                        OrnekleriYukle();
                    }
                    baslik(ad + ": AL"); Al("AL");
                }
            }
            SahneSec(sahneler.FirstOrDefault());
        }

        // ------------------------------------------------------------------ dosyalar
        private void VerileriOku()
        {
            try
            {
                if (VizrtExt.Dokum == null && File.Exists(VeriDosyasi))
                    veriler = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(VeriDosyasi)) ?? new();
            }
            catch (Exception ex) { log("GRAFİK", VeriDosyasi + " okunamadı: " + ex.Message); }
        }

        /// <summary>Girilen yazilari saklar. Dosya butun sayfalar icin ortaktir: once dosyadaki, ustune bu sayfadakiler.</summary>
        public void Kaydet()
        {
            if (VizrtExt.Dokum != null) return;
            try
            {
                KutulariSakla();
                var hepsi = File.Exists(VeriDosyasi)
                    ? JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(VeriDosyasi)) ?? new()
                    : new Dictionary<string, string>();
                foreach (var x in veriler) hepsi[x.Key] = x.Value;
                var ayar = new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
                File.WriteAllText(VeriDosyasi, JsonSerializer.Serialize(hepsi, ayar));
            }
            catch (Exception ex) { log("GRAFİK", VeriDosyasi + " yazılamadı: " + ex.Message); }
        }
    }
}
