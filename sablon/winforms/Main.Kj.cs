using System.Globalization;
using System.Text.Json;

namespace __NS__
{
    // viztools-sablon: 14
    /// <summary>
    /// KJ blogu: bolum/KJ listeleri (kj_list.json), duzenleme, VER/AL, acil durum, TUMUNU AL.
    ///
    /// Kumanda iki secimle calisir (ikisi de tek secimli, biri hep secili):
    ///  - BANT     : KjTipleri.Varyantlar (NORMAL + sahnedeki bant turleri)
    ///  - KULAKCIK : YOK + KjTipleri.Kulakciklar (bandin ustune eklenir; metin yazilmaz)
    /// TEKLI / CIFTLI butonu: secili bandin tekli/ciftli halini verir (TEKLI yalnizca ust satir),
    /// kulakcik seciliyse onu da yanina ekler. KJ AL ikisini birlikte alir.
    /// Yayin durumu ALAN bazinda tutulur: bant turleri "altbant" alanini paylasir; ozel turler (ISIM, TELEFON,
    /// LOKASYON...) kendi alanindadir, bant ekrandayken verilir ve kendi AL butonuyla alinir.
    /// Ayni alanda:
    ///  - ayni tur yayindayken yeni metin: grafik alinmaz; turun yuvasi varsa siradaki yuvaya gecilir, yoksa giris yeniden oynar
    ///  - cikisi ortak olan baska tur (tekli/ciftli, KJ_FULL_OUT gibi): dogrudan IN
    ///  - baska tur: once OUT, bekleme, sonra IN
    /// Ozel turun metni Kaynak'a gore gelir: "liste" (KJ listesi), "isim" (ISIMLER listesi), "kutu" (butonun ustundeki kutu).
    /// Ayni metin yeniden verilirse bir sey gonderilmez. CIFTLI'de alt satir bossa tekli verilir.
    /// FON kutusu varsa secilen zemin VER'den once gonderilir. Buton yazisinin sonundaki (F3) gibi tus o butonun kisayoludur.
    /// AL butonlari canli uygulamalardaki gibi duruma bakmadan gonderir: KJ AL ekranda bant gorunmuyorsa secili bandin
    /// cikisini, ozel AL o alandaki turlerin cikislarini oynatir (uygulama yeniden acildiginda ekranda kalan grafik alinabilsin).
    /// TUMUNU AL ayrica ana bandin, isim / telefon turlerinin ve yazili logonun cikisini her zaman gonderir.
    /// Satir bazli bantta (tur.AltTur dolu) ust ve alt satir ayri animasyonla girer: TEKLI ust satiri, CIFTLI ust satirin
    /// ardindan alt satiri verir; CIFTLI'den TEKLI'ye gecerken alt satir alinir.
    /// Satir secilince bant ve kulakcik satirin degerlerine gore kendiliginden secilir; reji degistirebilir.
    /// Sahneye ait her sey (turler, bantlar, kulakciklar, ozel turler, ogeler) KjTipleri.Sahne.cs'tedir;
    /// bu dosya sahneden bagimsizdir. Butonlar Tag ile baglanir: btn_ozel_*_ver (Tag = tur kodu),
    /// btn_oge_*_ver / btn_oge_*_al (Tag = oge anahtari), cbx_bant_* / cbx_kul_* (Tag = anahtar).
    /// </summary>
    public partial class Main
    {
        // ---- yayin durumu ----
        private sealed record AlanDurumu(KjTipi Tip, int Yuva, string Ust, string Alt, int AltYuva = -1);   // AltYuva: satir bazli bantta alt satirin yuvasi (-1 = yok)
        private readonly Dictionary<string, AlanDurumu> yayin = new();   // alan -> ekrandaki tur ve yuvasi
        private KjTipi? yayindakiKj => yayin.TryGetValue(KjTipleri.BantAlani, out var d) ? d.Tip : null;   // ekrandaki bant
        private string aktifKulakcik = "";     // ekrandaki kulakcik anahtari ("" = yok)
        private bool kjMesgul;                 // OUT->IN gecisi surerken yeni tiklamalari yut
        private const int TurGecisBeklemeMs = 700;
        private const int KulakcikGecisBeklemeMs = 400;
        private const int OzelGecisBeklemeMs = 400;    // isim <-> telefon gibi ayni yeri paylasan ozel turler arasi
        private const int OzelDegisBeklemeMs = 600;    // yuvasi olmayan ozel turde yazi degisimi: OUT, bekleme, IN
        private const int SatirBeklemeMs = 1000;       // satir bazli bantta ust satir ile alt satir arasi
        private const int ResimBeklemeMs = 250;        // resim gonderildikten sonra giris oncesi
        private const int BantAlmaBeklemeMs = 300;     // bandi alan oge icin
        private const int CakismaBeklemeMs = 500;      // ust uste binen grafik alindiktan sonra, yenisi girmeden once
        private const int TiklamaEngeliMs = 600;       // ayni alana art arda tiklama yutulur
        private readonly Dictionary<string, DateTime> sonVer = new();
        private readonly Dictionary<string, string> resimDosyalari = new(StringComparer.OrdinalIgnoreCase);   // tur kodu -> secilen dosya
        private readonly Dictionary<string, System.Windows.Forms.Timer> otoAl = new();                     // oge anahtari -> sureli alma
        private const string IsimDosyasi = "isimler.json";   // kj_list.json ile ayni klasorde

        private int yayindakiSatir = -1;       // listede kirmiziya boyanan satir

        private static readonly CultureInfo Tr = new CultureInfo("tr-TR");

        // liste sutun adlari
        private const string ColSira = "col_sira", ColTur = "col_tur", ColKul = "col_kulakcik", ColS1 = "col_satir1", ColS2 = "col_satir2";

        private KjBolumu? SeciliBolum =>
            dgv_Bolumler.SelectedRows.Count > 0 ? dgv_Bolumler.SelectedRows[0].Tag as KjBolumu : null;

        private DataGridViewRow? SeciliKjSatiri =>
            dgv_KjListesi.SelectedRows.Count > 0 ? dgv_KjListesi.SelectedRows[0] : null;

        private static string Hucre(DataGridViewRow row, string kolon) => row.Cells[kolon].Value?.ToString() ?? "";

        private string Sahne => SDC.KJ_Scenes;

        // =====================================================================
        //  DOKUM MODU ("/dokum cikti.txt"): engine'e baglanmadan her butonun gonderecegi komutlari dosyaya yazar
        // =====================================================================
        /// <summary>Bekleme. Dokum modunda beklenmez, dokume yazilir.</summary>
        private static Task Bekle(int ms)
        {
            if (VizrtExt.Dokum == null) return Task.Delay(ms);
            VizrtExt.Dokum.Add($"    (bekle {ms} ms)");
            return Task.CompletedTask;
        }

        /// <summary>Kullaniciya uyari. Dokum modunda pencere acilmaz, dokume yazilir.</summary>
        private static void Uyar(string mesaj)
        {
            if (VizrtExt.Dokum == null) MessageBox.Show(mesaj);
            else VizrtExt.Dokum.Add("    !! UYARI: " + mesaj);
        }

