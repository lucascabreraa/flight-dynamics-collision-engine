using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace InterfazGrafica
{
    public partial class login : Form
    {
        BaseDeDatos db = new BaseDeDatos();

        // ── Controles ──────────────────────────────────────────────────────
        private TextBox txtUsuario;
        private TextBox txtPassword;
        private Button btnLogin;
        private LinkLabel lnkRegistro;
        private Label lblError;

        public login()
        {
            InitializeComponent();
            ConstruirUI();
        }

        // ── Construcción de la UI completa en código ───────────────────────
        private void ConstruirUI()
        {
            BackColor = Color.FromArgb(13, 17, 23);

            // ── Panel de tarjeta central ───────────────────────────────────
            var card = new Panel
            {
                Size = new Size(380, 430),
                BackColor = Color.FromArgb(22, 27, 34),
                Location = new Point(50, 70),
                Padding = new Padding(30)
            };
            // Borde redondeado con Paint
            card.Paint += (s, e) =>
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using var pen = new Pen(Color.FromArgb(48, 54, 61), 1.5f);
                var rect = new Rectangle(0, 0, card.Width - 1, card.Height - 1);
                g.DrawRectangle(pen, rect);
            };
            Controls.Add(card);

            // ── Icono / Logo ───────────────────────────────────────────────
            var lblIcon = new Label
            {
                Text = "✈",
                Font = new Font("Segoe UI", 36, FontStyle.Regular),
                ForeColor = Color.FromArgb(47, 129, 247),
                AutoSize = false,
                Size = new Size(380, 60),
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(0, 20),
                BackColor = Color.Transparent
            };
            card.Controls.Add(lblIcon);

            // ── Título ─────────────────────────────────────────────────────
            var lblTitulo = new Label
            {
                Text = "ATC Simulator",
                Font = new Font("Segoe UI", 18, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = false,
                Size = new Size(380, 36),
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(0, 88),
                BackColor = Color.Transparent
            };
            card.Controls.Add(lblTitulo);

            var lblSub = new Label
            {
                Text = "Control del Espacio Aéreo",
                Font = new Font("Segoe UI", 9, FontStyle.Regular),
                ForeColor = Color.FromArgb(139, 148, 158),
                AutoSize = false,
                Size = new Size(380, 22),
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(0, 124),
                BackColor = Color.Transparent
            };
            card.Controls.Add(lblSub);

            // ── Separador ──────────────────────────────────────────────────
            var sep = new Panel
            {
                Size = new Size(300, 1),
                BackColor = Color.FromArgb(48, 54, 61),
                Location = new Point(40, 158)
            };
            card.Controls.Add(sep);

            // ── Campo Usuario ──────────────────────────────────────────────
            var lblUsuario = new Label
            {
                Text = "USUARIO",
                Font = new Font("Segoe UI", 8, FontStyle.Bold),
                ForeColor = Color.FromArgb(139, 148, 158),
                AutoSize = true,
                Location = new Point(40, 178),
                BackColor = Color.Transparent
            };
            card.Controls.Add(lblUsuario);

            txtUsuario = CrearTextBox("Introduce tu usuario", new Point(40, 198), false);
            card.Controls.Add(txtUsuario);

            // ── Campo Contraseña ───────────────────────────────────────────
            var lblPass = new Label
            {
                Text = "CONTRASEÑA",
                Font = new Font("Segoe UI", 8, FontStyle.Bold),
                ForeColor = Color.FromArgb(139, 148, 158),
                AutoSize = true,
                Location = new Point(40, 258),
                BackColor = Color.Transparent
            };
            card.Controls.Add(lblPass);

            txtPassword = CrearTextBox("Introduce tu contraseña", new Point(40, 278), true);
            card.Controls.Add(txtPassword);

            // ── Label error ────────────────────────────────────────────────
            lblError = new Label
            {
                Text = "",
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = Color.FromArgb(247, 129, 102),
                AutoSize = false,
                Size = new Size(300, 20),
                Location = new Point(40, 324),
                BackColor = Color.Transparent
            };
            card.Controls.Add(lblError);

            // ── Botón Login ────────────────────────────────────────────────
            btnLogin = new Button
            {
                Text = "INICIAR SESIÓN",
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.FromArgb(47, 129, 247),
                FlatStyle = FlatStyle.Flat,
                Size = new Size(300, 44),
                Location = new Point(40, 348),
                Cursor = Cursors.Hand
            };
            btnLogin.FlatAppearance.BorderSize = 0;
            btnLogin.MouseEnter += (s, e) => btnLogin.BackColor = Color.FromArgb(31, 111, 235);
            btnLogin.MouseLeave += (s, e) => btnLogin.BackColor = Color.FromArgb(47, 129, 247);
            btnLogin.Click += btnLogin_Click;
            // Permitir Enter para hacer login
            this.AcceptButton = btnLogin;
            card.Controls.Add(btnLogin);

            // ── Link Registro ──────────────────────────────────────────────
            lnkRegistro = new LinkLabel
            {
                Text = "¿No tienes cuenta? Regístrate",
                Font = new Font("Segoe UI", 9),
                LinkColor = Color.FromArgb(47, 129, 247),
                ActiveLinkColor = Color.FromArgb(31, 111, 235),
                VisitedLinkColor = Color.FromArgb(47, 129, 247),
                AutoSize = false,
                Size = new Size(300, 22),
                Location = new Point(40, 400),
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleCenter
            };
            lnkRegistro.LinkClicked += lnkRegistro_Click;
            card.Controls.Add(lnkRegistro);

            // ── Versión ────────────────────────────────────────────────────
            var lblVersion = new Label
            {
                Text = "v3.0  •  Grupo ATC",
                Font = new Font("Segoe UI", 8),
                ForeColor = Color.FromArgb(48, 54, 61),
                AutoSize = true,
                Location = new Point(0, 540),
                BackColor = Color.Transparent
            };
            Controls.Add(lblVersion);
        }

        private TextBox CrearTextBox(string placeholder, Point loc, bool esPassword)
        {
            var txt = new TextBox
            {
                Font = new Font("Segoe UI", 11),
                BackColor = Color.FromArgb(13, 17, 23),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Size = new Size(300, 34),
                Location = loc,
                PlaceholderText = placeholder
            };
            if (esPassword) txt.UseSystemPasswordChar = true;
            return txt;
        }

        // ── Eventos ────────────────────────────────────────────────────────
        private void login_Load(object sender, EventArgs e)
        {
            try { db.Iniciar(); }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Error de base de datos",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnLogin_Click(object sender, EventArgs e)
        {
            lblError.Text = "";
            string usuario = txtUsuario.Text.Trim();
            string contrasena = txtPassword.Text.Trim();

            if (string.IsNullOrEmpty(usuario) || string.IsNullOrEmpty(contrasena))
            {
                lblError.Text = "⚠ Completa usuario y contraseña.";
                return;
            }

            if (db.IniciarSesion(usuario, contrasena))
            {
                var principal = new Principal();
                principal.Show();
                this.Hide();
                principal.FormClosed += (s2, e2) => 
                {
                    if (principal.CerrarSesionFlag)
                    {
                        this.Show();
                        txtPassword.Clear();
                    }
                    else
                    {
                        this.Close();
                    }
                };
            }
            else
            {
                lblError.Text = "⚠ Usuario o contraseña incorrectos.";
                txtPassword.Clear();
            }
        }

        private void lnkRegistro_Click(object sender, LinkLabelLinkClickedEventArgs e)
        {
            MostrarRegistro();
        }

        private void MostrarRegistro()
        {
            using var dlg = new RegistroForm(db);
            dlg.ShowDialog(this);
        }

        private void login_FormClosing(object sender, FormClosingEventArgs e)
        {
            db.Cerrar();
        }
    }
}
