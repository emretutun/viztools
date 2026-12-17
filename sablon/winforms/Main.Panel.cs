namespace __NS__;

public partial class Main
{
    private static readonly Color Koyu = Color.FromArgb(23,45,64);
    private static readonly Color Acik = Color.FromArgb(239,244,248);
    private static readonly Color Kenar = Color.FromArgb(193,207,218);
    private static readonly Color VerRenk = Color.FromArgb(12,128,84);
    private static readonly Color AlRenk = Color.FromArgb(193,39,51);
    private static readonly Color Mavi = Color.FromArgb(0,101,181);
    private static readonly Color Serit = Color.FromArgb(16,101,86);
    private Button? veriTusu;

    // Statik yerleşim Main.Designer.cs içindedir. Burada yalnızca veriye bağlı durumlar kurulur.
    private void RejiPaneliniKur()
    {
        var fontlar = new Dictionary<(int,bool),Font>();
        Font Yazi(float pt, bool kalin = false)
        {
            int no = (int)Math.Round(pt * 2);
            if (!fontlar.TryGetValue((no,kalin),out var f))
                fontlar[(no,kalin)] = f = new Font("Segoe UI",no/2f,kalin ? FontStyle.Bold : FontStyle.Regular);
            return f;
        }
        var ipucu = new ToolTip { InitialDelay=350, ReshowDelay=100 };
        Disposed += (_,_) => { ipucu.Dispose(); foreach (var f in fontlar.Values) f.Dispose(); };
        void Tus(Button b, Color zemin, Color yazi, float boy = 9)
        {
            b.FlatStyle = FlatStyle.Flat;
            b.UseVisualStyleBackColor = false;
            b.BackColor = zemin;
            b.ForeColor = yazi;
            b.Font = Yazi(boy,true);
            b.FlatAppearance.BorderColor = zemin == Acik || zemin == Color.White ? Kenar : zemin;
            b.FlatAppearance.BorderSize = 1;
            b.AutoEllipsis = true;
            b.Padding = Padding.Empty;
            ipucu.SetToolTip(b,b.Text);
        }
        Label Etiket(Control yer, string metin)
        {
            var b = new Label { AutoEllipsis=true, Text=metin, ForeColor=Koyu, Font=Yazi(9,true), TextAlign=ContentAlignment.MiddleLeft };
            yer.Controls.Add(b);
            return b;
        }
        void Izgara(DataGridView g)
        {
            g.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
            g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            g.ColumnHeadersHeight = Math.Max(27,DeviceDpi*28/96);
            g.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle {
                Font=Yazi(9,true), BackColor=Acik, ForeColor=Koyu, SelectionBackColor=Acik,
                SelectionForeColor=Koyu, Padding=new Padding(4,0,0,0), Alignment=DataGridViewContentAlignment.MiddleLeft };
            var st = g.DefaultCellStyle;
            st.Font = Yazi(10,g!=dgv_KjListesi); st.BackColor=Color.White; st.ForeColor=Koyu;
            st.SelectionBackColor=Mavi; st.SelectionForeColor=Color.White;
            st.Padding=new Padding(4,4,3,4);
            g.AlternatingRowsDefaultCellStyle.BackColor=Color.FromArgb(240,246,250);
            g.RowTemplate.Height = Math.Max(29,DeviceDpi*30/96);
            g.RowsDefaultCellStyle.SelectionBackColor=Mavi;
            g.RowsDefaultCellStyle.SelectionForeColor=Color.White;
            g.AllowUserToResizeRows = false;
        }
        bool prova = VizrtExt.Dokum != null;
        bool coklu = Program.Liste.Length > 1;
        string program = Program.Liste[Program.Secili].Ad;
        adi.Text=(coklu ? "▼  " : "") + program;
        ipucu.SetToolTip(adi,KjTipleri.SahneYolu);
        if (prova || coklu)
        {
            Text = (prova ? "[ÇEVRİMDIŞI PROVA]  " : "") + Text + "  •  " + program;
            cbx_RejiAc.Checked=cbx_GrafikAc.Checked=false;
        }
        Button? komutlar=null;
        Label? provaBilgi=null;
        if (prova)
        {
            pnl_Reji.Visible=pnl_Grafik.Visible=false;
            provaBilgi=Etiket(pnl_Ust,"   ÇEVRİMDIŞI PROVA     •     "+KjTipleri.SahneYolu);
            provaBilgi.ForeColor=Color.White;
            provaBilgi.BackColor=Serit;
            provaBilgi.UseMnemonic=false;
            komutlar=new Button { Text="KOMUTLARI GÖR" };
            Tus(komutlar,Acik,Koyu);
            pnl_Ust.Controls.Add(komutlar);
            provaBilgi.SetBounds(pnl_Reji.Left,9,pnl_Grafik.Right-pnl_Reji.Left-172,34);
            komutlar.SetBounds(pnl_Grafik.Right-165,9,165,34);
            komutlar.Click+=(_,_)=>{
                using var f=new Form { Text="Prova komutları  •  "+program, Width=920, Height=540, StartPosition=FormStartPosition.CenterParent };
                var kutu=new TextBox { Dock=DockStyle.Fill, Multiline=true, ReadOnly=true, WordWrap=false, ScrollBars=ScrollBars.Both,
                    Lines=VizrtExt.Dokum!.Count==0 ? ["Henüz komut yok. Önce bir grafik veya KJ verin."] : VizrtExt.Dokum.ToArray() };
                f.Controls.Add(kutu);
                f.Shown+=(_,_)=>{ kutu.Select(kutu.TextLength,0); kutu.ScrollToCaret(); };
                f.ShowDialog(this);
            };
        }
        if (coklu)
        {
            adi.AutoEllipsis=true;
            adi.Cursor=Cursors.Hand;
            adi.BackColor=Mavi;
            adi.TextAlign=ContentAlignment.MiddleCenter;
            adi.UseMnemonic=false;
            adi.AccessibleName="Program seçimi";
            adi.Click+=(_,_)=>{
                var menu=new ContextMenuStrip();
                foreach (var (profil,i) in Program.Liste.Select((v,i)=>(v,i)))
                {
                    var sec=new ToolStripMenuItem(profil.Ad.Replace("&","&&")) {
                        Checked=i==Program.Secili, Enabled=i!=Program.Secili, ToolTipText=profil.Sahne };
                    sec.Click+=(_,_)=>{
                        if (kjMesgul || (!prova && (VizReji.isConnected || VizGrafik.isConnected || cbx_RejiAc.Checked || cbx_GrafikAc.Checked)))
                        {
                            MessageBox.Show(this,"İşlem bitince otomatik bağlantıları kapatıp iki motorun da bağlantısını kesin.","Program değişimi");
                            return;
                        }
                        if (MessageBox.Show(this,profil.Ad + " açılsın mı?\nKaydedilmemiş düzenlemeler kapanacak. Motora komut gönderilmez.",
                            "Program değişimi",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes) return;
                        Program.Sonraki=i;
                        Close();
                        if (!IsDisposed) Program.Sonraki=-1;
                    };
                    menu.Items.Add(sec);
                }
                menu.Closed+=(_,_)=>menu.Dispose();
                menu.Show(adi,0,adi.Height);
            };
        }
        lbl_Saat.Text=DateTime.Now.ToString("dd-MM-yyyy HH:mm:ss");
        btn_Kelebek.Visible=btn_Kelebek.Enabled;
        ipucu.SetToolTip(btn_Yukari,"Seçili satırı yukarı taşı");
        ipucu.SetToolTip(btn_Asagi,"Seçili satırı aşağı taşı");
        dgv_KjListesi.Columns[ColSira].Width=40;
        dgv_KjListesi.Columns[ColTur].Width=105;
        dgv_KjListesi.Columns[ColKul].Width=92;
        Izgara(dgv_Bolumler); Izgara(dgv_KjListesi);
        if (IsimListesi is {} isim) Izgara(isim);
        bool ikiSatir=KjTipleri.ListeTurleri().Any(t=>t.CiftSatir) ||
            SDC.Kj.Bolumler.Any(b=>b.Kjler.Any(k=>!string.IsNullOrEmpty(k.Satir2)));
        dgv_KjListesi.Columns[ColS2].Visible=ikiSatir;
        alt.Visible=altAd.Visible=lbl_AcilAlt.Visible=txt_AcilAlt.Visible=ikiSatir;
        if (!ikiSatir)
        {
            if (ustAd.Text == "Üst satır") ustAd.Text="KJ metni";
            if (lbl_AcilUst.Text == "Üst satır") lbl_AcilUst.Text="KJ metni";
            ust.Multiline=txt_AcilUst.Multiline=true;
            ust.ScrollBars=txt_AcilUst.ScrollBars=ScrollBars.Vertical;
        }
        dgv_KjListesi.Columns[ColS1].HeaderText=ikiSatir ? "ÜST SATIR" : "KJ METNİ";
        dgv_KjListesi.Columns[ColS2].HeaderText="ALT SATIR";
        dgv_KjListesi.Columns[ColS1].DefaultCellStyle.Font=Yazi(10,true);
        dgv_KjListesi.Columns[ColTur].HeaderText="TÜR";
        dgv_KjListesi.Columns[ColSira].HeaderText="NO";
        dgv_Bolumler.Columns[0].HeaderText="No";

        // Editör ve tablo aynı satır üzerinde çalışır. Kalıcı kayıt mevcut Kaydet düğmesindedir.
        bool okuyor=false;
        void SatiriOku()
        {
            if (okuyor) return;
            var row=SeciliKjSatiri;
            okuyor=true;
            try
            {
                ust.Enabled=alt.Enabled=row!=null;
                ust.Text=row==null ? "" : Hucre(row,ColS1);
                alt.Text=row==null ? "" : Hucre(row,ColS2);
                duzen.Text=row==null ? "KJ DÜZENLE" : $"SEÇİLİ KJ     /     {row.Index+1:00}";
            }
            finally { okuyor=false; }
        }
        void Yaz(TextBox kaynak,string alan)
        {
            if (okuyor || SeciliKjSatiri is not {} row) return;
            okuyor=true;
            try { row.Cells[alan].Value=kaynak.Text; }
            finally { okuyor=false; }
        }
        ust.TextChanged+=(_,_)=>Yaz(ust,ColS1);
        alt.TextChanged+=(_,_)=>Yaz(alt,ColS2);
        dgv_KjListesi.SelectionChanged+=(_,_)=>SatiriOku();
        dgv_KjListesi.CellValueChanged+=(_,e)=>{ if(e.RowIndex>=0 && e.RowIndex==SeciliKjSatiri?.Index) SatiriOku(); };
        dgv_KjListesi.RowsRemoved+=(_,_)=>SatiriOku();
        SatiriOku();

        if (!ikiSatir && btn_cift_ver.Text=="ÇİFTLİ KJ VER" && KjTipleri.Varyantlar.Count>0)
        {
            if (btn_tek_ver.Text=="TEKLİ KJ VER") btn_tek_ver.Text="KJ VER";
            veriTusu=btn_cift_ver;
            veriTusu.Click-=btn_cift_ver_Click;
            veriTusu.Text="SADECE VERİ";
            veriTusu.Enabled=false;
            ipucu.SetToolTip(veriTusu,"Açık bandın metnini animasyonsuz güncelle");
            veriTusu.Click+=async (_,_)=>await KjVerAsync(KjTipleri.Coz(SeciliBantAnahtari(),false),
                btn_tek_ver,false,true,"guncelle");
        }
        foreach (Control c in grp_Kumanda.Controls)
        {
            if (c is CheckBox k && k.Appearance==Appearance.Button) SeciciRenk(k);
            if (c is Button b) ipucu.SetToolTip(b,b.Text);
        }
    }
}