        /// <summary>
        /// Sabit senaryo: rejinin yaptigi sirayla her bant, kulakcik, ozel buton ve oge verilir, yazisi degistirilir, alinir.
        /// Yazilar sabittir (UST 1, ALT 1, ISIM 1 ...) ki dokum her calistirmada ayni ciksin.
        /// </summary>
        private async Task DokumCalistirAsync()
        {
            var d = VizrtExt.Dokum!;
            void Baslik(string s) { d.Add(""); d.Add("== " + s + " =="); }
            try
            {
                d.Insert(0, "# viztools dokum  ·  sahne: " + Sahne + "  ·  oynatma: " + KjTipleri.Oynatma);
                cbx_AcilDurum.Checked = true;   // bant ve "liste" kaynakli ozel turlerin yazisi kutulardan gelsin

                async Task Bant(KjTipleri.Varyant v, bool cift, string ust, string alt, string kulakcik, string aciklama)
                {
                    SeciciSec(BantSecicileri(), v.Anahtar);
                    SeciciSec(KulakcikSecicileri(), kulakcik);
                    txt_AcilUst.Text = ust; txt_AcilAlt.Text = alt;
                    sonVer.Clear();
                    Baslik(aciklama);
                    await KjVerAsync(KjTipleri.Coz(v.Anahtar, cift), cift ? btn_cift_ver : btn_tek_ver, cift, kulakcikla: true);
                }

                // 1) her bant: tekli, yeni yazi, ciftli, yeni yazilar, tekliye donus, AL
                foreach (var v in KjTipleri.Varyantlar)
                {
                    string ad = "BANT " + v.Etiket, kul = v.Kulakcik;
                    await Bant(v, false, "UST 1", "", kul, ad + ": TEKLI (ekran bos)");
                    await Bant(v, false, "UST 2", "", kul, ad + ": TEKLI (yeni yazi)");
                    await Bant(v, true, "UST 2", "ALT 1", kul, ad + ": CIFTLI (tekli ekrandayken)");
                    await Bant(v, true, "UST 3", "ALT 2", kul, ad + ": CIFTLI (yeni yazilar)");
                    await Bant(v, false, "UST 3", "", kul, ad + ": TEKLI (ciftli ekrandayken)");
                    Baslik(ad + ": KJ AL"); KjAl();
                    await Bant(v, true, "UST 4", "ALT 4", kul, ad + ": CIFTLI (ekran bos)");
                    Baslik(ad + ": KJ AL (ciftliden)"); KjAl();
                }

                // 2) bant degisimi: her bant bir sonrakine
                for (int i = 0; i + 1 < KjTipleri.Varyantlar.Count; i++)
                {
                    var a = KjTipleri.Varyantlar[i]; var b = KjTipleri.Varyantlar[i + 1];
                    await Bant(a, false, "UST 1", "", a.Kulakcik, $"GECIS {a.Etiket} -> {b.Etiket}: once {a.Etiket}");
                    await Bant(b, false, "UST 2", "", b.Kulakcik, $"GECIS {a.Etiket} -> {b.Etiket}: sonra {b.Etiket}");
                    Baslik($"GECIS {a.Etiket} -> {b.Etiket}: KJ AL"); KjAl();
                }

                // 3) kulakciklar: ana bantla ver, sonraki kulakciga gec, AL
                var ana = KjTipleri.Varyantlar.FirstOrDefault(x => x.Anahtar == "") ?? KjTipleri.Varyantlar.FirstOrDefault();
                if (ana != null)
                    for (int i = 0; i < KjTipleri.Kulakciklar.Count; i++)
                    {
                        var k = KjTipleri.Kulakciklar[i];
                        await Bant(ana, false, "UST 1", "", k.Anahtar, $"KULAKCIK {k.Etiket}: ana bantla VER");
                        if (i + 1 < KjTipleri.Kulakciklar.Count)
                            await Bant(ana, false, "UST 2", "", KjTipleri.Kulakciklar[i + 1].Anahtar, $"KULAKCIK {k.Etiket} -> {KjTipleri.Kulakciklar[i + 1].Etiket}");
                        Baslik($"KULAKCIK {k.Etiket}: KJ AL"); KjAl();
                    }

                // 4) ozel turler: ver, yeni yaziyla ver, AL
                if (IsimListesi is { } isimler)
                {
                    isimler.Rows.Clear();
                    isimler.Rows.Add("ISIM 1", "UNVAN 1"); isimler.Rows.Add("ISIM 2", "UNVAN 2"); isimler.Rows.Add("ISIM 3", "");
                }
                void OzelYazi(KjTipi tip, int no)
                {
                    if (tip.Kaynak == "isim" && IsimListesi is { } g) { g.ClearSelection(); g.Rows[no - 1].Selected = true; }
                    else if (tip.Kaynak == "kutu" && Kontrol<TextBox>("txt_ozel_", tip.Kod) is { } kutu) kutu.Text = "KUTU " + no;
                    else { txt_AcilUst.Text = "UST " + no; txt_AcilAlt.Text = "ALT " + no; }
                }
                async Task OzelVer(KjTipleri.Ozel o, int no, string aciklama)
                {
                    var tip = KjTipleri.Bul(o.Kod);
                    var buton = OzelButonlari().FirstOrDefault(b => TagEsit(b, o.Kod));
                    if (tip == null || buton == null) { Baslik(aciklama); d.Add("    !! panelde butonu yok"); return; }
                    OzelYazi(tip, no);
                    sonVer.Clear();
                    Baslik(aciklama);
                    await KjVerAsync(tip, buton, tip.CiftSatir, kulakcikla: false);
                }
                void OzelAl(KjTipleri.Ozel o, string aciklama)
                {
                    Baslik(aciklama);
                    if (OzelAlButonu(o.Kod) is Button al) btn_ozel_al_Click(al, EventArgs.Empty); else d.Add("    !! AL butonu yok");
                }
                foreach (var o in KjTipleri.Ozeller)
                {
                    string ad = "OZEL " + o.Etiket;
                    await OzelVer(o, 1, ad + ": VER (ekran bos)");
                    await OzelVer(o, 2, ad + ": VER (yeni yazi)");
                    if (KjTipleri.Bul(o.Kod)?.Kaynak == "isim") await OzelVer(o, 3, ad + ": VER (unvansiz)");
                    OzelAl(o, ad + ": AL");
                }
                // ayni alani paylasan ozel turler: biri ekrandayken digeri
                foreach (var grup in KjTipleri.Ozeller.GroupBy(o => KjTipleri.Bul(o.Kod)?.Alan ?? o.Kod).Where(g => g.Count() > 1))
                {
                    var uye = grup.ToList();
                    for (int i = 0; i + 1 < uye.Count; i++)
                    {
                        await OzelVer(uye[i], 1, $"ALAN {grup.Key}: once {uye[i].Etiket}");
                        await OzelVer(uye[i + 1], 2, $"ALAN {grup.Key}: sonra {uye[i + 1].Etiket}");
                        OzelAl(uye[i + 1], $"ALAN {grup.Key}: AL");
                    }
                }

                // 5) ogeler: ver, AL
                foreach (var o in KjTipleri.Ogeler)
                {
                    Baslik("OGE " + o.Etiket + ": VER"); await OgeVerAsync(o);
                    if (o.OtoAlSn > 0) d.Add($"    ({o.OtoAlSn} sn sonra kendiliginden AL)");
                    Baslik("OGE " + o.Etiket + ": AL"); OgeAl(o.Anahtar);
                }

                // 6) bant ekrandayken ozel tur ve oge; sonra KJ AL (ozel ve oge kalmali), sonra TUMUNU AL
                if (ana != null)
                {
                    await Bant(ana, false, "UST 1", "", ana.Kulakcik, "BIRLIKTE: bant");
                    if (KjTipleri.Ozeller.Count > 0) await OzelVer(KjTipleri.Ozeller[0], 1, "BIRLIKTE: bant ekrandayken " + KjTipleri.Ozeller[0].Etiket);
                    if (KjTipleri.Ogeler.Count > 0) { Baslik("BIRLIKTE: bant ekrandayken " + KjTipleri.Ogeler[0].Etiket); await OgeVerAsync(KjTipleri.Ogeler[0]); }
                    Baslik("BIRLIKTE: KJ AL (ozel tur ve oge ekranda kalir)"); KjAl();
                    Baslik("BIRLIKTE: TUMUNU AL"); btn_TumunuAl_Click(btn_TumunuAl, EventArgs.Empty);
                }
                foreach (var (a, b) in KjTipleri.Cakismalar)
                {
                    foreach (var (once, sonra) in new[] { (a, b), (b, a) })
                    {
                        d.Add(""); d.Add("-- (ekran temizleniyor) --"); btn_TumunuAl_Click(btn_TumunuAl, EventArgs.Empty); sonVer.Clear();
                        Baslik("UST USTE " + once + " ekrandayken " + sonra + ": once " + once); await DokumVer(once);
                        Baslik("UST USTE " + once + " ekrandayken " + sonra + ": sonra " + sonra); await DokumVer(sonra);
                    }
                }
                if (KjTipleri.Cakismalar.Length > 0) { d.Add(""); d.Add("-- (ekran temizleniyor) --"); btn_TumunuAl_Click(btn_TumunuAl, EventArgs.Empty); sonVer.Clear(); }
                if (GrafikTipleri.Tumu.Count > 0)
                {
                    using var gf = new GrafikForm(VizGrafik, (a, b) => { });
                    await gf.DokumAsync(Baslik);
                    if (Environment.GetEnvironmentVariable("VIZTOOLS_GORUNTU") == "1") gf.GoruntuleriYaz(VizrtExt.DokumDosyasi);   // pencere goruntuleri (PNG)
                }
                Baslik("EKRAN BOSKEN: KJ AL"); KjAl();
                Baslik("EKRAN BOSKEN: TUMUNU AL"); btn_TumunuAl_Click(btn_TumunuAl, EventArgs.Empty);
            }
            catch (Exception ex)
            {
                d.Add("");
                d.Add("!! HATA: " + ex);
            }
            File.WriteAllLines(VizrtExt.DokumDosyasi, d, new System.Text.UTF8Encoding(false));
            Application.Exit();
        }

        /// <summary>Dokum senaryosu: kimligi verilen grafigi (bant / ozel:KOD / oge:anahtar) verir.</summary>
        private async Task DokumVer(string kimlik)
        {
            sonVer.Clear();
            if (kimlik == "bant") await KjVerAsync(KjTipleri.Coz(SeciliBantAnahtari(), cift: false), btn_tek_ver, cift: false, kulakcikla: false);
            else if (kimlik.StartsWith("ozel:") && KjTipleri.Bul(kimlik.Substring(5)) is { } tip)
            {
                if (tip.Kaynak == "isim" && IsimListesi is { } g && g.Rows.Count > 0) { g.ClearSelection(); g.Rows[0].Selected = true; }
                else if (tip.Kaynak == "kutu" && Kontrol<TextBox>("txt_ozel_", tip.Kod) is { } kutu) kutu.Text = "KUTU 1";
                await KjVerAsync(tip, OzelButonlari().FirstOrDefault(b => TagEsit(b, tip.Kod)) ?? btn_tek_ver, tip.CiftSatir, kulakcikla: false);
            }
            else if (kimlik.StartsWith("oge:") && KjTipleri.OgeBul(kimlik.Substring(4)) is { } oge) await OgeVerAsync(oge);
        }

