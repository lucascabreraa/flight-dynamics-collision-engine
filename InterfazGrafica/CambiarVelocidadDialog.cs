using System;
using System.Drawing;
using System.Windows.Forms;
using FlightLib;

namespace InterfazGrafica
{
    public class CambiarVelocidadDialog : Form
    {
        public string VueloIdSeleccionado { get; private set; }
        public double NuevaVelocidad { get; private set; }

        private ComboBox cmbVuelos;
        private NumericUpDown numVelocidad;
        private FlightPlanlist listaVuelos;

        public CambiarVelocidadDialog(FlightPlanlist vuelos)
        {
            listaVuelos = vuelos;
            InitializeComponent();
            CargarVuelos();
        }

        private void InitializeComponent()
        {
            this.Text = "Cambiar Velocidad";
            this.Width = 350;
            this.Height = 220;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.StartPosition = FormStartPosition.CenterParent;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.BackColor = Color.FromArgb(22, 27, 34);
            this.ForeColor = Color.White;

            var lblVuelo = new Label
            {
                Text = "Selecciona el avión:",
                Location = new Point(20, 20),
                AutoSize = true,
                Font = new Font("Segoe UI", 9)
            };
            this.Controls.Add(lblVuelo);

            cmbVuelos = new ComboBox
            {
                Location = new Point(20, 45),
                Width = 290,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9)
            };
            cmbVuelos.SelectedIndexChanged += CmbVuelos_SelectedIndexChanged;
            this.Controls.Add(cmbVuelos);

            var lblVel = new Label
            {
                Text = "Nueva velocidad (km/h):",
                Location = new Point(20, 85),
                AutoSize = true,
                Font = new Font("Segoe UI", 9)
            };
            this.Controls.Add(lblVel);

            numVelocidad = new NumericUpDown
            {
                Location = new Point(20, 110),
                Width = 290,
                Minimum = 100,
                Maximum = 2000,
                DecimalPlaces = 1,
                Font = new Font("Segoe UI", 9)
            };
            this.Controls.Add(numVelocidad);

            var btnAceptar = new Button
            {
                Text = "Aceptar",
                DialogResult = DialogResult.OK,
                Location = new Point(130, 150),
                Width = 85,
                BackColor = Color.FromArgb(47, 129, 247),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnAceptar.FlatAppearance.BorderSize = 0;
            this.Controls.Add(btnAceptar);

            var btnCancelar = new Button
            {
                Text = "Cancelar",
                DialogResult = DialogResult.Cancel,
                Location = new Point(225, 150),
                Width = 85,
                BackColor = Color.FromArgb(33, 38, 45),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnCancelar.FlatAppearance.BorderColor = Color.FromArgb(48, 54, 61);
            this.Controls.Add(btnCancelar);

            this.AcceptButton = btnAceptar;
            this.CancelButton = btnCancelar;
        }

        private void CargarVuelos()
        {
            cmbVuelos.Items.Clear();
            for (int i = 0; i < listaVuelos.Count; i++)
            {
                cmbVuelos.Items.Add(listaVuelos.GetFlightPlan(i).GetId());
            }
            if (cmbVuelos.Items.Count > 0)
                cmbVuelos.SelectedIndex = 0;
        }

        private void CmbVuelos_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (cmbVuelos.SelectedItem == null) return;
            string id = cmbVuelos.SelectedItem.ToString();
            var fp = listaVuelos.GetFlightById(id);
            if (fp != null)
            {
                numVelocidad.Value = (decimal)fp.GetVelocidad();
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (this.DialogResult == DialogResult.OK)
            {
                VueloIdSeleccionado = cmbVuelos.SelectedItem?.ToString();
                NuevaVelocidad = (double)numVelocidad.Value;
                if (string.IsNullOrEmpty(VueloIdSeleccionado)) e.Cancel = true;
            }
            base.OnFormClosing(e);
        }
    }
}
