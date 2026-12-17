namespace __NS__
{
    partial class KelebekAciklama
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
            kaynak = new TextBox();
            unvan = new TextBox();
            metin = new TextBox();
            SuspendLayout();
            //
            // baslik
            //
            baslik.Location = new Point(32, 0);
            baslik.Name = "baslik";
            baslik.Size = new Size(670, 24);
            baslik.TabIndex = 0;
            baslik.Text = "AÇIKLAMA   /   KONUŞMACI, ÜNVAN VE METİN";
            baslik.BackColor = Color.FromArgb(16, 101, 86);
            baslik.ForeColor = Color.White;
            baslik.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            baslik.Padding = new Padding(8, 0, 0, 0);
            baslik.TextAlign = ContentAlignment.MiddleLeft;
            baslik.AutoEllipsis = true;
            //
            // kaynak
            //
            kaynak.Location = new Point(32, 30);
            kaynak.Name = "kaynak";
            kaynak.Size = new Size(270, 28);
            kaynak.TabIndex = 1;
            kaynak.Font = new Font("Segoe UI", 10F);
            kaynak.PlaceholderText = "Açıklama sahibinin adı";
            //
            // unvan
            //
            unvan.Location = new Point(310, 30);
            unvan.Name = "unvan";
            unvan.Size = new Size(392, 28);
            unvan.TabIndex = 2;
            unvan.Font = new Font("Segoe UI", 10F);
            unvan.PlaceholderText = "Açıklama sahibinin ünvanı";
            //
            // metin
            //
            metin.Location = new Point(32, 64);
            metin.Name = "metin";
            metin.Size = new Size(670, 108);
            metin.TabIndex = 3;
            metin.Multiline = true;
            metin.Font = new Font("Segoe UI", 10F);
            metin.ScrollBars = ScrollBars.Vertical;
            metin.PlaceholderText = "Açıklama metni";
            //
            // KelebekAciklama
            //
            AutoScaleMode = AutoScaleMode.None;
            Size = new Size(702, 181);
            Controls.Add(baslik);
            Controls.Add(kaynak);
            Controls.Add(unvan);
            Controls.Add(metin);
            Name = "KelebekAciklama";
            Margin = new Padding(0);
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Label baslik;
        private TextBox kaynak;
        private TextBox unvan;
        private TextBox metin;
    }
}