        private static bool TagEsit(Control c, string? deger) =>
            string.Equals(c.Tag as string, deger, StringComparison.OrdinalIgnoreCase);

        /// <summary>Kumanda panelindeki uretilmis kontrol: ad on eki + Tag.</summary>
        private T? Kontrol<T>(string onEk, string? tag) where T : Control =>
            grp_Kumanda.Controls.OfType<T>().FirstOrDefault(c => c.Name.StartsWith(onEk) && TagEsit(c, tag));

        private DataGridView? IsimListesi => grp_Kumanda.Controls.OfType<DataGridView>().FirstOrDefault(g => g.Name == "dgv_Isimler");
        private ComboBox? FonKutusu => grp_Kumanda.Controls.OfType<ComboBox>().FirstOrDefault(c => c.Name == "cmb_Fon");

        /// <summary>Sahne yalnizca yuklu degilse yuklenir (her VER'de SCENE LOAD, SET edilen metni ezer).</summary>
        private void SahneyiHazirla()
        {
            if (VizReji.CurrentScene_Middle == Sahne) return;
            VizReji.LoadScene(Sahne);
            if (VizrtExt.GosterDevam) VizReji.KatmaniBasaSar();   // sahnenin kayitli hali degil, animasyonlarin basi gorunsun
        }

        /// <summary>
        /// AL butonlari kayitta olmayan grafigin cikisini da gonderir mi? Basa sarip oynatilan sahnelerde (GosterDevam)
        /// hayir: ekranda olmayan grafigin cikisi basa sarilinca grafik bir an gorunur. O sahnelerde AL yalnizca verileni alir.
        /// </summary>
        private static bool ZorlaAl => !VizrtExt.GosterDevam;

        // =====================================================================
        //  ARAYUZ HAZIRLIK
        // =====================================================================
        private void KjArayuzunuHazirla()
        {
            cmb_YeniTur.Items.Clear();
            foreach (var t in KjTipleri.ListeTurleri()) cmb_YeniTur.Items.Add(t);
            if (cmb_YeniTur.Items.Count > 0) cmb_YeniTur.SelectedIndex = 0;

            // Bolumler
            dgv_Bolumler.Columns.Clear();
            dgv_Bolumler.Columns.Add("col_sira", "Sıra");
            dgv_Bolumler.Columns[0].Width = 34;
            dgv_Bolumler.Columns.Add("col_baslik", "Bölüm");
            dgv_Bolumler.Columns[1].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            dgv_Bolumler.DefaultCellStyle.BackColor = Color.AliceBlue;
            dgv_Bolumler.AlternatingRowsDefaultCellStyle.BackColor = Color.LightYellow;

            // KJ listesi: TUR ve KULAKCIK acilir liste; satirlar yerinde duzenlenir, KAYDET ile JSON'a yazilir
            dgv_KjListesi.Columns.Clear();
            dgv_KjListesi.Columns.Add(ColSira, "SIRA");
            dgv_KjListesi.Columns[ColSira].Width = 52;
            dgv_KjListesi.Columns[ColSira].ReadOnly = true;

            var tur = new DataGridViewComboBoxColumn { Name = ColTur, HeaderText = "BANT / TÜR", Width = 200, DisplayStyle = DataGridViewComboBoxDisplayStyle.Nothing, FlatStyle = FlatStyle.Flat };
            foreach (var t in KjTipleri.ListeTurleri()) tur.Items.Add(t.Kod);
            dgv_KjListesi.Columns.Add(tur);

            var kul = new DataGridViewComboBoxColumn { Name = ColKul, HeaderText = "KULAKÇIK", Width = 110, DisplayStyle = DataGridViewComboBoxDisplayStyle.Nothing, FlatStyle = FlatStyle.Flat };
            kul.Items.Add("");
            foreach (var k in KjTipleri.Kulakciklar) kul.Items.Add(k.Anahtar);
            dgv_KjListesi.Columns.Add(kul);

            // Gereksiz sutunlar gizlenir: tek bantta TUR, kulakcik yoksa KULAKCIK (canli uygulamalardaki gibi yalnizca iki satir)
            tur.Visible = !KjTipleri.TekBant;
            kul.Visible = KjTipleri.Kulakciklar.Count > 0;

            dgv_KjListesi.Columns.Add(ColS1, "SATIR 1 / ÜST");
            dgv_KjListesi.Columns.Add(ColS2, "SATIR 2 / ALT");
            dgv_KjListesi.Columns[ColS1].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            dgv_KjListesi.Columns[ColS2].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            dgv_KjListesi.DefaultCellStyle.BackColor = Color.AntiqueWhite;
            dgv_KjListesi.AlternatingRowsDefaultCellStyle.BackColor = Color.LightYellow;
            dgv_KjListesi.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            dgv_KjListesi.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
            dgv_KjListesi.EditMode = DataGridViewEditMode.EditOnKeystrokeOrF2;
            dgv_KjListesi.DataError += (s, e) => e.ThrowException = false; // bilinmeyen kod gridi kilitlemesin

            // Kendi AL butonu olan ozel tur ayri gruptur (ayni alani paylasanlar tek AL kullanir);
            // AL'i olmayan (eski panel) bant grubuna girer ve KJ AL ile alinir
            _btnGrup.AddGroup(btn_KjAl, new[] { btn_tek_ver, btn_cift_ver }
                .Concat(OzelButonlari().Where(b => OzelAlButonu(b.Tag as string) == null)).ToArray());
            foreach (var g in OzelButonlari().GroupBy(b => OzelAlButonu(b.Tag as string)))
                if (g.Key != null) _btnGrup.AddGroup(g.Key, g.ToArray());
            foreach (var ver in OgeVerButonlari())
                if (OgeAlButonu(ver.Tag as string) is Button al) _btnGrup.AddGroup(al, ver);

            foreach (var k in BantSecicileri().Concat(KulakcikSecicileri())) SeciciRenk(k);

            VizrtExt.GosterDevam = KjTipleri.Oynatma == "goster_devam";
            VizrtExt.KatmanSahnesi = Sahne;

            // Oge gruplari (logo listesi): tek liste + VER / AL
            foreach (var liste in grp_Kumanda.Controls.OfType<ComboBox>().Where(c => c.Name.StartsWith("cmb_ogegrup_")))
            {
                liste.Items.Clear();
                foreach (var o in KjTipleri.Ogeler.Where(o => o.Grup == (liste.Tag as string))) liste.Items.Add(o);
                if (liste.Items.Count > 0) liste.SelectedIndex = 0;
            }

            // AL butonlari hep aciktir (duruma bakmadan gonderir)
            btn_KjAl.Enabled = true;
            foreach (var al in grp_Kumanda.Controls.OfType<Button>().Where(b => b.Name.StartsWith("btn_ozel_") && b.Name.EndsWith("_al"))) al.Enabled = true;

            IsimleriHazirla();
            if (FonKutusu is { } fon)
            {
                fon.Items.Clear();
                foreach (var f in KjTipleri.FonSecenekleri) fon.Items.Add(f);
                int i = fon.Items.IndexOf(KjTipleri.FonVarsayilan);
                if (fon.Items.Count > 0) fon.SelectedIndex = Math.Max(0, i);
            }
            KeyPreview = true;
            KeyDown += Kisayol_KeyDown;

            // KELEBEK: sahneleri KelebekTipleri.Sahne.cs'te; ikinci motorda (GRAFIK-1) calisir
            if (VizrtExt.Dokum != null) BeginInvoke(new Action(async () => await DokumCalistirAsync()));   // "/dokum": senaryoyu oynat, kapan

            // GRAFIK penceresi: KELEBEK sekmesi + her grafik klasoru icin bir sekme (yalnizca uygulamada tanimli olanlar)
            btn_Kelebek.Text = GrafikTipleri.Tumu.Count > 0 ? "GRAFİK" : "KELEBEK";
            btn_Kelebek.Enabled = KelebekTipleri.Tumu.Count > 0 || GrafikTipleri.Tumu.Count > 0;
            btn_Kelebek.Click += (s, e) =>
            {
                if (grafikForm == null || grafikForm.IsDisposed) grafikForm = new GrafikForm(VizGrafik, (a, b) => Log.Log(a, b));
                grafikForm.Show();
                grafikForm.Activate();
            };
            FormClosing += (s, e) => grafikForm?.Kaydet();
        }

        private GrafikForm? grafikForm;

