namespace __NS__
{
    partial class KelebekForm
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
            baslik = new Label();
            ara = new TextBox();
            lst = new ListBox();
            lblYayin = new Label();
            lblBilgi = new Label();
            isimBaslik = new Label();
            titrBaslik = new Label();
            alanlar = new FlowLayoutPanel();
            btnVer = new Button();
            btnAl = new Button();
            btnGuncelle = new Button();
            btnTemizle = new Button();
            btnIsim = new Button();
            btnIsimTitr = new Button();
            basOnizleme = new Label();
            onizleme = new PictureBox();
            ((System.ComponentModel.ISupportInitialize)onizleme).BeginInit();
            SuspendLayout();
            //
            // baslik
            //
            baslik.Location = new Point(12, 10);
            baslik.Name = "baslik";
            baslik.Size = new Size(260, 24);
            baslik.TabIndex = 0;
            baslik.Text = "KELEBEKLER   /   ARA";
            baslik.BackColor = Color.FromArgb(16, 101, 86);
            baslik.ForeColor = Color.White;
            baslik.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            baslik.Padding = new Padding(8, 0, 0, 0);
            baslik.TextAlign = ContentAlignment.MiddleLeft;
            baslik.AutoEllipsis = true;
            //
            // ara
            //
            ara.Location = new Point(12, 37);
            ara.Name = "ara";
            ara.Size = new Size(260, 26);
            ara.TabIndex = 1;
            ara.PlaceholderText = "Sahne ara";
            //
            // lst
            //
            lst.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Bottom;
            lst.Location = new Point(12, 67);
            lst.Name = "lst";
            lst.Size = new Size(260, 535);
            lst.TabIndex = 2;
            lst.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            lst.IntegralHeight = false;
            lst.ItemHeight = 29;
            //
            // lblYayin
            //
            lblYayin.Location = new Point(288, 10);
            lblYayin.Name = "lblYayin";
            lblYayin.Size = new Size(702, 26);
            lblYayin.TabIndex = 3;
            lblYayin.Text = " YAYINDAKİ";
            lblYayin.BackColor = Color.Yellow;
            lblYayin.ForeColor = Color.DarkRed;
            lblYayin.Font = new Font("Segoe UI", 13F, FontStyle.Bold);
            lblYayin.Padding = new Padding(8, 0, 0, 0);
            lblYayin.TextAlign = ContentAlignment.MiddleLeft;
            lblYayin.AutoEllipsis = true;
            //
            // lblBilgi
            //
            lblBilgi.Location = new Point(288, 40);
            lblBilgi.Name = "lblBilgi";
            lblBilgi.Size = new Size(702, 22);
            lblBilgi.TabIndex = 4;
            lblBilgi.Text = "Sahne yolu";
            lblBilgi.ForeColor = Color.DimGray;
            //
            // isimBaslik
            //
            isimBaslik.Location = new Point(320, 66);
            isimBaslik.Name = "isimBaslik";
            isimBaslik.Size = new Size(270, 24);
            isimBaslik.TabIndex = 5;
            isimBaslik.Text = "PENCERE  /  İSİM";
            isimBaslik.BackColor = Color.FromArgb(16, 101, 86);
            isimBaslik.ForeColor = Color.White;
            isimBaslik.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            isimBaslik.Padding = new Padding(8, 0, 0, 0);
            isimBaslik.TextAlign = ContentAlignment.MiddleLeft;
            isimBaslik.AutoEllipsis = true;
            //
            // titrBaslik
            //
            titrBaslik.Location = new Point(598, 66);
            titrBaslik.Name = "titrBaslik";
            titrBaslik.Size = new Size(392, 24);
            titrBaslik.TabIndex = 6;
            titrBaslik.Text = "ÜNVAN";
            titrBaslik.BackColor = Color.FromArgb(16, 101, 86);
            titrBaslik.ForeColor = Color.White;
            titrBaslik.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            titrBaslik.Padding = new Padding(8, 0, 0, 0);
            titrBaslik.TextAlign = ContentAlignment.MiddleLeft;
            titrBaslik.AutoEllipsis = true;
            //
            // alanlar
            //
            alanlar.Location = new Point(288, 94);
            alanlar.Name = "alanlar";
            alanlar.Size = new Size(726, 281);
            alanlar.TabIndex = 7;
            alanlar.WrapContents = false;
            alanlar.FlowDirection = FlowDirection.TopDown;
            alanlar.AutoScroll = true;
            //
            // btnVer
            //
            btnVer.Location = new Point(320, 388);
            btnVer.Name = "btnVer";
            btnVer.Size = new Size(150, 60);
            btnVer.TabIndex = 8;
            btnVer.Text = "VER";
            btnVer.BackColor = Color.LimeGreen;
            btnVer.ForeColor = Color.FromArgb(23, 45, 64);
            btnVer.FlatStyle = FlatStyle.Flat;
            btnVer.FlatAppearance.BorderSize = 1;
            btnVer.Font = new Font("Candara", 12F, FontStyle.Bold);
            btnVer.UseVisualStyleBackColor = false;
            btnVer.AutoEllipsis = true;
            //
            // btnAl
            //
            btnAl.Location = new Point(478, 388);
            btnAl.Name = "btnAl";
            btnAl.Size = new Size(110, 60);
            btnAl.TabIndex = 9;
            btnAl.Text = "AL";
            btnAl.BackColor = Color.Silver;
            btnAl.ForeColor = Color.FromArgb(23, 45, 64);
            btnAl.FlatStyle = FlatStyle.Flat;
            btnAl.FlatAppearance.BorderSize = 1;
            btnAl.Font = new Font("Candara", 12F, FontStyle.Bold);
            btnAl.UseVisualStyleBackColor = false;
            btnAl.AutoEllipsis = true;
            //
            // btnGuncelle
            //
            btnGuncelle.Location = new Point(598, 388);
            btnGuncelle.Name = "btnGuncelle";
            btnGuncelle.Size = new Size(200, 60);
            btnGuncelle.TabIndex = 10;
            btnGuncelle.Text = "İSİM / ÜNVAN GÜNCELLE";
            btnGuncelle.BackColor = Color.Silver;
            btnGuncelle.ForeColor = Color.FromArgb(23, 45, 64);
            btnGuncelle.FlatStyle = FlatStyle.Flat;
            btnGuncelle.FlatAppearance.BorderSize = 1;
            btnGuncelle.Font = new Font("Candara", 12F, FontStyle.Bold);
            btnGuncelle.UseVisualStyleBackColor = false;
            btnGuncelle.AutoEllipsis = true;
            //
            // btnTemizle
            //
            btnTemizle.Location = new Point(806, 388);
            btnTemizle.Name = "btnTemizle";
            btnTemizle.Size = new Size(184, 60);
            btnTemizle.TabIndex = 11;
            btnTemizle.Text = "TÜMÜNÜ SİL";
            btnTemizle.BackColor = Color.DarkGray;
            btnTemizle.ForeColor = Color.FromArgb(23, 45, 64);
            btnTemizle.FlatStyle = FlatStyle.Flat;
            btnTemizle.FlatAppearance.BorderSize = 1;
            btnTemizle.Font = new Font("Candara", 12F, FontStyle.Bold);
            btnTemizle.UseVisualStyleBackColor = false;
            btnTemizle.AutoEllipsis = true;
            //
            // btnIsim
            //
            btnIsim.Location = new Point(320, 456);
            btnIsim.Name = "btnIsim";
            btnIsim.Size = new Size(268, 48);
            btnIsim.TabIndex = 12;
            btnIsim.Text = "İSİM VER";
            btnIsim.BackColor = Color.LimeGreen;
            btnIsim.ForeColor = Color.FromArgb(23, 45, 64);
            btnIsim.FlatStyle = FlatStyle.Flat;
            btnIsim.FlatAppearance.BorderSize = 1;
            btnIsim.Font = new Font("Candara", 12F, FontStyle.Bold);
            btnIsim.UseVisualStyleBackColor = false;
            btnIsim.AutoEllipsis = true;
            //
            // btnIsimTitr
            //
            btnIsimTitr.Location = new Point(598, 456);
            btnIsimTitr.Name = "btnIsimTitr";
            btnIsimTitr.Size = new Size(268, 48);
            btnIsimTitr.TabIndex = 13;
            btnIsimTitr.Text = "İSİM + ÜNVAN VER";
            btnIsimTitr.BackColor = Color.LimeGreen;
            btnIsimTitr.ForeColor = Color.FromArgb(23, 45, 64);
            btnIsimTitr.FlatStyle = FlatStyle.Flat;
            btnIsimTitr.FlatAppearance.BorderSize = 1;
            btnIsimTitr.Font = new Font("Candara", 12F, FontStyle.Bold);
            btnIsimTitr.UseVisualStyleBackColor = false;
            btnIsimTitr.AutoEllipsis = true;
            //
            // basOnizleme
            //
            basOnizleme.Location = new Point(1020, 10);
            basOnizleme.Name = "basOnizleme";
            basOnizleme.Size = new Size(440, 24);
            basOnizleme.TabIndex = 14;
            basOnizleme.Text = "ÖNİZLEME";
            basOnizleme.BackColor = Color.FromArgb(16, 101, 86);
            basOnizleme.ForeColor = Color.White;
            basOnizleme.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            basOnizleme.Padding = new Padding(8, 0, 0, 0);
            basOnizleme.TextAlign = ContentAlignment.MiddleLeft;
            basOnizleme.AutoEllipsis = true;
            //
            // onizleme
            //
            onizleme.Location = new Point(1020, 34);
            onizleme.Name = "onizleme";
            onizleme.Size = new Size(440, 248);
            onizleme.TabIndex = 15;
            onizleme.SizeMode = PictureBoxSizeMode.Zoom;
            onizleme.BackColor = Color.Black;
            onizleme.BorderStyle = BorderStyle.FixedSingle;
            //
            // KelebekForm
            //
            AutoScaleMode = AutoScaleMode.None;
            ClientSize = new Size(1480, 614);
            Controls.Add(baslik);
            Controls.Add(ara);
            Controls.Add(lst);
            Controls.Add(lblYayin);
            Controls.Add(lblBilgi);
            Controls.Add(isimBaslik);
            Controls.Add(titrBaslik);
            Controls.Add(alanlar);
            Controls.Add(btnVer);
            Controls.Add(btnAl);
            Controls.Add(btnGuncelle);
            Controls.Add(btnTemizle);
            Controls.Add(btnIsim);
            Controls.Add(btnIsimTitr);
            Controls.Add(basOnizleme);
            Controls.Add(onizleme);
            Name = "KelebekForm";
            MinimumSize = new Size(1010, 530);
            Font = new Font("Segoe UI", 9.75F);
            BackColor = Color.LightCyan;
            Text = "KELEBEK";
            StartPosition = FormStartPosition.CenterParent;
            AutoScroll = true;
            ((System.ComponentModel.ISupportInitialize)onizleme).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Label baslik;
        private TextBox ara;
        private ListBox lst;
        private Label lblYayin;
        private Label lblBilgi;
        private Label isimBaslik;
        private Label titrBaslik;
        private FlowLayoutPanel alanlar;
        private Button btnVer;
        private Button btnAl;
        private Button btnGuncelle;
        private Button btnTemizle;
        private Button btnIsim;
        private Button btnIsimTitr;
        private Label basOnizleme;
        private PictureBox onizleme;
    }
}
