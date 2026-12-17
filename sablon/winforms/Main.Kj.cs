using System.Globalization;
using System.Text.Json;

namespace __NS__
{
    // viztools-sablon: 24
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
    /// Tekrar, yuva, bos alt satir ve bekleme kurallari tip.Davranis ile belirlenir.
    /// FON kutusu varsa secilen zemin VER'den once gonderilir. Buton yazisinin sonundaki (F3) gibi tus o butonun kisayoludur.
    /// Bant AL, F7 ve F8 kapsamı, zorunlu çıkışlar ve alan kilitleri RejiMotoru tarafından belirlenir.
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
        private bool kjMesgul;
        private readonly Dictionary<string, string> resimDosyalari = new(StringComparer.OrdinalIgnoreCase);   // tur kodu -> secilen dosya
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
                    Baslik(ad + ": KJ AL"); BantAl();
                    await Bant(v, true, "UST 4", "ALT 4", kul, ad + ": CIFTLI (ekran bos)");
                    Baslik(ad + ": KJ AL (ciftliden)"); BantAl();
                }

                // 2) bant degisimi: her bant bir sonrakine
                for (int i = 0; i + 1 < KjTipleri.Varyantlar.Count; i++)
                {
                    var a = KjTipleri.Varyantlar[i]; var b = KjTipleri.Varyantlar[i + 1];
                    await Bant(a, false, "UST 1", "", a.Kulakcik, $"GECIS {a.Etiket} -> {b.Etiket}: once {a.Etiket}");
                    await Bant(b, false, "UST 2", "", b.Kulakcik, $"GECIS {a.Etiket} -> {b.Etiket}: sonra {b.Etiket}");
                    Baslik($"GECIS {a.Etiket} -> {b.Etiket}: KJ AL"); BantAl();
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
                        Baslik($"KULAKCIK {k.Etiket}: KJ AL"); BantAl();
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

                foreach (var sayfa in KjTipleri.Sayfalar)
                {
                    foreach (int sira in new[] { 1, 2 })
                    {
                        Baslik($"SAYFA {sayfa.Etiket}: VER {sira}");
                        await SayfaVer(sayfa, sayfa.Alanlar.Select(a => a.Resim ? $"ornek{sira}.png" : $"METIN {sira}").ToArray());
                    }
                    Baslik($"SAYFA {sayfa.Etiket}: AL");
                    await SayfaAl(sayfa);
                    if (motor.P.Kartlar[SayfaId(sayfa)].Sayfa?.MetinGrup != null)
                    {
                        foreach (int sira in new[] { 1, 2 })
                        {
                            Baslik($"SAYFA {sayfa.Etiket}: METIN {sira}");
                            await SayfaVer(sayfa, sayfa.Alanlar.Select(a => a.Resim ? "" : $"METIN {sira}").ToArray(), mod: "metin");
                        }
                        Baslik($"SAYFA {sayfa.Etiket}: METIN AL");
                        await SayfaAl(sayfa);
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
                    Baslik("BIRLIKTE: KJ AL (ozel tur ve oge ekranda kalir)"); BantAl();
                    Baslik("BIRLIKTE: TUMUNU AL"); btn_TumunuAl_Click(btn_TumunuAl, EventArgs.Empty);
                    if (motor.P.Akis.F7.Length > 0)
                    {
                        await Bant(ana, false, "UST 1", "", ana.Kulakcik, "F7: BANT");
                        var alanlar = new HashSet<string>();
                        foreach (var id in motor.P.Akis.F7)
                            if (motor.P.Kartlar.TryGetValue(id, out var kart) && alanlar.Add(kart.Alan))
                            {
                                Baslik("F7: " + kart.Etiket);
                                await DokumVer(id);
                            }
                        Baslik("F7: CIKIS"); KjAl();
                    }
                    foreach (var id in motor.P.Akis.BantOncesi)
                    {
                        if (!motor.P.Kartlar.TryGetValue(id, out var kart) || kart.Tip.OtoAlSn <= 0) continue;
                        Baslik("ZAMANLAYICI: " + kart.Etiket);
                        await DokumVer(id);
                        await Bant(ana, false, "UST 2", "", ana.Kulakcik, "ZAMANLAYICI: BANDA DON");
                        Baslik("ZAMANLAYICI: KJ AL"); BantAl();
                    }
                    foreach (var k in motor.P.Akis.Kestirmeler)
                    {
                        foreach (string islem in new[] { "VER", "AL" })
                        {
                            Baslik("KESTIRME: " + k.Metin + " " + islem);
                            await Islet(new() { Islem = "kestirme", Id = k.Metin,
                                Deger = motor.P.Kartlar["bant:"].Alanlar.Length == 1 ? ["UST"] : ["UST", ""] });
                        }
                    }
                }
                foreach (var (a, b) in KjTipleri.Cakismalar)
                {
                    foreach (var (once, sonra) in new[] { (a, b), (b, a) })
                    {
                        d.Add(""); d.Add("-- (ekran temizleniyor) --"); btn_TumunuAl_Click(btn_TumunuAl, EventArgs.Empty);
                        Baslik("UST USTE " + once + " ekrandayken " + sonra + ": once " + once); await DokumVer(once);
                        Baslik("UST USTE " + once + " ekrandayken " + sonra + ": sonra " + sonra); await DokumVer(sonra);
                    }
                }
                if (KjTipleri.Cakismalar.Length > 0) { d.Add(""); d.Add("-- (ekran temizleniyor) --"); btn_TumunuAl_Click(btn_TumunuAl, EventArgs.Empty);  }
                if (GrafikTipleri.Tumu.Count > 0 || KelebekTipleri.Tumu.Count > 0)
                {
                    using var gf = new GrafikForm(VizGrafik, (a, b) => { });
                    await gf.DokumAsync(Baslik);
                    if (Environment.GetEnvironmentVariable("VIZTOOLS_GORUNTU") == "1") gf.GoruntuleriYaz(VizrtExt.DokumDosyasi);   // pencere goruntuleri (PNG)
                }
                Baslik("EKRAN BOSKEN: KJ AL"); BantAl();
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
            if (motor.P.Akis.KatmanYonetimi)
            {
                katmanHatasi = false;
                YayinDurumunuSifirla();
                return;
            }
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
        private static string TurEtiketi(KjTipi t) =>
            KjTipleri.Varyantlar.FirstOrDefault(x => x.Tek == t.Kod && x.Cift == t.Kod)?.Etiket ?? t.Etiket;

        private void KjArayuzunuHazirla()
        {
            ProgramPaneli();
            _btnGrup = new ButtonGroupManager(AlRenk, VerRenk, Color.White, Color.White);
            cmb_YeniTur.Items.Clear();
            cmb_YeniTur.Format += (_,e) => { if (e.ListItem is KjTipi t) e.Value = TurEtiketi(t); };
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
            tur.DisplayMember = nameof(KjTipi.Etiket);
            tur.ValueMember = nameof(KjTipi.Kod);
            tur.DataSource = KjTipleri.ListeTurleri().Select(t => new { t.Kod, Etiket = TurEtiketi(t) }).ToArray();
            dgv_KjListesi.Columns.Add(tur);

            var kul = new DataGridViewComboBoxColumn { Name = ColKul, HeaderText = "KULAKÇIK", Width = 110, DisplayStyle = DataGridViewComboBoxDisplayStyle.Nothing, FlatStyle = FlatStyle.Flat };
            kul.DisplayMember = "Ad";
            kul.ValueMember = "Kod";
            kul.DataSource = KjTipleri.Kulakciklar.Select(k => new { Kod=k.Anahtar, Ad=k.Etiket })
                .Prepend(new { Kod="", Ad="" }).ToArray();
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
            MotorHazirla();

            // KELEBEK: sahneleri KelebekTipleri.Sahne.cs'te; ikinci motorda (GRAFIK-1) calisir
            if (VizrtExt.DokumDosyasi.Length > 0) BeginInvoke(new Action(async () => await DokumCalistirAsync()));

            // GRAFIK penceresi: KELEBEK sekmesi + her grafik klasoru icin bir sekme (yalnizca uygulamada tanimli olanlar)
            btn_Kelebek.Text = GrafikTipleri.Tumu.Count > 0 ? "GRAFİK" : "KELEBEK";
            btn_Kelebek.Enabled = KelebekTipleri.Tumu.Count > 0 || GrafikTipleri.Tumu.Count > 0;
            bool grafikVar = btn_Kelebek.Enabled;
            if (KjTipleri.Sayfalar.Length > 0)
            {
                btn_Kelebek.Text = grafikVar ? "GRAFİK ▾" : "SAYFALAR";
                btn_Kelebek.Enabled = true;
            }
            btn_Kelebek.Click += (s, e) =>
            {
                if (KjTipleri.Sayfalar.Length == 0) GrafikAc();
                else if (!grafikVar) SayfalariAc();
                else
                {
                    var menu = new ContextMenuStrip();
                    menu.Items.Add("Grafik / Kelebek", null, (_, _) => GrafikAc());
                    menu.Items.Add("Sayfalar", null, (_, _) => SayfalariAc());
                    menu.Closed += (_, _) => menu.Dispose();
                    menu.Show(btn_Kelebek, 0, btn_Kelebek.Height);
                }
            };
            void GrafikAc()
            {
                if (grafikForm == null || grafikForm.IsDisposed) grafikForm = new GrafikForm(VizGrafik, (a, b) => Log.Log(a, b));
                if (!grafikForm.Visible) grafikForm.Show(this);
                grafikForm.Activate();
            }
            FormClosing += (s, e) => grafikForm?.Kaydet();
            RejiPaneliniKur();
        }

        private GrafikForm? grafikForm;

        /// <summary>
        /// Kisayol: buton yazisinin sonundaki "(F3)" gibi tus o butona basar. F7 / F8 Main.cs'te islenir.
        /// Tusu degistirmek icin Designer'da buton yazisini degistirmek yeter.
        /// </summary>
        private void Kisayol_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyData == Keys.F6 && motor.P.Kartlar.Values.Any(k => k.AltCikis != null || k.Tip.Oz.AltCikis != null || k.Cift?.Oz.AltCikis != null))
            {
                e.Handled = e.SuppressKeyPress = true;
                _ = Islet(new() { Islem = "alt" });
                return;
            }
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
            lbl_Tur.Text = tip == null ? "-" : $"{TurEtiketi(tip)} ({(tip.CiftSatir ? "çift satır" : "tek satır")})";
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
            VeriTusunuYenile();
            // Bant secilince ona bagli kose (kulakcik) de secilir; reji sonradan degistirebilir
            if (kutu.Checked && kutu.Name.StartsWith("cbx_bant_")) SeciciSec(KulakcikSecicileri(), BagliKulakcik(kutu.Tag as string));
        }

        private static string BagliKulakcik(string? bantAnahtari) =>
            KjTipleri.Varyantlar.FirstOrDefault(v => v.Anahtar == (bantAnahtari ?? ""))?.Kulakcik ?? "";

        private static void SeciciRenk(CheckBox k)
        {
            bool bant = k.Name.StartsWith("cbx_bant_");
            k.UseVisualStyleBackColor = false;
            k.BackColor = k.Checked ? (bant ? Mavi : Koyu) : Acik;
            k.FlatAppearance.CheckedBackColor = k.BackColor;
            k.FlatAppearance.BorderColor = k.Checked ? k.BackColor : Kenar;
            k.ForeColor = k.Checked ? Color.White : Koyu;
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
            VeriTusunuYenile();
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

        private void btn_ozel_al_Click(object? sender, EventArgs e)
        {
            if (sender is not Button b) return;
            var kod = KjTipleri.Ozeller.FirstOrDefault(o => OzelAlButonu(o.Kod) == b)?.Kod;
            if (kod != null) _ = Islet(new() { Id = "ozel:" + kod, Islem = "al" });
        }

        private void btn_KjAl_Click(object? sender, EventArgs e) => BantAl();

        private async Task KjVerAsync(KjTipi? tip, Button buton, bool cift, bool kulakcikla, string islem = "ver")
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
            if (tip.Davranis.TekliyeDon(bant, cift, alt) && KjTipleri.Coz(SeciliBantAnahtari(), cift: false) is { } tek)
            {
                tip = tek;
                alt = "";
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

            string id = bant ? "bant:" + SeciliBantAnahtari() : "ozel:" + tip.Kod;
            if (!motor.P.Kartlar.TryGetValue(id, out var kart)) return;
            string[] deger = kart.Alanlar.Select(x => x == "Alt satır" ? alt : x == "Görsel yolu" ? resim ?? "" : ust).ToArray();
            var olay = new RejiMotoru.Olay { Id = id, Islem = islem, Deger = deger, Cift = cift,
                Kulakcik = kulakcikla ? SeciliKulakcikAnahtari() : "" };
            if (bant)
                foreach (var c in grp_Kumanda.Controls.OfType<CheckBox>().Where(c => c.Name.StartsWith("cbx_ogekj_") && c.Checked))
                    if (c.Tag is string ad) olay.Birlikte["oge:" + ad] = OgeMetni(ad);
            if (await Islet(olay) && listeden && olay.Islem != "guncelle")
            {
                YayinSatiriniIsaretle();
                if (tip.Davranis.ListeIlerlet) SonrakiSatiraGec();
            }
        }

        private IEnumerable<Button> OgeVerButonlari() =>
            grp_Kumanda.Controls.OfType<Button>().Where(b => b.Name.StartsWith("btn_oge_") && b.Name.EndsWith("_ver"));

        private Button? OgeAlButonu(string? anahtar) =>
            grp_Kumanda.Controls.OfType<Button>().FirstOrDefault(b => b.Name.StartsWith("btn_oge_") && b.Name.EndsWith("_al") && (b.Tag as string) == anahtar);

        /// <summary>Oge VER butonlarinin ortak olayi (Tag = oge anahtari).</summary>
        private async void btn_oge_ver_Click(object? sender, EventArgs e)
        {
            if (sender is Button ver && KjTipleri.OgeBul(ver.Tag as string) is { } oge) await OgeVerAsync(oge);
        }

        private string OgeMetni(string ad) =>
            Kontrol<TextBox>("txt_oge_", ad) is { } yazi
                ? string.Join("\n", yazi.Lines.Select(x => x.Trim()).Where(x => x.Length > 0))
                : Kontrol<ComboBox>("cmb_oge_", ad)?.Text.Replace("\\n", "\n") ?? "";

        private Task OgeVerAsync(KjTipleri.Oge o) => Islet(new() { Id = "oge:" + o.Anahtar,
            Deger = o.Metin == null ? [] : [OgeMetni(o.Anahtar)],
            Oto = Kontrol<CheckBox>("cbx_ogeoto_", o.Anahtar)?.Checked ?? true });

        private bool OgeAcik(string ad) => motor.Aktif.ContainsKey("oge:" + ad);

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
            if (secili != null && OgeAcik(secili.Anahtar)) { OgeAl(secili.Anahtar); return; }
            var acik = KjTipleri.Ogeler.Where(o => o.Grup == (b.Tag as string) && OgeAcik(o.Anahtar)).ToList();
            foreach (var o in acik) OgeAl(o.Anahtar);
            if (ZorlaAl && acik.Count == 0 && secili != null) OgeAl(secili.Anahtar);
        }

        /// <summary>Metinsiz oge AL butonlarinin ortak olayi (Tag = oge anahtari).</summary>
        private void btn_oge_al_Click(object? sender, EventArgs e)
        {
            if (sender is Button al) OgeAl(al.Tag as string);
        }

        private void OgeAl(string? ad)
        {
            if (ad != null) _ = Islet(new() { Id = "oge:" + ad, Islem = "al" });
        }

        private void btn_TumunuAl_Click(object? sender, EventArgs e) => _ = Islet(new() { Islem = "tum" });

        private void YayinDurumunuSifirla()
        {
            motor = RejiMotoru.Oku(KjTipleri.MotorPlani);
            VizrtExt.StageSifirla();
            PaneliYenile();
        }

        /// <summary>Secili satir icin basilacak ana butonu kalin mavi cerceveyle gosterir.</summary>
        private void AnaButonuIsaretle(Button? hedef)
        {
            foreach (var b in new[] { btn_tek_ver, btn_cift_ver }.Concat(OzelButonlari()))
            {
                b.FlatAppearance.BorderSize = b == hedef ? 3 : 1;
                b.FlatAppearance.BorderColor = b == hedef ? Color.FromArgb(11,64,91) : Color.FromArgb(12,114,79);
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
