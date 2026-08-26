using System;
using System.Drawing;
using System.Windows.Forms;
using FlightLib;

namespace InterfazGrafica
{
    public partial class PlanesDeVuelo : Form
    {
        public FlightPlan? VueloResultado { get; private set; }
        public System.Collections.Generic.List<FlightPlan> VuelosMultiples { get; private set; }
        private ComboBox cbCompany;

        static readonly Color C_BG     = Color.FromArgb(13, 17, 23);
        static readonly Color C_CARD   = Color.FromArgb(22, 27, 34);
        static readonly Color C_ACENTO = Color.FromArgb(47, 129, 247);
        static readonly Color C_BORDER = Color.FromArgb(48, 54, 61);
        static readonly Color C_DIM    = Color.FromArgb(139, 148, 158);
        static readonly Color C_OK     = Color.FromArgb(46, 160, 67);

        public PlanesDeVuelo()
        {
            InitializeComponent();
            ConstruirUI();
        }

        private void ConstruirUI()
        {
            BackColor = C_BG;

            // ── Título ─────────────────────────────────────────────────────
            Controls.Add(new Label
            {
                Text = "✈  Nuevo Plan de Vuelo",
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = false,
                Size = new Size(680, 44),
                Location = new Point(20, 16),
                BackColor = Color.Transparent
            });

            Controls.Add(new Panel { Size = new Size(680, 1), Location = new Point(20, 62), BackColor = C_BORDER });

            // ── ID del vuelo ───────────────────────────────────────────────
            var cardId = CrearCard(new Point(20, 74), new Size(680, 80));
            Controls.Add(cardId);
            cardId.Controls.Add(CrearLblBold("Identificador del Vuelo", new Point(16, 10)));
            cardId.Controls.Add(CrearLblSub("Código ICAO o nombre único del vuelo", new Point(16, 30)));
            txtId = CrearInput("Ej: IB3456  /  VLG8001", new Point(16, 52), 380, false);
            cardId.Controls.Add(txtId);

            // ── Dos columnas: ORIGEN | DESTINO ─────────────────────────────
            int yGeo = 168;

            // Cargar aeropuertos
            string jsonPath = "";
            string currentDir = AppDomain.CurrentDomain.BaseDirectory;
            while (currentDir != null)
            {
                string potentialPath = System.IO.Path.Combine(currentDir, "files", "aeropuertos.json");
                if (System.IO.File.Exists(potentialPath)) { jsonPath = potentialPath; break; }
                currentDir = System.IO.Directory.GetParent(currentDir)?.FullName;
            }
            AeropuertosData aeroData = null;
            if (!string.IsNullOrEmpty(jsonPath) && System.IO.File.Exists(jsonPath))
            {
                string jsonString = System.IO.File.ReadAllText(jsonPath);
                aeroData = System.Text.Json.JsonSerializer.Deserialize<AeropuertosData>(jsonString);
            }

            // Columna ORIGEN
            var cardOrigen = CrearCard(new Point(20, yGeo), new Size(320, 200));
            Controls.Add(cardOrigen);

            var lblOrigenHead = new Label
            {
                Text = "ORIGEN",
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                ForeColor = C_ACENTO,
                AutoSize = true,
                Location = new Point(16, 10),
                BackColor = Color.Transparent
            };
            cardOrigen.Controls.Add(lblOrigenHead);
            cardOrigen.Controls.Add(new Panel { Size = new Size(290, 1), Location = new Point(16, 30), BackColor = C_BORDER });

            rbOrigenManual = new RadioButton { Text = "Manual", ForeColor = Color.White, Location = new Point(16, 36), AutoSize = true, Checked = true };
            rbOrigenAero = new RadioButton { Text = "Aeropuerto", ForeColor = Color.White, Location = new Point(90, 36), AutoSize = true };
            cardOrigen.Controls.Add(rbOrigenManual);
            cardOrigen.Controls.Add(rbOrigenAero);

            var pnlOrigenManual = new Panel { Location = new Point(16, 66), Size = new Size(290, 120), BackColor = Color.Transparent };
            cardOrigen.Controls.Add(pnlOrigenManual);
            pnlOrigenManual.Controls.Add(CrearLblSmall("Latitud (°)  de -90 a +90", new Point(0, 0)));
            txtLatOrigen = CrearInput("-90 … +90", new Point(0, 18), 280, false);
            pnlOrigenManual.Controls.Add(txtLatOrigen);
            pnlOrigenManual.Controls.Add(CrearLblSmall("Longitud (°)  de -180 a +180", new Point(0, 62)));
            txtLonOrigen = CrearInput("-180 … +180", new Point(0, 80), 280, false);
            pnlOrigenManual.Controls.Add(txtLonOrigen);

            var pnlOrigenAero = new Panel { Location = new Point(16, 66), Size = new Size(290, 120), BackColor = Color.Transparent, Visible = false };
            cardOrigen.Controls.Add(pnlOrigenAero);
            pnlOrigenAero.Controls.Add(CrearLblSmall("Selecciona un aeropuerto:", new Point(0, 0)));
            cbOrigenAero = new ComboBox { Location = new Point(0, 18), Size = new Size(280, 30), Font = new Font("Segoe UI", 11), BackColor = C_BG, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, AutoCompleteMode = AutoCompleteMode.SuggestAppend, AutoCompleteSource = AutoCompleteSource.ListItems };
            pnlOrigenAero.Controls.Add(cbOrigenAero);

            if (aeroData != null && aeroData.aeropuertos != null)
                foreach (var a in aeroData.aeropuertos) cbOrigenAero.Items.Add(a);

            rbOrigenManual.CheckedChanged += (s, e) => { pnlOrigenManual.Visible = rbOrigenManual.Checked; pnlOrigenAero.Visible = !rbOrigenManual.Checked; };

            // Flecha central
            Controls.Add(new Label
            {
                Text = "→",
                Font = new Font("Segoe UI", 20, FontStyle.Bold),
                ForeColor = C_DIM,
                AutoSize = false,
                Size = new Size(40, 200),
                Location = new Point(346, yGeo),
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.Transparent
            });

            // Columna DESTINO
            var cardDestino = CrearCard(new Point(380, yGeo), new Size(320, 200));
            Controls.Add(cardDestino);

            var lblDestinoHead = new Label
            {
                Text = "DESTINO",
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                ForeColor = Color.FromArgb(46, 160, 67),
                AutoSize = true,
                Location = new Point(16, 10),
                BackColor = Color.Transparent
            };
            cardDestino.Controls.Add(lblDestinoHead);
            cardDestino.Controls.Add(new Panel { Size = new Size(290, 1), Location = new Point(16, 30), BackColor = C_BORDER });

            rbDestinoManual = new RadioButton { Text = "Manual", ForeColor = Color.White, Location = new Point(16, 36), AutoSize = true, Checked = true };
            rbDestinoAero = new RadioButton { Text = "Aeropuerto", ForeColor = Color.White, Location = new Point(90, 36), AutoSize = true };
            cardDestino.Controls.Add(rbDestinoManual);
            cardDestino.Controls.Add(rbDestinoAero);

            var pnlDestinoManual = new Panel { Location = new Point(16, 66), Size = new Size(290, 120), BackColor = Color.Transparent };
            cardDestino.Controls.Add(pnlDestinoManual);
            pnlDestinoManual.Controls.Add(CrearLblSmall("Latitud (°)  de -90 a +90", new Point(0, 0)));
            txtLatDestino = CrearInput("-90 … +90", new Point(0, 18), 280, false);
            pnlDestinoManual.Controls.Add(txtLatDestino);
            pnlDestinoManual.Controls.Add(CrearLblSmall("Longitud (°)  de -180 a +180", new Point(0, 62)));
            txtLonDestino = CrearInput("-180 … +180", new Point(0, 80), 280, false);
            pnlDestinoManual.Controls.Add(txtLonDestino);

            var pnlDestinoAero = new Panel { Location = new Point(16, 66), Size = new Size(290, 120), BackColor = Color.Transparent, Visible = false };
            cardDestino.Controls.Add(pnlDestinoAero);
            pnlDestinoAero.Controls.Add(CrearLblSmall("Selecciona un aeropuerto:", new Point(0, 0)));
            cbDestinoAero = new ComboBox { Location = new Point(0, 18), Size = new Size(280, 30), Font = new Font("Segoe UI", 11), BackColor = C_BG, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, AutoCompleteMode = AutoCompleteMode.SuggestAppend, AutoCompleteSource = AutoCompleteSource.ListItems };
            pnlDestinoAero.Controls.Add(cbDestinoAero);

            if (aeroData != null && aeroData.aeropuertos != null)
                foreach (var a in aeroData.aeropuertos) cbDestinoAero.Items.Add(a);

            rbDestinoManual.CheckedChanged += (s, e) => { pnlDestinoManual.Visible = rbDestinoManual.Checked; pnlDestinoAero.Visible = !rbDestinoManual.Checked; };

            // ── Velocidad y FL ─────────────────────────────────────────────
            int yFoot = yGeo + 216;
            Controls.Add(new Panel { Size = new Size(680, 1), Location = new Point(20, yFoot), BackColor = C_BORDER });

            var cardFoot = CrearCard(new Point(20, yFoot + 10), new Size(680, 90));
            Controls.Add(cardFoot);

            // Velocidad
            cardFoot.Controls.Add(CrearLblBold("Velocidad", new Point(16, 10)));
            cardFoot.Controls.Add(CrearLblSub("km/h", new Point(16, 30)));
            txtVelocidad = CrearInput("900", new Point(16, 52), 140, false);
            cardFoot.Controls.Add(txtVelocidad);

            // Flight Level
            cardFoot.Controls.Add(CrearLblBold("Flight Level (FL)", new Point(200, 10)));
            cardFoot.Controls.Add(CrearLblSub("FL350 = 35.000 ft ≈ 10.668 m", new Point(200, 30)));
            nudFL = new NumericUpDown
            {
                Font = new Font("Segoe UI", 11),
                BackColor = C_BG,
                ForeColor = Color.White,
                Size = new Size(120, 30),
                Location = new Point(200, 52),
                Minimum = 0,
                Maximum = 600,
                Increment = 10,
                Value = 350,
                TextAlign = HorizontalAlignment.Center
            };
            cardFoot.Controls.Add(nudFL);

            var lblFLHint = new Label
            {
                Text = $"altura ~{(int)(350 * 30.48)} m",
                Font = new Font("Segoe UI", 8),
                ForeColor = C_DIM,
                AutoSize = true,
                Location = new Point(330, 62),
                BackColor = Color.Transparent
            };
            cardFoot.Controls.Add(lblFLHint);

            nudFL.ValueChanged += (s, e) =>
                lblFLHint.Text = $"altura ~{(int)((double)nudFL.Value * 30.48)} m";

            // Compañía
            cardFoot.Controls.Add(CrearLblBold("Compañía", new Point(480, 10)));
            cardFoot.Controls.Add(CrearLblSub("Aerolínea", new Point(480, 30)));
            cbCompany = new ComboBox
            {
                Font = new Font("Segoe UI", 11),
                BackColor = C_BG,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(140, 30),
                Location = new Point(480, 52),
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            
            var btnAddComp = new Button
            {
                Text = "⚙",
                Font = new Font("Segoe UI", 10),
                ForeColor = Color.White,
                BackColor = C_BORDER,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(30, 30),
                Location = new Point(625, 52),
                Cursor = Cursors.Hand
            };
            btnAddComp.FlatAppearance.BorderSize = 0;
            btnAddComp.Click += (s, e) => {
                using (var form = new CompanyManagerForm()) {
                    form.ShowDialog();
                    cbCompany.Items.Clear();
                    cbCompany.Items.Add("Unknown");
                    BaseDeDatos db2 = new BaseDeDatos();
                    db2.Iniciar();
                    var dt = db2.ObtenerCompanies();
                    foreach(System.Data.DataRow row in dt.Rows) cbCompany.Items.Add(row["Nombre"].ToString());
                    db2.Cerrar();
                    cbCompany.SelectedIndex = 0;
                }
            };
            cardFoot.Controls.Add(btnAddComp);

            cbCompany.Items.Add("Unknown");
            BaseDeDatos db = new BaseDeDatos();
            db.Iniciar();
            var dtCompanies = db.ObtenerCompanies();
            foreach(System.Data.DataRow row in dtCompanies.Rows)
            {
                cbCompany.Items.Add(row["Nombre"].ToString());
            }
            db.Cerrar();
            cbCompany.SelectedIndex = 0;
            cardFoot.Controls.Add(cbCompany);

            // ── Botones ────────────────────────────────────────────────────
            int yBtns = yFoot + 120;
            btnAnadir = new Button
            {
                Text = "✈  AÑADIR VUELO",
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = C_ACENTO,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(360, 46),
                Location = new Point(20, yBtns),
                Cursor = Cursors.Hand
            };
            btnAnadir.FlatAppearance.BorderSize = 0;
            btnAnadir.MouseEnter += (s, e) => btnAnadir.BackColor = Color.FromArgb(31, 111, 235);
            btnAnadir.MouseLeave += (s, e) => btnAnadir.BackColor = C_ACENTO;
            btnAnadir.Click += btnAnadir_Click;
            AcceptButton = btnAnadir;
            Controls.Add(btnAnadir);

            btnCancelar = new Button
            {
                Text = "Cancelar",
                Font = new Font("Segoe UI", 10),
                ForeColor = C_DIM,
                BackColor = Color.FromArgb(33, 38, 45),
                FlatStyle = FlatStyle.Flat,
                Size = new Size(300, 46),
                Location = new Point(396, yBtns),
                Cursor = Cursors.Hand
            };
            btnCancelar.FlatAppearance.BorderSize = 1;
            btnCancelar.FlatAppearance.BorderColor = C_BORDER;
            btnCancelar.MouseEnter += (s, e) => btnCancelar.BackColor = Color.FromArgb(48, 54, 61);
            btnCancelar.MouseLeave += (s, e) => btnCancelar.BackColor = Color.FromArgb(33, 38, 45);
            btnCancelar.Click += btnCancelar_Click;
            CancelButton = btnCancelar;
            Controls.Add(btnCancelar);

            // ── Separador Tests ────────────────────────────────────────────
            int ySep = yBtns + 64;
            Controls.Add(new Panel { Size = new Size(680, 1), Location = new Point(20, ySep), BackColor = C_BORDER });

            // ── Botones Rápidos de Test ────────────────────────────────────
            int yTest = ySep + 16;
            var btnTestChoque = new Button
            {
                Text = "💥  TEST CHOQUE (Auto)",
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                ForeColor = Color.FromArgb(210, 153, 34),
                BackColor = Color.FromArgb(38, 30, 20),
                FlatStyle = FlatStyle.Flat,
                Size = new Size(330, 40),
                Location = new Point(20, yTest),
                Cursor = Cursors.Hand
            };
            btnTestChoque.FlatAppearance.BorderSize = 0;
            btnTestChoque.Click += btnTestChoque_Click;
            Controls.Add(btnTestChoque);

            var btnTestSeguro = new Button
            {
                Text = "✅  TEST SEGURO (Auto)",
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                ForeColor = Color.FromArgb(46, 160, 67),
                BackColor = Color.FromArgb(20, 38, 26),
                FlatStyle = FlatStyle.Flat,
                Size = new Size(330, 40),
                Location = new Point(366, yTest),
                Cursor = Cursors.Hand
            };
            btnTestSeguro.FlatAppearance.BorderSize = 0;
            btnTestSeguro.Click += btnTestSeguro_Click;
            Controls.Add(btnTestSeguro);

            this.ClientSize = new Size(720, yTest + 60);
        }

        // ── Helpers ────────────────────────────────────────────────────────
        private Panel CrearCard(Point loc, Size size)
        {
            var card = new Panel { Location = loc, Size = size, BackColor = C_CARD };
            card.Paint += (s, e) =>
            {
                using var pen = new Pen(C_BORDER, 1);
                e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
            };
            return card;
        }

        private Label CrearLblBold(string t, Point p)
            => new Label { Text = t, Font = new Font("Segoe UI", 9, FontStyle.Bold),
                ForeColor = Color.White, AutoSize = true, Location = p, BackColor = Color.Transparent };

        private Label CrearLblSub(string t, Point p)
            => new Label { Text = t, Font = new Font("Segoe UI", 8),
                ForeColor = C_DIM, AutoSize = true, Location = p, BackColor = Color.Transparent };

        private Label CrearLblSmall(string t, Point p)
            => new Label { Text = t, Font = new Font("Segoe UI", 8),
                ForeColor = C_DIM, AutoSize = true, Location = p, BackColor = Color.Transparent };

        private TextBox CrearInput(string placeholder, Point loc, int width, bool esPass)
        {
            var t = new TextBox
            {
                Font = new Font("Segoe UI", 11),
                BackColor = C_BG,
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Size = new Size(width, 30),
                Location = loc,
                PlaceholderText = placeholder
            };
            if (esPass) t.UseSystemPasswordChar = true;
            return t;
        }

        // ── Lógica (igual que antes) ────────────────────────────────────────
        private void btnAnadir_Click(object sender, EventArgs e)
        {
            try
            {
                string id = txtId.Text.Trim();
                if (string.IsNullOrEmpty(id))
                {
                    MessageBox.Show("El identificador no puede estar vacío.", "Error",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                double latOrigen, lonOrigen, latDestino, lonDestino;

                if (rbOrigenManual.Checked)
                {
                    latOrigen = double.Parse(txtLatOrigen.Text.Trim().Replace(',', '.'), System.Globalization.CultureInfo.InvariantCulture);
                    lonOrigen = double.Parse(txtLonOrigen.Text.Trim().Replace(',', '.'), System.Globalization.CultureInfo.InvariantCulture);
                }
                else
                {
                    var a = cbOrigenAero.SelectedItem as Aeropuerto;
                    if (a == null) { MessageBox.Show("Selecciona un aeropuerto de origen válido.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                    latOrigen = a.latitud;
                    lonOrigen = a.longitud;
                }

                if (rbDestinoManual.Checked)
                {
                    latDestino = double.Parse(txtLatDestino.Text.Trim().Replace(',', '.'), System.Globalization.CultureInfo.InvariantCulture);
                    lonDestino = double.Parse(txtLonDestino.Text.Trim().Replace(',', '.'), System.Globalization.CultureInfo.InvariantCulture);
                }
                else
                {
                    var a = cbDestinoAero.SelectedItem as Aeropuerto;
                    if (a == null) { MessageBox.Show("Selecciona un aeropuerto de destino válido.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                    latDestino = a.latitud;
                    lonDestino = a.longitud;
                }

                double velocidad  = double.Parse(txtVelocidad.Text.Trim().Replace(',', '.'),
                    System.Globalization.CultureInfo.InvariantCulture);
                int fl = (int)nudFL.Value;

                if (velocidad <= 0)
                { MessageBox.Show("La velocidad debe ser mayor que cero.", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }

                if (latOrigen < -90 || latOrigen > 90 || latDestino < -90 || latDestino > 90)
                { MessageBox.Show("La latitud debe estar entre -90 y 90.", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }

                if (lonOrigen < -180 || lonOrigen > 180 || lonDestino < -180 || lonDestino > 180)
                { MessageBox.Show("La longitud debe estar entre -180 y 180.", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }

                string companyName = cbCompany.SelectedItem?.ToString() ?? "Unknown";

                VueloResultado = new FlightPlan(id, latOrigen, lonOrigen, latDestino, lonDestino, velocidad, fl, companyName);
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (FormatException)
            {
                MessageBox.Show("Revisa los valores numéricos introducidos.", "Error de formato",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnCancelar_Click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }

        private void btnTestChoque_Click(object sender, EventArgs e)
        {
            VuelosMultiples = new System.Collections.Generic.List<FlightPlan>
            {
                // Vuelo 1: Oeste a Este cruzando (40, 0)
                new FlightPlan("CRASH-1", 40, -15, 40, 15, 300, 350, "Ryanair"),
                // Vuelo 2: Sur a Norte cruzando (40, 0) calibrado para que choquen exactamente a la vez
                new FlightPlan("CRASH-2", 28.5, 0, 51.5, 0, 300, 350, "Iberia")
            };
            DialogResult = DialogResult.OK;
            Close();
        }

        private void btnTestSeguro_Click(object sender, EventArgs e)
        {
            VuelosMultiples = new System.Collections.Generic.List<FlightPlan>
            {
                // Vuelo 1: Ruta superior paralela
                new FlightPlan("SAFE-1", 45, -15, 45, 15, 300, 350, "Vueling"),
                // Vuelo 2: Ruta inferior paralela
                new FlightPlan("SAFE-2", 35, -15, 35, 15, 300, 350, "EasyJet")
            };
            DialogResult = DialogResult.OK;
            Close();
        }

        private void PlanesDeVuelo_Load(object sender, EventArgs e) { }
    }

    public class Aeropuerto
    {
        public string codigoICAO { get; set; }
        public string nombre { get; set; }
        public double latitud { get; set; }
        public double longitud { get; set; }
        public override string ToString() => $"{nombre} [{codigoICAO}]";
    }

    public class AeropuertosData
    {
        public System.Collections.Generic.List<Aeropuerto> aeropuertos { get; set; }
    }
}
