using System;
using System.Drawing;
using System.Windows.Forms;

namespace InterfazGrafica
{
    public partial class Parametros : Form
    {
        private int ciclo;
        private int distanciametros;

        public int getCiclo() => ciclo;
        public int getDistanciametros() => distanciametros;

        static readonly Color C_BG      = Color.FromArgb(13, 17, 23);
        static readonly Color C_CARD    = Color.FromArgb(22, 27, 34);
        static readonly Color C_ACENTO  = Color.FromArgb(47, 129, 247);
        static readonly Color C_BORDER  = Color.FromArgb(48, 54, 61);
        static readonly Color C_DIM     = Color.FromArgb(139, 148, 158);

        public Parametros()
        {
            InitializeComponent();
            ConstruirUI();
        }

        private void ConstruirUI()
        {
            BackColor = C_BG;

            // ── Título ─────────────────────────────────────────────────────
            var lblTitulo = new Label
            {
                Text = "⚙  Parámetros de Simulación",
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = false,
                Size = new Size(460, 40),
                Location = new Point(20, 20),
                BackColor = Color.Transparent
            };
            Controls.Add(lblTitulo);

            var sep0 = new Panel { Size = new Size(460, 1), Location = new Point(20, 66), BackColor = C_BORDER };
            Controls.Add(sep0);

            // ── Card Ciclo ─────────────────────────────────────────────────
            var cardCiclo = CrearCard(new Point(20, 82), new Size(460, 90));
            Controls.Add(cardCiclo);

            cardCiclo.Controls.Add(CrearLabelTitulo("⏱  Ciclo de Simulación", new Point(16, 10)));
            cardCiclo.Controls.Add(CrearLabelSub("Tiempo de cada paso de simulación", new Point(16, 32)));
            cicloBox = CrearInput("60", new Point(16, 58), 100);
            cardCiclo.Controls.Add(cicloBox);
            cardCiclo.Controls.Add(CrearUnidad("minutos", new Point(124, 62)));

            // ── Card Distancia ─────────────────────────────────────────────
            var cardDist = CrearCard(new Point(20, 184), new Size(460, 90));
            Controls.Add(cardDist);

            cardDist.Controls.Add(CrearLabelTitulo("📏  Distancia de Seguridad", new Point(16, 10)));
            cardDist.Controls.Add(CrearLabelSub("Separación mínima entre aeronaves para conflicto", new Point(16, 32)));
            metrosBox = CrearInput("50", new Point(16, 58), 100);
            cardDist.Controls.Add(metrosBox);
            cardDist.Controls.Add(CrearUnidad("km", new Point(124, 62)));

            // ── Separador ──────────────────────────────────────────────────
            var sep1 = new Panel { Size = new Size(460, 1), Location = new Point(20, 286), BackColor = C_BORDER };
            Controls.Add(sep1);

            // ── Perfiles preconfigurados ───────────────────────────────────
            var lblPerfiles = new Label
            {
                Text = "PERFILES RÁPIDOS",
                Font = new Font("Segoe UI", 8, FontStyle.Bold),
                ForeColor = C_DIM,
                AutoSize = true,
                Location = new Point(20, 300),
                BackColor = Color.Transparent
            };
            Controls.Add(lblPerfiles);

            DatosSinChoque = CrearBtnPerfil("✅  Perfil Relajado\nciclo 1h  •  dist. 20 km",
                new Point(20, 320), Color.FromArgb(22, 44, 28), Color.FromArgb(46, 160, 67));
            DatosSinChoque.Click += DatosSinChoque_Click;
            Controls.Add(DatosSinChoque);

            DatosConChoque = CrearBtnPerfil("⚠  Perfil Crítico\nciclo 1h  •  dist. 30 km",
                new Point(248, 320), Color.FromArgb(44, 28, 12), Color.FromArgb(210, 153, 34));
            DatosConChoque.Click += DatosConChoque_Click;
            Controls.Add(DatosConChoque);

            // ── Botón Aplicar ──────────────────────────────────────────────
            btnAceptar = new Button
            {
                Text = "APLICAR",
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = C_ACENTO,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(460, 44),
                Location = new Point(20, 390),
                Cursor = Cursors.Hand
            };
            btnAceptar.FlatAppearance.BorderSize = 0;
            btnAceptar.MouseEnter += (s, e) => btnAceptar.BackColor = Color.FromArgb(31, 111, 235);
            btnAceptar.MouseLeave += (s, e) => btnAceptar.BackColor = C_ACENTO;
            btnAceptar.Click += btnAceptar_Click;
            AcceptButton = btnAceptar;
            Controls.Add(btnAceptar);
        }

        // ── Helpers ────────────────────────────────────────────────────────
        private Panel CrearCard(Point loc, Size size)
        {
            var card = new Panel { Location = loc, Size = size, BackColor = Color.FromArgb(22, 27, 34) };
            card.Paint += (s, e) =>
            {
                using var pen = new Pen(Color.FromArgb(48, 54, 61), 1);
                e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
            };
            return card;
        }

        private Label CrearLabelTitulo(string texto, Point loc)
            => new Label { Text = texto, Font = new Font("Segoe UI", 10, FontStyle.Bold),
                ForeColor = Color.White, AutoSize = true, Location = loc, BackColor = Color.Transparent };

        private Label CrearLabelSub(string texto, Point loc)
            => new Label { Text = texto, Font = new Font("Segoe UI", 8.5f),
                ForeColor = Color.FromArgb(139, 148, 158), AutoSize = true, Location = loc, BackColor = Color.Transparent };

        private TextBox CrearInput(string defVal, Point loc, int width)
            => new TextBox
            {
                Text = defVal,
                Font = new Font("Segoe UI", 11),
                BackColor = Color.FromArgb(13, 17, 23),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Size = new Size(width, 30),
                Location = loc,
                TextAlign = HorizontalAlignment.Center
            };

        private Label CrearUnidad(string texto, Point loc)
            => new Label { Text = texto, Font = new Font("Segoe UI", 9),
                ForeColor = Color.FromArgb(139, 148, 158), AutoSize = true, Location = loc, BackColor = Color.Transparent };

        private Button CrearBtnPerfil(string texto, Point loc, Color bg, Color borde)
        {
            var btn = new Button
            {
                Text = texto,
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = borde,
                BackColor = bg,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(210, 52),
                Location = loc,
                Cursor = Cursors.Hand,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(8, 0, 0, 0)
            };
            btn.FlatAppearance.BorderSize = 1;
            btn.FlatAppearance.BorderColor = borde;
            return btn;
        }

        // ── Validación y eventos ───────────────────────────────────────────
        private bool ValidarDatos()
        {
            if (!int.TryParse(cicloBox.Text, out ciclo) ||
                !int.TryParse(metrosBox.Text, out distanciametros) ||
                ciclo <= 0 || distanciametros <= 0)
            {
                MessageBox.Show("Introduce números enteros positivos en ambos campos.",
                    "Error de validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            return true;
        }

        private void btnAceptar_Click(object sender, EventArgs e)
        {
            if (!ValidarDatos()) return;
            DialogResult = DialogResult.OK;
            Close();
        }

        private void DatosSinChoque_Click(object sender, EventArgs e)
        {
            ciclo = 60; distanciametros = 20;
            DialogResult = DialogResult.OK; Close();
        }

        private void DatosConChoque_Click(object sender, EventArgs e)
        {
            ciclo = 60; distanciametros = 30;
            DialogResult = DialogResult.OK; Close();
        }

        private void metrosBox_TextChanged(object sender, EventArgs e) { }
        private void Parametros_Load(object sender, EventArgs e) { }
    }
}
