using System.Text.Json;

namespace __NS__
{
    /// <summary>
    /// Bir klasorun sayfasi. Solda sahneler ve sahnenin grafikleri (zebra liste), ortada secili grafigin yazi alanlari
    /// (etiket + kutu), sagda sahnenin onizleme resmi, yayin durumu ve VER / AL / GUNCELLE / SIFIRLA.
    /// </summary>
    public sealed partial class GrafikSayfasi : UserControl
    {
        private const int GirisBeklemeMs = 300;      // sahne katmana konduktan sonra giris oncesi
        private const int DegisimBeklemeMs = 500;    // ayni katmanda baska grafik alindiktan sonra
        private const int TiklamaEngeliMs = 800;
        private const string VeriDosyasi = "grafik_data.json";

        /// <summary>GRAFIK-1 motorunda grafik katmaninda duran sahne (butun sayfalar icin ortak).</summary>
        public static string? KatmandakiSahne;

        private readonly Vizrt viz = null!;
        private readonly Action<string, string> log = null!;
        private readonly List<GrafikSayfasi> kardesler = null!;
        private readonly List<GrafikSahne> sahneler = null!;

        private readonly List<(GrafikAlan Alan, TextBox Kutu)> kutular = new();
        private GrafikSahne? seciliSahne;
        private GrafikGrup? seciliGrup;
        private (GrafikSahne Sahne, GrafikGrup Grup)? yayinda;
        private bool mesgul, dolduruluyor;
        private DateTime sonTik = DateTime.MinValue;
        private Dictionary<string,string> veriler = new();
        private readonly Dictionary<string,string> dosyalar = new();
        private string bolum = "";
        private readonly List<DataGridView> tablolar = new();

        public GrafikSayfasi()
        {
            InitializeComponent();
        }

        public GrafikSayfasi(Vizrt grafikMotoru, Action<string,string> logla, List<GrafikSahne> sahneListesi, List<GrafikSayfasi> butunSayfalar) : this()
        {
            viz=grafikMotoru; log=logla; kardesler=butunSayfalar; sahneler=sahneListesi;
            VerileriOku();
            var basliklar = sahneler.SelectMany(s=>s.Gruplar).Select(g=>g.Bolum).Distinct().ToList();
            if (basliklar.Count>1)
            {
                foreach (var ad in basliklar.OrderBy(b=>b.StartsWith("Fikstür") ? 0 : b.StartsWith("Kadro") ? 1 : 2))
                {
                    var b=Tus(ad==""?"Diğer":ad);
                    b.Tag=ad; b.AutoSize=true; b.Height=32; b.Padding=new Padding(12,0,12,0);
                    b.Click+=(_,_)=> { bolum=ad; ara.Clear(); Listele(); };
                    bolumler.Controls.Add(b);
                }
                bolum=(string)bolumler.Controls[0].Tag!;
            }
            else bolum=basliklar.FirstOrDefault()??"";
            liste.DefaultCellStyle.WrapMode=DataGridViewTriState.True;
            liste.DefaultCellStyle.Padding=new Padding(4,0,2,0);
            liste.DefaultCellStyle.SelectionBackColor=Color.FromArgb(0,101,181);
            liste.AlternatingRowsDefaultCellStyle.BackColor=Acik;
            liste.Columns.Add("grafik","Grafik"); liste.RowTemplate.Height=39;
            liste.CurrentCellChanged+=(_,_)=> {
                if (!dolduruluyor && liste.CurrentRow?.Tag is ValueTuple<GrafikSahne,GrafikGrup> t)
                    Ac(t.Item1,t.Item2);
            };
            ara.TextChanged+=(_,_)=>Listele();
            btnVer.Click+=async (_,_)=>await VerAsync();
            btnAl.Click+=(_,_)=>Al("AL");
            btnGuncelle.Click+=(_,_)=>Guncelle();
            btnOrnek.Click+=(_,_)=>OrnekleriYukle();
            btnSifirla.Click+=(_,_)=>Sifirla();
            yardimci.SizeChanged+=(_,_)=>YardimciGenisligi();
            Listele();
        }

        private void Listele()
        {
            foreach (Control b in bolumler.Controls)
            {
                b.BackColor=Equals(b.Tag,bolum)?Koyu:Acik;
                b.ForeColor=Equals(b.Tag,bolum)?Color.White:Koyu;
            }
            dolduruluyor=true;
            liste.Rows.Clear();
            var sorgu=ara.Text.Trim().ToUpperInvariant().Replace('İ','I');
            var aday=sahneler.OrderByDescending(s=>s.Gruplar.Count)
                .SelectMany(s=>s.Gruplar.Select(g=>(s,g)))
                .Where(t=>sorgu=="" ? t.g.Bolum==bolum :
                    (t.s.Etiket+" "+t.g.Etiket).ToUpperInvariant().Replace('İ','I').Contains(sorgu)).ToList();
            foreach (var (s,g) in aday)
            {
                var etiket=g.Ad=="SAHNE"?s.Etiket:g.Etiket;
                if (sahneler.Count>1 && g.Ad!="SAHNE")
                    etiket+="\n"+s.Etiket;
                var row=liste.Rows[liste.Rows.Add(etiket)];
                row.Tag=(s,g); row.Cells[0].ToolTipText=s.Sahne;
                row.Height=etiket.Contains('\n')?48:36;
            }
            basGrafik.Text="GRAFİKLER    /    "+aday.Count;
            dolduruluyor=false;
            var ilk=aday.FirstOrDefault();
            Ac(ilk.s,ilk.g);
        }

