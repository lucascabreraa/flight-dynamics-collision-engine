namespace InterfazGrafica
{
    partial class EspacioAereo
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
            ClientSize = new System.Drawing.Size(1280, 800);
            Margin = new System.Windows.Forms.Padding(2);
            Name = "EspacioAereo";
            Text = "Control de Espacio Aéreo 3D";
            Load += EspacioAereo_Load;
            ResumeLayout(false);
        }
        #endregion
    }
}
