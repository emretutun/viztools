using System.Text.RegularExpressions;

namespace __NS__;

public sealed partial class GrafikSayfasi
{
    private static readonly Color Koyu=Color.FromArgb(23,45,64), Yesil=Color.FromArgb(13,126,82), Acik=Color.FromArgb(241,246,250);
    private static readonly Font Normal=new("Segoe UI",10), Kalin=new("Segoe UI",9,FontStyle.Bold);

    private static Label Serit(string metin) => new() {
        Text=metin, BackColor=Color.FromArgb(16,101,86), ForeColor=Color.White,
        Font=Kalin, Padding=new Padding(8,0,0,0), TextAlign=ContentAlignment.MiddleLeft, AutoEllipsis=true
    };
    private static Button Tus(string metin,Color? renk=null) => new() {
        Text=metin, Font=Kalin, Height=34, FlatStyle=FlatStyle.Flat, UseVisualStyleBackColor=false,
        ForeColor=renk==null?Koyu:Color.White, BackColor=renk??Acik, FlatAppearance={ BorderSize=0 }
    };
    private static DataGridView Tablo()
    {
        var t=new DataGridView {
            RowHeadersVisible=false, AllowUserToAddRows=false, AllowUserToDeleteRows=false,
            AllowUserToResizeRows=false, AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,
            MultiSelect=false, Font=Normal, BorderStyle=BorderStyle.None, BackgroundColor=Color.White,
            GridColor=Color.FromArgb(211,224,233), EnableHeadersVisualStyles=false,
            ColumnHeadersHeightSizeMode=DataGridViewColumnHeadersHeightSizeMode.DisableResizing, ColumnHeadersHeight=38,
            ColumnHeadersDefaultCellStyle=new DataGridViewCellStyle { BackColor=Koyu, ForeColor=Color.White, Font=Kalin, WrapMode=DataGridViewTriState.True },
            DefaultCellStyle=new DataGridViewCellStyle { Padding=new Padding(4,0,2,0), ForeColor=Koyu, SelectionBackColor=Color.FromArgb(0,101,181), SelectionForeColor=Color.White, WrapMode=DataGridViewTriState.True }
        };
        t.AlternatingRowsDefaultCellStyle.BackColor=Acik;
        t.RowTemplate.Height=34;
        return t;
    }

    private static string Baslik(string ad)
    {
        string Degistir(string kelime)=>kelime switch {
            "SIRA"=>"Sıra", "HAFTA"=>"Hafta", "LIG"=>"Lig", "BASILK" or "BASLIK"=>"Başlık",
            "TAKIM"=>"Takım", "PUAN"=>"Puan", "ISIM"=>"İsim", "TITR"=>"Unvan",
            "YAZI"=>"Metin", "EV"=>"Ev", "DEP"=>"Dep", "MAC"=>"Maç", "TARIH"=>"Tarih",
            "DURUMU"=>"durumu","HAKEM"=>"Hakem","NO"=>"No","SKOR"=>"Skor","AVERAJ"=>"Averaj",
            "FORMASYON"=>"Formasyon","OYNANAN"=>"Oynanan","YEDEKLER"=>"Yedekler",
            "OYUNCU" or "FUTBOLCU"=>"Oyuncu", "YD"=>"Yedek", "AD"=>"Ad",
            "SAYAC"=>"Sayaç", "FOTO"=>"Fotoğraf", _=>kelime
        };
        return string.Join(" ",ad.Split(' ').Select(Degistir));
    }

    // Her tablo hücresi aynı grafik alanına bağlıdır. Satır numarasına göre sıralamak hedefi değiştirmez.
    private static (string satir,string kolon)? Hucre(string ad)
    {
        var mac=Regex.Match(ad,@"^(.*?)(?:SIRA|SATIR) (\d+)(?: (.*))?$");
        if(mac.Success)
        {
            string on=mac.Groups[1].Value.Trim(), son=mac.Groups[3].Value;
            string yon=Regex.Match(on,@"(?:^| )(EV|DEP|SOL|SAG)$").Value.Trim();
            string no=mac.Groups[2].Value;
            if(son.EndsWith(" ALTERNATIF")) { no+="*"; son=son[..^11].Trim(); }
            return (no,(yon+" "+(son==""?"DEĞER":son)).Trim());
        }
        var tur=Regex.Match(ad,@"^(.*?)(SOL|SAG)(\d+)(?: MAC| )(\d+)(.*)$");
        if(tur.Success)
            return (tur.Groups[4].Value,(tur.Groups[2].Value+" "+tur.Groups[3].Value+" "+tur.Groups[1].Value+" "+tur.Groups[5].Value).Trim());
        return null;
    }

