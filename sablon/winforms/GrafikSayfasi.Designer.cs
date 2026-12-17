namespace __NS__
{
    partial class GrafikSayfasi
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null) components.Dispose();
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            bolumler = new FlowLayoutPanel();
            ara = new TextBox();
            basGrafik = new Label();
            liste = new DataGridView();
            basYazi = new Label();
            editor = new Panel();
            basIslem = new Label();
            lblYayin = new Label();
            lblBilgi = new Label();
            btnVer = new Button();
            btnAl = new Button();
            btnGuncelle = new Button();
            btnOrnek = new Button();
            btnSifirla = new Button();
            yardimci = new FlowLayoutPanel();
            ((System.ComponentModel.ISupportInitialize)liste).BeginInit();
            SuspendLayout();
            //
            // bolumler
            //
            bolumler.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            bolumler.Location = new Point(5, 3);
            bolumler.Name = "bolumler";
            bolumler.Size = new Size(1470, 41);
            bolumler.TabIndex = 0;
            bolumler.WrapContents = false;
            bolumler.AutoScroll = true;
            //
            // ara
            //
            ara.Location = new Point(8, 80);
            ara.Name = "ara";
            ara.Size = new Size(244, 26);
            ara.TabIndex = 1;
            ara.PlaceholderText = "Grafik veya sahne ara…";
            ara.Font = new Font("Segoe UI", 10F);
            //
            // basGrafik
            //
            basGrafik.Location = new Point(8, 46);
            basGrafik.Name = "basGrafik";
            basGrafik.Size = new Size(244, 30);
            basGrafik.TabIndex = 2;
            basGrafik.Text = "GRAFİKLER";
            basGrafik.BackColor = Color.FromArgb(16, 101, 86);
            basGrafik.ForeColor = Color.White;
            basGrafik.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            basGrafik.Padding = new Padding(8, 0, 0, 0);
            basGrafik.TextAlign = ContentAlignment.MiddleLeft;
            basGrafik.AutoEllipsis = true;
            //
            // liste
            //
            liste.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Bottom;
            liste.Location = new Point(8, 109);
            liste.Name = "liste";
            liste.Size = new Size(244, 583);
            liste.TabIndex = 3;
            liste.AllowUserToAddRows = false;
            liste.AllowUserToDeleteRows = false;
            liste.AllowUserToResizeRows = false;
            liste.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            liste.BackgroundColor = Color.White;
            liste.BorderStyle = BorderStyle.None;
            liste.ColumnHeadersVisible = false;
            liste.RowHeadersVisible = false;
            liste.ReadOnly = true;
            liste.MultiSelect = false;
            liste.Font = new Font("Segoe UI", 10F);
            liste.GridColor = Color.FromArgb(211, 224, 233);
            liste.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            //
            // basYazi
            //
            basYazi.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            basYazi.Location = new Point(260, 46);
            basYazi.Name = "basYazi";
            basYazi.Size = new Size(948, 30);
            basYazi.TabIndex = 4;
            basYazi.Text = "İÇERİK";
            basYazi.BackColor = Color.FromArgb(16, 101, 86);
            basYazi.ForeColor = Color.White;
            basYazi.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            basYazi.Padding = new Padding(8, 0, 0, 0);
            basYazi.TextAlign = ContentAlignment.MiddleLeft;
            basYazi.AutoEllipsis = true;
            //
            // editor
            //
            editor.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Bottom | AnchorStyles.Right;
            editor.Location = new Point(260, 76);
            editor.Name = "editor";
            editor.Size = new Size(948, 556);
            editor.TabIndex = 5;
            editor.BackColor = Color.White;
            //
            // basIslem
            //
            basIslem.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            basIslem.Location = new Point(1216, 46);
            basIslem.Name = "basIslem";
            basIslem.Size = new Size(256, 30);
            basIslem.TabIndex = 6;
            basIslem.Text = "KUMANDA";
            basIslem.BackColor = Color.FromArgb(16, 101, 86);
            basIslem.ForeColor = Color.White;
            basIslem.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            basIslem.Padding = new Padding(8, 0, 0, 0);
            basIslem.TextAlign = ContentAlignment.MiddleLeft;
            basIslem.AutoEllipsis = true;
            //
            // lblYayin
            //
            lblYayin.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            lblYayin.Location = new Point(1216, 76);
            lblYayin.Name = "lblYayin";
            lblYayin.Size = new Size(256, 52);
            lblYayin.TabIndex = 7;
            lblYayin.Text = "  Grafik kapalı";
            lblYayin.BackColor = Color.FromArgb(239, 244, 248);
            lblYayin.ForeColor = Color.FromArgb(23, 45, 64);
            lblYayin.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            lblYayin.Padding = new Padding(8, 0, 0, 0);
            lblYayin.TextAlign = ContentAlignment.MiddleLeft;
            lblYayin.AutoEllipsis = true;
            //
            // lblBilgi
            //
            lblBilgi.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            lblBilgi.Location = new Point(260, 666);
            lblBilgi.Name = "lblBilgi";
            lblBilgi.Size = new Size(948, 26);
            lblBilgi.TabIndex = 8;
            lblBilgi.Text = "Sahne";
            lblBilgi.Font = new Font("Segoe UI", 10F);
            lblBilgi.AutoEllipsis = true;
            //
            // btnVer
            //
            btnVer.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnVer.Location = new Point(1216, 134);
            btnVer.Name = "btnVer";
            btnVer.Size = new Size(151, 46);
            btnVer.TabIndex = 9;
            btnVer.Text = "VER";
            btnVer.BackColor = Color.FromArgb(13, 126, 82);
            btnVer.ForeColor = Color.White;
            btnVer.FlatStyle = FlatStyle.Flat;
            btnVer.FlatAppearance.BorderSize = 0;
            btnVer.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            btnVer.UseVisualStyleBackColor = false;
            btnVer.AutoEllipsis = true;
            //
            // btnAl
            //
            btnAl.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnAl.Location = new Point(1373, 134);
            btnAl.Name = "btnAl";
            btnAl.Size = new Size(99, 46);
            btnAl.TabIndex = 10;
            btnAl.Text = "AL";
            btnAl.BackColor = Color.FromArgb(23, 45, 64);
            btnAl.ForeColor = Color.White;
            btnAl.FlatStyle = FlatStyle.Flat;
            btnAl.FlatAppearance.BorderSize = 0;
            btnAl.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            btnAl.UseVisualStyleBackColor = false;
            btnAl.AutoEllipsis = true;
            //
            // btnGuncelle
            //
            btnGuncelle.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnGuncelle.Location = new Point(1216, 186);
            btnGuncelle.Name = "btnGuncelle";
            btnGuncelle.Size = new Size(256, 35);
            btnGuncelle.TabIndex = 11;
            btnGuncelle.Text = "VERİ GÜNCELLE";
            btnGuncelle.BackColor = Color.FromArgb(239, 244, 248);
            btnGuncelle.ForeColor = Color.FromArgb(23, 45, 64);
            btnGuncelle.FlatStyle = FlatStyle.Flat;
            btnGuncelle.FlatAppearance.BorderSize = 0;
            btnGuncelle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            btnGuncelle.UseVisualStyleBackColor = false;
            btnGuncelle.AutoEllipsis = true;
            //
            // btnOrnek
            //
            btnOrnek.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnOrnek.Location = new Point(1216, 620);
            btnOrnek.Name = "btnOrnek";
            btnOrnek.Size = new Size(256, 32);
            btnOrnek.TabIndex = 12;
            btnOrnek.Text = "ÖRNEKLERİ YÜKLE";
            btnOrnek.BackColor = Color.FromArgb(239, 244, 248);
            btnOrnek.ForeColor = Color.FromArgb(23, 45, 64);
            btnOrnek.FlatStyle = FlatStyle.Flat;
            btnOrnek.FlatAppearance.BorderSize = 0;
            btnOrnek.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            btnOrnek.UseVisualStyleBackColor = false;
            btnOrnek.AutoEllipsis = true;
            //
            // btnSifirla
            //
            btnSifirla.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnSifirla.Location = new Point(1216, 658);
            btnSifirla.Name = "btnSifirla";
            btnSifirla.Size = new Size(256, 34);
            btnSifirla.TabIndex = 13;
            btnSifirla.Text = "KATMANI SIFIRLA";
            btnSifirla.BackColor = Color.FromArgb(239, 244, 248);
            btnSifirla.ForeColor = Color.FromArgb(23, 45, 64);
            btnSifirla.FlatStyle = FlatStyle.Flat;
            btnSifirla.FlatAppearance.BorderSize = 0;
            btnSifirla.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            btnSifirla.UseVisualStyleBackColor = false;
            btnSifirla.AutoEllipsis = true;
            //
            // yardimci
            //
            yardimci.Anchor = AnchorStyles.Top | AnchorStyles.Right | AnchorStyles.Bottom;
            yardimci.Location = new Point(1216, 229);
            yardimci.Name = "yardimci";
            yardimci.Size = new Size(256, 381);
            yardimci.TabIndex = 14;
            yardimci.FlowDirection = FlowDirection.TopDown;
            yardimci.AutoScroll = true;
            yardimci.WrapContents = false;
            //
            // GrafikSayfasi
            //
            AutoScaleMode = AutoScaleMode.None;
            Size = new Size(1480, 700);
            Controls.Add(bolumler);
            Controls.Add(ara);
            Controls.Add(basGrafik);
            Controls.Add(liste);
            Controls.Add(basYazi);
            Controls.Add(editor);
            Controls.Add(basIslem);
            Controls.Add(lblYayin);
            Controls.Add(lblBilgi);
            Controls.Add(btnVer);
            Controls.Add(btnAl);
            Controls.Add(btnGuncelle);
            Controls.Add(btnOrnek);
            Controls.Add(btnSifirla);
            Controls.Add(yardimci);
            Name = "GrafikSayfasi";
            BackColor = Color.FromArgb(229, 236, 241);
            ((System.ComponentModel.ISupportInitialize)liste).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private FlowLayoutPanel bolumler;
        private TextBox ara;
        private Label basGrafik;
        private DataGridView liste;
        private Label basYazi;
        private Panel editor;
        private Label basIslem;
        private Label lblYayin;
        private Label lblBilgi;
        private Button btnVer;
        private Button btnAl;
        private Button btnGuncelle;
        private Button btnOrnek;
        private Button btnSifirla;
        private FlowLayoutPanel yardimci;
    }
}
