using System.Text.Json;

namespace __NS__
{
    /// <summary>
    /// KELEBEK penceresi (sahneden bagimsiz; sahneler KelebekTipleri.Sahne.cs'te). Canli uygulamalardaki akis:
    ///   VER      : "duz" -> yazilar + gorunurluk, sonra sahne katmana; "stage" -> katmana, STAGE bastan oynar;
    ///              "director" -> BASA_CEK, katmana, gorunur, 300 ms, IN (isimler ayrica verilir)
    ///   AL       : "director" -> BASA_CEK; digerleri -> katman bosaltilir (kesme)
    ///   ISIM VER / ISIM TITR VER : ISIM_IN / ISIM_TITRI_IN animasyonlari (0 = yok, 1 = isim, 2 = isim + unvan), arada 700 ms
    ///   GUNCELLE : yazilari animasyonsuz yeniden gonderir
    /// Isim listesi KJ panelindeki ISIMLER ile ortaktir (isimler.json); son girilenler kelebek_data.json'da saklanir.
    /// Kelebek KJ motoruna dokunmaz; yalnizca GRAFIK-1 motoruna gonderir.
    /// </summary>
    public sealed partial class KelebekForm : Form
    {
        private const int GirisBeklemeMs = 300;      // katmana koyduktan sonra IN oncesi
        private const int IsimTitrBeklemeMs = 700;   // isim ile unvan animasyonu arasi
        private const int TiklamaEngeliMs = 1000;
        private const string VeriDosyasi = "kelebek_data.json";
        private const string IsimDosyasi = "isimler.json";

        private readonly Vizrt viz = null!;
        private readonly Action<string, string> log = null!;
        private readonly List<KelebekSatiri> satirlar = new();
        private readonly KelebekAciklama aciklama = new();
        private readonly KelebekTelefon telefon = new();
        private TextBox kaynak => aciklama.Kaynak;
        private TextBox unvan => aciklama.Unvan;
        private TextBox metin => aciklama.Metin;
        private TextBox foto => telefon.Foto;
        private string filtre = "";

        private KelebekTipi? yayinda;
        private int isimDurum;                 // 0 = isim yok, 1 = isim, 2 = isim + unvan
        private bool mesgul;
        private DateTime sonTik = DateTime.MinValue;
        private Dictionary<string, string> isimler = new(StringComparer.CurrentCultureIgnoreCase);

        private sealed class Satir { public string Isim { get; set; } = ""; public string Titr { get; set; } = ""; }

        public KelebekForm()
        {
            InitializeComponent();
        }

