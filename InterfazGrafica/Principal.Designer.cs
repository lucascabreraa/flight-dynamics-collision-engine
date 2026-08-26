namespace InterfazGrafica
{
    partial class Principal
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null)) components.Dispose();
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code
        private void InitializeComponent()
        {
            SuspendLayout();
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.None;
            ClientSize = new System.Drawing.Size(1100, 660);
            MinimumSize = new System.Drawing.Size(900, 550);
            StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            Text = "ATC Simulator — Panel de Control";
            Name = "Principal";
            WindowState = System.Windows.Forms.FormWindowState.Maximized;
            Load += Principal_Load;
            ResumeLayout(false);
        }
        #endregion

        // Controles del sidebar y contenido se crean en Principal.cs
        private System.Windows.Forms.OpenFileDialog abrir = new System.Windows.Forms.OpenFileDialog();
    }
}
