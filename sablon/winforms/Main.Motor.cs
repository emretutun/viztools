namespace __NS__;

public partial class Main
{
    private RejiMotoru motor = RejiMotoru.Oku(KjTipleri.MotorPlani);
    private long dokumAni;
    private bool katmanHatasi;
    private void MotorHazirla()
    {
        foreach (var b in new[] { btn_tek_ver, btn_cift_ver }.Concat(OzelButonlari()))
        {
            var menu = b.ContextMenuStrip ??= new ContextMenuStrip();
            foreach (var (islem,etiket) in new[] { ("guncelle","Sadece veriyi güncelle"), ("ver_guncelle","Ver / güncelle") })
                menu.Items.Add(etiket, null, async (_,_) =>
                {
                    bool bant = b == btn_tek_ver || b == btn_cift_ver;
                    var t = bant ? KjTipleri.Coz(SeciliBantAnahtari(), b == btn_cift_ver) : KjTipleri.Bul(b.Tag as string);
                    await KjVerAsync(t,b,bant ? b == btn_cift_ver : t?.CiftSatir ?? false,bant,islem);
                });
        }
        if (VizrtExt.Dokum == null)
        {
            var saat = new System.Windows.Forms.Timer { Interval = 50 };
            saat.Tick += async (_, _) =>
            {
                if (!kjMesgul && motor.Aktif.Values.Any(d => d.Bitis <= Environment.TickCount64))
                    await Islet(new() { Islem = "bekle" });
            };
            FormClosed += (_, _) => saat.Dispose();
            saat.Start();
        }
        foreach (var grup in motor.P.Akis.Kestirmeler.GroupBy(k => k.Oge))
        {
            var b = OgeVerButonlari().FirstOrDefault(x => TagEsit(x, grup.Key));
            if (b == null) continue;
            var menu = new ContextMenuStrip();
            foreach (var k in grup)
                menu.Items.Add(k.Metin, null, async (_, _) =>
                {
                    string ust = cbx_AcilDurum.Checked ? txt_AcilUst.Text : SeciliKjSatiri is { } r ? Hucre(r, ColS1) : "";
                    string alt = cbx_AcilDurum.Checked ? txt_AcilAlt.Text : SeciliKjSatiri is { } s ? Hucre(s, ColS2) : "";
                    var ana = motor.P.Kartlar.GetValueOrDefault("bant:");
                    await Islet(new() { Islem = "kestirme", Id = k.Metin,
                        Deger = ana?.Alanlar.Length == 1 ? [ust] : [ust,alt] });
                });
            b.ContextMenuStrip = menu;
            b.Text += " ▾";
        }
        PaneliYenile();
    }

    private void BantAl() => _ = Islet(new() { Id = "bant:" + SeciliBantAnahtari(), Islem = "al" });
    // Main.cs F7 için bu metodu çağırır. Paneldeki AL yalnızca bandı alır.
    private void KjAl() => _ = Islet(new() { Islem = "f7" });

