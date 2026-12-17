namespace GrafikProva;
public record IsimKaydi(string Isim,string Titr);

public sealed class Vizrt
{
    public bool isConnected => true;
    public void Send(string komut) => VizrtExt.Dokum!.Add(komut);
}

internal static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        VizrtExt.Dokum=[];
        using var gf=new GrafikForm(new Vizrt(),(islem,ad)=>Console.WriteLine(islem+"  "+ad));
        gf.Text="VizTools   /   GRAFİK PROVASI     •     Çevrimdışı     •     F12 komutlar";
        gf.KeyPreview=true;
        gf.KeyDown+=(_,e)=>{
            if(e.KeyCode!=Keys.F12)return;
            using var pencere=new Form { Text="Simülasyon komutları", Width=1080,Height=620 };
            pencere.Controls.Add(new TextBox { Multiline=true, ScrollBars=ScrollBars.Both, Dock=DockStyle.Fill,
                WordWrap=false, ReadOnly=true, Font=new Font("Consolas",10), Lines=VizrtExt.Dokum.ToArray() });
            pencere.ShowDialog(gf);
        };
        if(args.Length==0)
        {
            gf.WindowState=FormWindowState.Maximized;
            Application.Run(gf);
            return 0;
        }
        string hedef=Path.Combine(args[0],"panel");
        gf.GoruntuleriYaz(hedef);
        gf.Show();
        var tabs=gf.Controls.OfType<TabControl>().Single();
        int n=0;
        foreach(TabPage tab in tabs.TabPages)
        {
            tabs.SelectedTab=tab;
            if(tab.Controls.OfType<GrafikSayfasi>().FirstOrDefault() is not {} sayfa)continue;
            foreach(var b in sayfa.Controls.OfType<FlowLayoutPanel>().SelectMany(p=>p.Controls.OfType<Button>()).Where(b=>b.Tag is string && b.Tag.ToString()!="sayfa").Cast<Button?>().DefaultIfEmpty().ToList())
            {
                b?.PerformClick();
                Application.DoEvents();
                var liste=sayfa.Controls.OfType<DataGridView>().Single();
                foreach(DataGridViewRow row in liste.Rows)
                {
                    var pair=((GrafikSahne s,GrafikGrup g))row.Tag!;
                    if(!new[]{"TAKIM_DIZILIS","FOTOLU_ACIKLAMA","PUAN_DURUMU","SKOR","SAHNE"}.Contains(pair.g.Ad))continue;
                    liste.CurrentCell=row.Cells[0];
                    Application.DoEvents();
                    if(!sayfa.Controls.OfType<Label>().Any(l=>l.Text.StartsWith(pair.g.Etiket+"     /")))
                        throw new InvalidOperationException("Seçim ve editör farklı grafikleri gösteriyor.");
                    using var bmp=new Bitmap(gf.Width,gf.Height);
                    gf.DrawToBitmap(bmp,new Rectangle(0,0,gf.Width,gf.Height));
                    bmp.Save(hedef+"-"+(++n)+".png");
                    if(pair.g.Sayfalar.Length>0)
                    {
                        var ver=sayfa.Controls.OfType<Button>().Single(x=>x.Text=="VER  1. SAYFA");
                        var ikinci=sayfa.Controls.OfType<FlowLayoutPanel>().SelectMany(p=>p.Controls.OfType<Button>()).First(x=>x.Tag is "sayfa");
                        if(ikinci.Enabled) throw new InvalidOperationException("Kapalı grafikte ek sayfa etkin.");
                        ver.PerformClick();
                        Application.DoEvents();
                        Thread.Sleep(820);
                        ikinci.PerformClick();
                        if(!VizrtExt.Dokum.Last().EndsWith(pair.g.Sayfalar[0]+" START"))
                            throw new InvalidOperationException("Sayfa geçiş komutu üretilemedi.");
                        sayfa.Al("prova");
                    }
                }
            }
        }
        VizrtExt.Dokum.Clear();
        gf.DurumuSifirla();
        gf.DokumAsync(t=>VizrtExt.Dokum.Add("== "+t+" ==")).GetAwaiter().GetResult();
        File.WriteAllLines(hedef+".txt",VizrtExt.Dokum);
        return 0;
    }
}
