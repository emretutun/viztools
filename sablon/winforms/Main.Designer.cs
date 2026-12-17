namespace __NS__
{
    partial class Main
    {
        /// <summary>Required designer variable.</summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>Clean up any resources being used.</summary>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            duzen = new Label();
            ustAd = new Label();
            ust = new TextBox();
            altAd = new Label();
            alt = new TextBox();
            hizli = new Panel();
            hizliBaslik = new Label();
            komuta = new Label();
            kaydir = new Panel();
            adi = new Label();
            pnl_Govde = new Panel();
            tab_Ana = new TabControl();
            tp_Kj = new TabPage();
            btn_TumunuAl = new Button();
            grp_Kumanda = new GroupBox();
            pnl_Degerler = new Panel();
            txt_AcilAlt = new TextBox();
            lbl_AcilAlt = new Label();
            txt_AcilUst = new TextBox();
            lbl_AcilUst = new Label();
            cbx_AcilDurum = new CheckBox();
            btn_YeniEkle = new Button();
            cmb_YeniTur = new ComboBox();
            lbl_YeniTur = new Label();
            btn_Asagi = new Button();
            btn_Yukari = new Button();
            btn_Kaydet = new Button();
            btn_Sil = new Button();
            lbl_Tur = new Label();
            lbl_TurBaslik = new Label();
            dgv_KjListesi = new DataGridView();
            lbl_KjBaslik = new Label();
            dgv_Bolumler = new DataGridView();
            btn_AraTemizle = new Button();
            txt_Ara = new TextBox();
            lbl_Ara = new Label();
            lbl_BolumBaslik = new Label();
            pnl_Diagnostic = new Panel();
            tbx_diagnostic = new TextBox();
            pnl_DiagnosticAlt = new Panel();
            btn_HamKomut = new Button();
            txt_HamKomut = new TextBox();
            btn_DiagnosticTemizle = new Button();
            btn_DiagnosticStep = new Button();
            cbx_stepMode_manuel = new CheckBox();
            edt_sleep = new NumericUpDown();
            cbx_stepMode = new CheckBox();
            pnl_Ust = new Panel();
            lbl_Saat = new Label();
            btn_Kelebek = new Button();
            pnl_Grafik = new Panel();
            lbl_GrafikDurum = new Label();
            cmb_GrafikIp = new ComboBox();
            cbx_GrafikAc = new CheckBox();
            cbx_GrafikHb = new CheckBox();
            btn_GrafikBaglan = new Button();
            btn_GrafikSifirla = new Button();
            lbl_GrafikBaslik = new Label();
            pnl_Reji = new Panel();
            lbl_RejiDurum = new Label();
            cmb_RejiIp = new ComboBox();
            cbx_RejiAc = new CheckBox();
            cbx_RejiHb = new CheckBox();
            btn_RejiBaglan = new Button();
            btn_RejiSifirla = new Button();
            lbl_RejiBaslik = new Label();
            pnl_Cerceve1 = new Panel();
            pnl_Cerceve2 = new Panel();
            pnl_Cerceve3 = new Panel();
            pnl_Cerceve4 = new Panel();
            tmr_Tik = new System.Windows.Forms.Timer(components);
            kaydir.SuspendLayout();
            hizli.SuspendLayout();
            pnl_Govde.SuspendLayout();
            tab_Ana.SuspendLayout();
            tp_Kj.SuspendLayout();
            grp_Kumanda.SuspendLayout();
            pnl_Degerler.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)dgv_KjListesi).BeginInit();
            ((System.ComponentModel.ISupportInitialize)dgv_Bolumler).BeginInit();
            pnl_Diagnostic.SuspendLayout();
            pnl_DiagnosticAlt.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)edt_sleep).BeginInit();
            pnl_Ust.SuspendLayout();
            pnl_Grafik.SuspendLayout();
            pnl_Reji.SuspendLayout();
            SuspendLayout();
            //
            // duzen
            //
            duzen.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            duzen.Location = new Point(0, 0);
            duzen.Size = new Size(568, 27);
            duzen.BackColor = Color.FromArgb(16, 101, 86);
            duzen.ForeColor = Color.White;
            duzen.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            duzen.Padding = new Padding(8, 0, 0, 0);
            duzen.TextAlign = ContentAlignment.MiddleLeft;
            duzen.AutoEllipsis = true;
            duzen.Text = "SEÇİLİ KJ";
            duzen.Name = "duzen";
            //
            // ustAd
            //
            ustAd.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            ustAd.Location = new Point(9, 66);
            ustAd.Size = new Size(70, 27);
            ustAd.AutoSize = false;
            ustAd.AutoEllipsis = true;
            ustAd.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            ustAd.TextAlign = ContentAlignment.MiddleLeft;
            ustAd.ForeColor = Color.FromArgb(23, 45, 64);
            ustAd.Text = "Üst satır";
            ustAd.Name = "ustAd";
            //
            // ust
            //
            ust.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            ust.Location = new Point(82, 68);
            ust.Size = new Size(477, 27);
            ust.Font = new Font("Segoe UI", 10F);
            ust.BorderStyle = BorderStyle.FixedSingle;
            ust.Name = "ust";
            //
            // altAd
            //
            altAd.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            altAd.Location = new Point(9, 101);
            altAd.Size = new Size(70, 27);
            altAd.AutoSize = false;
            altAd.AutoEllipsis = true;
            altAd.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            altAd.TextAlign = ContentAlignment.MiddleLeft;
            altAd.ForeColor = Color.FromArgb(23, 45, 64);
            altAd.Text = "Alt satır";
            altAd.Name = "altAd";
            //
            // alt
            //
            alt.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            alt.Location = new Point(82, 103);
            alt.Size = new Size(477, 27);
            alt.Font = new Font("Segoe UI", 10F);
            alt.BorderStyle = BorderStyle.FixedSingle;
            alt.Name = "alt";
            //
            // hizli
            //
            hizli.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            hizli.Location = new Point(6, 473);
            hizli.Size = new Size(212, 202);
            hizli.BackColor = Color.White;
            hizli.Name = "hizli";
            //
            // hizliBaslik
            //
            hizliBaslik.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            hizliBaslik.Location = new Point(0, 0);
            hizliBaslik.Size = new Size(212, 27);
            hizliBaslik.BackColor = Color.FromArgb(16, 101, 86);
            hizliBaslik.ForeColor = Color.White;
            hizliBaslik.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            hizliBaslik.Padding = new Padding(8, 0, 0, 0);
            hizliBaslik.TextAlign = ContentAlignment.MiddleLeft;
            hizliBaslik.AutoEllipsis = true;
            hizliBaslik.Text = "HIZLI GİRİŞ";
            hizliBaslik.Name = "hizliBaslik";
            //
            // komuta
            //
            komuta.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            komuta.Location = new Point(798, 6);
            komuta.Size = new Size(658, 29);
            komuta.BackColor = Color.FromArgb(16, 101, 86);
            komuta.ForeColor = Color.White;
            komuta.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            komuta.Padding = new Padding(8, 0, 0, 0);
            komuta.TextAlign = ContentAlignment.MiddleLeft;
            komuta.AutoEllipsis = true;
            komuta.Text = "YAYIN KUMANDASI";
            komuta.Name = "komuta";
            //
            // kaydir
            //
            kaydir.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Right;
            kaydir.Location = new Point(798, 35);
            kaydir.Size = new Size(658, 591);
            kaydir.AutoScroll = true;
            kaydir.BackColor = Color.White;
            kaydir.Name = "kaydir";
            //
            // adi
            //
            adi.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            adi.Location = new Point(923, 6);
            adi.Size = new Size(352, 40);
            adi.AutoSize = false;
            adi.AutoEllipsis = true;
            adi.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            adi.TextAlign = ContentAlignment.MiddleLeft;
            adi.ForeColor = Color.White;
            adi.UseMnemonic = false;
            adi.Text = "Program";
            adi.Name = "adi";
            pnl_Degerler.Controls.Add(duzen);
            pnl_Degerler.Controls.Add(ustAd);
            pnl_Degerler.Controls.Add(ust);
            pnl_Degerler.Controls.Add(altAd);
            pnl_Degerler.Controls.Add(alt);
            tp_Kj.Controls.Add(hizli);
            hizli.Controls.Add(hizliBaslik);
            tp_Kj.Controls.Add(komuta);
            tp_Kj.Controls.Add(kaydir);
            pnl_Ust.Controls.Add(adi);
            hizli.Controls.Add(cbx_AcilDurum);
            hizli.Controls.Add(lbl_AcilUst);
            hizli.Controls.Add(txt_AcilUst);
            hizli.Controls.Add(lbl_AcilAlt);
            hizli.Controls.Add(txt_AcilAlt);
            kaydir.Controls.Add(grp_Kumanda);
            //
            // pnl_Govde
            //
            pnl_Govde.Controls.Add(tab_Ana);
            pnl_Govde.Controls.Add(pnl_Diagnostic);
            pnl_Govde.Controls.Add(pnl_Ust);
            pnl_Govde.Dock = DockStyle.Fill;
            pnl_Govde.Location = new Point(5, 5);
            pnl_Govde.Name = "pnl_Govde";
            pnl_Govde.Size = new Size(1470, 930);
            pnl_Govde.TabIndex = 0;
            //
            // tab_Ana
            //
            tab_Ana.Controls.Add(tp_Kj);
            tab_Ana.Dock = DockStyle.Fill;
            tab_Ana.Font = new Font("Segoe UI", 11.25F, FontStyle.Bold);
            tab_Ana.Location = new Point(0, 52);
            tab_Ana.Name = "tab_Ana";
            tab_Ana.SelectedIndex = 0;
            tab_Ana.Size = new Size(1470, 714);
            tab_Ana.TabIndex = 1;
            //
            // tp_Kj
            //
            tp_Kj.Controls.Add(btn_TumunuAl);
            tp_Kj.Controls.Add(pnl_Degerler);
            tp_Kj.Controls.Add(dgv_KjListesi);
            tp_Kj.Controls.Add(lbl_KjBaslik);
            tp_Kj.Controls.Add(dgv_Bolumler);
            tp_Kj.Controls.Add(btn_AraTemizle);
            tp_Kj.Controls.Add(txt_Ara);
            tp_Kj.Controls.Add(lbl_Ara);
            tp_Kj.Controls.Add(lbl_BolumBaslik);
            tp_Kj.Font = new Font("Segoe UI", 9F);
            tp_Kj.Location = new Point(4, 29);
            tp_Kj.BackColor = Color.FromArgb(218, 228, 235);
            tp_Kj.Name = "tp_Kj";
            tp_Kj.Padding = new Padding(3);
            tp_Kj.Size = new Size(1462, 681);
            tp_Kj.TabIndex = 0;
            tp_Kj.Text = "KJ";
            tp_Kj.UseVisualStyleBackColor = false;
            //
            // btn_TumunuAl
            //
            btn_TumunuAl.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btn_TumunuAl.BackColor = Color.FromArgb(193, 39, 51);
            btn_TumunuAl.FlatStyle = FlatStyle.Flat;
            btn_TumunuAl.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            btn_TumunuAl.Location = new Point(798, 632);
            btn_TumunuAl.ForeColor = Color.White;
            btn_TumunuAl.FlatAppearance.BorderSize = 0;
            btn_TumunuAl.AutoEllipsis = true;
            btn_TumunuAl.Name = "btn_TumunuAl";
            btn_TumunuAl.Size = new Size(658, 43);
            btn_TumunuAl.TabIndex = 9;
            btn_TumunuAl.Text = "TÜMÜNÜ AL (F8)";
            btn_TumunuAl.UseVisualStyleBackColor = false;
            btn_TumunuAl.Click += btn_TumunuAl_Click;
            //
            // grp_Kumanda
            //
            grp_Kumanda.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            grp_Kumanda.BackColor = Color.White;
            grp_Kumanda.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            grp_Kumanda.Location = new Point(1, 0);
            grp_Kumanda.Name = "grp_Kumanda";
            grp_Kumanda.Size = new Size(638, 590);
            grp_Kumanda.TabIndex = 8;
            grp_Kumanda.TabStop = false;
            grp_Kumanda.Text = "KUMANDA";
            //
            // pnl_Degerler
            //
            pnl_Degerler.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            pnl_Degerler.BorderStyle = BorderStyle.None;
            pnl_Degerler.Controls.Add(btn_YeniEkle);
            pnl_Degerler.Controls.Add(cmb_YeniTur);
            pnl_Degerler.Controls.Add(lbl_YeniTur);
            pnl_Degerler.Controls.Add(btn_Asagi);
            pnl_Degerler.Controls.Add(btn_Yukari);
            pnl_Degerler.Controls.Add(btn_Kaydet);
            pnl_Degerler.Controls.Add(btn_Sil);
            pnl_Degerler.Controls.Add(lbl_Tur);
            pnl_Degerler.Controls.Add(lbl_TurBaslik);
            pnl_Degerler.Location = new Point(224, 473);
            pnl_Degerler.BackColor = Color.White;
            pnl_Degerler.Name = "pnl_Degerler";
            pnl_Degerler.Size = new Size(568, 202);
            pnl_Degerler.TabIndex = 7;
            //
            // txt_AcilAlt
            //
            txt_AcilAlt.Font = new Font("Segoe UI", 10F);
            txt_AcilAlt.Location = new Point(9, 137);
            txt_AcilAlt.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            txt_AcilAlt.BorderStyle = BorderStyle.FixedSingle;
            txt_AcilAlt.Name = "txt_AcilAlt";
            txt_AcilAlt.Size = new Size(194, 27);
            txt_AcilAlt.TabIndex = 13;
            //
            // lbl_AcilAlt
            //
            lbl_AcilAlt.AutoSize = false;
            lbl_AcilAlt.ForeColor = Color.FromArgb(23, 45, 64);
            lbl_AcilAlt.Location = new Point(9, 115);
            lbl_AcilAlt.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            lbl_AcilAlt.AutoEllipsis = true;
            lbl_AcilAlt.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            lbl_AcilAlt.TextAlign = ContentAlignment.MiddleLeft;
            lbl_AcilAlt.Name = "lbl_AcilAlt";
            lbl_AcilAlt.Size = new Size(194, 20);
            lbl_AcilAlt.TabIndex = 12;
            lbl_AcilAlt.Text = "Alt satır";
            //
            // txt_AcilUst
            //
            txt_AcilUst.Font = new Font("Segoe UI", 10F);
            txt_AcilUst.Location = new Point(9, 83);
            txt_AcilUst.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            txt_AcilUst.BorderStyle = BorderStyle.FixedSingle;
            txt_AcilUst.Name = "txt_AcilUst";
            txt_AcilUst.Size = new Size(194, 27);
            txt_AcilUst.TabIndex = 11;
            //
            // lbl_AcilUst
            //
            lbl_AcilUst.AutoSize = false;
            lbl_AcilUst.ForeColor = Color.FromArgb(23, 45, 64);
            lbl_AcilUst.Location = new Point(9, 61);
            lbl_AcilUst.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            lbl_AcilUst.AutoEllipsis = true;
            lbl_AcilUst.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            lbl_AcilUst.TextAlign = ContentAlignment.MiddleLeft;
            lbl_AcilUst.Name = "lbl_AcilUst";
            lbl_AcilUst.Size = new Size(194, 20);
            lbl_AcilUst.TabIndex = 10;
            lbl_AcilUst.Text = "Üst satır";
            //
            // cbx_AcilDurum
            //
            cbx_AcilDurum.AutoSize = false;
            cbx_AcilDurum.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            cbx_AcilDurum.ForeColor = Color.FromArgb(193, 39, 51);
            cbx_AcilDurum.Location = new Point(9, 31);
            cbx_AcilDurum.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            cbx_AcilDurum.BackColor = Color.White;
            cbx_AcilDurum.Name = "cbx_AcilDurum";
            cbx_AcilDurum.Size = new Size(194, 28);
            cbx_AcilDurum.TabIndex = 9;
            cbx_AcilDurum.Text = "ACİL DURUM KJ";
            cbx_AcilDurum.UseVisualStyleBackColor = true;
            cbx_AcilDurum.CheckedChanged += cbx_AcilDurum_CheckedChanged;
            //
            // btn_YeniEkle
            //
            btn_YeniEkle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            btn_YeniEkle.Location = new Point(432, 160);
            btn_YeniEkle.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btn_YeniEkle.BackColor = Color.FromArgb(239, 244, 248);
            btn_YeniEkle.ForeColor = Color.FromArgb(23, 45, 64);
            btn_YeniEkle.FlatStyle = FlatStyle.Flat;
            btn_YeniEkle.FlatAppearance.BorderSize = 0;
            btn_YeniEkle.AutoEllipsis = true;
            btn_YeniEkle.Name = "btn_YeniEkle";
            btn_YeniEkle.Size = new Size(127, 30);
            btn_YeniEkle.TabIndex = 8;
            btn_YeniEkle.Text = "YENİ KJ EKLE";
            btn_YeniEkle.UseVisualStyleBackColor = false;
            btn_YeniEkle.Click += btn_YeniEkle_Click;
            //
            // cmb_YeniTur
            //
            cmb_YeniTur.DropDownStyle = ComboBoxStyle.DropDownList;
            cmb_YeniTur.Font = new Font("Segoe UI", 10F);
            cmb_YeniTur.FormattingEnabled = true;
            cmb_YeniTur.Location = new Point(82, 163);
            cmb_YeniTur.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            cmb_YeniTur.Name = "cmb_YeniTur";
            cmb_YeniTur.Size = new Size(344, 27);
            cmb_YeniTur.TabIndex = 7;
            //
            // lbl_YeniTur
            //
            lbl_YeniTur.AutoSize = false;
            lbl_YeniTur.Location = new Point(9, 161);
            lbl_YeniTur.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            lbl_YeniTur.AutoEllipsis = true;
            lbl_YeniTur.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            lbl_YeniTur.TextAlign = ContentAlignment.MiddleLeft;
            lbl_YeniTur.ForeColor = Color.FromArgb(23, 45, 64);
            lbl_YeniTur.Name = "lbl_YeniTur";
            lbl_YeniTur.Size = new Size(70, 29);
            lbl_YeniTur.TabIndex = 6;
            lbl_YeniTur.Text = "Yeni tür";
            //
            // btn_Asagi
            //
            btn_Asagi.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            btn_Asagi.Location = new Point(371, 32);
            btn_Asagi.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btn_Asagi.BackColor = Color.FromArgb(239, 244, 248);
            btn_Asagi.ForeColor = Color.FromArgb(23, 45, 64);
            btn_Asagi.FlatStyle = FlatStyle.Flat;
            btn_Asagi.FlatAppearance.BorderSize = 0;
            btn_Asagi.AutoEllipsis = true;
            btn_Asagi.Name = "btn_Asagi";
            btn_Asagi.Size = new Size(56, 28);
            btn_Asagi.TabIndex = 5;
            btn_Asagi.Text = "↓";
            btn_Asagi.UseVisualStyleBackColor = false;
            btn_Asagi.Click += btn_Asagi_Click;
            //
            // btn_Yukari
            //
            btn_Yukari.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            btn_Yukari.Location = new Point(311, 32);
            btn_Yukari.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btn_Yukari.BackColor = Color.FromArgb(239, 244, 248);
            btn_Yukari.ForeColor = Color.FromArgb(23, 45, 64);
            btn_Yukari.FlatStyle = FlatStyle.Flat;
            btn_Yukari.FlatAppearance.BorderSize = 0;
            btn_Yukari.AutoEllipsis = true;
            btn_Yukari.Name = "btn_Yukari";
            btn_Yukari.Size = new Size(56, 28);
            btn_Yukari.TabIndex = 4;
            btn_Yukari.Text = "↑";
            btn_Yukari.UseVisualStyleBackColor = false;
            btn_Yukari.Click += btn_Yukari_Click;
            //
            // btn_Kaydet
            //
            btn_Kaydet.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            btn_Kaydet.Location = new Point(483, 32);
            btn_Kaydet.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btn_Kaydet.BackColor = Color.FromArgb(0, 101, 181);
            btn_Kaydet.ForeColor = Color.White;
            btn_Kaydet.FlatStyle = FlatStyle.Flat;
            btn_Kaydet.FlatAppearance.BorderSize = 0;
            btn_Kaydet.AutoEllipsis = true;
            btn_Kaydet.Name = "btn_Kaydet";
            btn_Kaydet.Size = new Size(76, 28);
            btn_Kaydet.TabIndex = 3;
            btn_Kaydet.Text = "KAYDET";
            btn_Kaydet.UseVisualStyleBackColor = false;
            btn_Kaydet.Click += btn_Kaydet_Click;
            //
            // btn_Sil
            //
            btn_Sil.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            btn_Sil.Location = new Point(431, 32);
            btn_Sil.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btn_Sil.BackColor = Color.FromArgb(239, 244, 248);
            btn_Sil.ForeColor = Color.FromArgb(193, 39, 51);
            btn_Sil.FlatStyle = FlatStyle.Flat;
            btn_Sil.FlatAppearance.BorderSize = 0;
            btn_Sil.AutoEllipsis = true;
            btn_Sil.Name = "btn_Sil";
            btn_Sil.Size = new Size(48, 28);
            btn_Sil.TabIndex = 2;
            btn_Sil.Text = "SİL";
            btn_Sil.UseVisualStyleBackColor = false;
            btn_Sil.Click += btn_Sil_Click;
            //
            // lbl_Tur
            //
            lbl_Tur.AutoSize = false;
            lbl_Tur.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            lbl_Tur.ForeColor = Color.FromArgb(23, 45, 64);
            lbl_Tur.Location = new Point(43, 32);
            lbl_Tur.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            lbl_Tur.AutoEllipsis = true;
            lbl_Tur.TextAlign = ContentAlignment.MiddleLeft;
            lbl_Tur.Name = "lbl_Tur";
            lbl_Tur.Size = new Size(265, 29);
            lbl_Tur.TabIndex = 1;
            lbl_Tur.Text = "-";
            //
            // lbl_TurBaslik
            //
            lbl_TurBaslik.AutoSize = false;
            lbl_TurBaslik.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            lbl_TurBaslik.Location = new Point(9, 32);
            lbl_TurBaslik.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            lbl_TurBaslik.AutoEllipsis = true;
            lbl_TurBaslik.TextAlign = ContentAlignment.MiddleLeft;
            lbl_TurBaslik.ForeColor = Color.FromArgb(23, 45, 64);
            lbl_TurBaslik.Name = "lbl_TurBaslik";
            lbl_TurBaslik.Size = new Size(33, 29);
            lbl_TurBaslik.TabIndex = 0;
            lbl_TurBaslik.Text = "Tür";
            //
            // dgv_KjListesi
            //
            dgv_KjListesi.AllowUserToAddRows = false;
            dgv_KjListesi.AllowUserToDeleteRows = false;
            dgv_KjListesi.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Bottom | AnchorStyles.Right;
            dgv_KjListesi.BackgroundColor = Color.White;
            dgv_KjListesi.Font = new Font("Segoe UI", 11.25F, FontStyle.Bold);
            dgv_KjListesi.Location = new Point(224, 35);
            dgv_KjListesi.MultiSelect = false;
            dgv_KjListesi.BorderStyle = BorderStyle.None;
            dgv_KjListesi.GridColor = Color.FromArgb(215, 225, 233);
            dgv_KjListesi.EnableHeadersVisualStyles = false;
            dgv_KjListesi.AllowUserToResizeRows = false;
            dgv_KjListesi.Name = "dgv_KjListesi";
            dgv_KjListesi.RowHeadersVisible = false;
            dgv_KjListesi.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgv_KjListesi.Size = new Size(568, 432);
            dgv_KjListesi.TabIndex = 6;
            dgv_KjListesi.SelectionChanged += dgv_KjListesi_SelectionChanged;
            //
            // lbl_KjBaslik
            //
            lbl_KjBaslik.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            lbl_KjBaslik.BackColor = Color.FromArgb(16, 101, 86);
            lbl_KjBaslik.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            lbl_KjBaslik.ForeColor = Color.White;
            lbl_KjBaslik.Location = new Point(224, 6);
            lbl_KjBaslik.AutoEllipsis = true;
            lbl_KjBaslik.Name = "lbl_KjBaslik";
            lbl_KjBaslik.Padding = new Padding(8, 0, 0, 0);
            lbl_KjBaslik.Size = new Size(568, 29);
            lbl_KjBaslik.TabIndex = 5;
            lbl_KjBaslik.Text = "KJ LİSTESİ";
            lbl_KjBaslik.TextAlign = ContentAlignment.MiddleLeft;
            //
            // dgv_Bolumler
            //
            dgv_Bolumler.AllowUserToAddRows = false;
            dgv_Bolumler.AllowUserToDeleteRows = false;
            dgv_Bolumler.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left;
            dgv_Bolumler.BackgroundColor = Color.White;
            dgv_Bolumler.ColumnHeadersVisible = false;
            dgv_Bolumler.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            dgv_Bolumler.Location = new Point(6, 69);
            dgv_Bolumler.MultiSelect = false;
            dgv_Bolumler.BorderStyle = BorderStyle.None;
            dgv_Bolumler.GridColor = Color.FromArgb(215, 225, 233);
            dgv_Bolumler.EnableHeadersVisualStyles = false;
            dgv_Bolumler.AllowUserToResizeRows = false;
            dgv_Bolumler.Name = "dgv_Bolumler";
            dgv_Bolumler.ReadOnly = true;
            dgv_Bolumler.RowHeadersVisible = false;
            dgv_Bolumler.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgv_Bolumler.Size = new Size(212, 398);
            dgv_Bolumler.TabIndex = 4;
            dgv_Bolumler.SelectionChanged += dgv_Bolumler_SelectionChanged;
            //
            // btn_AraTemizle
            //
            btn_AraTemizle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            btn_AraTemizle.Location = new Point(190, 39);
            btn_AraTemizle.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            btn_AraTemizle.BackColor = Color.FromArgb(239, 244, 248);
            btn_AraTemizle.ForeColor = Color.FromArgb(23, 45, 64);
            btn_AraTemizle.FlatStyle = FlatStyle.Flat;
            btn_AraTemizle.FlatAppearance.BorderSize = 0;
            btn_AraTemizle.AutoEllipsis = true;
            btn_AraTemizle.Name = "btn_AraTemizle";
            btn_AraTemizle.Size = new Size(28, 25);
            btn_AraTemizle.TabIndex = 3;
            btn_AraTemizle.Text = "×";
            btn_AraTemizle.UseVisualStyleBackColor = false;
            btn_AraTemizle.Click += btn_AraTemizle_Click;
            //
            // txt_Ara
            //
            txt_Ara.Font = new Font("Segoe UI", 10F);
            txt_Ara.Location = new Point(46, 40);
            txt_Ara.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            txt_Ara.BorderStyle = BorderStyle.FixedSingle;
            txt_Ara.Name = "txt_Ara";
            txt_Ara.Size = new Size(140, 25);
            txt_Ara.TabIndex = 2;
            txt_Ara.TextChanged += txt_Ara_TextChanged;
            //
            // lbl_Ara
            //
            lbl_Ara.AutoSize = false;
            lbl_Ara.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            lbl_Ara.Location = new Point(10, 39);
            lbl_Ara.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            lbl_Ara.AutoEllipsis = true;
            lbl_Ara.TextAlign = ContentAlignment.MiddleLeft;
            lbl_Ara.ForeColor = Color.FromArgb(23, 45, 64);
            lbl_Ara.Name = "lbl_Ara";
            lbl_Ara.Size = new Size(36, 26);
            lbl_Ara.TabIndex = 1;
            lbl_Ara.Text = "ARA";
            //
            // lbl_BolumBaslik
            //
            lbl_BolumBaslik.BackColor = Color.FromArgb(16, 101, 86);
            lbl_BolumBaslik.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            lbl_BolumBaslik.ForeColor = Color.White;
            lbl_BolumBaslik.Location = new Point(6, 6);
            lbl_BolumBaslik.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            lbl_BolumBaslik.AutoEllipsis = true;
            lbl_BolumBaslik.Name = "lbl_BolumBaslik";
            lbl_BolumBaslik.Padding = new Padding(8, 0, 0, 0);
            lbl_BolumBaslik.Size = new Size(212, 29);
            lbl_BolumBaslik.TabIndex = 0;
            lbl_BolumBaslik.Text = "BÖLÜMLER";
            lbl_BolumBaslik.TextAlign = ContentAlignment.MiddleLeft;
            //
            // pnl_Diagnostic
            //
            pnl_Diagnostic.BackColor = Color.Black;
            pnl_Diagnostic.Controls.Add(tbx_diagnostic);
            pnl_Diagnostic.Controls.Add(pnl_DiagnosticAlt);
            pnl_Diagnostic.Dock = DockStyle.Bottom;
            pnl_Diagnostic.Location = new Point(0, 760);
            pnl_Diagnostic.Name = "pnl_Diagnostic";
            pnl_Diagnostic.Size = new Size(1470, 170);
            pnl_Diagnostic.TabIndex = 2;
            pnl_Diagnostic.Visible = false;
            //
            // tbx_diagnostic
            //
            tbx_diagnostic.BackColor = Color.Black;
            tbx_diagnostic.BorderStyle = BorderStyle.None;
            tbx_diagnostic.Dock = DockStyle.Fill;
            tbx_diagnostic.Font = new Font("Consolas", 9F);
            tbx_diagnostic.ForeColor = Color.Lime;
            tbx_diagnostic.Location = new Point(0, 0);
            tbx_diagnostic.Multiline = true;
            tbx_diagnostic.Name = "tbx_diagnostic";
            tbx_diagnostic.ReadOnly = true;
            tbx_diagnostic.ScrollBars = ScrollBars.Vertical;
            tbx_diagnostic.Size = new Size(1470, 136);
            tbx_diagnostic.TabIndex = 0;
            //
            // pnl_DiagnosticAlt
            //
            pnl_DiagnosticAlt.BackColor = Color.DimGray;
            pnl_DiagnosticAlt.Controls.Add(btn_HamKomut);
            pnl_DiagnosticAlt.Controls.Add(txt_HamKomut);
            pnl_DiagnosticAlt.Controls.Add(btn_DiagnosticTemizle);
            pnl_DiagnosticAlt.Controls.Add(btn_DiagnosticStep);
            pnl_DiagnosticAlt.Controls.Add(cbx_stepMode_manuel);
            pnl_DiagnosticAlt.Controls.Add(edt_sleep);
            pnl_DiagnosticAlt.Controls.Add(cbx_stepMode);
            pnl_DiagnosticAlt.Dock = DockStyle.Bottom;
            pnl_DiagnosticAlt.Location = new Point(0, 136);
            pnl_DiagnosticAlt.Name = "pnl_DiagnosticAlt";
            pnl_DiagnosticAlt.Size = new Size(1470, 34);
            pnl_DiagnosticAlt.TabIndex = 1;
            //
            // btn_HamKomut
            //
            btn_HamKomut.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btn_HamKomut.BackColor = Color.Violet;
            btn_HamKomut.Location = new Point(1384, 4);
            btn_HamKomut.Name = "btn_HamKomut";
            btn_HamKomut.Size = new Size(80, 26);
            btn_HamKomut.TabIndex = 6;
            btn_HamKomut.Text = "SEND";
            btn_HamKomut.UseVisualStyleBackColor = false;
            btn_HamKomut.Click += btn_HamKomut_Click;
            //
            // txt_HamKomut
            //
            txt_HamKomut.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            txt_HamKomut.Font = new Font("Consolas", 9F);
            txt_HamKomut.Location = new Point(450, 6);
            txt_HamKomut.Name = "txt_HamKomut";
            txt_HamKomut.Size = new Size(928, 22);
            txt_HamKomut.TabIndex = 5;
            //
            // btn_DiagnosticTemizle
            //
            btn_DiagnosticTemizle.Location = new Point(366, 4);
            btn_DiagnosticTemizle.Name = "btn_DiagnosticTemizle";
            btn_DiagnosticTemizle.Size = new Size(70, 26);
            btn_DiagnosticTemizle.TabIndex = 4;
            btn_DiagnosticTemizle.Text = "CLEAN";
            btn_DiagnosticTemizle.UseVisualStyleBackColor = true;
            btn_DiagnosticTemizle.Click += btn_DiagnosticTemizle_Click;
            //
            // btn_DiagnosticStep
            //
            btn_DiagnosticStep.Enabled = false;
            btn_DiagnosticStep.Location = new Point(290, 4);
            btn_DiagnosticStep.Name = "btn_DiagnosticStep";
            btn_DiagnosticStep.Size = new Size(70, 26);
            btn_DiagnosticStep.TabIndex = 3;
            btn_DiagnosticStep.Text = "STEP";
            btn_DiagnosticStep.UseVisualStyleBackColor = true;
            btn_DiagnosticStep.Click += btn_DiagnosticStep_Click;
            //
            // cbx_stepMode_manuel
            //
            cbx_stepMode_manuel.AutoSize = true;
            cbx_stepMode_manuel.ForeColor = Color.White;
            cbx_stepMode_manuel.Location = new Point(186, 8);
            cbx_stepMode_manuel.Name = "cbx_stepMode_manuel";
            cbx_stepMode_manuel.Size = new Size(92, 19);
            cbx_stepMode_manuel.TabIndex = 2;
            cbx_stepMode_manuel.Text = "Manuel Step";
            cbx_stepMode_manuel.UseVisualStyleBackColor = true;
            //
            // edt_sleep
            //
            edt_sleep.Location = new Point(98, 6);
            edt_sleep.Maximum = new decimal(new int[] { 5000, 0, 0, 0 });
            edt_sleep.Name = "edt_sleep";
            edt_sleep.Size = new Size(74, 23);
            edt_sleep.TabIndex = 1;
            edt_sleep.Value = new decimal(new int[] { 200, 0, 0, 0 });
            //
            // cbx_stepMode
            //
            cbx_stepMode.AutoSize = true;
            cbx_stepMode.ForeColor = Color.White;
            cbx_stepMode.Location = new Point(8, 8);
            cbx_stepMode.Name = "cbx_stepMode";
            cbx_stepMode.Size = new Size(79, 19);
            cbx_stepMode.TabIndex = 0;
            cbx_stepMode.Text = "Auto Step";
            cbx_stepMode.UseVisualStyleBackColor = true;
            //
            // pnl_Ust
            //
            pnl_Ust.BackColor = Color.FromArgb(23, 45, 64);
            pnl_Ust.Controls.Add(lbl_Saat);
            pnl_Ust.Controls.Add(btn_Kelebek);
            pnl_Ust.Controls.Add(pnl_Grafik);
            pnl_Ust.Controls.Add(pnl_Reji);
            pnl_Ust.Dock = DockStyle.Top;
            pnl_Ust.Location = new Point(0, 0);
            pnl_Ust.Name = "pnl_Ust";
            pnl_Ust.Size = new Size(1470, 52);
            pnl_Ust.TabIndex = 0;
            //
            // lbl_Saat
            //
            lbl_Saat.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            lbl_Saat.AutoSize = false;
            lbl_Saat.BackColor = Color.FromArgb(23, 45, 64);
            lbl_Saat.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            lbl_Saat.ForeColor = Color.White;
            lbl_Saat.Location = new Point(1281, 6);
            lbl_Saat.AutoEllipsis = true;
            lbl_Saat.TextAlign = ContentAlignment.MiddleRight;
            lbl_Saat.Name = "lbl_Saat";
            lbl_Saat.Size = new Size(177, 40);
            lbl_Saat.TabIndex = 3;
            lbl_Saat.Text = "00-00-0000 00:00:00";
            //
            // btn_Kelebek
            //
            btn_Kelebek.BackColor = Color.FromArgb(54, 83, 107);
            btn_Kelebek.Enabled = false;
            btn_Kelebek.FlatStyle = FlatStyle.Flat;
            btn_Kelebek.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            btn_Kelebek.Location = new Point(806, 9);
            btn_Kelebek.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            btn_Kelebek.ForeColor = Color.White;
            btn_Kelebek.FlatAppearance.BorderSize = 0;
            btn_Kelebek.AutoEllipsis = true;
            btn_Kelebek.Name = "btn_Kelebek";
            btn_Kelebek.Size = new Size(104, 34);
            btn_Kelebek.TabIndex = 2;
            btn_Kelebek.Text = "KELEBEK";
            btn_Kelebek.UseVisualStyleBackColor = false;
            //
            // pnl_Grafik
            //
            pnl_Grafik.BackColor = Color.FromArgb(239, 244, 248);
            pnl_Grafik.Controls.Add(lbl_GrafikDurum);
            pnl_Grafik.Controls.Add(cmb_GrafikIp);
            pnl_Grafik.Controls.Add(cbx_GrafikAc);
            pnl_Grafik.Controls.Add(cbx_GrafikHb);
            pnl_Grafik.Controls.Add(btn_GrafikBaglan);
            pnl_Grafik.Controls.Add(btn_GrafikSifirla);
            pnl_Grafik.Controls.Add(lbl_GrafikBaslik);
            pnl_Grafik.Location = new Point(405, 5);
            pnl_Grafik.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            pnl_Grafik.Name = "pnl_Grafik";
            pnl_Grafik.Size = new Size(393, 42);
            pnl_Grafik.TabIndex = 1;
            //
            // lbl_GrafikDurum
            //
            lbl_GrafikDurum.AutoSize = false;
            lbl_GrafikDurum.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            lbl_GrafikDurum.ForeColor = Color.FromArgb(193, 39, 51);
            lbl_GrafikDurum.Location = new Point(7, 20);
            lbl_GrafikDurum.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            lbl_GrafikDurum.AutoEllipsis = true;
            lbl_GrafikDurum.TextAlign = ContentAlignment.MiddleLeft;
            lbl_GrafikDurum.BackColor = Color.Transparent;
            lbl_GrafikDurum.Name = "lbl_GrafikDurum";
            lbl_GrafikDurum.Size = new Size(82, 20);
            lbl_GrafikDurum.TabIndex = 6;
            lbl_GrafikDurum.Text = "Bağlı değil";
            //
            // cmb_GrafikIp
            //
            cmb_GrafikIp.FormattingEnabled = true;
            cmb_GrafikIp.Location = new Point(280, 9);
            cmb_GrafikIp.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            cmb_GrafikIp.Name = "cmb_GrafikIp";
            cmb_GrafikIp.Size = new Size(107, 24);
            cmb_GrafikIp.TabIndex = 5;
            //
            // cbx_GrafikAc
            //
            cbx_GrafikAc.AutoSize = false;
            cbx_GrafikAc.Checked = true;
            cbx_GrafikAc.CheckState = CheckState.Checked;
            cbx_GrafikAc.Location = new Point(237, 21);
            cbx_GrafikAc.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            cbx_GrafikAc.Font = new Font("Segoe UI", 8F);
            cbx_GrafikAc.Name = "cbx_GrafikAc";
            cbx_GrafikAc.Size = new Size(43, 18);
            cbx_GrafikAc.TabIndex = 4;
            cbx_GrafikAc.Text = "AC";
            cbx_GrafikAc.UseVisualStyleBackColor = true;
            //
            // cbx_GrafikHb
            //
            cbx_GrafikHb.AutoSize = false;
            cbx_GrafikHb.Location = new Point(237, 2);
            cbx_GrafikHb.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            cbx_GrafikHb.Font = new Font("Segoe UI", 8F);
            cbx_GrafikHb.Name = "cbx_GrafikHb";
            cbx_GrafikHb.Size = new Size(43, 18);
            cbx_GrafikHb.TabIndex = 3;
            cbx_GrafikHb.Text = "Hb";
            cbx_GrafikHb.UseVisualStyleBackColor = true;
            cbx_GrafikHb.CheckedChanged += cbx_GrafikHb_CheckedChanged;
            //
            // btn_GrafikBaglan
            //
            btn_GrafikBaglan.BackColor = Color.Maroon;
            btn_GrafikBaglan.FlatStyle = FlatStyle.Flat;
            btn_GrafikBaglan.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            btn_GrafikBaglan.ForeColor = Color.White;
            btn_GrafikBaglan.Location = new Point(90, 5);
            btn_GrafikBaglan.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            btn_GrafikBaglan.FlatAppearance.BorderSize = 0;
            btn_GrafikBaglan.AutoEllipsis = true;
            btn_GrafikBaglan.Name = "btn_GrafikBaglan";
            btn_GrafikBaglan.Size = new Size(75, 32);
            btn_GrafikBaglan.TabIndex = 2;
            btn_GrafikBaglan.Text = "BAĞLAN";
            btn_GrafikBaglan.UseVisualStyleBackColor = false;
            btn_GrafikBaglan.Click += btn_GrafikBaglan_Click;
            //
            // btn_GrafikSifirla
            //
            btn_GrafikSifirla.BackColor = Color.FromArgb(255, 226, 155);
            btn_GrafikSifirla.FlatStyle = FlatStyle.Flat;
            btn_GrafikSifirla.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            btn_GrafikSifirla.Location = new Point(169, 5);
            btn_GrafikSifirla.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            btn_GrafikSifirla.ForeColor = Color.FromArgb(23, 45, 64);
            btn_GrafikSifirla.FlatAppearance.BorderSize = 0;
            btn_GrafikSifirla.AutoEllipsis = true;
            btn_GrafikSifirla.Name = "btn_GrafikSifirla";
            btn_GrafikSifirla.Size = new Size(62, 32);
            btn_GrafikSifirla.TabIndex = 1;
            btn_GrafikSifirla.Text = "SIFIRLA";
            btn_GrafikSifirla.UseVisualStyleBackColor = false;
            btn_GrafikSifirla.Click += btn_GrafikSifirla_Click;
            //
            // lbl_GrafikBaslik
            //
            lbl_GrafikBaslik.AutoSize = false;
            lbl_GrafikBaslik.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            lbl_GrafikBaslik.Location = new Point(7, 1);
            lbl_GrafikBaslik.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            lbl_GrafikBaslik.AutoEllipsis = true;
            lbl_GrafikBaslik.TextAlign = ContentAlignment.MiddleLeft;
            lbl_GrafikBaslik.ForeColor = Color.FromArgb(23, 45, 64);
            lbl_GrafikBaslik.BackColor = Color.Transparent;
            lbl_GrafikBaslik.Name = "lbl_GrafikBaslik";
            lbl_GrafikBaslik.Size = new Size(78, 20);
            lbl_GrafikBaslik.TabIndex = 0;
            lbl_GrafikBaslik.Text = "GRAFİK-1";
            //
            // pnl_Reji
            //
            pnl_Reji.BackColor = Color.FromArgb(239, 244, 248);
            pnl_Reji.Controls.Add(lbl_RejiDurum);
            pnl_Reji.Controls.Add(cmb_RejiIp);
            pnl_Reji.Controls.Add(cbx_RejiAc);
            pnl_Reji.Controls.Add(cbx_RejiHb);
            pnl_Reji.Controls.Add(btn_RejiBaglan);
            pnl_Reji.Controls.Add(btn_RejiSifirla);
            pnl_Reji.Controls.Add(lbl_RejiBaslik);
            pnl_Reji.Location = new Point(6, 5);
            pnl_Reji.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            pnl_Reji.Name = "pnl_Reji";
            pnl_Reji.Size = new Size(393, 42);
            pnl_Reji.TabIndex = 0;
            //
            // lbl_RejiDurum
            //
            lbl_RejiDurum.AutoSize = false;
            lbl_RejiDurum.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            lbl_RejiDurum.ForeColor = Color.FromArgb(193, 39, 51);
            lbl_RejiDurum.Location = new Point(7, 20);
            lbl_RejiDurum.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            lbl_RejiDurum.AutoEllipsis = true;
            lbl_RejiDurum.TextAlign = ContentAlignment.MiddleLeft;
            lbl_RejiDurum.BackColor = Color.Transparent;
            lbl_RejiDurum.Name = "lbl_RejiDurum";
            lbl_RejiDurum.Size = new Size(82, 20);
            lbl_RejiDurum.TabIndex = 6;
            lbl_RejiDurum.Text = "Bağlı değil";
            //
            // cmb_RejiIp
            //
            cmb_RejiIp.FormattingEnabled = true;
            cmb_RejiIp.Location = new Point(280, 9);
            cmb_RejiIp.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            cmb_RejiIp.Name = "cmb_RejiIp";
            cmb_RejiIp.Size = new Size(107, 24);
            cmb_RejiIp.TabIndex = 5;
            //
            // cbx_RejiAc
            //
            cbx_RejiAc.AutoSize = false;
            cbx_RejiAc.Checked = true;
            cbx_RejiAc.CheckState = CheckState.Checked;
            cbx_RejiAc.Location = new Point(237, 21);
            cbx_RejiAc.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            cbx_RejiAc.Font = new Font("Segoe UI", 8F);
            cbx_RejiAc.Name = "cbx_RejiAc";
            cbx_RejiAc.Size = new Size(43, 18);
            cbx_RejiAc.TabIndex = 4;
            cbx_RejiAc.Text = "AC";
            cbx_RejiAc.UseVisualStyleBackColor = true;
            //
            // cbx_RejiHb
            //
            cbx_RejiHb.AutoSize = false;
            cbx_RejiHb.Location = new Point(237, 2);
            cbx_RejiHb.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            cbx_RejiHb.Font = new Font("Segoe UI", 8F);
            cbx_RejiHb.Name = "cbx_RejiHb";
            cbx_RejiHb.Size = new Size(43, 18);
            cbx_RejiHb.TabIndex = 3;
            cbx_RejiHb.Text = "Hb";
            cbx_RejiHb.UseVisualStyleBackColor = true;
            cbx_RejiHb.CheckedChanged += cbx_RejiHb_CheckedChanged;
            //
            // btn_RejiBaglan
            //
            btn_RejiBaglan.BackColor = Color.Maroon;
            btn_RejiBaglan.FlatStyle = FlatStyle.Flat;
            btn_RejiBaglan.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            btn_RejiBaglan.ForeColor = Color.White;
            btn_RejiBaglan.Location = new Point(90, 5);
            btn_RejiBaglan.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            btn_RejiBaglan.FlatAppearance.BorderSize = 0;
            btn_RejiBaglan.AutoEllipsis = true;
            btn_RejiBaglan.Name = "btn_RejiBaglan";
            btn_RejiBaglan.Size = new Size(75, 32);
            btn_RejiBaglan.TabIndex = 2;
            btn_RejiBaglan.Text = "BAĞLAN";
            btn_RejiBaglan.UseVisualStyleBackColor = false;
            btn_RejiBaglan.Click += btn_RejiBaglan_Click;
            //
            // btn_RejiSifirla
            //
            btn_RejiSifirla.BackColor = Color.FromArgb(255, 226, 155);
            btn_RejiSifirla.FlatStyle = FlatStyle.Flat;
            btn_RejiSifirla.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            btn_RejiSifirla.Location = new Point(169, 5);
            btn_RejiSifirla.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            btn_RejiSifirla.ForeColor = Color.FromArgb(23, 45, 64);
            btn_RejiSifirla.FlatAppearance.BorderSize = 0;
            btn_RejiSifirla.AutoEllipsis = true;
            btn_RejiSifirla.Name = "btn_RejiSifirla";
            btn_RejiSifirla.Size = new Size(62, 32);
            btn_RejiSifirla.TabIndex = 1;
            btn_RejiSifirla.Text = "SIFIRLA";
            btn_RejiSifirla.UseVisualStyleBackColor = false;
            btn_RejiSifirla.Click += btn_RejiSifirla_Click;
            //
            // lbl_RejiBaslik
            //
            lbl_RejiBaslik.AutoSize = false;
            lbl_RejiBaslik.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            lbl_RejiBaslik.Location = new Point(7, 1);
            lbl_RejiBaslik.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            lbl_RejiBaslik.AutoEllipsis = true;
            lbl_RejiBaslik.TextAlign = ContentAlignment.MiddleLeft;
            lbl_RejiBaslik.ForeColor = Color.FromArgb(23, 45, 64);
            lbl_RejiBaslik.BackColor = Color.Transparent;
            lbl_RejiBaslik.Name = "lbl_RejiBaslik";
            lbl_RejiBaslik.Size = new Size(78, 20);
            lbl_RejiBaslik.TabIndex = 0;
            lbl_RejiBaslik.Text = "KJ REJİ";
            //
            // pnl_Cerceve1
            //
            pnl_Cerceve1.BackColor = Color.Gray;
            pnl_Cerceve1.Dock = DockStyle.Top;
            pnl_Cerceve1.Location = new Point(0, 0);
            pnl_Cerceve1.Name = "pnl_Cerceve1";
            pnl_Cerceve1.Size = new Size(1480, 5);
            pnl_Cerceve1.TabIndex = 1;
            //
            // pnl_Cerceve2
            //
            pnl_Cerceve2.BackColor = Color.Gray;
            pnl_Cerceve2.Dock = DockStyle.Bottom;
            pnl_Cerceve2.Location = new Point(0, 935);
            pnl_Cerceve2.Name = "pnl_Cerceve2";
            pnl_Cerceve2.Size = new Size(1480, 5);
            pnl_Cerceve2.TabIndex = 2;
            //
            // pnl_Cerceve3
            //
            pnl_Cerceve3.BackColor = Color.Gray;
            pnl_Cerceve3.Dock = DockStyle.Left;
            pnl_Cerceve3.Location = new Point(0, 5);
            pnl_Cerceve3.Name = "pnl_Cerceve3";
            pnl_Cerceve3.Size = new Size(5, 930);
            pnl_Cerceve3.TabIndex = 3;
            //
            // pnl_Cerceve4
            //
            pnl_Cerceve4.BackColor = Color.Gray;
            pnl_Cerceve4.Dock = DockStyle.Right;
            pnl_Cerceve4.Location = new Point(1475, 5);
            pnl_Cerceve4.Name = "pnl_Cerceve4";
            pnl_Cerceve4.Size = new Size(5, 930);
            pnl_Cerceve4.TabIndex = 4;
            //
            // tmr_Tik
            //
            tmr_Tik.Tick += tmr_Tik_Tick;
            //
            // Main
            //
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1480, 940);
            Controls.Add(pnl_Govde);
            Controls.Add(pnl_Cerceve4);
            Controls.Add(pnl_Cerceve3);
            Controls.Add(pnl_Cerceve2);
            Controls.Add(pnl_Cerceve1);
            MinimumSize = new Size(1230, 650);
            Name = "Main";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "__BASLIK__";
            Activated += Main_Activated;
            Deactivate += Main_Deactivate;
            FormClosing += Main_FormClosing;
            Load += Main_Load;
            kaydir.ResumeLayout(false);
            hizli.ResumeLayout(false);
            hizli.PerformLayout();
            pnl_Govde.ResumeLayout(false);
            tab_Ana.ResumeLayout(false);
            tp_Kj.ResumeLayout(false);
            tp_Kj.PerformLayout();
            grp_Kumanda.ResumeLayout(false);
            grp_Kumanda.PerformLayout();
            pnl_Degerler.ResumeLayout(false);
            pnl_Degerler.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)dgv_KjListesi).EndInit();
            ((System.ComponentModel.ISupportInitialize)dgv_Bolumler).EndInit();
            pnl_Diagnostic.ResumeLayout(false);
            pnl_Diagnostic.PerformLayout();
            pnl_DiagnosticAlt.ResumeLayout(false);
            pnl_DiagnosticAlt.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)edt_sleep).EndInit();
            pnl_Ust.ResumeLayout(false);
            pnl_Ust.PerformLayout();
            pnl_Grafik.ResumeLayout(false);
            pnl_Grafik.PerformLayout();
            pnl_Reji.ResumeLayout(false);
            pnl_Reji.PerformLayout();
            ResumeLayout(false);
        }

        #endregion

        private Label duzen;
        private Label ustAd;
        private TextBox ust;
        private Label altAd;
        private TextBox alt;
        private Panel hizli;
        private Label hizliBaslik;
        private Label komuta;
        private Panel kaydir;
        private Label adi;
        private Panel pnl_Govde;
        private TabControl tab_Ana;
        private TabPage tp_Kj;
        private Button btn_TumunuAl;
        private GroupBox grp_Kumanda;
        private Panel pnl_Degerler;
        private TextBox txt_AcilAlt;
        private Label lbl_AcilAlt;
        private TextBox txt_AcilUst;
        private Label lbl_AcilUst;
        private CheckBox cbx_AcilDurum;
        private Button btn_YeniEkle;
        private ComboBox cmb_YeniTur;
        private Label lbl_YeniTur;
        private Button btn_Asagi;
        private Button btn_Yukari;
        private Button btn_Kaydet;
        private Button btn_Sil;
        private Label lbl_Tur;
        private Label lbl_TurBaslik;
        private DataGridView dgv_KjListesi;
        private Label lbl_KjBaslik;
        private DataGridView dgv_Bolumler;
        private Button btn_AraTemizle;
        private TextBox txt_Ara;
        private Label lbl_Ara;
        private Label lbl_BolumBaslik;
        private Panel pnl_Diagnostic;
        private Panel pnl_DiagnosticAlt;
        private Button btn_HamKomut;
        private TextBox txt_HamKomut;
        private Button btn_DiagnosticTemizle;
        private Panel pnl_Ust;
        private Label lbl_Saat;
        private Button btn_Kelebek;
        private Panel pnl_Grafik;
        private Label lbl_GrafikDurum;
        private ComboBox cmb_GrafikIp;
        private CheckBox cbx_GrafikAc;
        private CheckBox cbx_GrafikHb;
        private Button btn_GrafikBaglan;
        private Button btn_GrafikSifirla;
        private Label lbl_GrafikBaslik;
        private Panel pnl_Reji;
        private Label lbl_RejiDurum;
        private ComboBox cmb_RejiIp;
        private CheckBox cbx_RejiAc;
        private CheckBox cbx_RejiHb;
        private Button btn_RejiBaglan;
        private Button btn_RejiSifirla;
        private Label lbl_RejiBaslik;
        private Panel pnl_Cerceve1;
        private Panel pnl_Cerceve2;
        private Panel pnl_Cerceve3;
        private Panel pnl_Cerceve4;
        private System.Windows.Forms.Timer tmr_Tik;
        // CClientSession (NTR Show'dan kopya) bu kontrollere eristigi icin internal:
        internal TextBox tbx_diagnostic;
        internal CheckBox cbx_stepMode;
        internal NumericUpDown edt_sleep;
        internal CheckBox cbx_stepMode_manuel;
        internal Button btn_DiagnosticStep;
    }
}
