namespace __NS__
{
    public sealed record SayfaAlani(string Ad, string Yol, bool Resim);
    public sealed record SayfaTipi(string Etiket, string Giris, string Gecis, string Cikis, SayfaAlani[] Alanlar);

    public partial class Main
    {
        private Form? sayfaPencere;
        private Action SayfaDurumu = () => { };
        private string SayfaId(SayfaTipi s) =>
            motor.P.Kartlar.First(x => x.Value.Sayfa != null && x.Value.Tip.Giris == s.Giris).Key;

        private Task SayfaVer(SayfaTipi s, string[] degerler, string? kanal = null, string? mod = null) =>
            Islet(new() { Id = SayfaId(s), Deger = degerler, Motor = kanal, Mod = mod });
        private Task SayfaAl(SayfaTipi s) => Islet(new() { Id = SayfaId(s), Islem = "al" });

        private void SayfalariAc()
        {
            if (sayfaPencere is { IsDisposed: false }) { sayfaPencere.Activate(); return; }
            var f = sayfaPencere = new Form { Text = "KJ Reji · Sayfalar", Width = 590, Height = 530,
                StartPosition = FormStartPosition.CenterParent, MinimumSize = new Size(410, 260) };
            var tabs = new TabControl { Dock = DockStyle.Fill };
            f.Controls.Add(tabs);
            var yenile = new List<Action>();
            foreach (var s in KjTipleri.Sayfalar)
            {
                var tab = new TabPage(s.Etiket);
                tabs.TabPages.Add(tab);
                var satirlar = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown,
                    WrapContents = false, AutoScroll = true, Padding = new Padding(12) };
                tab.Controls.Add(satirlar);
                var kutular = new List<TextBox>();
                string id = SayfaId(s);
                var bag = motor.P.Kartlar[id].Sayfa!;
                var acik = motor.Aktif.GetValueOrDefault(id);
                var eski = acik?.Deger;
                bool dal = bag.ResimGrup != null && bag.MetinGrup != null;
                var kanal = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 180 };
                kanal.Items.AddRange(new object[] { "KJ Reji", "Grafik 1" });
                kanal.SelectedIndex = (acik?.Motor ?? bag.Motor) == "grafik" ? 1 : 0;
                var mod = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
                mod.Items.AddRange(new object[] { "Görsel", "DVE metni" });
                mod.SelectedIndex = acik?.Mod == "metin" ? 1 : 0;
                if (bag.Sahne.Length > 0)
                {
                    satirlar.Controls.Add(new Label { Text = bag.Sahne, AutoSize = true });
                    satirlar.Controls.Add(kanal);
                }
                if (dal) satirlar.Controls.Add(mod);
                foreach (var alan in s.Alanlar)
                {
                    satirlar.Controls.Add(new Label { Text = alan.Ad + (alan.Resim ? " · Görsel yolu" : ""),
                        AutoSize = true, Margin = new Padding(3, 10, 3, 2) });
                    var kutu = new TextBox { Width = 490, MaxLength = 512, Text = eski?[kutular.Count] ?? "" };
                    satirlar.Controls.Add(kutu);
                    kutular.Add(kutu);
                }
                var dugmeler = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 16, 0, 0) };
                satirlar.Controls.Add(dugmeler);
                var ver = new Button { AutoSize = true, Height = 34 };
                var al = new Button { Text = "AL", AutoSize = true, Height = 34 };
                dugmeler.Controls.AddRange(new Control[] { ver, al });
                var durum = new Label { AutoSize = true };
                satirlar.Controls.Add(durum);
                void Alanlar()
                {
                    for (int i = 0; i < kutular.Count; i++)
                        kutular[i].Enabled = s.Alanlar[i].Ad == "Başlık" ? !dal || !al.Enabled :
                            !dal || s.Alanlar[i].Resim == (mod.SelectedIndex == 0);
                }
                mod.SelectedIndexChanged += (_, _) => Alanlar();
                yenile.Add(() =>
                {
                    al.Enabled = motor.Aktif.ContainsKey(id);
                    mod.Enabled = kanal.Enabled = !al.Enabled;
                    Alanlar();
                    ver.Text = al.Enabled ? "SONRAKİ SAYFA" : "VER";
                    tab.Text = (al.Enabled ? "● " : "") + s.Etiket;
                    durum.Text = "";
                });
                ver.Click += async (_, _) =>
                {
                    var deger = kutular.Select(t => t.Text.Trim()).ToArray();
                    string hedef = kanal.SelectedIndex == 1 ? "grafik" : "reji";
                    if (!(hedef == "grafik" ? VizGrafik : VizReji).isConnected)
                    { durum.Text = "Seçili motor bağlantısı kapalı."; return; }
                    if (deger.Any(v => v.Any(char.IsControl))) { durum.Text = "Geçersiz karakter."; return; }
                    await SayfaVer(s, deger, hedef, mod.SelectedIndex == 0 ? "resim" : "metin");
                };
                al.Click += async (_, _) => await SayfaAl(s);
            }
            SayfaDurumu = () => yenile.ForEach(a => a());
            f.FormClosed += (_, _) => SayfaDurumu = () => { };
            SayfaDurumu();
            f.Show(this);
        }
    }
}