    private void AlanBagla(TextBox eski, TextBox yeni)
    {
        int i = kutular.FindIndex(k => k.Kutu == eski);
        yeni.AccessibleName = eski.AccessibleName;
        yeni.Text = eski.Text;
        kutular[i] = (kutular[i].Alan, yeni);
        eski.Dispose();
    }

    private void DuzenKur(GrafikSahne s,GrafikGrup g)
    {
        if(ElemeTablosu() || SkorPaneli(g)) { YardimciKur(s,g);return; }
        var alan=new TableLayoutPanel { Dock=DockStyle.Fill, ColumnCount=1, RowCount=2, Padding=new Padding(8) };
        alan.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        editor.Controls.Add(alan);
        var form=new FlowLayoutPanel { Dock=DockStyle.Fill, AutoScroll=true, BackColor=Color.White };
        alan.Controls.Add(form,0,0);
        var matris=new Dictionary<(string satir,string kolon),TextBox>();
        var diger=new List<(GrafikAlan a,TextBox t)>();
        foreach(var (a,t) in kutular)
        {
            var sutun=Hucre(a.Ad);
            if(sutun==null || !matris.TryAdd(sutun.Value,t)) diger.Add((a,t));
        }
        bool tablo=matris.Count>=2;
        if(!tablo) diger=kutular.ToList();
        bool saha=tablo && g.Ad.Contains("DIZILIS");
        foreach(var (a,t) in diger)
        {
            var kart=new GrafikAlani();
            bool cok=a.Ad=="YAZI" || a.Ad.StartsWith("MADDE ") || a.Ornek.Length>70 || a.Ornek.Contains('\n') || a.Ornek.Contains('\r');
            kart.Hazirla(Baslik(a.Ad), cok, a.Ad.StartsWith("MADDE "));
            AlanBagla(t, kart.Deger);
            form.Controls.Add(kart);
        }
        void Boyut()
        {
            int en=Math.Max(220,form.ClientSize.Width-23);
            int adet=Math.Max(1,Math.Min(3,en/240));
            foreach(Control kart in form.Controls)
            {
                kart.Width=(kart.Tag is true?en:en/adet)-9;
            }
        }
        form.Resize+=(_,_)=>Boyut();
        alan.RowStyles.Add(tablo ? new RowStyle(SizeType.Absolute,diger.Count==0?0:diger.Count<=3?72:143) : new RowStyle(SizeType.Percent,100));
        alan.RowStyles.Add(tablo ? new RowStyle(SizeType.Percent,100) : new RowStyle(SizeType.Absolute,0));
        Boyut();
        if(tablo)
        {
            var grid=Tablo();
            grid.AutoSizeRowsMode=DataGridViewAutoSizeRowsMode.AllCells;
            grid.RowTemplate.MinimumHeight=31;
            grid.Dock=DockStyle.Fill;
            tablolar.Add(grid);
            var kolonlar=matris.Keys.Select(x=>x.kolon).Distinct().ToList();
            grid.Columns.Add("sira","#");
            grid.Columns[0].ReadOnly=true; grid.Columns[0].AutoSizeMode=DataGridViewAutoSizeColumnMode.None; grid.Columns[0].Width=40;
            foreach(string ad in kolonlar)
            {
                var c=new DataGridViewTextBoxColumn { HeaderText=Baslik(ad), MinimumWidth=ad.EndsWith(" NO")||ad=="NO"?53:95,
                    FillWeight=ad.EndsWith(" NO")||ad=="NO"?55:ad.Contains("TAKIM")||ad.Contains("ISIM")?168:100 };
                grid.Columns.Add(c);
            }
            foreach(DataGridViewColumn c in grid.Columns) c.SortMode=DataGridViewColumnSortMode.NotSortable;
            foreach(string no in matris.Keys.Select(x=>x.satir).Distinct())
            {
                var row=grid.Rows[grid.Rows.Add(no)];
                for(int i=0;i<kolonlar.Count;i++)
                {
                    var cell=row.Cells[i+1];
                    if(matris.TryGetValue((no,kolonlar[i]),out var t)) { cell.Tag=t; cell.Value=t.Text; cell.ToolTipText=t.AccessibleName; }
                    else {cell.ReadOnly=true; cell.Style.BackColor=Color.Gainsboro;}
                }
            }
            grid.CellValueChanged+=(_,e)=>{
                if(e.RowIndex>=0 && e.ColumnIndex>0 && grid[e.ColumnIndex,e.RowIndex] is {Tag: TextBox t} c) t.Text=c.Value?.ToString()??"";
            };
            foreach(var (konum,t) in matris)
            {
                int i=kolonlar.IndexOf(konum.kolon)+1;
                var cell=grid.Rows.Cast<DataGridViewRow>().First(r=>r.Cells[0].Value?.ToString()==konum.satir).Cells[i];
                t.TextChanged+=(_,_)=>{if(!grid.IsDisposed && !Equals(cell.Value,t.Text)) cell.Value=t.Text;};
            }
            if(saha)
            {
                var split=new TableLayoutPanel { Dock=DockStyle.Fill, ColumnCount=2, RowCount=1 };
                split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,43)); split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,57));
                split.Controls.Add(grid,0,0); split.Controls.Add(Saha(grid),1,0); alan.Controls.Add(split,0,1);
            }
            else alan.Controls.Add(grid,0,1);
        }
        else if(kutular.Count==0 && g.Resimler.Length==0)
            form.Controls.Add(new Label { Text="Bu grafik için düzenlenebilir metin bulunamadı.", AutoSize=true, ForeColor=Koyu, Font=Normal });
        YardimciKur(s,g);
    }


    private bool ElemeTablosu()
    {
        // SOL1 / SAG1 → ikinci tur → yarı final → final. Her kademenin kendi hedefi korunur.
        var desen=new Regex(@"^(?:FINAL (ISIM|NUMARA) (SOL|SAG)|(ISIM|NUMARA) (SOL|SAG)([1-3]) ([1-8]))$");
        if(kutular.Count!=60 || kutular.Any(x=>!desen.IsMatch(x.Alan.Ad))) return false;
        var alanlar=kutular.ToDictionary(x=>x.Alan.Ad,x=>x.Kutu);
        var agac=new Panel { Dock=DockStyle.Fill, AutoScroll=true, BackColor=Acik };
        var saha=new Panel { BackColor=Acik, Size=new Size(1080,452) };
        var ciftler=new List<(Control kart,int sutun,int sira,int adet)>();
        foreach(var taraf in new[]{"SOL","SAG"})
        {
            for(int tur=1;tur<=4;tur++)
            {
                int adet=16>>tur;
                int sutun=taraf=="SOL"?tur-1:7-tur;
                for(int i=1;i<=adet;i++)
                {
                    string Ad(string a,int turNo,int kisi)=>turNo==4?$"FINAL {a} {taraf}":$"{a} {taraf}{turNo} {kisi}";
                    var panel=new Panel { BackColor=Color.White, Height=38 };
                    var no=alanlar[Ad("NUMARA",tur,i)];
                    var isim=alanlar[Ad("ISIM",tur,i)];
                    no.SetBounds(1,5,34,26); isim.SetBounds(37,5,80,26);
                    panel.Controls.AddRange([no,isim]);
                    if(tur<4)
                    {
                        var ileri=Tus(taraf=="SOL"?"›":"‹",Yesil);
                        int t=tur+1,k=(i+1)/2;
                        ileri.Click+=(_,_)=>{
                            alanlar[Ad("NUMARA",t,k)].Text=no.Text;
                            alanlar[Ad("ISIM",t,k)].Text=isim.Text;
                        };
                        ileri.SetBounds(118,5,22,26); panel.Controls.Add(ileri);
                    }
                    saha.Controls.Add(panel); ciftler.Add((panel,sutun,i-1,adet));
                }
            }
        }
        var isimler=new[]{"Son 16","Çeyrek final","Yarı final","Final","Yarı final","Çeyrek final","Son 16"}.Select(Serit).ToArray();
        saha.Controls.AddRange(isimler);
        void Diz()
        {
            int w=Math.Max(812,agac.ClientSize.Width-6),h=Math.Max(425,agac.ClientSize.Height-21);
            saha.Size=new Size(w,h);
            for(int j=0;j<7;j++) isimler[j].SetBounds(j*w/7,0,w/7-3,28);
            foreach(var (kart,j,r,n) in ciftler)
            {
                int y=28+(2*r+1)*(h-28)/(2*n)-19;
                if(j==3)y+=kart.Controls[0].AccessibleName!.EndsWith("SOL")?-24:24;
                kart.SetBounds(j*w/7,y,w/7-3,38);
                kart.Controls[1].Width=kart.Width-(j==3?39:63);
                if(j!=3) kart.Controls[2].Left=kart.Width-24;
            }
        }
        agac.Controls.Add(saha); editor.Controls.Add(agac);
        agac.Resize+=(_,_)=>Diz(); Diz();
        return true;
    }

    private bool SkorPaneli(GrafikGrup g)
    {
        if(g.Ad!="SKOR" || !kutular.Any(x=>x.Alan.Ad.Contains("SKOR")))return false;
        var govde=new FlowLayoutPanel { Dock=DockStyle.Fill, AutoScroll=true, Padding=new Padding(10) };
        editor.Controls.Add(govde);
        foreach(var grup in kutular.GroupBy(x=>Regex.Match(x.Alan.Yol,@"\$mac(\d+)_group\$",RegexOptions.IgnoreCase).Groups[1].Value))
        {
            var panel = new FlowLayoutPanel { BackColor=Acik, AutoSize=true, WrapContents=false,
                FlowDirection=FlowDirection.TopDown, Padding=new Padding(0,0,0,10) };
            var bas = Serit(grup.Key.Length == 0 ? "MAÇ SKORU" : "MAÇ  " + grup.Key);
            bas.Size = new Size(335,29);
            bas.Margin = new Padding(0,0,0,8);
            panel.Controls.Add(bas);
            foreach (var (a,t) in grup)
            {
                var satir = new SkorSatiri();
                satir.Hazirla(Baslik(a.Ad), Regex.IsMatch(a.Ad,@"SKOR (EV|DEP)$"));
                AlanBagla(t, satir.Deger);
                panel.Controls.Add(satir);
            }
            govde.Controls.Add(panel);
        }
        return true;
    }

    private Control Saha(DataGridView grid)
    {
        var host=new Panel { Dock=DockStyle.Fill, BackColor=Acik };
        var alan=new Panel { Dock=DockStyle.Fill, BackColor=Color.FromArgb(21,104,68) };
        var alt=new Label { Dock=DockStyle.Bottom, Height=44, Font=Kalin, TextAlign=ContentAlignment.MiddleCenter,
            Text="Kadro önizlemesi   •   İki oyuncuyu sürükleyerek yer değiştirin" };
        host.Controls.AddRange([alan,alt]);
        var sistem=kutular.FirstOrDefault(t=>t.Alan.Ad.Contains("FORMASYON")).Kutu;
        var oyuncu=new List<Label>();
        int ilk=-1;
        void Diz()
        {
            int w=alan.ClientSize.Width,h=alan.ClientSize.Height;
            var s=(sistem?.Text??"").Where(char.IsAsciiDigit).Select(c=>c-'0').ToList();
            if(s.Sum()!=oyuncu.Count-1 || s.Contains(0)) s=[4,4,2];
            s.Insert(0,1);
            int i=0;
            for(int r=0;r<s.Count;r++)
                for(int j=0;j<s[r] && i<oyuncu.Count;j++,i++) {
                    var t=oyuncu[i];
                    int en=Math.Clamp(w/s[r]-5,40,122);
                    t.SetBounds((2*j+1)*w/(2*s[r])-en/2,h-(2*r+1)*h/(2*s.Count)-20,en,40);
                    t.Text=string.Join("\n",grid.Rows[i].Cells.Cast<DataGridViewCell>().Skip(1).Select(c=>c.Value?.ToString()));
                }
        }
        alan.Paint+=(_,e)=>{
            int w=alan.ClientSize.Width,h=alan.ClientSize.Height;
            if(w<30 || h<30)return;
            using var p=new Pen(Color.FromArgb(160,255,255,255),2);
            e.Graphics.DrawRectangle(p,8,8,w-16,h-16);
            e.Graphics.DrawLine(p,8,h/2,w-8,h/2);
            e.Graphics.DrawEllipse(p,w/2-36,h/2-36,72,72);
            foreach(int y in new[]{8,h-h/7-8}) e.Graphics.DrawRectangle(p,w/4,y,w/2,h/7);
        };
        foreach(DataGridViewRow r in grid.Rows)
        {
            var l=new Label { BackColor=Koyu, ForeColor=Color.White, Font=Kalin, AutoEllipsis=true, Cursor=Cursors.Hand, TextAlign=ContentAlignment.MiddleCenter };
            oyuncu.Add(l); alan.Controls.Add(l);
            l.MouseDown+=(_,e)=>{if(e.Button==MouseButtons.Left){grid.EndEdit();ilk=r.Index;l.Capture=true;l.BackColor=Color.RoyalBlue;}};
            l.MouseUp+=(_,e)=>{
                l.Capture=false;l.BackColor=Koyu;
                int k=oyuncu.FindIndex(o=>o.Bounds.Contains(alan.PointToClient(l.PointToScreen(e.Location))));
                if(ilk>=0 && k>=0 && k!=ilk)
                    for(int i=1;i<grid.Columns.Count;i++)
                        (grid[i,ilk].Value,grid[i,k].Value)=(grid[i,k].Value,grid[i,ilk].Value);
                ilk=-1; Diz();
            };
        }
        alan.Resize+=(_,_)=>{Diz();alan.Invalidate();};
        grid.CellValueChanged+=(_,_)=>Diz();
        if(sistem!=null) sistem.TextChanged+=(_,_)=>Diz();
        Diz(); return host;
    }

    private void YardimciKur(GrafikSahne s,GrafikGrup g)
    {
        void Bas(string metin) {var b=Serit(metin);b.Height=26;yardimci.Controls.Add(b);}
        Button Ekle(string metin,Action e)
        {
            var b=Tus(metin); b.Click+=(_,_)=>e(); yardimci.Controls.Add(b);return b;
        }
        for(int i=0;i<g.Sayfalar.Length;i++)
        {
            string yol=g.Sayfalar[i];
            Ekle("VER  "+(i+2)+". SAYFA",()=>{
                if(yayinda is {} y && y.Sahne==s && y.Grup==g && Bagli() && !mesgul && !HizliTik())
                {
                    YazilariGonder(s,g); viz.Start(s.Sahne,yol);
                    log("GRAFİK SAYFA",yol);
                }
            }).Tag="sayfa";
        }
        var ortak=s.Gruplar.Where(x=>x!=g && (
            (g.Ad.Contains("FOTOLU")||g.Ad.Contains("FOTOSUZ")) &&
            x.Ad.Replace("FOTOSUZ","FOTOLU")==g.Ad.Replace("FOTOSUZ","FOTOLU") ||
            x.Ortak==g.Ortak)).ToList();
        if(ortak.Count>0) Bas("AYNI İÇERİK");
        foreach(var x in ortak) Ekle(x.Etiket+"  →",()=>{
            KutulariSakla();
            foreach(var a in x.Alanlar)
                if(kutular.FirstOrDefault(t=>t.Alan.Ad==a.Ad).Kutu is {} t) veriler[Anahtar(s,x,a)]=t.Text;
            Git(s,x);
        });
        if(g.Ad=="MAC_FIKSTUR" && tablolar.Count>0)
        {
            Bas("SEÇİLİ MAÇTAN HAZIRLA");
            foreach(var hedef in s.Gruplar.Where(x=>x.Ad.StartsWith("TEKLI_MAC_")))
                Ekle(hedef.Etiket+"  →",()=>{
                    var grid=tablolar[0]; grid.EndEdit();
                    if(grid.CurrentRow is not {} r)return;
                    foreach(var a in hedef.Alanlar)
                    {
                        var ad=a.Ad.Replace("BASILK","BASLIK").Replace("HAKEM ISIM","MAC HAKEM");
                        string? v=kutular.FirstOrDefault(x=>x.Alan.Ad.Replace("BASILK","BASLIK")==ad ||
                            x.Alan.Ad=="SIRA "+r.Cells[0].Value+" "+ad).Kutu?.Text;
                        if(v!=null) veriler[Anahtar(s,hedef,a)]=v;
                    }
                    Git(s,hedef);
                });
        }
        if (g.Alanlar.Any(a=>a.Ad.EndsWith(" ALTERNATIF")))
            yardimci.Controls.Add(new Label { Text="* Aynı sıra numarasıyla ayrı bir sahne alanı var.", ForeColor=Koyu, Height=54, Font=Kalin });
        if(g.Ad.Contains("DIZILIS") && tablolar.Count>0)
        {
            var kadro=s.Gruplar.FirstOrDefault(x=>x.Ad=="ILK_11");
            if(kadro!=null) Ekle("İLK 11’DEN AKTAR",()=>{
                foreach(var (a,t) in kutular)
                {
                    var key=Hucre(a.Ad);
                    var kaynak=kadro.Alanlar.FirstOrDefault(k=>key is {} p && Hucre(k.Ad) is {} q &&
                        p.satir==q.satir && !q.kolon.Contains("YD") && p.kolon.EndsWith(" NO")==q.kolon.EndsWith(" NO") ||
                        a.Ad=="TAKIM AD" && k.Ad.EndsWith("TAKIM AD"));
                    if(kaynak!=null) t.Text=veriler.GetValueOrDefault(Anahtar(s,kadro,kaynak),kaynak.Ornek);
                }
            });
        }
        var onizleme=new PictureBox { Height=128, SizeMode=PictureBoxSizeMode.Zoom, BackColor=Color.White };
        onizleme.Disposed+=(_,_)=>onizleme.Image?.Dispose();
        void Goster(string dosya)
        {
            onizleme.Image?.Dispose();
            onizleme.Image=null;
            try {
                using var img=Image.FromFile(dosya);
                onizleme.Image=new Bitmap(img);
            } catch(Exception ex) {log("GÖRSEL ÖNİZLEME",ex.Message);}
            onizleme.Visible=onizleme.Image!=null;
        }
        if (g.Resimler.Length>0) Bas("GÖRSEL SEÇ");
        foreach(var a in g.Resimler)
        {
            string id=Anahtar(s,g,a);
            var sec=Tus(dosyalar.TryGetValue(id,out var d)?Path.GetFileName(d):a.Ad);
            sec.AutoEllipsis=true;
            sec.Click+=(_,_)=>{
                using var dlg=new OpenFileDialog { Filter="Görsel|*.png;*.jpg;*.jpeg;*.tga;*.bmp",Title=a.Ad };
                if(dlg.ShowDialog()!=DialogResult.OK)return;
                if(!Regex.IsMatch(dlg.FileName,@"^[a-zA-Z]:\\[^\s""]+$"))
                {
                    MessageBox.Show("Boşluksuz bir yerel dosya yolu seçin.");return;
                }
                dosyalar[id]=dlg.FileName;sec.Text=Path.GetFileName(dlg.FileName); Goster(dlg.FileName);
            };
            yardimci.Controls.Add(sec);
        }
        if(g.Resimler.Length>0) Ekle("GÖRSEL SEÇİMİNİ KALDIR",()=>{
            foreach(var a in g.Resimler)dosyalar.Remove(Anahtar(s,g,a));
            Ac(s,g);
        });
        onizleme.Visible=false;
        if (s.Resim!=null) Goster(Path.Combine(AppContext.BaseDirectory,s.Resim));
        foreach (var a in g.Resimler)
            if (dosyalar.TryGetValue(Anahtar(s,g,a),out var yol)) Goster(yol);
        yardimci.Controls.Add(onizleme);
        if(g.Ad=="SAHNE" && g.Cikis==null)
            yardimci.Controls.Add(new Label { Text="Bağımsız çıkış yok. AL katmanı boşaltır.", ForeColor=Color.Maroon, Height=56, Font=Kalin });
    }

    private void Git(GrafikSahne s,GrafikGrup g)
    {
        bolum=g.Bolum; ara.Clear(); Listele();
        foreach(DataGridViewRow r in liste.Rows)
            if(Equals(r.Tag,(s,g))) {liste.CurrentCell=r.Cells[0];break;}
    }
}
