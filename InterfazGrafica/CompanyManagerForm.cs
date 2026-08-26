using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace InterfazGrafica
{
    public class CompanyManagerForm : Form
    {
        private BaseDeDatos db;
        private DataGridView dgv;
        private TextBox txtName;
        private TextBox txtPhone;
        private TextBox txtEmail;
        private Button btnInsert;
        private Button btnDelete;

        public CompanyManagerForm()
        {
            db = new BaseDeDatos();
            db.Iniciar();
            InitializeComponent();
            CargarDatos();
        }

        private void InitializeComponent()
        {
            this.Text = "Gestión de Compañías";
            this.Width = 600;
            this.Height = 450;
            this.BackColor = Color.FromArgb(13, 17, 23);
            this.ForeColor = Color.White;
            this.StartPosition = FormStartPosition.CenterParent;

            // Panel superior para formulario
            Panel panelTop = new Panel
            {
                Dock = DockStyle.Top,
                Height = 120,
                BackColor = Color.FromArgb(22, 27, 34),
                Padding = new Padding(10)
            };

            Label lblName = new Label { Text = "Nombre:", Location = new Point(10, 15), AutoSize = true };
            txtName = new TextBox { Location = new Point(80, 12), Width = 150 };

            Label lblPhone = new Label { Text = "Teléfono:", Location = new Point(10, 45), AutoSize = true };
            txtPhone = new TextBox { Location = new Point(80, 42), Width = 150 };

            Label lblEmail = new Label { Text = "Email:", Location = new Point(10, 75), AutoSize = true };
            txtEmail = new TextBox { Location = new Point(80, 72), Width = 150 };

            btnInsert = new Button
            {
                Text = "Guardar",
                Location = new Point(250, 10),
                Width = 100,
                Height = 35,
                BackColor = Color.FromArgb(46, 160, 67),
                FlatStyle = FlatStyle.Flat
            };
            btnInsert.FlatAppearance.BorderSize = 0;
            btnInsert.Click += BtnInsert_Click;

            btnDelete = new Button
            {
                Text = "Eliminar",
                Location = new Point(250, 50),
                Width = 100,
                Height = 35,
                BackColor = Color.FromArgb(218, 54, 51),
                FlatStyle = FlatStyle.Flat
            };
            btnDelete.FlatAppearance.BorderSize = 0;
            btnDelete.Click += BtnDelete_Click;

            panelTop.Controls.Add(lblName);
            panelTop.Controls.Add(txtName);
            panelTop.Controls.Add(lblPhone);
            panelTop.Controls.Add(txtPhone);
            panelTop.Controls.Add(lblEmail);
            panelTop.Controls.Add(txtEmail);
            panelTop.Controls.Add(btnInsert);
            panelTop.Controls.Add(btnDelete);

            this.Controls.Add(panelTop);

            // DataGridView
            dgv = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                AllowUserToAddRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                BackgroundColor = Color.FromArgb(13, 17, 23),
                ForeColor = Color.Black
            };
            dgv.CellClick += Dgv_CellClick;
            
            this.Controls.Add(dgv);
            dgv.BringToFront(); // Ensure it takes the remaining space correctly
        }

        private void CargarDatos()
        {
            dgv.DataSource = db.ObtenerCompanies();
        }

        private void BtnInsert_Click(object sender, EventArgs e)
        {
            string name = txtName.Text.Trim();
            string phone = txtPhone.Text.Trim();
            string email = txtEmail.Text.Trim();

            if (string.IsNullOrEmpty(name))
            {
                MessageBox.Show("El nombre es obligatorio.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (db.InsertarCompany(name, phone, email))
            {
                MessageBox.Show("Compañía guardada correctamente.", "Éxito", MessageBoxButtons.OK, MessageBoxIcon.Information);
                CargarDatos();
                txtName.Clear();
                txtPhone.Clear();
                txtEmail.Clear();
            }
            else
            {
                MessageBox.Show("Error al guardar.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnDelete_Click(object sender, EventArgs e)
        {
            string name = txtName.Text.Trim();
            if (string.IsNullOrEmpty(name))
            {
                MessageBox.Show("Seleccione o escriba un nombre para eliminar.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (MessageBox.Show($"¿Eliminar la compañía {name}?", "Confirmar", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                if (db.EliminarCompany(name))
                {
                    MessageBox.Show("Compañía eliminada.", "Éxito", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    CargarDatos();
                    txtName.Clear();
                    txtPhone.Clear();
                    txtEmail.Clear();
                }
                else
                {
                    MessageBox.Show("Error al eliminar.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void Dgv_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
            {
                DataGridViewRow row = dgv.Rows[e.RowIndex];
                txtName.Text = row.Cells["Nombre"].Value?.ToString();
                txtPhone.Text = row.Cells["Telefono"].Value?.ToString();
                txtEmail.Text = row.Cells["Email"].Value?.ToString();
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            db.Cerrar();
            base.OnFormClosing(e);
        }
    }
}
