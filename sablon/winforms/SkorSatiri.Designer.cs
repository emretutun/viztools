namespace __NS__
{
    partial class SkorSatiri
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
            etiket = new Label();
            deger = new TextBox();
            azalt = new Button();
            artir = new Button();
            SuspendLayout();
            //
            // etiket
            //
            etiket.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            etiket.Location = new Point(10, 0);
            etiket.Name = "etiket";
            etiket.Size = new Size(314, 20);
            etiket.TabIndex = 0;
            etiket.Text = "Skor";
            etiket.ForeColor = Color.FromArgb(23, 45, 64);
            etiket.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            //
            // deger
            //
            deger.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            deger.Location = new Point(10, 21);
            deger.Name = "deger";
            deger.Size = new Size(180, 30);
            deger.TabIndex = 1;
            deger.Font = new Font("Segoe UI", 10F);
            deger.BorderStyle = BorderStyle.FixedSingle;
            //
            // azalt
            //
            azalt.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            azalt.Location = new Point(197, 20);
            azalt.Name = "azalt";
            azalt.Size = new Size(58, 28);
            azalt.TabIndex = 2;
            azalt.Text = "−";
            azalt.BackColor = Color.FromArgb(23, 45, 64);
            azalt.ForeColor = Color.White;
            azalt.FlatStyle = FlatStyle.Flat;
            azalt.FlatAppearance.BorderSize = 0;
            azalt.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            azalt.UseVisualStyleBackColor = false;
            azalt.AutoEllipsis = true;
            //
            // artir
            //
            artir.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            artir.Location = new Point(264, 20);
            artir.Name = "artir";
            artir.Size = new Size(58, 28);
            artir.TabIndex = 3;
            artir.Text = "+";
            artir.BackColor = Color.FromArgb(23, 45, 64);
            artir.ForeColor = Color.White;
            artir.FlatStyle = FlatStyle.Flat;
            artir.FlatAppearance.BorderSize = 0;
            artir.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            artir.UseVisualStyleBackColor = false;
            artir.AutoEllipsis = true;
            //
            // SkorSatiri
            //
            AutoScaleMode = AutoScaleMode.None;
            Size = new Size(335, 66);
            Controls.Add(etiket);
            Controls.Add(deger);
            Controls.Add(azalt);
            Controls.Add(artir);
            Name = "SkorSatiri";
            Margin = new Padding(0);
            BackColor = Color.FromArgb(239, 244, 248);
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Label etiket;
        private TextBox deger;
        private Button azalt;
        private Button artir;
    }
}
