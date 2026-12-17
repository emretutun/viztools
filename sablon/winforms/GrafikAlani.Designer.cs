namespace __NS__
{
    partial class GrafikAlani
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
            SuspendLayout();
            //
            // etiket
            //
            etiket.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            etiket.Location = new Point(0, 0);
            etiket.Name = "etiket";
            etiket.Size = new Size(280, 21);
            etiket.TabIndex = 0;
            etiket.Text = "Alan";
            etiket.AutoEllipsis = true;
            etiket.ForeColor = Color.FromArgb(23, 45, 64);
            etiket.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            //
            // deger
            //
            deger.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            deger.Location = new Point(0, 22);
            deger.Name = "deger";
            deger.Size = new Size(278, 27);
            deger.TabIndex = 1;
            deger.Font = new Font("Segoe UI", 10F);
            deger.BorderStyle = BorderStyle.FixedSingle;
            //
            // GrafikAlani
            //
            AutoScaleMode = AutoScaleMode.None;
            Size = new Size(280, 58);
            Controls.Add(etiket);
            Controls.Add(deger);
            Name = "GrafikAlani";
            Margin = new Padding(4);
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Label etiket;
        private TextBox deger;
    }
}
