namespace InterfazGrafica
{
    partial class PlanesDeVuelo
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
            ClientSize = new System.Drawing.Size(720, 620);
            FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            Text = "Nuevo Plan de Vuelo";
            Name = "PlanesDeVuelo";
            Load += PlanesDeVuelo_Load;
            ResumeLayout(false);
        }
        #endregion

        // Controles declarados en PlanesDeVuelo.cs
        private System.Windows.Forms.TextBox txtId;
        private System.Windows.Forms.TextBox txtLatOrigen;
        private System.Windows.Forms.TextBox txtLonOrigen;
        private System.Windows.Forms.TextBox txtLatDestino;
        private System.Windows.Forms.TextBox txtLonDestino;
        private System.Windows.Forms.TextBox txtVelocidad;
        private System.Windows.Forms.NumericUpDown nudFL;
        private System.Windows.Forms.Button btnAnadir;
        private System.Windows.Forms.Button btnCancelar;
        private System.Windows.Forms.ComboBox cbOrigenAero;
        private System.Windows.Forms.ComboBox cbDestinoAero;
        private System.Windows.Forms.RadioButton rbOrigenManual;
        private System.Windows.Forms.RadioButton rbOrigenAero;
        private System.Windows.Forms.RadioButton rbDestinoManual;
        private System.Windows.Forms.RadioButton rbDestinoAero;
        // Labels (mantenidos por compatibilidad con el .cs original)
        private System.Windows.Forms.Label lblTitulo, lblId, lblOrigen, lblDestino;
        private System.Windows.Forms.Label lblLatOrigen, lblLonOrigen;
        private System.Windows.Forms.Label lblLatDestino, lblLonDestino;
        private System.Windows.Forms.Label lblVelocidad, lblFL, lblFLHint;
    }
}
