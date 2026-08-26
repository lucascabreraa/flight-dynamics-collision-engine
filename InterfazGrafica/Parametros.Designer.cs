namespace InterfazGrafica
{
    partial class Parametros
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
            ClientSize = new System.Drawing.Size(500, 460);
            FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            Text = "Parámetros de Simulación";
            Name = "Parametros";
            Load += Parametros_Load;
            ResumeLayout(false);
        }
        #endregion

        // Controles declarados en Parametros.cs
        private System.Windows.Forms.TextBox cicloBox;
        private System.Windows.Forms.TextBox metrosBox;
        private System.Windows.Forms.Button btnAceptar;
        private System.Windows.Forms.Button DatosSinChoque;
        private System.Windows.Forms.Button DatosConChoque;
    }
}
