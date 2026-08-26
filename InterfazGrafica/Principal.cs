using FlightLib;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace InterfazGrafica
{
    public partial class Principal : Form
    {
        public bool CerrarSesionFlag { get; private set; } = false;

        // ── Estado de la simulación ────────────────────────────────────────
        private FlightPlanlist listaVuelos = new FlightPlanlist();
        private int ciclo = 1;
        private float distanciaSeguridad = 50f;

        // ── Controles UI ───────────────────────────────────────────────────
        private Panel sidebar;
        private Panel contenido;
        private Label lblVuelosCard;
        private Label lblCicloCard;
        private Label lblDistCard;

        // ── Paleta de colores ──────────────────────────────────────────────
        static readonly Color C_BG        = Color.FromArgb(13, 17, 23);
        static readonly Color C_SIDEBAR    = Color.FromArgb(22, 27, 34);
        static readonly Color C_ACENTO     = Color.FromArgb(47, 129, 247);
        static readonly Color C_ACENTO2    = Color.FromArgb(31, 111, 235);
        static readonly Color C_BORDER     = Color.FromArgb(48, 54, 61);
        static readonly Color C_TEXT_DIM   = Color.FromArgb(139, 148, 158);
        static readonly Color C_SUCCESS    = Color.FromArgb(46, 160, 67);
        static readonly Color C_WARN       = Color.FromArgb(210, 153, 34);

        public Principal()
        {
            InitializeComponent();
            ConstruirUI();
        }

        // ── Construcción UI ────────────────────────────────────────────────
        private void ConstruirUI()
        {
            BackColor = C_BG;

            // ── SIDEBAR izquierdo ──────────────────────────────────────────
            sidebar = new Panel
            {
                Dock = DockStyle.Left,
                Width = 240,
                BackColor = C_SIDEBAR
            };
            // Línea separadora derecha del sidebar
            sidebar.Paint += (s, e) =>
            {
                using var pen = new Pen(C_BORDER, 1);
                e.Graphics.DrawLine(pen, sidebar.Width - 1, 0, sidebar.Width - 1, sidebar.Height);
            };
            Controls.Add(sidebar);

            // Logo / Título
            var pnlLogo = new Panel
            {
                Size = new Size(240, 90),
                Location = new Point(0, 0),
                BackColor = Color.Transparent
            };
            sidebar.Controls.Add(pnlLogo);

            var lblIcon = new Label
            {
                Text = "✈",
                Font = new Font("Segoe UI", 26),
                ForeColor = C_ACENTO,
                AutoSize = false,
                Size = new Size(50, 50),
                Location = new Point(20, 20),
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleCenter
            };
            pnlLogo.Controls.Add(lblIcon);

            var lblAppName = new Label
            {
                Text = "ATC\nSimulator",
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = false,
                Size = new Size(145, 50),
                Location = new Point(70, 20),
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleLeft
            };
            pnlLogo.Controls.Add(lblAppName);

            // Separador
            sidebar.Controls.Add(Separador(90));

            // Sección NAVEGACIÓN
            sidebar.Controls.Add(SideLabel("NAVEGACIÓN", 104));

            int yBtn = 128;
            sidebar.Controls.Add(SideBtn("⚙  Parámetros",       yBtn,      fijarParametros_Click));     yBtn += 54;
            sidebar.Controls.Add(SideBtn("✈  Nuevo Vuelo",       yBtn,      datosDeVuelo_Click));         yBtn += 54;
            sidebar.Controls.Add(SideBtn("🌍  Espacio Aéreo",    yBtn,      espacioAereo_Click));         yBtn += 54;
            sidebar.Controls.Add(SideBtn("📂  Cargar Fichero",   yBtn,      cargarFichero_Click));        yBtn += 54;

            sidebar.Controls.Add(Separador(yBtn + 10));

            // Sección INFO
            sidebar.Controls.Add(SideLabel("ESTADO", yBtn + 26));
            var lblVuelosTag = SideInfoTag("Vuelos cargados", yBtn + 50); sidebar.Controls.Add(lblVuelosTag);
            lblVuelosCard = SideInfoVal("0", yBtn + 68, C_WARN);         sidebar.Controls.Add(lblVuelosCard);
            var lblCicloTag = SideInfoTag("Ciclo (min)", yBtn + 96);     sidebar.Controls.Add(lblCicloTag);
            lblCicloCard = SideInfoVal("1", yBtn + 114, C_TEXT_DIM);     sidebar.Controls.Add(lblCicloCard);
            var lblDistTag = SideInfoTag("Dist. seguridad (km)", yBtn + 142); sidebar.Controls.Add(lblDistTag);
            lblDistCard = SideInfoVal("50", yBtn + 160, C_TEXT_DIM);     sidebar.Controls.Add(lblDistCard);

            // Botón Cerrar Sesión (abajo)
            var btnCerrar = new Button
            {
                Text = "🚪  Cerrar Sesión",
                Font = new Font("Segoe UI", 10),
                ForeColor = Color.FromArgb(247, 129, 102),
                BackColor = Color.FromArgb(48, 22, 22),
                FlatStyle = FlatStyle.Flat,
                Size = new Size(200, 40),
                Location = new Point(20, 590),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left,
                Cursor = Cursors.Hand
            };
            btnCerrar.FlatAppearance.BorderSize = 0;
            btnCerrar.MouseEnter += (s, e) => btnCerrar.BackColor = Color.FromArgb(80, 30, 30);
            btnCerrar.MouseLeave += (s, e) => btnCerrar.BackColor = Color.FromArgb(48, 22, 22);
            btnCerrar.Click += (s, e) => { CerrarSesionFlag = true; Close(); };
            sidebar.Controls.Add(btnCerrar);

            // ── PANEL DE CONTENIDO derecho ────────────────────────────────
            contenido = new Panel
            {
                Location = new Point(240, 0),
                Size = new Size(ClientSize.Width - 240, ClientSize.Height),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                BackColor = C_BG,
                Padding = new Padding(40)
            };
            Controls.Add(contenido);
            ConstruirContenido();
        }

        private void ConstruirContenido()
        {
            contenido.Controls.Clear();

            // ── Cabecera ───────────────────────────────────────────────────
            var lblBienvenida = new Label
            {
                Text = "Panel de Control",
                Font = new Font("Segoe UI", 22, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = true,
                Location = new Point(40, 40),
                BackColor = Color.Transparent
            };
            contenido.Controls.Add(lblBienvenida);

            var lblDesc = new Label
            {
                Text = "Gestiona los vuelos y accede al espacio aéreo 3D desde el menú lateral.",
                Font = new Font("Segoe UI", 10),
                ForeColor = C_TEXT_DIM,
                AutoSize = true,
                Location = new Point(40, 78),
                BackColor = Color.Transparent
            };
            contenido.Controls.Add(lblDesc);

            // ── Separador ──────────────────────────────────────────────────
            var sep = new Panel
            {
                Size = new Size(800, 1),
                BackColor = C_BORDER,
                Location = new Point(40, 110)
            };
            contenido.Controls.Add(sep);

            // ── Lista de instrucciones ─────────────────────────────────────
            int xItem = 40, yItem = 130, h = 80;

            contenido.Controls.Add(InstrCard(
                "1", "⚙", "1. Fija los Parámetros",
                "Define el ciclo de simulación y la distancia de seguridad.",
                xItem, yItem, 600, h));

            contenido.Controls.Add(InstrCard(
                "2", "✈", "2. Añade Vuelos",
                "Crea planes de vuelo o carga un fichero automático (.txt).",
                xItem, yItem + h, 600, h));

            contenido.Controls.Add(InstrCard(
                "3", "🌍", "3. Abre el Espacio Aéreo",
                "Lanza el visor interactivo 3D para monitorizar y resolver conflictos.",
                xItem, yItem + h * 2, 600, h));

            // ── Tips ──────────────────────────────────────────────────────
            var tip = new Label
            {
                Text = "💡  Usa el menú lateral izquierdo para navegar por las distintas opciones.",
                Font = new Font("Segoe UI", 10, FontStyle.Italic),
                ForeColor = C_TEXT_DIM,
                AutoSize = true,
                Location = new Point(40, yItem + h * 3 + 10),
                BackColor = Color.Transparent
            };
            contenido.Controls.Add(tip);
        }

        // ── Helpers de construcción ────────────────────────────────────────
        private Panel Separador(int y)
            => new Panel { Size = new Size(200, 1), Location = new Point(20, y), BackColor = C_BORDER };

        private Label SideLabel(string texto, int y)
            => new Label
            {
                Text = texto,
                Font = new Font("Segoe UI", 8, FontStyle.Bold),
                ForeColor = C_TEXT_DIM,
                AutoSize = true,
                Location = new Point(20, y),
                BackColor = Color.Transparent
            };

        private Button SideBtn(string texto, int y, EventHandler click)
        {
            var btn = new Button
            {
                Text = texto,
                Font = new Font("Segoe UI", 10),
                ForeColor = Color.White,
                BackColor = Color.Transparent,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(200, 44),
                Location = new Point(20, y),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(8, 0, 0, 0),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(33, 41, 54);
            btn.Click += click;
            return btn;
        }

        private Label SideInfoTag(string texto, int y)
            => new Label
            {
                Text = texto,
                Font = new Font("Segoe UI", 8),
                ForeColor = C_TEXT_DIM,
                AutoSize = true,
                Location = new Point(20, y),
                BackColor = Color.Transparent
            };

        private Label SideInfoVal(string valor, int y, Color col)
            => new Label
            {
                Text = valor,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                ForeColor = col,
                AutoSize = true,
                Location = new Point(20, y),
                BackColor = Color.Transparent
            };

        private Panel InstrCard(string num, string icon, string titulo, string desc, int x, int y, int w, int h)
        {
            var card = new Panel
            {
                Size = new Size(w, h),
                Location = new Point(x, y),
                BackColor = Color.Transparent,
                Cursor = Cursors.Default
            };

            card.Controls.Add(new Label
            {
                Text = icon,
                Font = new Font("Segoe UI", 24),
                ForeColor = C_ACENTO,
                AutoSize = false,
                Size = new Size(54, 54),
                Location = new Point(0, 0),
                TextAlign = ContentAlignment.TopLeft,
                BackColor = Color.Transparent
            });
            card.Controls.Add(new Label
            {
                Text = titulo,
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = true,
                Location = new Point(54, 6),
                BackColor = Color.Transparent
            });
            card.Controls.Add(new Label
            {
                Text = desc,
                Font = new Font("Segoe UI", 9.5f),
                ForeColor = C_TEXT_DIM,
                AutoSize = false,
                Size = new Size(w - 54, 60),
                Location = new Point(54, 32),
                TextAlign = ContentAlignment.TopLeft,
                BackColor = Color.Transparent
            });
            return card;
        }

        private void ActualizarCards()
        {
            if (lblVuelosCard == null) return;
            lblVuelosCard.Text = listaVuelos.Count.ToString();
            lblVuelosCard.ForeColor = listaVuelos.Count > 0 ? C_SUCCESS : C_WARN;
            lblCicloCard.Text = ciclo.ToString();
            lblDistCard.Text = distanciaSeguridad.ToString("F0");
        }

        // ── Eventos de carga ───────────────────────────────────────────────
        private void Principal_Load(object sender, EventArgs e) { }

        // ── Handlers de los botones del sidebar ───────────────────────────
        private void fijarParametros_Click(object sender, EventArgs e)
        {
            using var f = new Parametros();
            if (f.ShowDialog() == DialogResult.OK)
            {
                ciclo = f.getCiclo();
                distanciaSeguridad = f.getDistanciametros();
                ActualizarCards();
            }
        }

        private void datosDeVuelo_Click(object sender, EventArgs e)
        {
            using var dlg = new PlanesDeVuelo();
            if (dlg.ShowDialog() == DialogResult.OK)
            {
                bool added = false;
                if (dlg.VuelosMultiples != null && dlg.VuelosMultiples.Count > 0)
                {
                    listaVuelos = new FlightPlanlist(); // Reset para tests
                    foreach (var v in dlg.VuelosMultiples)
                        listaVuelos.AddFlightPlan(v);
                    added = true;
                }
                else if (dlg.VueloResultado != null)
                {
                    int res = listaVuelos.AddFlightPlan(dlg.VueloResultado);
                    if (res == 0) added = true;
                    else MessageBox.Show("No se pudo añadir el vuelo (lista llena).", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }

                if (added)
                {
                    ActualizarCards();
                    MostrarToast("✈  Vuelo(s) añadidos correctamente");
                }
            }
        } 

        private void espacioAereo_Click(object sender, EventArgs e)
        {
            if (listaVuelos.Count == 0)
            {
                MessageBox.Show("Añade al menos un vuelo antes de abrir el espacio aéreo.",
                    "Sin vuelos", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            var ea = new EspacioAereo(listaVuelos, ciclo, distanciaSeguridad);
            ea.ShowDialog();
        }

        private void cargarFichero_Click(object sender, EventArgs e)
        {
            using var ofd = new OpenFileDialog
            {
                Filter = "Fichero de vuelo|*.txt;*.csv",
                Title = "Cargar fichero de vuelo"
            };
            if (ofd.ShowDialog() != DialogResult.OK) return;

            try
            {
                string[] ls = System.IO.File.ReadAllLines(ofd.FileName);
                if (ls.Length > 0 && ls[0].Contains(";")) 
                {
                    var nueva = new FlightPlanlist();
                    int res = nueva.Load(ofd.FileName);

                    if (res == 0 && nueva.Count > 0)
                    {
                        listaVuelos = nueva;
                        ActualizarCards();
                        MostrarToast($"📂  {listaVuelos.Count} vuelo(s) cargados correctamente");

                        var ea = new EspacioAereo(listaVuelos, ciclo, distanciaSeguridad);
                        ea.ShowDialog();
                    }
                    else
                        MessageBox.Show("El fichero no contiene vuelos válidos o está vacío.",
                            "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                else if (ls.Length > 0)
                {
                    int idx = 0;
                    var inv = System.Globalization.CultureInfo.InvariantCulture;
                    string S() => ls[idx++].Trim();
                    double N() => double.Parse(S().Replace(',', '.'), inv);

                    ciclo = (int)N();
                    distanciaSeguridad = (float)N();
                    int n = (int)N();

                    var nueva = new FlightPlanlist();
                    for (int i = 0; i < n; i++)
                    {
                        string rawId = S();
                        string id = rawId;
                        string compName = "Unknown";
                        if (rawId.Contains(";"))
                        {
                            var parts = rawId.Split(';');
                            id = parts[0].Trim();
                            compName = parts[1].Trim();
                        }
                        double cLat = N();
                        double cLon = N();
                        double fLat = N();
                        double fLon = N();
                        double vel = N();
                        int fl = (int)N();
                        nueva.AddFlightPlan(new FlightPlan(id, cLat, cLon, fLat, fLon, vel, fl, compName));
                    }
                    
                    listaVuelos = nueva;
                    ActualizarCards();
                    MostrarToast($"📂  {listaVuelos.Count} vuelo(s) cargados correctamente");

                    var ea = new EspacioAereo(listaVuelos, ciclo, distanciaSeguridad);
                    ea.ShowDialog();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al cargar: " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ── Toast informativo ──────────────────────────────────────────────
        private void MostrarToast(string mensaje)
        {
            var toast = new Label
            {
                Text = mensaje,
                Font = new Font("Segoe UI", 9.5f),
                ForeColor = Color.White,
                BackColor = Color.FromArgb(47, 129, 247),
                AutoSize = false,
                Size = new Size(500, 36),
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(40, contenido.Height - 60),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left,
                Padding = new Padding(10, 0, 0, 0)
            };
            contenido.Controls.Add(toast);
            toast.BringToFront();

            var timer = new System.Windows.Forms.Timer { Interval = 3000 };
            timer.Tick += (s, e2) =>
            {
                contenido.Controls.Remove(toast);
                toast.Dispose();
                timer.Stop();
                timer.Dispose();
            };
            timer.Start();
        }
    }
}
