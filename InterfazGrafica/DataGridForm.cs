
using FlightLib;
using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace InterfazGrafica
{
    public partial class DataGridForm : Form
    {
        private FlightPlan[] vuelos;


        public DataGridForm(FlightPlan[] vuelos)
        {
            InitializeComponent();
            this.vuelos = vuelos;
            InicializarDataGrid();
        }


        private void InicializarDataGrid()
        {
            DataGridView dgv = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                AllowUserToAddRows = false
            };

            dgv.Columns.Add("Id", "ID");
            dgv.Columns.Add("PosX", "Posicion X");
            dgv.Columns.Add("PosY", "Posicion Y");
            dgv.Columns.Add("PosFinalX", "Destino X");
            dgv.Columns.Add("PosFinalY", "Destino Y");
            dgv.Columns.Add("Company", "Compañía");
            dgv.Columns.Add("Phone", "Teléfono");
            dgv.Columns.Add("Email", "Email");

            BaseDeDatos db = new BaseDeDatos();
            db.Iniciar();
            DataTable dtCompanies = db.ObtenerCompanies();
            System.Collections.Generic.Dictionary<string, (string phone, string email)> compDict = new System.Collections.Generic.Dictionary<string, (string, string)>();
            foreach (DataRow row in dtCompanies.Rows)
            {
                compDict[row["Nombre"].ToString()] = (row["Telefono"].ToString(), row["Email"].ToString());
            }
            db.Cerrar();

            int i = 0;
            while (i < vuelos.Length)
            {
                FlightPlan vuelo = vuelos[i];
                string compName = vuelo.CompanyName ?? "Unknown";
                string phone = "-";
                string email = "-";

                if (compDict.ContainsKey(compName))
                {
                    phone = compDict[compName].phone;
                    email = compDict[compName].email;
                }

                dgv.Rows.Add(
                    vuelo.GetId(),
                    vuelo.GetCurrentPosition().GetX(),
                    vuelo.GetCurrentPosition().GetY(),
                    vuelo.GetFinalPosition().GetX(),
                    vuelo.GetFinalPosition().GetY(),
                    compName,
                    phone,
                    email
                );
                i++;
            }

            dgv.CellClick += Dgv_CellClick;
            this.Controls.Add(dgv);
            this.Text = "Datos de los vuelos";
            this.Width = 600;
            this.Height = 300;
        }


        private void Dgv_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= vuelos.Length) return;

            FlightPlan vueloSeleccionado = vuelos[e.RowIndex];

            DistanciaForm distanciaForm = new DistanciaForm(vueloSeleccionado, vuelos);
            distanciaForm.ShowDialog();
        }


        private void DataGridForm_Load(object sender, EventArgs e) { }
    }
}
