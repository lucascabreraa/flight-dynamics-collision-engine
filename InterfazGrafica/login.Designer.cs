namespace InterfazGrafica
{
    partial class login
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

            // ── Configuración del formulario ───────────────────────────────
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.None;
            ClientSize = new System.Drawing.Size(480, 600);
            FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            Text = "ATC Simulator — Iniciar Sesión";
            Name = "login";
            Load += login_Load;
            FormClosing += login_FormClosing;

            // Todos los controles se construyen en código desde login.cs
            ResumeLayout(false);
        }
        #endregion
    }
}
