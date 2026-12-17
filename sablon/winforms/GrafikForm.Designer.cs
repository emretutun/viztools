namespace __NS__
{
    partial class GrafikForm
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
            lblMotor = new Label();
            sekmeler = new TabControl();
            kenar0 = new Panel();
            kenar1 = new Panel();
            kenar2 = new Panel();
            kenar3 = new Panel();
            SuspendLayout();
            //
            // lblMotor
            //
            lblMotor.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            lblMotor.Location = new Point(1429, 11);
            lblMotor.Name = "lblMotor";
            lblMotor.Size = new Size(58, 26);
            lblMotor.TabIndex = 0;
            lblMotor.Text = "GR-1";
            lblMotor.BackColor = Color.Maroon;
            lblMotor.ForeColor = Color.White;
            lblMotor.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            lblMotor.Padding = new Padding(0);
            lblMotor.TextAlign = ContentAlignment.MiddleCenter;
            lblMotor.AutoEllipsis = true;
            //
            // sekmeler
            //
            sekmeler.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Bottom | AnchorStyles.Right;
            sekmeler.Location = new Point(7, 10);
            sekmeler.Name = "sekmeler";
            sekmeler.Size = new Size(1486, 743);
            sekmeler.TabIndex = 1;
            sekmeler.Font = new Font("Microsoft Sans Serif", 12F, FontStyle.Bold);
            sekmeler.SizeMode = TabSizeMode.Fixed;
            sekmeler.ItemSize = new Size(155, 30);
            sekmeler.Padding = new Point(14, 5);
            //
            // kenar0
            //
            kenar0.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            kenar0.Location = new Point(0, 0);
            kenar0.Name = "kenar0";
            kenar0.Size = new Size(1500, 5);
            kenar0.TabIndex = 2;
            kenar0.BackColor = Color.FromArgb(23, 45, 64);
            //
            // kenar1
            //
            kenar1.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            kenar1.Location = new Point(0, 755);
            kenar1.Name = "kenar1";
            kenar1.Size = new Size(1500, 5);
            kenar1.TabIndex = 3;
            kenar1.BackColor = Color.FromArgb(23, 45, 64);
            //
            // kenar2
            //
            kenar2.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Bottom;
            kenar2.Location = new Point(0, 0);
            kenar2.Name = "kenar2";
            kenar2.Size = new Size(5, 760);
            kenar2.TabIndex = 4;
            kenar2.BackColor = Color.FromArgb(23, 45, 64);
            //
            // kenar3
            //
            kenar3.Anchor = AnchorStyles.Top | AnchorStyles.Right | AnchorStyles.Bottom;
            kenar3.Location = new Point(1495, 0);
            kenar3.Name = "kenar3";
            kenar3.Size = new Size(5, 760);
            kenar3.TabIndex = 5;
            kenar3.BackColor = Color.FromArgb(23, 45, 64);
            //
            // GrafikForm
            //
            AutoScaleMode = AutoScaleMode.None;
            ClientSize = new Size(1500, 760);
            Controls.Add(lblMotor);
            Controls.Add(sekmeler);
            Controls.Add(kenar0);
            Controls.Add(kenar1);
            Controls.Add(kenar2);
            Controls.Add(kenar3);
            Name = "GrafikForm";
            MinimumSize = new Size(1100, 600);
            Text = "Grafik";
            StartPosition = FormStartPosition.CenterScreen;
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Label lblMotor;
        private TabControl sekmeler;
        private Panel kenar0;
        private Panel kenar1;
        private Panel kenar2;
        private Panel kenar3;
    }
}