        /// <summary>
        /// Kisayol: buton yazisinin sonundaki "(F3)" gibi tus o butona basar. F7 / F8 Main.cs'te islenir.
        /// Tusu degistirmek icin Designer'da buton yazisini degistirmek yeter.
        /// </summary>
        private void Kisayol_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.Modifiers != Keys.None || e.KeyCode < Keys.F1 || e.KeyCode > Keys.F12 || e.KeyCode is Keys.F7 or Keys.F8) return;
            string ek = "(" + e.KeyCode + ")";
            var b = grp_Kumanda.Controls.OfType<Button>().FirstOrDefault(x => x.Text.TrimEnd().EndsWith(ek, StringComparison.OrdinalIgnoreCase));
            if (b == null) return;
            e.Handled = e.SuppressKeyPress = true;
            Log?.Reji("Kısayol", b.Text);
            if (b.Enabled) b.PerformClick();
        }

        // =====================================================================
        //  ISIMLER LISTESI (isim + unvan; ISIM / TELEFON gibi ozel turlerin metin kaynagi)
        // =====================================================================
        private void IsimleriHazirla()
        {
            if (IsimListesi is not { } g) return;
            g.Columns.Clear();
            g.Columns.Add("col_isim", "İSİM");
            g.Columns.Add("col_titr", "TİTR / ÜNVAN");
            g.Columns[0].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            g.Columns[1].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            g.DefaultCellStyle.BackColor = Color.Honeydew;
            g.EditMode = DataGridViewEditMode.EditOnKeystroke;   // F2 kisayol olarak kullanilabilsin
            g.Rows.Clear();
            try
            {
                var liste = File.Exists(IsimDosyasi)
                    ? JsonSerializer.Deserialize<List<IsimKaydi>>(File.ReadAllText(IsimDosyasi)) ?? new List<IsimKaydi>()
                    : KjTipleri.IsimOrnekleri.Select(x => new IsimKaydi { Isim = x.Isim, Titr = x.Titr }).ToList();
                foreach (var k in liste) g.Rows.Add(k.Isim, k.Titr);
            }
            catch (Exception ex)
            {
                Log.Log("İSİMLER", "isimler.json okunamadı: " + ex.Message);
            }
        }

        private void IsimleriKaydet()
        {
            if (IsimListesi is not { } g) return;
            g.EndEdit();
            var liste = new List<IsimKaydi>();
            foreach (DataGridViewRow r in g.Rows)
            {
                if (r.IsNewRow) continue;
                string isim = r.Cells[0].Value?.ToString() ?? "", titr = r.Cells[1].Value?.ToString() ?? "";
                if (isim.Trim().Length + titr.Trim().Length > 0) liste.Add(new IsimKaydi { Isim = isim, Titr = titr });
            }
            try
            {
                var ayar = new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
                File.WriteAllText(IsimDosyasi, JsonSerializer.Serialize(liste, ayar));
                Log.Log("İSİMLER", $"Kaydedildi ({liste.Count} satır)");
            }
            catch (Exception ex)
            {
                MessageBox.Show("isimler.json yazılamadı: " + ex.Message, "Kayıt hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btn_IsimKaydet_Click(object? sender, EventArgs e) => IsimleriKaydet();

        private void btn_IsimSil_Click(object? sender, EventArgs e)
        {
            if (IsimListesi is not { } g) return;
            var r = g.SelectedRows.Count > 0 ? g.SelectedRows[0] : g.CurrentRow;
            if (r == null || r.IsNewRow) return;
            g.Rows.Remove(r);
            IsimleriKaydet();
        }

        /// <summary>Fotografli tur icin GOZAT (Tag = tur kodu). Dosya yolu engine'in gorebildigi bir yol olmalidir.</summary>
        private void btn_ozel_gozat_Click(object? sender, EventArgs e)
        {
            if (sender is not Button b || b.Tag is not string kod) return;
            using var d = new OpenFileDialog { Filter = "Resimler|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tga|Tüm dosyalar|*.*" };
            if (d.ShowDialog(this) != DialogResult.OK) return;
            var lbl = Kontrol<Label>("lbl_ozel_", kod);
            if (d.FileName.Contains(' '))
            {
                resimDosyalari.Remove(kod);
                if (lbl != null) lbl.Text = "DOSYA ADINDA BOŞLUK VAR!";
                return;
            }
            resimDosyalari[kod] = d.FileName;
            if (lbl != null) lbl.Text = Path.GetFileName(d.FileName);
        }

        /// <summary>FON (zemin) ayarlarini secime gore gonderir. Hedef: alan, tur kodu ya da oge anahtari.</summary>
        private void FonUygula(params string?[] hedefler)
        {
            if (FonKutusu is not { } kutu || KjTipleri.FonAyarlari.Count == 0) return;
            foreach (var a in KjTipleri.FonAyarlari)
            {
                if (!hedefler.Any(h => string.Equals(h, a.Hedef, StringComparison.OrdinalIgnoreCase))) continue;
                if (!a.Degerler.TryGetValue(kutu.Text, out var deger) && !a.Degerler.TryGetValue("*", out deger)) continue;
                switch (a.Tip)
                {
                    case "imageclip": VizReji.SetImageClipFile(Sahne, a.Yol, deger); break;
                    case "image": VizReji.SetImageFile(Sahne, a.Yol, deger); break;
                    case "director":
                        if (deger.Equals("REVERSE", StringComparison.OrdinalIgnoreCase)) VizReji.StartReverse(Sahne, a.Yol);
                        else VizReji.Start(Sahne, a.Yol);
                        break;
                }
            }
        }

        // =====================================================================
        //  LISTELER
        // =====================================================================
        private void BolumleriYukle()
        {
            dgv_Bolumler.Rows.Clear();
            int sira = 1;
            foreach (var b in SDC.Kj.Bolumler)
            {
                int r = dgv_Bolumler.Rows.Add(sira++.ToString(), b.Baslik);
                dgv_Bolumler.Rows[r].Tag = b;
            }
            if (dgv_Bolumler.Rows.Count > 0)
            {
                dgv_Bolumler.ClearSelection();
                dgv_Bolumler.Rows[0].Selected = true;
            }
            KjListesiniDoldur();
        }

        private void KjListesiniDoldur()
        {
            dgv_KjListesi.Rows.Clear();
            yayindakiSatir = -1;
            var bolum = SeciliBolum;
            if (bolum == null) return;
            int sira = 1;
            foreach (var kj in bolum.Kjler)
            {
                string tur = KjTipleri.Bul(kj.Tur)?.Kod ?? kj.Tur;
                string kul = KjTipleri.KulakcikBul(kj.Kulakcik)?.Anahtar ?? "";
                int r = dgv_KjListesi.Rows.Add(sira++.ToString(), tur, kul, kj.Satir1, kj.Satir2);
                dgv_KjListesi.Rows[r].Tag = kj;
            }
        }

        private void dgv_Bolumler_SelectionChanged(object? sender, EventArgs e)
        {
            if (SDC == null) return;
            KjListesiniDoldur();
        }

        /// <summary>Satir secilince bant, kulakcik ve basilacak ana buton satirin degerlerine gore ayarlanir.</summary>
        private void dgv_KjListesi_SelectionChanged(object? sender, EventArgs e)
        {
            var row = SeciliKjSatiri;
            var tip = row == null ? null : KjTipleri.Bul(Hucre(row, ColTur));
            lbl_Tur.Text = tip == null ? "-" : $"{tip.Etiket} ({(tip.CiftSatir ? "çift satır" : "tek satır")})";
            if (row == null || tip == null) { AnaButonuIsaretle(null); return; }

            SeciciSec(KulakcikSecicileri(), Hucre(row, ColKul));

            var ayr = KjTipleri.Ayristir(tip.Kod);
            if (ayr == null)   // ozel tur (kendi butonu var)
            {
                AnaButonuIsaretle(OzelButonlari().FirstOrDefault(b => string.Equals(b.Tag as string, tip.Kod, StringComparison.OrdinalIgnoreCase)));
                return;
            }
            SeciciSec(BantSecicileri(), ayr.Value.Anahtar);
            if (Hucre(row, ColKul).Length == 0) SeciciSec(KulakcikSecicileri(), BagliKulakcik(ayr.Value.Anahtar));
            bool cift = ayr.Value.Cift ?? !string.IsNullOrWhiteSpace(Hucre(row, ColS2));
            AnaButonuIsaretle(cift ? btn_cift_ver : btn_tek_ver);
        }

        private void txt_Ara_TextChanged(object? sender, EventArgs e)
        {
            string q = txt_Ara.Text.Trim().ToUpper(Tr);
            foreach (DataGridViewRow row in dgv_Bolumler.Rows)
            {
                string baslik = (row.Cells[1].Value?.ToString() ?? "").ToUpper(Tr);
                row.Visible = q.Length == 0 || baslik.Contains(q) || row.Selected;
            }
        }

        private void btn_AraTemizle_Click(object? sender, EventArgs e) => txt_Ara.Text = "";

        // =====================================================================
        //  DUZENLEME (JSON)
        // =====================================================================
        private void KjListesiniKaydet()
        {
            var bolum = SeciliBolum;
            if (bolum == null) return;
            dgv_KjListesi.EndEdit();
            var yeni = new List<KjKaydi>();
            foreach (DataGridViewRow row in dgv_KjListesi.Rows)
            {
                if (row.IsNewRow) continue;
                var kj = row.Tag as KjKaydi ?? new KjKaydi();
                kj.Tur = Hucre(row, ColTur) is { Length: > 0 } t ? t : (KjTipleri.Tumu.FirstOrDefault()?.Kod ?? "");
                kj.Kulakcik = Hucre(row, ColKul);
                kj.Satir1 = Hucre(row, ColS1);
                kj.Satir2 = Hucre(row, ColS2);
                row.Tag = kj;
                yeni.Add(kj);
            }
            bolum.Kjler = yeni;
            try
            {
                SDC.KjKaydet();
                Log.Log("KJ LİSTESİ", $"Kaydedildi: {bolum.Baslik} ({yeni.Count} satır)");
            }
            catch (Exception ex)
            {
                MessageBox.Show("kj_list.json yazılamadı: " + ex.Message, "Kayıt hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            SiraNolariniGuncelle();
        }

        private void SiraNolariniGuncelle()
        {
            int sira = 1;
            foreach (DataGridViewRow row in dgv_KjListesi.Rows)
                if (!row.IsNewRow) row.Cells[ColSira].Value = (sira++).ToString();
        }

        private void btn_Kaydet_Click(object? sender, EventArgs e) => KjListesiniKaydet();

        private void btn_Sil_Click(object? sender, EventArgs e)
        {
            var row = SeciliKjSatiri;
            if (row == null) return;
            if (MessageBox.Show("Seçili KJ silinecek. Emin misiniz?", "KJ Sil", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            if (row.Index == yayindakiSatir) yayindakiSatir = -1;
            dgv_KjListesi.Rows.Remove(row);
            KjListesiniKaydet();
        }

        private void btn_Yukari_Click(object? sender, EventArgs e) => SatirTasi(-1);
        private void btn_Asagi_Click(object? sender, EventArgs e) => SatirTasi(+1);

        private void SatirTasi(int yon)
        {
            var row = SeciliKjSatiri;
            if (row == null) return;
            int i = row.Index, j = i + yon;
            if (j < 0 || j >= dgv_KjListesi.Rows.Count) return;
            YayinIsaretiniTemizle();
            dgv_KjListesi.Rows.RemoveAt(i);
            dgv_KjListesi.Rows.Insert(j, row);
            dgv_KjListesi.ClearSelection();
            dgv_KjListesi.Rows[j].Selected = true;
            KjListesiniKaydet();
        }

        private void btn_YeniEkle_Click(object? sender, EventArgs e)
        {
            if (SeciliBolum == null) { MessageBox.Show("Önce soldan bir bölüm seçin."); return; }
            if (cmb_YeniTur.SelectedItem is not KjTipi tip) return;
            var kj = new KjKaydi { Tur = tip.Kod, Kulakcik = SeciliKulakcikAnahtari(), Satir1 = txt_AcilUst.Text, Satir2 = tip.CiftSatir ? txt_AcilAlt.Text : "" };
            int r = dgv_KjListesi.Rows.Add("", kj.Tur, kj.Kulakcik, kj.Satir1, kj.Satir2);
            dgv_KjListesi.Rows[r].Tag = kj;
            dgv_KjListesi.ClearSelection();
            dgv_KjListesi.Rows[r].Selected = true;
            KjListesiniKaydet();
        }

        // =====================================================================
        //  BANT / KULAKCIK SECICILERI (tek secimli, biri hep secili)
        // =====================================================================
        private bool seciciKilit;

        private IEnumerable<CheckBox> BantSecicileri() =>
            grp_Kumanda.Controls.OfType<CheckBox>().Where(c => c.Name.StartsWith("cbx_bant_"));

        private IEnumerable<CheckBox> KulakcikSecicileri() =>
            grp_Kumanda.Controls.OfType<CheckBox>().Where(c => c.Name.StartsWith("cbx_kul_"));

        private void Secici_CheckedChanged(object? sender, EventArgs e)
        {
            if (seciciKilit || sender is not CheckBox kutu) return;
            var grup = kutu.Name.StartsWith("cbx_bant_") ? BantSecicileri() : KulakcikSecicileri();
            seciciKilit = true;
            if (kutu.Checked)
            {
                foreach (var k in grup) if (k != kutu) k.Checked = false;
            }
            else if (!grup.Any(k => k.Checked))
            {
                kutu.Checked = true;   // biri hep secili kalir: secili olana tekrar basmak kaldirmaz
            }
            seciciKilit = false;
            foreach (var k in grup) SeciciRenk(k);
            // Bant secilince ona bagli kose (kulakcik) de secilir; reji sonradan degistirebilir
            if (kutu.Checked && kutu.Name.StartsWith("cbx_bant_")) SeciciSec(KulakcikSecicileri(), BagliKulakcik(kutu.Tag as string));
        }

        private static string BagliKulakcik(string? bantAnahtari) =>
            KjTipleri.Varyantlar.FirstOrDefault(v => v.Anahtar == (bantAnahtari ?? ""))?.Kulakcik ?? "";

        private static void SeciciRenk(CheckBox k)
        {
            bool bant = k.Name.StartsWith("cbx_bant_");
            k.BackColor = k.Checked ? (bant ? Color.Gold : Color.DeepSkyBlue) : Color.WhiteSmoke;
            k.ForeColor = k.Checked && !bant ? Color.White : Color.Black;
        }

        private void SeciciSec(IEnumerable<CheckBox> grup, string anahtar)
        {
            var liste = grup.ToList();
            if (liste.Count == 0) return;
            var hedef = liste.FirstOrDefault(k => (k.Tag as string ?? "") == anahtar)
                        ?? liste.FirstOrDefault(k => (k.Tag as string ?? "") == "") ?? liste[0];
            seciciKilit = true;
            foreach (var k in liste) k.Checked = k == hedef;
            seciciKilit = false;
            foreach (var k in liste) SeciciRenk(k);
        }

        private string SeciliBantAnahtari() => BantSecicileri().FirstOrDefault(k => k.Checked)?.Tag as string ?? "";
        private string SeciliKulakcikAnahtari() => KulakcikSecicileri().FirstOrDefault(k => k.Checked)?.Tag as string ?? "";

        // =====================================================================
        //  VER / AL
        // =====================================================================
        private async void btn_tek_ver_Click(object? sender, EventArgs e) =>
            await KjVerAsync(KjTipleri.Coz(SeciliBantAnahtari(), cift: false), btn_tek_ver, cift: false, kulakcikla: true);

        private async void btn_cift_ver_Click(object? sender, EventArgs e) =>
            await KjVerAsync(KjTipleri.Coz(SeciliBantAnahtari(), cift: true), btn_cift_ver, cift: true, kulakcikla: true);

        /// <summary>Ozel tur butonlarinin ortak olayi (Tag = tur kodu). Turun iki metin alani varsa iki satir da verilir; kulakcik eklenmez.</summary>
        private async void btn_ozel_ver_Click(object? sender, EventArgs e)
        {
            if (sender is not Button b) return;
            var tip = KjTipleri.Bul(b.Tag as string);
            await KjVerAsync(tip, b, cift: tip?.CiftSatir ?? false, kulakcikla: false);
        }

        private IEnumerable<Button> OzelButonlari() =>
            grp_Kumanda.Controls.OfType<Button>().Where(b => b.Name.StartsWith("btn_ozel_") && b.Name.EndsWith("_ver"));

        /// <summary>Ozel turun AL butonu: Tag = turun alani (ayni alani paylasanlar tek AL kullanir) ya da tur kodu.</summary>
        private Button? OzelAlButonu(string? kod)
        {
            var tip = KjTipleri.Bul(kod);
            return grp_Kumanda.Controls.OfType<Button>().FirstOrDefault(b => b.Name.StartsWith("btn_ozel_") && b.Name.EndsWith("_al")
                && (TagEsit(b, kod) || (tip != null && TagEsit(b, tip.Alan))));
        }

        /// <summary>Ozel tur AL butonlarinin ortak olayi (Tag = alan ya da tur kodu): o alanda ekranda ne varsa alir.</summary>
        private void btn_ozel_al_Click(object? sender, EventArgs e)
        {
            if (sender is not Button al || al.Tag is not string hedef) return;
            if (VizReji == null || !VizReji.isConnected) return;
            string alan = KjTipleri.Tumu.Any(t => string.Equals(t.Alan, hedef, StringComparison.OrdinalIgnoreCase))
                ? hedef : KjTipleri.Bul(hedef)?.Alan ?? hedef;
            var anahtar = yayin.Keys.FirstOrDefault(k => string.Equals(k, alan, StringComparison.OrdinalIgnoreCase));
            if (anahtar != null)
            {
                Log.Log(yayin[anahtar].Tip.Etiket + " ALINDI", "");
                AlanAl(anahtar, komut: true);
            }
            else if (ZorlaAl)   // uygulamanin kaydinda yok: yine de o alandaki turlerin cikislarini gonder
            {
                CikislariGonder(KjTipleri.Tumu.Where(t => string.Equals(t.Alan, alan, StringComparison.OrdinalIgnoreCase)));
                Log.Log(alan.ToUpper(Tr) + " AL (zorla)", "");
            }
            YayinDurumunuYaz();
        }

        private void btn_KjAl_Click(object? sender, EventArgs e) => KjAl();

        /// <summary>Turun AL butonu: ozel turun kendi AL'i, yoksa KJ AL.</summary>
        private Button AlButonu(KjTipi tip) => OzelAlButonu(tip.Kod) ?? btn_KjAl;

        /// <summary>Verilen turlerin cikislarini (yuva cikislari dahil, her biri bir kez) gonderir.</summary>
        private void CikislariGonder(IEnumerable<KjTipi> turler)
        {
            foreach (var cikis in turler.SelectMany(t => t.Cikislar).Distinct().ToList()) VizReji.Start(Sahne, cikis);
        }

        /// <summary>Alandaki grafigi kayittan duser, istenirse cikisini oynatir ve butonlarini eski haline getirir.</summary>
        private void AlanAl(string alan, bool komut)
        {
            if (!yayin.Remove(alan, out var d)) return;
            if (komut) foreach (var cikis in d.Tip.Cikislar) VizReji.Start(Sahne, cikis);
            var al = AlButonu(d.Tip);
            if (yayin.Values.All(x => AlButonu(x.Tip) != al))   // ayni AL'i kullanan baska grafik kalmadiysa
            {
                _btnGrup.HandleAlClick(al);
                al.Enabled = true;   // AL hep acik kalir
            }
        }

        // =====================================================================
        //  UST USTE BINENLER (kumanda.json: ozeller / ogeler[].cakisir)
        //  Kimlik: "bant" (alt bant, hangisi olursa), "ozel:KOD", "oge:anahtar". Biri verilirken oburu ekrandaysa
        //  once o alinir, kisa bir bekleme, sonra yenisi girer.
        // =====================================================================
        private bool Ekranda(string kimlik)
        {
            if (kimlik == "bant") return yayin.ContainsKey(KjTipleri.BantAlani);
            if (kimlik.StartsWith("ozel:")) return yayin.Values.Any(d => d.Tip.Kod == kimlik.Substring(5));
            if (kimlik.StartsWith("oge:")) return yayindakiOgeler.Contains(kimlik.Substring(4));
            return false;
        }

        /// <summary>Verilecek grafikle ust uste binen ve ekranda olanlari alir. Bir sey alindiysa true.</summary>
        private bool CakisanlariAl(string kimlik)
        {
            bool alindi = false;
            foreach (var (a, b) in KjTipleri.Cakismalar)
            {
                string? diger = a == kimlik ? b : b == kimlik ? a : null;
                if (diger == null || !Ekranda(diger)) continue;
                if (diger == "bant") KjAl();
                else if (diger.StartsWith("ozel:"))
                    foreach (var alan in yayin.Where(x => x.Value.Tip.Kod == diger.Substring(5)).Select(x => x.Key).ToList()) AlanAl(alan, komut: true);
                else OgeAl(diger.Substring(4));
                Log.Log("ÜST ÜSTE BİNEN ALINDI", diger + "  (verilen: " + kimlik + ")");
                alindi = true;
            }
            if (alindi) YayinDurumunuYaz();
            return alindi;
        }

        private async Task KjVerAsync(KjTipi? tip, Button buton, bool cift, bool kulakcikla)
        {
            if (VizReji == null || !VizReji.isConnected || kjMesgul) return;
            if (tip == null) { Uyar("Bu tür sahnede tanımlı değil."); return; }

            bool bant = tip.Alan == KjTipleri.BantAlani;
            string kaynak = bant ? "liste" : tip.Kaynak;
            bool listeden = false;

            // Metin: ozel turde kaynagina gore (ISIMLER listesi / kendi kutusu); bantta acil durumda kutulardan,
            // degilse secili KJ satirindan. TEKLI yalnizca ust satiri verir.
            string ust, alt;
            if (kaynak == "isim" && IsimListesi is { } isimler)
            {
                isimler.EndEdit();
                var r = isimler.SelectedRows.Count > 0 ? isimler.SelectedRows[0] : isimler.CurrentRow;
                if (r == null || r.IsNewRow) { Uyar("İSİMLER listesinden bir satır seçin."); return; }
                ust = r.Cells[0].Value?.ToString() ?? "";
                alt = r.Cells[1].Value?.ToString() ?? "";
            }
            else if (kaynak == "kutu" && Kontrol<TextBox>("txt_ozel_", tip.Kod) is { } kutu)
            {
                ust = kutu.Text;
                alt = "";
                if (ust.Trim().Length == 0) { Uyar(tip.Etiket + " yazısını yazın."); return; }
            }
            else if (cbx_AcilDurum.Checked)
            {
                ust = txt_AcilUst.Text;
                alt = txt_AcilAlt.Text;
            }
            else
            {
                var row = SeciliKjSatiri;
                if (row == null) return;
                dgv_KjListesi.EndEdit();
                ust = Hucre(row, ColS1);
                alt = Hucre(row, ColS2);
                listeden = true;
            }
            if (!cift) alt = "";
            if (tip.Alt == null && tip.AltTur == null) alt = "";   // tek satirlik turde alt satir yok: ayni yazi "ciftli" diye yeniden gonderilmesin

            // CIFTLI'de alt satir bossa tekli verilir (canli uygulamalardaki gibi)
            if (bant && cift && string.IsNullOrWhiteSpace(alt) && KjTipleri.Coz(SeciliBantAnahtari(), cift: false) is { } tek)
            {
                tip = tek;
                buton = btn_tek_ver;
                cift = false;
            }

            // Fotografli tur: dosya adinda bosluk olmamali (engine komutu bosluktan boler)
            string? resim = null;
            if (tip.Resim != null)
            {
                resimDosyalari.TryGetValue(tip.Kod, out resim);
                if (string.IsNullOrWhiteSpace(resim)) resim = tip.ResimVarsayilan;
            }

            // Ayni alana art arda tiklama yutulur
            if (sonVer.TryGetValue(tip.Alan, out var son) && (DateTime.Now - son).TotalMilliseconds < TiklamaEngeliMs) return;
            sonVer[tip.Alan] = DateTime.Now;

            kjMesgul = true;
            try
            {
                yayin.TryGetValue(tip.Alan, out var onceki);

                // Ayni tur ayni metinle zaten ekranda: bir sey gonderme
                if (onceki != null && onceki.Tip == tip && onceki.Ust == ust && onceki.Alt == alt)
                {
                    if (listeden) SonrakiSatiraGec();
                    return;
                }

                SahneyiHazirla();

                // Ust uste binen baska grafik ekrandaysa once o alinir
                if (CakisanlariAl(bant ? "bant" : "ozel:" + tip.Kod)) await Bekle(CakismaBeklemeMs);

                // Ayni alanda baska tur yayinda. Cikislari ortaksa (tekli <-> ciftli) dogrudan IN; degilse once OUT, bekle.
                if (onceki != null && onceki.Tip != tip)
                {
                    bool ortakCikis = onceki.Tip.Cikis == tip.Cikis;
                    AlanAl(tip.Alan, komut: !ortakCikis);
                    if (!ortakCikis) await Bekle(bant ? TurGecisBeklemeMs : OzelGecisBeklemeMs);
                    onceki = null;
                }
                // Yuvasi olmayan ozel tur yayindayken yeni yazi (canli uygulamalardaki gibi): OUT, bekleme, sonra IN
                else if (onceki != null && !bant && tip.Yuvalar.Count == 0)
                {
                    foreach (var c in tip.Cikislar) VizReji.Start(Sahne, c);
                    await Bekle(OzelDegisBeklemeMs);
                }

                if (tip.AltTur != null && KjTipleri.Bul(tip.AltTur) is { } altTip)
                {
                    FonUygula(tip.Alan, tip.Kod);
                    yayin[tip.Alan] = SatirliVer(tip, altTip, onceki, ust, alt, cift, out int bekle1, out Action? sonra);
                    if (sonra != null)
                    {
                        await Bekle(bekle1);
                        sonra();
                    }
                }
                else
                {

                if (onceki != null && tip.Degisim != null)
                {
                    // Degisim (intra) animasyonu: yazi yazilir, grafik alinmadan degisim oynar (sahne yaziyi kendisi tasir)
                    FonUygula(tip.Alan, tip.Kod);
                    VizReji.SetTextPath(Sahne, tip.Ust, ust);
                    foreach (var g in tip.Gorunur) VizReji.SetActivePath(Sahne, g, true);
                    VizReji.Start(Sahne, tip.Degisim);
                    yayin[tip.Alan] = new AlanDurumu(tip, 0, ust, alt);
                }
                else
                {
                // Ayni tur yayindayken yeni metin: yuvasi varsa siradaki yuvaya gec (grafik alinmaz)
                int yuva = onceki != null && tip.Yuvalar.Count > 0 ? (onceki.Yuva + 1) % (tip.Yuvalar.Count + 1) : 0;
                var (giris, ustYol, altYol, ayirac) = tip.Yuva(yuva);

                FonUygula(tip.Alan, tip.Kod);
                VizReji.SetTextPath(Sahne, ustYol, ust);
                if (altYol != null) VizReji.SetTextPath(Sahne, altYol, alt);
                if (ayirac != null) VizReji.SetActivePath(Sahne, ayirac, !string.IsNullOrWhiteSpace(alt));
                foreach (var g in tip.Gorunur) VizReji.SetActivePath(Sahne, g, true);
                if (tip.Resim != null && !string.IsNullOrWhiteSpace(resim))
                {
                    VizReji.SetImageFile(Sahne, tip.Resim, resim);
                    await Bekle(ResimBeklemeMs);
                }
                VizReji.Start(Sahne, giris);
                foreach (var ek in tip.EkGiris) VizReji.Start(Sahne, ek);
                yayin[tip.Alan] = new AlanDurumu(tip, yuva, ust, alt);
                }
                }

                // Kulakcik bandin parcasidir: yalnizca bant verilirken guncellenir; ozel tur kulakciga dokunmaz
                if (bant) await KulakcigiGuncelleAsync(kulakcikla ? SeciliKulakcikAnahtari() : "");

                _btnGrup.HandleVerClick(buton);
                AlButonu(tip).Enabled = true;
                YayinDurumunuYaz();
                if (listeden) { YayinSatiriniIsaretle(); SonrakiSatiraGec(); }

                // Bantla gelen ogeler (program logosu) her bantla birlikte girer
                if (bant)
                    foreach (var o in KjTipleri.Ogeler.Where(o => o.Bantla && !yayindakiOgeler.Contains(o.Anahtar)).ToList()) await OgeVerAsync(o);
                // "KJ ile" kutusu isaretli ogeler (yazili logo gibi) bantla birlikte verilir
                if (bant)
                    foreach (var c in grp_Kumanda.Controls.OfType<CheckBox>().Where(c => c.Name.StartsWith("cbx_ogekj_") && c.Checked).ToList())
                        if (KjTipleri.OgeBul(c.Tag as string) is { } o && !yayindakiOgeler.Contains(o.Anahtar)) await OgeVerAsync(o);
                Log.Log($"KJ VERİLDİ ({tip.Kod}{(aktifKulakcik.Length > 0 ? " + " + aktifKulakcik : "")})", $"Üst: {ust} | Alt: {alt}");
            }
            finally
            {
                kjMesgul = false;
            }
        }

        /// <summary>
        /// Satir bazli bant (canli NTR HT akisi). Hemen gonderilecek komutlari gonderir; beklemeden sonra gonderilecekler
        /// "sonra" ile doner (cagiran bekle ms bekleyip calistirir). Donus: yeni yayin durumu.
        ///   ilk giris      : ust yaz, ust IN, alt cikis, alt yuvalari bosalt; ciftliyse bekle, alt yaz, alt IN
        ///   tekli -> tekli : yazi degistiyse ust satir siradaki yuvaya gecer
        ///   tekli -> ciftli: ust (degistiyse) doner; alt yaz, alt IN
        ///   ciftli -> ciftli: degisen satir(lar) kendi yuvasinda doner
        ///   ciftli -> tekli: alt cikis, bekle, ust (degistiyse) doner
        /// </summary>
        private AlanDurumu SatirliVer(KjTipi tip, KjTipi altTip, AlanDurumu? onceki, string ust, string alt, bool cift,
                                      out int bekle, out Action? sonra)
        {
            bekle = 0;
            sonra = null;
            void UstYaz(int y) { var (g, yol, _, _) = tip.Yuva(y); VizReji.SetTextPath(Sahne, yol, ust); VizReji.Start(Sahne, g); }
            void AltYaz(int y) { var (g, yol, _, _) = altTip.Yuva(y); VizReji.SetTextPath(Sahne, yol, alt); VizReji.Start(Sahne, g); }
            int Sonraki(KjTipi t, int y) => t.Yuvalar.Count > 0 ? (y + 1) % (t.Yuvalar.Count + 1) : 0;

            if (onceki == null)   // ilk giris
            {
                UstYaz(0);
                if (tip.AltCikis != null) VizReji.Start(Sahne, tip.AltCikis);
                for (int i = 0; i <= altTip.Yuvalar.Count; i++) VizReji.SetTextPath(Sahne, altTip.Yuva(i).Ust, "");
                if (cift)
                {
                    bekle = SatirBeklemeMs;
                    sonra = () => AltYaz(0);
                }
                return new AlanDurumu(tip, 0, ust, alt, cift ? 0 : -1);
            }

            bool altVar = onceki.AltYuva >= 0;
            int ustYuva = onceki.Ust == ust ? onceki.Yuva : Sonraki(tip, onceki.Yuva);
            int altYuva = -1;
            if (!cift && altVar)   // ciftliden tekliye: once alt satir cikar
            {
                if (tip.AltCikis != null) VizReji.Start(Sahne, tip.AltCikis);
                if (onceki.Ust != ust)
                {
                    bekle = SatirBeklemeMs;
                    sonra = () => UstYaz(ustYuva);
                }
                return new AlanDurumu(tip, ustYuva, ust, "", -1);
            }
            if (onceki.Ust != ust) UstYaz(ustYuva);
            if (cift)
            {
                altYuva = !altVar ? 0 : onceki.Alt == alt ? onceki.AltYuva : Sonraki(altTip, onceki.AltYuva);
                if (!altVar || onceki.Alt != alt) AltYaz(altYuva);
            }
            return new AlanDurumu(tip, ustYuva, ust, cift ? alt : "", altYuva);
        }

        /// <summary>Kulakcik degisimi: eskisi cikar, kisa bekleme, yenisi girer (ikisi ayni yerde durur).</summary>
        private async Task KulakcigiGuncelleAsync(string hedef)
        {
            if (aktifKulakcik == hedef) return;
            var eski = KjTipleri.KulakcikBul(aktifKulakcik);
            var yeni = KjTipleri.KulakcikBul(hedef);
            aktifKulakcik = yeni?.Anahtar ?? "";
            if (eski != null) VizReji.Start(Sahne, eski.Cikis);
            if (eski != null && yeni != null) await Bekle(KulakcikGecisBeklemeMs);
            if (yeni != null) VizReji.Start(Sahne, yeni.Giris);
        }

        private void KulakcigiAl()
        {
            if (KjTipleri.KulakcikBul(aktifKulakcik) is { } eski) VizReji.Start(Sahne, eski.Cikis);
            aktifKulakcik = "";
        }

        /// <summary>KJ AL (F7): bandi ve kulakcigi alir. Kendi AL butonu olmayan ozel turler (eski panel) de bununla alinir.</summary>
        private void KjAl()
        {
            if (VizReji == null || !VizReji.isConnected) return;
            var alanlar = yayin.Where(x => AlButonu(x.Value.Tip) == btn_KjAl).Select(x => x.Key).ToList();
            foreach (var alan in alanlar)
            {
                Log.Log("KJ ALINDI", yayin[alan].Tip.Kod);
                AlanAl(alan, komut: true);
            }
            if (ZorlaAl && !alanlar.Contains(KjTipleri.BantAlani) && KjTipleri.Coz(SeciliBantAnahtari(), cift: false) is { } secili)
            {
                // Kayitta bant yok (uygulama yeniden acilmis olabilir): secili bandin cikisini yine de gonder
                SahneyiHazirla();
                CikislariGonder(new[] { secili });
                Log.Log("KJ AL (zorla)", secili.Kod);
            }
            KulakcigiAl();
            foreach (var o in KjTipleri.Ogeler.Where(o => o.Bantla).ToList())   // bantla gelen logo bantla birlikte cikar
            {
                if (ZorlaAl && !yayindakiOgeler.Contains(o.Anahtar)) VizReji.Start(Sahne, o.Cikis);   // kayitta yoksa da gonder
                OgeAl(o.Anahtar);
            }
            _btnGrup.HandleAlClick(btn_KjAl);
            btn_KjAl.Enabled = true;
            YayinDurumunuYaz();
            YayinIsaretiniTemizle();
        }

        private void YayinDurumunuYaz()
        {
            if (yayin.Count == 0) { lbl_YayinTuru.Text = "YAYINDA: -"; return; }
            var kul = KjTipleri.KulakcikBul(aktifKulakcik);
            var adlar = yayin.OrderBy(x => x.Key != KjTipleri.BantAlani).Select(x => x.Value.Tip.Etiket);
            lbl_YayinTuru.Text = "YAYINDA: " + string.Join("  |  ", adlar) + (kul != null ? "  +  " + kul.Etiket : "");
        }

        // =====================================================================
        //  LOGO / SOSYAL MEDYA / AZ SONRA KAPAK (metinsiz, ayri VER/AL)
        // =====================================================================
        private readonly HashSet<string> yayindakiOgeler = new HashSet<string>();

        private IEnumerable<Button> OgeVerButonlari() =>
            grp_Kumanda.Controls.OfType<Button>().Where(b => b.Name.StartsWith("btn_oge_") && b.Name.EndsWith("_ver"));

        private Button? OgeAlButonu(string? anahtar) =>
            grp_Kumanda.Controls.OfType<Button>().FirstOrDefault(b => b.Name.StartsWith("btn_oge_") && b.Name.EndsWith("_al") && (b.Tag as string) == anahtar);

        /// <summary>Oge VER butonlarinin ortak olayi (Tag = oge anahtari).</summary>
        private async void btn_oge_ver_Click(object? sender, EventArgs e)
        {
            if (sender is Button ver && KjTipleri.OgeBul(ver.Tag as string) is { } oge) await OgeVerAsync(oge);
        }

        private async Task OgeVerAsync(KjTipleri.Oge oge)
        {
            if (VizReji == null || !VizReji.isConnected) return;
            SahneyiHazirla();
            if (oge.BandiAl && yayin.ContainsKey(KjTipleri.BantAlani))
            {
                KjAl();
                await Bekle(BantAlmaBeklemeMs);
            }
            if (CakisanlariAl("oge:" + oge.Anahtar)) await Bekle(CakismaBeklemeMs);
            FonUygula(oge.Anahtar);
            // Yazi: cok satirli kutudan (satirlar oldugu gibi) ya da hazir secenek listesinden
            string metin = Kontrol<TextBox>("txt_oge_", oge.Anahtar) is { } yazi
                ? string.Join("\n", yazi.Lines.Select(x => x.Trim()).Where(x => x.Length > 0))
                : Kontrol<ComboBox>("cmb_oge_", oge.Anahtar)?.Text.Replace("\\n", "\n") ?? "";
            if (oge.Metin != null && metin.Trim().Length > 0)
                VizReji.SetTextPath(Sahne, oge.Metin, metin);
            foreach (var g in oge.Gorunur) VizReji.SetActivePath(Sahne, g, true);
            VizReji.Start(Sahne, oge.Giris);
            yayindakiOgeler.Add(oge.Anahtar);
            if (OgeVerButonlari().FirstOrDefault(b => TagEsit(b, oge.Anahtar)) is Button ver) _btnGrup.HandleVerClick(ver);
            if (OgeAlButonu(oge.Anahtar) is Button al) al.Enabled = true;
            if (oge.OtoAlSn > 0 && (Kontrol<CheckBox>("cbx_ogeoto_", oge.Anahtar)?.Checked ?? true)) OtoAlKur(oge);
            Log.Log(oge.Etiket + " VERİLDİ", metin.Replace("\n", " / "));
        }

        /// <summary>Sureli alma: VER'den OtoAlSn saniye sonra oge kendiliginden alinir.</summary>
        private void OtoAlKur(KjTipleri.Oge oge)
        {
            OtoAlDurdur(oge.Anahtar);
            var t = new System.Windows.Forms.Timer { Interval = oge.OtoAlSn * 1000 };
            t.Tick += (s, e) => OgeAl(oge.Anahtar);
            otoAl[oge.Anahtar] = t;
            t.Start();
        }

        private void OtoAlDurdur(string anahtar)
        {
            if (!otoAl.Remove(anahtar, out var t)) return;
            t.Stop();
            t.Dispose();
        }

        /// <summary>Oge grubu (logo listesi) VER: listede secili ogeyi verir (Tag = grup adi).</summary>
        private async void btn_ogegrup_ver_Click(object? sender, EventArgs e)
        {
            if (sender is Button b && Kontrol<ComboBox>("cmb_ogegrup_", b.Tag as string)?.SelectedItem is KjTipleri.Oge oge) await OgeVerAsync(oge);
        }

        /// <summary>Oge grubu AL: listede secili oge ekrandaysa onu, degilse grubun ekrandaki butun ogelerini alir.</summary>
        private void btn_ogegrup_al_Click(object? sender, EventArgs e)
        {
            if (sender is not Button b) return;
            var secili = Kontrol<ComboBox>("cmb_ogegrup_", b.Tag as string)?.SelectedItem as KjTipleri.Oge;
            if (secili != null && yayindakiOgeler.Contains(secili.Anahtar)) { OgeAl(secili.Anahtar); return; }
            var acik = KjTipleri.Ogeler.Where(o => o.Grup == (b.Tag as string) && yayindakiOgeler.Contains(o.Anahtar)).ToList();
            foreach (var o in acik) OgeAl(o.Anahtar);
            if (ZorlaAl && acik.Count == 0 && secili != null && VizReji != null && VizReji.isConnected) VizReji.Start(Sahne, secili.Cikis);   // kayitta yok: yine de gonder
        }

        /// <summary>Metinsiz oge AL butonlarinin ortak olayi (Tag = oge anahtari).</summary>
        private void btn_oge_al_Click(object? sender, EventArgs e)
        {
            if (sender is Button al) OgeAl(al.Tag as string);
        }

        private void OgeAl(string? anahtar)
        {
            if (KjTipleri.OgeBul(anahtar) is not { } oge) return;
            OtoAlDurdur(oge.Anahtar);
            if (VizReji == null || !VizReji.isConnected) return;
            if (yayindakiOgeler.Remove(oge.Anahtar)) VizReji.Start(Sahne, oge.Cikis);
            if (OgeAlButonu(oge.Anahtar) is Button al)
            {
                _btnGrup.HandleAlClick(al);
                al.Enabled = false;
            }
            Log.Log(oge.Etiket + " ALINDI", "");
        }

        private void btn_TumunuAl_Click(object? sender, EventArgs e)
        {
            if (VizReji == null || !VizReji.isConnected) return;
            VizrtExt.TekSefer = new HashSet<string>();
            try
            {
                KjAl();
                foreach (var alan in yayin.Keys.ToList()) AlanAl(alan, komut: true);   // ozel turler
                foreach (var anahtar in yayindakiOgeler.ToList()) OgeAl(anahtar);
                // Canli uygulamalardaki gibi duruma bakmadan: ana bant, isim / telefon turleri ve yazili logo her zaman alinir
                if (ZorlaAl)
                {
                    CikislariGonder(KjTipleri.Tumu.Where(t => t.Kaynak == "isim" || t == KjTipleri.Coz("", cift: false)));
                    foreach (var o in KjTipleri.Ogeler.Where(o => o.Metin != null)) VizReji.Start(Sahne, o.Cikis);
                }
            }
            finally { VizrtExt.TekSefer = null; }
            YayinDurumunuYaz();
            _btnGrup.ResetAllGroups();
            Log.Log("TÜMÜNÜ AL", "");
        }

        /// <summary>SIFIRLA sonrasi: komut gondermeden yayin durumunu temizler.</summary>
        private void YayinDurumunuSifirla()
        {
            yayin.Clear();
            aktifKulakcik = "";
            yayindakiOgeler.Clear();
            foreach (var a in otoAl.Keys.ToList()) OtoAlDurdur(a);
            sonVer.Clear();
            VizrtExt.StageSifirla();
            btn_KjAl.Enabled = true;
            foreach (var ver in OzelButonlari()) if (OzelAlButonu(ver.Tag as string) is Button ozelAl) ozelAl.Enabled = true;
            foreach (var ver in OgeVerButonlari()) if (OgeAlButonu(ver.Tag as string) is Button al) al.Enabled = false;
            YayinDurumunuYaz();
            _btnGrup.ResetAllGroups();
            YayinIsaretiniTemizle();
        }

        /// <summary>Secili satir icin basilacak ana butonu kalin mavi cerceveyle gosterir.</summary>
        private void AnaButonuIsaretle(Button? hedef)
        {
            foreach (var b in new[] { btn_tek_ver, btn_cift_ver }.Concat(OzelButonlari()))
            {
                b.FlatAppearance.BorderSize = b == hedef ? 4 : 1;
                b.FlatAppearance.BorderColor = b == hedef ? Color.Blue : Color.Black;
            }
        }

        private void cbx_AcilDurum_CheckedChanged(object? sender, EventArgs e)
        {
            // Yalnizca metin kaynagini degistirir; sahneye komut gondermez.
            cbx_AcilDurum.BackColor = cbx_AcilDurum.Checked ? Color.Red : SystemColors.Control;
            cbx_AcilDurum.ForeColor = cbx_AcilDurum.Checked ? Color.White : Color.Red;
        }

        // =====================================================================
        //  LISTEDE YAYIN ISARETI
        // =====================================================================
        private void YayinSatiriniIsaretle()
        {
            YayinIsaretiniTemizle();
            var row = SeciliKjSatiri;
            if (row == null) return;
            yayindakiSatir = row.Index;
            row.DefaultCellStyle.BackColor = Color.Red;
            row.DefaultCellStyle.ForeColor = Color.White;
            row.DefaultCellStyle.SelectionBackColor = Color.DarkRed;
        }

        private void YayinIsaretiniTemizle()
        {
            if (yayindakiSatir >= 0 && yayindakiSatir < dgv_KjListesi.Rows.Count)
            {
                var st = dgv_KjListesi.Rows[yayindakiSatir].DefaultCellStyle;
                st.BackColor = Color.Empty;
                st.ForeColor = Color.Empty;
                st.SelectionBackColor = Color.Empty;
            }
            yayindakiSatir = -1;
        }

        private void SonrakiSatiraGec()
        {
            var row = SeciliKjSatiri;
            if (row == null || row.Index >= dgv_KjListesi.Rows.Count - 1) return;
            int j = row.Index + 1;
            dgv_KjListesi.ClearSelection();
            dgv_KjListesi.Rows[j].Selected = true;
            dgv_KjListesi.CurrentCell = dgv_KjListesi.Rows[j].Cells[ColS1];
        }
    }
}
