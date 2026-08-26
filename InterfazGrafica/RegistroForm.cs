using System;
using System.Drawing;
using System.Windows.Forms;

namespace InterfazGrafica
{
    /// <summary>
    /// Diálogo compacto de creación de cuenta, accesible desde el link del login.
    /// </summary>
    internal class RegistroForm : Form
    {
        private readonly BaseDeDatos _db;
        private TextBox txtUsuario;
        private TextBox txtPassword;
        private TextBox txtPasswordConfirm;
        private Button btnCrear;
        private Label lblError;

        public RegistroForm(BaseDeDatos db)
        {
            _db = db;
            ConstruirUI();
        }

        private void ConstruirUI()
        {
            Text = "Crear cuenta";
            AutoScaleMode = AutoScaleMode.None;
            ClientSize = new Size(400, 380);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.FromArgb(13, 17, 23);

            // ── Tarjeta ────────────────────────────────────────────────────
            var card = new Panel
            {
                Size = new Size(340, 320),
                BackColor = Color.FromArgb(22, 27, 34),
                Location = new Point(30, 30)
            };
            Controls.Add(card);

            // Título
            var lblTitulo = new Label
            {
                Text = "✈  Crear nueva cuenta",
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = false,
                Size = new Size(340, 40),
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(0, 16),
                BackColor = Color.Transparent
            };
            card.Controls.Add(lblTitulo);

            // Campos
            card.Controls.Add(CrearLabel("USUARIO", new Point(30, 68)));
            txtUsuario = CrearCampo("Nombre de usuario", new Point(30, 88), false);
            card.Controls.Add(txtUsuario);

            card.Controls.Add(CrearLabel("CONTRASEÑA", new Point(30, 134)));
            txtPassword = CrearCampo("Contraseña", new Point(30, 154), true);
            card.Controls.Add(txtPassword);

            card.Controls.Add(CrearLabel("CONFIRMAR CONTRASEÑA", new Point(30, 200)));
            txtPasswordConfirm = CrearCampo("Repite la contraseña", new Point(30, 220), true);
            card.Controls.Add(txtPasswordConfirm);

            // Error
            lblError = new Label
            {
                Text = "",
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = Color.FromArgb(247, 129, 102),
                AutoSize = false,
                Size = new Size(280, 18),
                Location = new Point(30, 260),
                BackColor = Color.Transparent
            };
            card.Controls.Add(lblError);

            // Botón
            btnCrear = new Button
            {
                Text = "CREAR CUENTA",
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.FromArgb(47, 129, 247),
                FlatStyle = FlatStyle.Flat,
                Size = new Size(280, 40),
                Location = new Point(30, 272),
                Cursor = Cursors.Hand
            };
            btnCrear.FlatAppearance.BorderSize = 0;
            btnCrear.MouseEnter += (s, e) => btnCrear.BackColor = Color.FromArgb(31, 111, 235);
            btnCrear.MouseLeave += (s, e) => btnCrear.BackColor = Color.FromArgb(47, 129, 247);
            btnCrear.Click += btnCrear_Click;
            AcceptButton = btnCrear;
            card.Controls.Add(btnCrear);
        }

        private Label CrearLabel(string texto, Point loc)
            => new Label
            {
                Text = texto,
                Font = new Font("Segoe UI", 8, FontStyle.Bold),
                ForeColor = Color.FromArgb(139, 148, 158),
                AutoSize = true,
                Location = loc,
                BackColor = Color.Transparent
            };

        private TextBox CrearCampo(string placeholder, Point loc, bool esPassword)
        {
            var t = new TextBox
            {
                Font = new Font("Segoe UI", 10),
                BackColor = Color.FromArgb(13, 17, 23),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Size = new Size(280, 30),
                Location = loc,
                PlaceholderText = placeholder
            };
            if (esPassword) t.UseSystemPasswordChar = true;
            return t;
        }

        private void btnCrear_Click(object sender, EventArgs e)
        {
            lblError.Text = "";
            string usuario = txtUsuario.Text.Trim();
            string pass = txtPassword.Text.Trim();
            string confirm = txtPasswordConfirm.Text.Trim();

            if (string.IsNullOrEmpty(usuario) || string.IsNullOrEmpty(pass))
            { lblError.Text = "⚠ Rellena todos los campos."; return; }

            if (pass != confirm)
            { lblError.Text = "⚠ Las contraseñas no coinciden."; return; }

            if (_db.CrearUsuario(usuario, pass))
            {
                MessageBox.Show("✅ Cuenta creada correctamente.\nYa puedes iniciar sesión.",
                    "Cuenta creada", MessageBoxButtons.OK, MessageBoxIcon.Information);
                Close();
            }
            else
            {
                lblError.Text = "⚠ El usuario ya existe o hubo un error.";
            }
        }
    }
}