        private void YardimciGenisligi()
        {
            foreach (Control c in yardimci.Controls) c.Width=Math.Max(40,yardimci.Width-24);
        }

        private static string Anahtar(GrafikSahne s,GrafikGrup g,GrafikAlan a) => s.Anahtar+"|"+g.Ortak+"|"+a.Yol;
        private static string Layer => "RENDERER*" + GrafikTipleri.KatmanAdi + "_LAYER";
        private static string Stage => GrafikTipleri.KatmanAdi + "_SCENE*STAGE";

        private void Ac(GrafikSahne? s,GrafikGrup? g)
        {
            KutulariSakla();
            foreach(var parent in new Control[]{editor,yardimci})
                while(parent.Controls.Count>0) parent.Controls[0].Dispose();
            foreach(var item in kutular) item.Kutu.Dispose();
            kutular.Clear(); tablolar.Clear();
            seciliSahne=s; seciliGrup=g;
            basYazi.Text=g==null?"Eşleşen grafik yok":g.Etiket+"     /     "+g.Alanlar.Count+" alan";
            lblBilgi.Text=s?.Sahne??"";
            if (s!=null && g!=null)
            {
                foreach (var a in g.Alanlar)
                    kutular.Add((a,new TextBox { Font=Normal, Text=veriler.GetValueOrDefault(Anahtar(s,g,a),a.Ornek), AccessibleName=a.Ad }));
                DuzenKur(s,g);
            }
            DurumuYaz(); YardimciGenisligi();
        }

        private void KutulariSakla()
        {
            if(seciliSahne is not {} s || seciliGrup is not {} g) return;
            foreach(var grid in tablolar) grid.EndEdit();
            foreach(var (a,t) in kutular) veriler[Anahtar(s,g,a)]=t.Text;
        }

        private void OrnekleriYukle()
        {
            KutulariSakla();
            foreach (var (a,t) in kutular) t.Text=a.Ornek;
            Ac(seciliSahne,seciliGrup);
        }

        private void DurumuYaz()
        {
            bool aktif=yayinda is {} y && y.Sahne==seciliSahne && y.Grup==seciliGrup;
            lblYayin.Text=yayinda is {} z ? "  "+z.Grup.Etiket+"\n  "+z.Sahne.Etiket : "  Grafik kapalı";
            lblYayin.ForeColor=yayinda==null?Koyu:Color.Firebrick;
            btnVer.Text=seciliGrup?.Sayfalar.Length>0?"VER  1. SAYFA":aktif?"GÜNCELLE":"VER";
            btnVer.Enabled=seciliGrup!=null && !mesgul;
            btnAl.Enabled=(yayinda!=null || seciliGrup!=null) && !mesgul;
            btnGuncelle.Enabled=aktif && !mesgul && (kutular.Count>0 || seciliGrup?.Resimler.Length>0);
            btnOrnek.Enabled=kutular.Count>0;
            foreach (Control c in yardimci.Controls) if(c.Tag is "sayfa") c.Enabled=aktif && !mesgul;
            foreach(DataGridViewRow r in liste.Rows)
                r.DefaultCellStyle.ForeColor=Equals(r.Tag,yayinda)?Color.Firebrick:Koyu;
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
                viz.SetTextPath(s.Sahne, a.Yol, veriler.GetValueOrDefault(Anahtar(s,g,a),a.Ornek).ReplaceLineEndings("\r").Replace("\0",""));
            foreach(var a in g.Resimler)
                if(dosyalar.TryGetValue(Anahtar(s,g,a),out var dosya))
                    viz.SetImageFile(s.Sahne,a.Yol,dosya);
        }

        /// <summary>VER: yayindaki grafik seciliyse yazilari animasyonsuz yeniler; degilse (once ayni katmandaki alinir) girer.</summary>
        private async Task VerAsync(bool dokum = false)
        {
            var s = seciliSahne;
            var g = seciliGrup;
            if (s == null || g == null) { MessageBox.Show(this, "Listeden bir grafik seçin.", "Grafik"); return; }
            if (mesgul || (!dokum && HizliTik()) || !Bagli()) return;
            if (yayinda is { } y && y.Sahne == s && y.Grup == g) {
                Guncelle();
                if(g.Sayfalar.Length>0 && g.Giris!=null) viz.Start(s.Sahne,g.Giris);
                return;
            }
            mesgul = true; DurumuYaz();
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

                foreach (var g in s.Gruplar)
                {
                    Ac(s,g);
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
            Listele();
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
