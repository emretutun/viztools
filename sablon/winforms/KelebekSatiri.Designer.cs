namespace __NS__
{
    partial class KelebekSatiri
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
            sira = new Label();
            isim = new ComboBox();
            titr = new TextBox();
            sil = new Button();
            SuspendLayout();
            //
            // sira
            //
            sira.Location = new Point(0, 3);
            sira.Name = "sira";
            sira.Size = new Size(28, 25);
            sira.TabIndex = 0;
            sira.Text = "1.";
            sira.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            //
            // isim
            //
            isim.Location = new Point(32, 0);
            isim.Name = "isim";
            isim.Size = new Size(270, 28);
            isim.TabIndex = 1;
            isim.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            //
            // titr
            //
            titr.Location = new Point(310, 0);
            titr.Name = "titr";
            titr.Size = new Size(320, 28);
            titr.TabIndex = 2;
            titr.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            titr.PlaceholderText = "Ünvan";
            //
            // sil
            //
            sil.Location = new Point(638, 0);
            sil.Name = "sil";
            sil.Size = new Size(64, 28);
            sil.TabIndex = 3;
            sil.Text = "SİL";
            sil.BackColor = Color.FromArgb(239, 244, 248);
            sil.ForeColor = Color.FromArgb(23, 45, 64);
            sil.FlatStyle = FlatStyle.Flat;
            sil.FlatAppearance.BorderSize = 0;
            sil.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            sil.UseVisualStyleBackColor = false;
            sil.AutoEllipsis = true;
            //
            // KelebekSatiri
            //
            AutoScaleMode = AutoScaleMode.None;
            Size = new Size(702, 39);
            Controls.Add(sira);
            Controls.Add(isim);
            Controls.Add(titr);
            Controls.Add(sil);
            Name = "KelebekSatiri";
            Margin = new Padding(0);
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Label sira;
        private ComboBox isim;
        private TextBox titr;
        private Button sil;
    }
}