        public KelebekForm(Vizrt grafikMotoru, Action<string, string> logla) : this()
        {
            viz = grafikMotoru;
            log = logla;
            int adet = KelebekTipleri.Tumu.Select(k => k.Pencereler.Count).DefaultIfEmpty(0).Max();
            basOnizleme.Visible = onizleme.Visible = KelebekTipleri.Tumu.Any(k => k.Resim != null);
            lst.DrawMode = DrawMode.OwnerDrawFixed;   // zebra liste; yayindaki kelebek kirmizi
            lst.ItemHeight = 29;
            lst.DrawItem += (s, e) =>
            {
                if (e.Index < 0) return;
                bool secili = (e.State & DrawItemState.Selected) != 0, yayin = lst.Items[e.Index] == yayinda;
                Color zemin = yayin ? (secili ? Color.DarkRed : Color.Red) : secili ? SystemColors.Highlight : e.Index % 2 == 0 ? Color.AliceBlue : Color.LightYellow;
                using (var f = new SolidBrush(zemin)) e.Graphics.FillRectangle(f, e.Bounds);
                TextRenderer.DrawText(e.Graphics, lst.Items[e.Index].ToString(), lst.Font, Rectangle.Inflate(e.Bounds, -4, 0),
                    yayin || secili ? Color.White : Color.Black, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
            };
            foreach (var k in KelebekTipleri.Tumu) lst.Items.Add(k);
            lst.SelectedIndexChanged += (s, e) => SecimDegisti();
            ara.TextChanged += (_, _) => Listele();

            telefon.GozAt.Click += (_, _) =>
            {
                using var dialog = new OpenFileDialog { Filter = "Görseller|*.png;*.jpg;*.jpeg;*.bmp;*.tga|Tüm dosyalar|*.*" };
                if (dialog.ShowDialog(this) == DialogResult.OK) foto.Text = dialog.FileName;
            };

            for (int i = 0; i < adet; i++)
            {
                var satir = new KelebekSatiri();
                satir.Hazirla(i + 1);
                satir.Isim.SelectedIndexChanged += (_, _) =>
                {
                    if (isimler.TryGetValue(satir.Isim.Text, out var t)) satir.Titr.Text = t;
                };
                satirlar.Add(satir);
                alanlar.Controls.Add(satir);
            }
            alanlar.Controls.AddRange(new Control[] { aciklama, telefon });
            btnVer.Click += async (_, _) => await VerAsync();
            btnAl.Click += (_, _) => { if (!mesgul) Al("AL"); };
            btnGuncelle.Click += async (_, _) => await GuncelleAsync();
            btnIsim.Click += async (_, _) => await IsimVerAsync();
            btnIsimTitr.Click += async (_, _) => await IsimTitrVerAsync();
            btnTemizle.Click += (_, _) =>
            {
                foreach (var r in satirlar) { r.Isim.Text = ""; r.Titr.Text = ""; }
                if (Secili?.Yazi != null) { kaynak.Clear(); unvan.Clear(); metin.Clear(); }
                if (Secili?.Foto != null) foto.Clear();
            };

            Load += (s, e) => { IsimleriOku(); VerileriOku(); if (lst.Items.Count > 0 && lst.SelectedIndex < 0) lst.SelectedIndex = 0; DurumuYaz(); };
            Activated += (s, e) => IsimleriOku();
            FormClosing += (s, e) =>
            {
                VerileriYaz();
                if (e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; Hide(); }   // yayindaki kelebek durumu kaybolmasin
            };
        }

        private KelebekTipi? Secili => lst.SelectedItem as KelebekTipi;
        private string Layer => "RENDERER*" + KelebekTipleri.KatmanAdi + "_LAYER";
        private string Stage => KelebekTipleri.KatmanAdi + "_SCENE*STAGE";

        // ------------------------------------------------------------------ arayuz
        public void Filtrele(string bolum)
        {
            filtre = bolum;
            if (ara.Text.Length > 0) ara.Clear();
            else Listele();
        }

        private void Listele()
        {
            var eski = Secili;
            string sorgu = ara.Text.Trim().Replace(' ', '_');
            lst.BeginUpdate();
            lst.Items.Clear();
            foreach (var k in KelebekTipleri.Tumu)
                if ((filtre == "" || k.Bolum == filtre) &&
                    (k.Anahtar.Contains(sorgu, StringComparison.OrdinalIgnoreCase) ||
                     k.Etiket.Contains(ara.Text.Trim(), StringComparison.CurrentCultureIgnoreCase)))
                    lst.Items.Add(k);
            if (eski != null && lst.Items.Contains(eski)) lst.SelectedItem = eski;
            else if (lst.Items.Count > 0) lst.SelectedIndex = 0;
            else SecimDegisti();
            lst.EndUpdate();
        }

        private void SecimDegisti()
        {
            var k = Secili;
            int n = k?.Pencereler.Count ?? 0;
            for (int i = 0; i < satirlar.Count; i++)
            {
                bool acik = i < n;
                satirlar[i].Visible = acik;
                satirlar[i].Titr.Enabled = acik && k!.Pencereler[i].Titr != null;
            }
            isimBaslik.Visible = titrBaslik.Visible = n > 0;
            aciklama.Visible = k?.Yazi != null;
            telefon.Visible = k?.Foto != null;
            kaynak.Visible = k?.AciklamaIsim != null;
            unvan.Visible = k?.AciklamaTitr != null;
            metin.Visible = k?.Yazi != null;
            btnGuncelle.Text = k?.Yazi != null || k?.Foto != null ? "VERİ GÜNCELLE" : "İSİM / ÜNVAN GÜNCELLE";
            lblBilgi.Text = k == null ? "Eşleşen sahne yok." :
                (k.Adet > 0 ? $"{k.Adet} pencere  ·  " : "") + (n == 0 ? "Yazı alanı yok  ·  " : "") + k.Sahne;
            onizleme.Image?.Dispose();
            onizleme.Image = null;
            try
            {
                string yol = k?.Resim == null ? "" : Path.Combine(AppContext.BaseDirectory, k.Resim);
                if (yol.Length > 0 && File.Exists(yol)) using (var ham = Image.FromFile(yol)) onizleme.Image = new Bitmap(ham);
            }
            catch (Exception ex) { log("KELEBEK", "önizleme resmi okunamadı: " + ex.Message); }
            DurumuYaz();
        }

        private void DurumuYaz()
        {
            var k = yayinda;
            lblYayin.Text = k == null ? " YAYINDAKİ: -" : " YAYINDAKİ: " + k.Etiket + (isimDurum == 1 ? "  (isim)" : isimDurum == 2 ? "  (isim + ünvan)" : "");
            btnVer.BackColor = k != null && k == Secili ? Color.Red : Color.LimeGreen;
            btnVer.ForeColor = k != null && k == Secili ? Color.White : Color.Black;
            var hedef = Secili;
            btnVer.Enabled = hedef != null;
            btnIsim.Enabled = k != null && hedef == k && k.IsimAnimasyonlu;
            btnIsimTitr.Enabled = k != null && hedef == k && k.TitrAnimasyonlu;
            btnIsim.Visible = hedef?.IsimAnimasyonlu ?? false;
            btnIsimTitr.Visible = hedef?.TitrAnimasyonlu ?? false;
            btnGuncelle.Enabled = (k == null || hedef == k) && (hedef?.Pencereler.Count > 0 || hedef?.Foto != null || hedef?.Yazi != null);
            btnGuncelle.Visible = btnTemizle.Visible = hedef?.Pencereler.Count > 0 || hedef?.Foto != null || hedef?.Yazi != null;
            btnIsim.BackColor = isimDurum >= 1 ? Color.Red : Color.LimeGreen;
            btnIsimTitr.BackColor = isimDurum == 2 ? Color.Red : Color.LimeGreen;
            btnIsim.ForeColor = isimDurum >= 1 ? Color.White : Color.Black;
            btnIsimTitr.ForeColor = isimDurum == 2 ? Color.White : Color.Black;
            lst.Invalidate();
        }

        private bool Bagli()
        {
            if (viz != null && viz.isConnected) return true;
            MessageBox.Show(this, "GRAFİK-1 motoruna bağlı değil. Ana pencerede GRAFİK-1'e bağlanın.", "Kelebek");
            return false;
        }

        private bool HizliTik()
        {
            if ((DateTime.Now - sonTik).TotalMilliseconds < TiklamaEngeliMs) return true;
            sonTik = DateTime.Now;
            return false;
        }

        // ------------------------------------------------------------------ komutlar
        /// <summary>Pencerelerin yazilarini ve gorunurluklerini gonderir (animasyonsuz).</summary>
        private void YazilariGonder(KelebekTipi k)
        {
            for (int i = 0; i < k.Pencereler.Count && i < satirlar.Count; i++)
            {
                var p = k.Pencereler[i];
                string isim = satirlar[i].Isim.Text.Trim(), titr = satirlar[i].Titr.Text.Trim();
                viz.SetTextPath(k.Sahne, p.Isim, isim);
                if (p.Gizle != null) viz.SetActivePath(k.Sahne, p.Gizle, isim.Length > 0);
                if (p.Titr == null) continue;
                if (p.TitrGizle) viz.SetActivePath(k.Sahne, p.Titr, titr.Length > 0);
                if (!p.TitrGizle || titr.Length > 0) viz.SetTextPath(k.Sahne, p.Titr, titr);
            }
        }

        private static Task Bekle(int ms) => VizrtExt.Dokum != null ? Task.CompletedTask : Task.Delay(ms);

        private async Task AciklamaAsync(KelebekTipi k, bool ilk)
        {
            string ad = kaynak.Text, gorev = unvan.Text, yazi = metin.Text;
            if (ilk)
            {
                viz.Send(Layer + " SET_OBJECT SCENE*" + k.Sahne);
                await Bekle(200);
            }
            viz.SetTextPath(k.Sahne, k.Yazi!, "");
            if (ilk && k.BasaCek != null) viz.Start(k.Sahne, k.BasaCek);
            if (!ilk && k.YaziGelis != null)
                viz.Send("SCENE*" + k.Sahne + "*STAGE*DIRECTOR*" + k.YaziGelis + " SHOW 0");
            if (k.AciklamaIsim != null) viz.SetTextPath(k.Sahne, k.AciklamaIsim, ad);
            if (k.AciklamaTitr != null) viz.SetTextPath(k.Sahne, k.AciklamaTitr, gorev);
            if (ilk && k.Giris != null) viz.Start(k.Sahne, k.Giris);
            await Bekle(ilk ? 200 : 100);
            viz.SetTextPath(k.Sahne, k.Yazi!, yazi);
            if (k.YaziGelis != null) viz.Start(k.Sahne, k.YaziGelis);
        }

        private void FotoGonder(KelebekTipi k)
        {
            if (k.Foto != null)
                viz.Send("SCENE*" + k.Sahne + "*TREE*" + k.Foto + "*FUNCTION*ControlImage*input SET " + foto.Text.Trim());
        }

        private async Task VerAsync()
        {
            var k = Secili;
            if (k == null) { MessageBox.Show(this, "Listeden bir kelebek seçin.", "Kelebek"); return; }
            if (mesgul || HizliTik() || !Bagli()) return;
            if (k.Yazi != null && k == yayinda) { await GuncelleAsync(); return; }
            mesgul = true;
            try
            {
                if (yayinda != null) Al("değişim");   // baska kelebek ekrandaysa once o alinir
                if (k.Yazi != null) await AciklamaAsync(k, true);
                else if (k.Foto != null)
                {
                    viz.Send(Layer + " SET_OBJECT SCENE*" + k.Sahne);
                    if (k.BasaCek != null) viz.Start(k.Sahne, k.BasaCek);
                    YazilariGonder(k);
                    FotoGonder(k);
                    if (k.Giris != null) viz.Start(k.Sahne, k.Giris);
                }
                else if (k.Akis == "director")
                {
                    if (k.BasaCek != null) viz.Start(k.Sahne, k.BasaCek);
                    viz.Send(Layer + " SET_OBJECT SCENE*" + k.Sahne);
                    if (k.Klip != null && KelebekTipleri.KlipDosya.Length > 0) viz.SetSoftClipFile(k.Sahne, k.Klip, KelebekTipleri.KlipDosya);
                    foreach (var g in k.Gorunur) viz.SetActivePath(k.Sahne, g, true);
                    if (!k.IsimAnimasyonlu) YazilariGonder(k);   // isim animasyonu yoksa yazilar girisle birlikte gorunur
                    await Bekle(GirisBeklemeMs);
                    if (k.Giris != null) viz.Start(k.Sahne, k.Giris);
                }
                else
                {
                    YazilariGonder(k);
                    viz.Send(Layer + " SET_OBJECT SCENE*" + k.Sahne);
                    if (k.Akis == "stage")
                    {
                        viz.Send(Stage + " TO_START");
                        viz.Send(Stage + " START");
                    }
                }
                yayinda = k;
                isimDurum = 0;
                log("KELEBEK VERİLDİ", k.Etiket + "  |  " + string.Join("  |  ", satirlar.Take(k.Pencereler.Count).Select(r => r.Isim.Text)));
            }
            finally
            {
                mesgul = false;
                DurumuYaz();
            }
        }

        /// <summary>AL duruma bakmadan gonderir: kayitta kelebek yoksa secili kelebege gore alir.</summary>
        private void Al(string neden)
        {
            var k = yayinda ?? Secili;
            if (k == null || !Bagli()) return;
            if (k.Akis == "director" && k.BasaCek != null) viz.Start(k.Sahne, k.BasaCek);
            else
            {
                if (k.Akis == "stage") viz.Send(Stage + " TO_START");
                viz.Send(Layer + " SET_OBJECT");
            }
            log("KELEBEK ALINDI", k.Etiket + " (" + neden + ")");
            yayinda = null;
            isimDurum = 0;
            DurumuYaz();
        }

        private async Task GuncelleAsync()
        {
            var k = Secili;
            if (mesgul || k == null || (yayinda != null && k != yayinda) || !Bagli()) return;
            mesgul = true;
            try
            {
                if (k.Yazi != null) await AciklamaAsync(k, false);
                if (k.Yazi == null || isimDurum > 0) YazilariGonder(k);
                FotoGonder(k);
                log("KELEBEK GÜNCELLENDİ", k.Etiket);
            }
            finally { mesgul = false; DurumuYaz(); }
        }

        /// <summary>ISIM VER: 0 -> isim girer; 1 -> isim cikar; 2 -> unvan cikar (isim kalir).</summary>
        private async Task IsimVerAsync()
        {
            var k = yayinda;
            if (k == null || k != Secili || !k.IsimAnimasyonlu || mesgul || HizliTik() || !Bagli()) return;
            mesgul = true;
            try
            {
                if (isimDurum == 1) { viz.Start(k.Sahne, k.IsimOut!); isimDurum = 0; }
                else if (isimDurum == 2 && k.TitrOut != null) { viz.Start(k.Sahne, k.TitrOut); isimDurum = 1; }
                else { YazilariGonder(k); viz.Start(k.Sahne, k.IsimIn!); isimDurum = 1; }
                log("KELEBEK İSİM", k.Etiket + " -> " + isimDurum);
                await Task.CompletedTask;
            }
            finally { mesgul = false; DurumuYaz(); }
        }

        /// <summary>ISIM + UNVAN VER: 2 -> unvan cikar, 700 ms, isim cikar; degilse (gerekirse isim girer, 700 ms) unvan girer.</summary>
        private async Task IsimTitrVerAsync()
        {
            var k = yayinda;
            if (k == null || k != Secili || !k.TitrAnimasyonlu || mesgul || HizliTik() || !Bagli()) return;
            mesgul = true;
            try
            {
                if (isimDurum == 2)
                {
                    viz.Start(k.Sahne, k.TitrOut!);
                    await Bekle(IsimTitrBeklemeMs);
                    viz.Start(k.Sahne, k.IsimOut!);
                    isimDurum = 0;
                }
                else
                {
                    bool dolu = satirlar.Take(k.Pencereler.Count).Any(r => r.Isim.Text.Trim().Length > 0 && r.Titr.Text.Trim().Length > 0);
                    if (!dolu) { MessageBox.Show(this, "İsmi ve ünvanı dolu en az bir pencere olmalı.", "Kelebek"); return; }
                    YazilariGonder(k);
                    if (isimDurum == 0)
                    {
                        viz.Start(k.Sahne, k.IsimIn!);
                        await Bekle(IsimTitrBeklemeMs);
                    }
                    viz.Start(k.Sahne, k.TitrIn!);
                    isimDurum = 2;
                }
                log("KELEBEK İSİM + ÜNVAN", k.Etiket + " -> " + isimDurum);
            }
            finally { mesgul = false; DurumuYaz(); }
        }

        internal async Task DokumAsync(Action<string> baslik)
        {
            if (VizrtExt.Dokum == null) return;
            Filtrele("");
            foreach (var k in KelebekTipleri.Tumu.Where(t => t.Bolum.Length > 0))
            {
                lst.SelectedItem = k;
                baslik("KELEBEK " + k.Anahtar);
                kaynak.Text = "Konuşmacı";
                unvan.Text = "Teknik direktör";
                metin.Text = "İlk açıklama";
                foto.Text = "C:/prova/foto.png";
                for (int i = 0; i < k.Pencereler.Count; i++)
                {
                    satirlar[i].Isim.Text = $"Konuk {i + 1}";
                    satirlar[i].Titr.Text = "Yorumcu";
                }
                sonTik = DateTime.MinValue;
                await VerAsync();
                sonTik = DateTime.MinValue;
                if (k.TitrAnimasyonlu && k.Pencereler.Any(p => p.Titr != null)) await IsimTitrVerAsync();
                metin.Text = "Yeni açıklama";
                if (k.Yazi != null || k.Foto != null) await GuncelleAsync();
                Al("prova");
            }
        }

        /// <summary>GRAFIK penceresinin sekmesi olarak gomuluyken pencere kapanirken yazilari saklar.</summary>
        public void Kaydet() => VerileriYaz();

        /// <summary>Ana penceredeki GRAFIK-1 SIFIRLA sonrasi: komut gondermeden durumu temizler.</summary>
        public void DurumuSifirla()
        {
            yayinda = null;
            isimDurum = 0;
            DurumuYaz();
        }

        // ------------------------------------------------------------------ dosyalar
        private void IsimleriOku()
        {
            try
            {
                var yeni = new Dictionary<string, string>(StringComparer.CurrentCultureIgnoreCase);
                if (File.Exists(IsimDosyasi))
                    foreach (var k in JsonSerializer.Deserialize<List<IsimKaydi>>(File.ReadAllText(IsimDosyasi)) ?? new List<IsimKaydi>())
                        if (k.Isim.Trim().Length > 0) yeni[k.Isim.Trim()] = k.Titr;
                if (yeni.Count == isimler.Count && yeni.All(x => isimler.TryGetValue(x.Key, out var t) && t == x.Value)) return;
                isimler = yeni;
                foreach (var r in satirlar)
                {
                    string eski = r.Isim.Text;
                    r.Isim.Items.Clear();
                    foreach (var ad in isimler.Keys) r.Isim.Items.Add(ad);
                    r.Isim.Text = eski;
                }
            }
            catch (Exception ex) { log("KELEBEK", "isimler.json okunamadı: " + ex.Message); }
        }

        private void VerileriOku()
        {
            try
            {
                if (!File.Exists(VeriDosyasi)) return;
                var liste = JsonSerializer.Deserialize<List<Satir>>(File.ReadAllText(VeriDosyasi)) ?? new List<Satir>();
                for (int i = 0; i < liste.Count && i < satirlar.Count; i++) { satirlar[i].Isim.Text = liste[i].Isim; satirlar[i].Titr.Text = liste[i].Titr; }
            }
            catch (Exception ex) { log("KELEBEK", "kelebek_data.json okunamadı: " + ex.Message); }
        }

        private void VerileriYaz()
        {
            try
            {
                var ayar = new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
                File.WriteAllText(VeriDosyasi, JsonSerializer.Serialize(satirlar.Select(r => new Satir { Isim = r.Isim.Text, Titr = r.Titr.Text }).ToList(), ayar));
            }
            catch (Exception ex) { log("KELEBEK", "kelebek_data.json yazılamadı: " + ex.Message); }
        }
    }
}
