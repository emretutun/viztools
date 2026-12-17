namespace __NS__
{
    partial class KelebekTelefon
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
            foto = new TextBox();
            gozAt = new Button();
            SuspendLayout();
            //
            // baslik
            //
            baslik.Location = new Point(32, 0);
            baslik.Name = "baslik";
            baslik.Size = new Size(670, 24);
            baslik.TabIndex = 0;
            baslik.Text = "TELEFON FOTOĞRAFI";
            baslik.BackColor = Color.FromArgb(16, 101, 86);
            baslik.ForeColor = Color.White;
            baslik.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            baslik.Padding = new Padding(8, 0, 0, 0);
            baslik.TextAlign = ContentAlignment.MiddleLeft;
            baslik.AutoEllipsis = true;
            //
            // foto
            //
            foto.Location = new Point(32, 30);
            foto.Name = "foto";
            foto.Size = new Size(550, 28);
            foto.TabIndex = 1;
            foto.Font = new Font("Segoe UI", 10F);
            foto.PlaceholderText = "Fotoğraf dosyasının yolu";
            //
            // gozAt
            //
            gozAt.Location = new Point(590, 29);
            gozAt.Name = "gozAt";
            gozAt.Size = new Size(112, 28);
            gozAt.TabIndex = 2;
            gozAt.Text = "GÖZAT";
            gozAt.BackColor = Color.FromArgb(239, 244, 248);
            gozAt.ForeColor = Color.FromArgb(23, 45, 64);
            gozAt.FlatStyle = FlatStyle.Flat;
            gozAt.FlatAppearance.BorderSize = 0;
            gozAt.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            gozAt.UseVisualStyleBackColor = false;
            gozAt.AutoEllipsis = true;
            //
            // KelebekTelefon
            //
            AutoScaleMode = AutoScaleMode.None;
            Size = new Size(702, 72);
            Controls.Add(baslik);
            Controls.Add(foto);
            Controls.Add(gozAt);
            Name = "KelebekTelefon";
            Margin = new Padding(0);
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Label baslik;
        private TextBox foto;
        private Button gozAt;
    }
}