    private async Task<bool> Islet(RejiMotoru.Olay olay)
    {
        if (kjMesgul) return false;
        var kart = motor.P.Kartlar.GetValueOrDefault(olay.Id);
        if (olay.Islem is "ver" or "al" or "guncelle" or "ver_guncelle" && kart == null) return false;
        if (katmanHatasi) { Log.Log("KATMAN", "Gönderim durdu. Sahneyi kontrol edip yeniden bağlanın."); return false; }
        kjMesgul = true;
        try
        {
            olay.Fon = FonKutusu?.Text;
            long zaman = VizrtExt.Dokum == null ? Environment.TickCount64 : dokumAni += 2000;
            var aday = motor.Kopya();
            var adimlar = aday.Calistir(olay, zaman);
            foreach (string kanal in adimlar.Where(a => a.Ms == 0).Select(a => a.Motor).Distinct())
                if ((kanal == "grafik" ? VizGrafik : VizReji)?.isConnected != true)
                {
                    if (olay.Islem != "bekle") Log.Log("BAĞLANTI KAPALI", kanal);
                    return false;
                }
            if (motor.P.Akis.KatmanYonetimi && adimlar.Count > 0 && adimlar.All(a => a.Sahne == "" && a.Motor == "reji"))
            {
                if (VizrtExt.Dokum == null && (VizReji.IP != "127.0.0.1" || VizReji.Port != 6100))
                    throw new InvalidOperationException("Katman yönetimi yalnızca 127.0.0.1:6100 üzerinden çalışır.");
                using var katman = new GecisKatmani(Sahne,VizrtExt.Dokum,Bekle,VizReji.CurrentScene_Middle == "");
                try
                {
                    aday = motor.Kopya();
                    await katman.Hazirla(aday,olay,adimlar);
                    adimlar = aday.Calistir(olay,zaman);
                    await katman.Gonder(aday,adimlar);
                    VizReji.CurrentScene_Middle = katman.Bosaltildi ? "" : Sahne;
                }
                catch
                {
                    katmanHatasi = true;
                    throw;
                }
            }
            else foreach (var a in adimlar)
            {
                if (a.Ms > 0) { await Bekle(a.Ms); continue; }
                var viz = a.Motor == "grafik" ? VizGrafik : VizReji;
                if (!viz.isConnected) { Log.Log("GÖNDERİLEMEDİ", a.Motor); return false; }
                string hedef = a.Sahne.Length > 0 ? a.Sahne : Sahne;
                if (a.Sahne.Length == 0 && a.Motor == "reji") SahneyiHazirla();
                else if (viz.CurrentScene_Middle != hedef)
                {
                    if (olay.Islem != "ver") { Log.Log("SAHNE DEĞİŞTİ", hedef); return false; }
                    viz.LoadScene(hedef);
                }
                const string dir = "STAGE*DIRECTOR*";
                if (a.Komut.StartsWith(dir) && a.Komut.EndsWith(" START"))
                    viz.Start(hedef, a.Komut[dir.Length..^6]);
                else
                {
                    string kok = VizrtExt.GosterDevam && hedef == Sahne && a.Motor == "reji"
                        ? "RENDERER*MAIN_LAYER*" : "SCENE*" + hedef + "*";
                    viz.Send(kok + a.Komut);
                }
            }
            if (VizrtExt.Dokum != null) dokumAni += adimlar.Sum(a => a.Ms);
            motor = aday;
            if (FonKutusu is { } kutu && kutu.Items.Contains(motor.SeciliFon)) kutu.SelectedItem = motor.SeciliFon;
            if (motor.Not.Length > 0) Log.Log("REJİ", motor.Not);
            else if (olay.Islem != "bekle") Log.Log(olay.Islem.ToUpper(Tr), olay.Id);
            PaneliYenile();
            return motor.Not.Length == 0;
        }
        catch (Exception ex)
        {
            Uyar(ex.Message + (katmanHatasi ? "\nGönderim durdu. Son paket kısmen uygulanmış olabilir. Sahneyi kontrol edin ve yeniden bağlanın." : ""));
            return false;
        }
        finally { kjMesgul = false; }
    }

    private void VeriTusunuYenile()
    {
        if (veriTusu != null)
            veriTusu.Enabled = motor.Aktif.GetValueOrDefault("bant")?.Id == "bant:" + SeciliBantAnahtari();
    }

    private void PaneliYenile()
    {
        _btnGrup.ResetAllGroups();
        VeriTusunuYenile();
        btn_KjAl.Enabled = true;
        foreach (var b in OzelButonlari()) if (OzelAlButonu(b.Tag as string) is Button al) al.Enabled = true;
        foreach (var b in OgeVerButonlari())
            if (b.Tag is string ad && OgeAlButonu(ad) is Button al)
                al.Enabled = OgeAcik(ad) || motor.P.Kartlar.GetValueOrDefault("oge:" + ad)?.Tip.Oz.ZorlaAl == true;
        foreach (var d in motor.Aktif.Values)
        {
            var k = motor.P.Kartlar[d.Id];
            Button? ver = k.Cift != null
                ? (d.Deger.Length > 1 && d.Deger[1].Length > 0 ? btn_cift_ver : btn_tek_ver)
                : d.Id.StartsWith("oge:") ? OgeVerButonlari().FirstOrDefault(b => TagEsit(b, d.Id[4..]))
                : OzelButonlari().FirstOrDefault(b => TagEsit(b,d.Kod));
            if (ver != null) _btnGrup.HandleVerClick(ver);
        }
        if (!motor.Aktif.ContainsKey("bant")) YayinIsaretiniTemizle();
        lbl_YayinTuru.Text = "YAYINDA: " + (motor.Aktif.Count == 0 ? "-" :
            string.Join(" + ", motor.Aktif.Values.Select(d => d.Etiket)));
        SayfaDurumu();
    }
}
