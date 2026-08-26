using FlightLib;
using HelixToolkit.Wpf;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using System.Windows.Forms.Integration;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using System.Speech.Recognition;

namespace InterfazGrafica
{
    /// <summary>
    /// Formulario principal de simulación simplificado.
    /// Contiene únicamente el espacio aéreo 3D y el panel de controles.
    /// </summary>
    public partial class EspacioAereo : Form
    {
        // ── Datos de simulación ────────────────────────────────────────
        private FlightPlanlist listaVuelos;
        private int ciclo;
        private float distanciaSeguridad; // km
        // La distancia efectiva de colisión toma en cuenta el tamaño físico del modelo 3D (aprox 12 unidades)
        private float DistanciaColisionEfectiva => Math.Max(distanciaSeguridad, (float)(12.0 * (6371.0 / RADIO_TIERRA)));
        private bool hayConflicto = false;
        

        private bool[] avionesEnPeligro = new bool[MAX_VUELOS];

        // ── Timers ─────────────────────────────────────────────────────
        private System.Windows.Forms.Timer simulacionTimer;
        private System.Windows.Forms.Timer animacion3DTimer;

        // ── Historial Undo ─────────────────────────────────────────────
        private Stack<SnapshotList> undoStack = new Stack<SnapshotList>();

        private struct SnapshotList
        {
            public Position[] Posiciones;
            public double[] Velocidades;
            public SnapshotList(FlightPlanlist lista)
            {
                int n = lista.Count;
                Posiciones = new Position[n];
                Velocidades = new double[n];
                for (int i = 0; i < n; i++)
                {
                    var fp = lista.GetFlightPlan(i);
                    var p = fp.GetCurrentPosition();
                    Posiciones[i] = new Position(p.GetLatitud(), p.GetLongitud(), p.GetFlightLevel());
                    Velocidades[i] = fp.GetVelocidad();
                }
            }
        }

        // ── Componentes 3D ─────────────────────────────────────────────
        private const double RADIO_TIERRA = 200.0;
        private ElementHost host3D;
        private HelixViewport3D viewport3D;
        private PerspectiveCamera camaraReal;
        
        private System.Windows.Controls.Grid gridWPF;
        private System.Windows.Controls.Canvas canvasWPF;
        private System.Windows.Controls.TextBlock lblTooltipWPF;
        
        private Button btnVoz;
        private Label lblVozInfo;
        private SpeechRecognitionEngine recognizer;
        
        private string vozPendingFlightId = "";
        private string vozPendingType = "";
        private double vozPendingSpeed = 0;
        private Aeropuerto vozPendingDestino = null;
        private Panel panelConfirmacionVoz;
        
        private AeropuertosData aeroData;
        private System.Collections.Generic.Dictionary<string, Aeropuerto> dictCiudades = new System.Collections.Generic.Dictionary<string, Aeropuerto>(StringComparer.OrdinalIgnoreCase);
        private Label lblConfirmacionVoz;

        // Variables de estado de Ingeniería (Estilo CAD / SolidWorks)
        private System.Drawing.Point posicionInicialRaton;
        private bool estaBottonCentralPresionado = false;

        // Ángulos iniciales apuntando a Europa (Z-Up)
        private double anguloHorizontal = 3.316; // Europa (Lon 10 -> offset +180)
        private double anguloVertical = 0.785;   // Europa (Lat 45 -> 45º desde Polo N)
        private double distanciaCamara = 600.0; // Distancia desde el origen (0,0,0)

        // Variables destino para suavizado (Damping / Lerp)
        private double targetAnguloHorizontal = 3.316;
        private double targetAnguloVertical = 0.785;
        private double targetDistanciaCamara = 600.0;


        // Hasta MAX_VUELOS aviones en escena
        private const int MAX_VUELOS = 20;
        private ModelVisual3D[] aviones3D = new ModelVisual3D[MAX_VUELOS];
        private SphereVisual3D[] esferas3D = new SphereVisual3D[MAX_VUELOS];
        private LinesVisual3D[] rutas3D = new LinesVisual3D[MAX_VUELOS];

        private Model3DGroup? modeloAvion1;
        private Model3DGroup? modeloAvion2;
        private Model3DGroup? modeloAvion3;
        private Model3D? modeloCompartidoPersonalizado = null;

        private string modeloActualName = "POR DEFECTO";

        private HashSet<string> avionesEstrellados = new HashSet<string>();
        
        private class Explosion3D
        {
            public SphereVisual3D Visual { get; set; }
            public DiffuseMaterial Material { get; set; }
            public double Edad { get; set; } // 0 a 1
        }
        private List<Explosion3D> explosionesActivas = new List<Explosion3D>();

        private void RecargarModeloPersonalizado()
        {
            if (modeloActualName == "POR DEFECTO")
            {
                modeloCompartidoPersonalizado = null;
            }
            else
            {
                string path = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Modelos", modeloActualName + ".obj");
                try
                {
                    var importer = new HelixToolkit.Wpf.ModelImporter();
                    var loadedModel = importer.Load(path);

                    // Auto-escalado y centrado
                    var bounds = loadedModel.Bounds;
                    double maxDim = Math.Max(bounds.SizeX, Math.Max(bounds.SizeY, bounds.SizeZ));
                    if (maxDim > 0)
                    {
                        double targetSize = 15.0; // Todos los modelos medirán ~15 unidades de máximo
                        if (modeloActualName != null && modeloActualName.Equals("UFO", StringComparison.OrdinalIgnoreCase))
                            targetSize = 8.0; // Hacer el UFO más pequeño

                        double scale = targetSize / maxDim;
                        
                        var tg = new Transform3DGroup();
                        // 1. Centrar el modelo en el origen
                        tg.Children.Add(new TranslateTransform3D(
                            -bounds.X - bounds.SizeX / 2.0, 
                            -bounds.Y - bounds.SizeY / 2.0, 
                            -bounds.Z - bounds.SizeZ / 2.0));
                        // 2. Escalar al tamaño estándar
                        tg.Children.Add(new ScaleTransform3D(scale, scale, scale));
                        
                        // 3. Rotar según el modelo para orientarlo correctamente (Conversión de ejes)
                        double rotX = 0.0;
                        double rotY = 0.0;
                        string nombreModelo = modeloActualName;
                        
                        if (nombreModelo.Equals("Misil", StringComparison.OrdinalIgnoreCase))
                        {
                            rotX = 0.0;
                            rotY = 180.0;
                        }
                        else if (nombreModelo.Equals("eagle", StringComparison.OrdinalIgnoreCase) || 
                                 nombreModelo.Equals("UFO", StringComparison.OrdinalIgnoreCase))
                        {
                            // El águila vuela de lado con 90 grados, lo que significa que el archivo original
                            // ya estaba bien orientado hacia el frente. Dejamos ambos en 0.
                            rotX = 0.0;
                            rotY = 0.0;
                        }
                        else if (nombreModelo.Equals("comercial", StringComparison.OrdinalIgnoreCase))
                        {
                            rotX = -90.0;
                            rotY = 90.0;
                        }
                        else
                        {
                            // B-2
                            rotX = -90.0;
                            rotY = 180.0;
                        }

                        if (rotX != 0) tg.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(1, 0, 0), rotX)));
                        if (rotY != 0) tg.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0, 1, 0), rotY)));
                        
                        loadedModel.Transform = tg;
                    }
                    modeloCompartidoPersonalizado = loadedModel;
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error cargando modelo 3D: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    modeloActualName = "POR DEFECTO";
                    return;
                }
            }

            // Aplicar el nuevo modelo a todos los aviones instanciados
            for (int i = 0; i < MAX_VUELOS; i++)
            {
                if (aviones3D[i] != null)
                {
                    if (modeloCompartidoPersonalizado != null)
                    {
                        aviones3D[i].Content = modeloCompartidoPersonalizado; // Compartido por todos
                    }
                    else
                    {
                        var original = (i % 3 == 0) ? modeloAvion1 : (i % 3 == 1) ? modeloAvion2 : modeloAvion3;
                        aviones3D[i].Content = original?.Clone();
                    }
                }
            }
        }

        // ── Componentes UI Controles ───────────────────────────────────
        private Panel panelControles;
        private FlowLayoutPanel flujoControles;
        private Label lblEstado;

        // ── Constructor ────────────────────────────────────────────────
        public EspacioAereo(FlightPlanlist lista, int ciclo, float distanciaSeguridad)
        {
            InitializeComponent();

            this.listaVuelos = lista;
            this.ciclo = ciclo;
            this.distanciaSeguridad = distanciaSeguridad;

            // Aseguramos que el estado del formulario sea Maximized desde el inicio
            this.WindowState = FormWindowState.Maximized;

            string jsonPath = "";
            string currentDir = AppDomain.CurrentDomain.BaseDirectory;
            while (currentDir != null)
            {
                string potentialPath = System.IO.Path.Combine(currentDir, "files", "aeropuertos.json");
                if (System.IO.File.Exists(potentialPath)) { jsonPath = potentialPath; break; }
                currentDir = System.IO.Directory.GetParent(currentDir)?.FullName;
            }
            if (!string.IsNullOrEmpty(jsonPath) && System.IO.File.Exists(jsonPath))
            {
                string jsonString = System.IO.File.ReadAllText(jsonPath);
                aeroData = System.Text.Json.JsonSerializer.Deserialize<AeropuertosData>(jsonString);
                if (aeroData != null && aeroData.aeropuertos != null)
                {
                    foreach (var a in aeroData.aeropuertos)
                    {
                        string ciudad = a.nombre.Split('-')[0].Trim();
                        dictCiudades[ciudad] = a;
                    }
                }
            }

            ConstruirUI();
            InicializarEntorno3D();
            DibujarTierra();
            CargarModelosAviones();
            InicializarAviones3D();
            DibujarRutas3D();
            InicializarTimers();
        }

        // ── Construcción de la UI (Solo 2 Partes) ──────────────────────
        private void ConstruirUI()
        {
            BackColor = System.Drawing.Color.FromArgb(13, 17, 23);

            panelControles = new Panel
            {
                Dock = DockStyle.Right,
                Width = 340,
                BackColor = System.Drawing.Color.FromArgb(22, 27, 34),
                Padding = new Padding(15)
            };
            Controls.Add(panelControles);

            flujoControles = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                BackColor = System.Drawing.Color.Transparent,
                Padding = new Padding(0)
            };
            panelControles.Controls.Add(flujoControles);

            var lblTitulo = new Label
            {
                Text = "ESPACIO AÉREO",
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                ForeColor = System.Drawing.Color.White,
                AutoSize = true,
                Margin = new Padding(0, 5, 0, 10)
            };
            flujoControles.Controls.Add(lblTitulo);

            lblEstado = new Label
            {
                Text = "Simulación lista",
                Width = 310,
                Height = 30,
                ForeColor = System.Drawing.Color.LightGreen,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Margin = new Padding(0, 0, 0, 10),
                TextAlign = ContentAlignment.MiddleLeft
            };
            flujoControles.Controls.Add(lblEstado);

            Button Btn(string texto, EventHandler ev, bool esPrimario = false)
            {
                var b = new Button
                {
                    Text = texto,
                    Width = 300,
                    Height = 40,
                    Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                    BackColor = esPrimario ? System.Drawing.Color.FromArgb(47, 129, 247) : System.Drawing.Color.FromArgb(33, 38, 45),
                    ForeColor = System.Drawing.Color.White,
                    FlatStyle = FlatStyle.Flat,
                    Margin = new Padding(0, 0, 0, 8),
                    TextAlign = ContentAlignment.MiddleLeft,
                    Padding = new Padding(10, 0, 0, 0),
                    Cursor = System.Windows.Forms.Cursors.Hand
                };
                b.FlatAppearance.BorderSize = 1;
                b.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(48, 54, 61);
                if (esPrimario) b.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(47, 129, 247);
                
                b.MouseEnter += (s, e) => b.BackColor = esPrimario ? System.Drawing.Color.FromArgb(31, 111, 235) : System.Drawing.Color.FromArgb(48, 54, 61);
                b.MouseLeave += (s, e) => b.BackColor = esPrimario ? System.Drawing.Color.FromArgb(47, 129, 247) : System.Drawing.Color.FromArgb(33, 38, 45);
                b.Click += ev;
                return b;
            }

            void AddSeccion(string titulo)
            {
                flujoControles.Controls.Add(new Label
                {
                    Text = titulo.ToUpper(),
                    Font = new Font("Segoe UI", 8, FontStyle.Bold),
                    ForeColor = System.Drawing.Color.FromArgb(139, 148, 158),
                    AutoSize = true,
                    Margin = new Padding(0, 15, 0, 8)
                });
            }

            AddSeccion("Control por Voz");
            btnVoz = Btn("HABLAR CON LOS PILOTOS", null, false);
            btnVoz.MouseDown += BtnVoz_MouseDown;
            btnVoz.MouseUp += BtnVoz_MouseUp;
            flujoControles.Controls.Add(btnVoz);

            lblVozInfo = new Label
            {
                Text = "Mantén pulsado para hablar.\nEj: \"Vuelo [ID] cambiar velocidad a [Número]\"\nEj: \"Vuelo [ID] cambiar rumbo a [Ciudad]\"",
                ForeColor = System.Drawing.Color.FromArgb(139, 148, 158),
                Font = new Font("Segoe UI", 8),
                AutoSize = true,
                Margin = new Padding(0, 5, 0, 10)
            };
            flujoControles.Controls.Add(lblVozInfo);

            panelConfirmacionVoz = new Panel
            {
                Width = 310,
                Height = 65,
                Visible = false,
                BackColor = System.Drawing.Color.FromArgb(48, 54, 61),
                Margin = new Padding(0, 0, 0, 10),
                Padding = new Padding(5)
            };
            lblConfirmacionVoz = new Label
            {
                Text = "",
                ForeColor = System.Drawing.Color.White,
                Font = new Font("Segoe UI", 8, FontStyle.Bold),
                Dock = DockStyle.Top,
                Height = 25,
                TextAlign = ContentAlignment.MiddleCenter
            };
            panelConfirmacionVoz.Controls.Add(lblConfirmacionVoz);
            
            var btnAceptarVoz = new Button { Text = "Aceptar", Width = 145, Height = 25, Location = new Point(5, 30), BackColor = System.Drawing.Color.FromArgb(35, 134, 54), ForeColor = System.Drawing.Color.White, FlatStyle = FlatStyle.Flat, Cursor = System.Windows.Forms.Cursors.Hand };
            btnAceptarVoz.FlatAppearance.BorderSize = 0;
            btnAceptarVoz.Click += (s, e) => {
                var fp = listaVuelos.GetFlightById(vozPendingFlightId);
                if (fp != null) {
                    if (vozPendingType == "Velocidad")
                    {
                        fp.SetVelocidad(vozPendingSpeed);
                        SetEstado($"Voz: {vozPendingFlightId} vel. a {vozPendingSpeed}", System.Drawing.Color.LightGreen);
                    }
                    else if (vozPendingType == "Rumbo" && vozPendingDestino != null)
                    {
                        fp.CambiarDestino(vozPendingDestino.latitud, vozPendingDestino.longitud);
                        SetEstado($"Voz: {vozPendingFlightId} desviado a {vozPendingDestino.nombre}", System.Drawing.Color.LightGreen);
                        DibujarRutas3D();
                    }
                    ActualizarPeligro();
                }
                panelConfirmacionVoz.Visible = false;
            };
            panelConfirmacionVoz.Controls.Add(btnAceptarVoz);

            var btnRechazarVoz = new Button { Text = "Rechazar", Width = 145, Height = 25, Location = new Point(155, 30), BackColor = System.Drawing.Color.FromArgb(218, 54, 51), ForeColor = System.Drawing.Color.White, FlatStyle = FlatStyle.Flat, Cursor = System.Windows.Forms.Cursors.Hand };
            btnRechazarVoz.FlatAppearance.BorderSize = 0;
            btnRechazarVoz.Click += (s, e) => {
                panelConfirmacionVoz.Visible = false;
                SetEstado("Orden de voz cancelada.", System.Drawing.Color.LightGray);
            };
            panelConfirmacionVoz.Controls.Add(btnRechazarVoz);

            flujoControles.Controls.Add(panelConfirmacionVoz);

            AddSeccion("Modelo 3D");
            var btnCambiarModelo = Btn("CAMBIAR MODELO 3D", (s, e) => 
            {
                using (var selector = new SelectorModelos(modeloActualName))
                {
                    if (selector.ShowDialog() == DialogResult.OK)
                    {
                        modeloActualName = selector.ModeloSeleccionado;
                        RecargarModeloPersonalizado();
                    }
                }
            }, true);
            flujoControles.Controls.Add(btnCambiarModelo);

            AddSeccion("Controles de Vuelo");
            flujoControles.Controls.Add(Btn("Avanzar un Ciclo", btnMoverCiclo_Click, true));
            flujoControles.Controls.Add(Btn("Auto Simulación", btnIniciarAuto_Click));
            flujoControles.Controls.Add(Btn("Detener Simulación", btnDetenerAuto_Click));
            
            AddSeccion("Análisis y Resolución");
            flujoControles.Controls.Add(Btn("Comprobar Conflictos", btnComprobarConflicto_Click));
            flujoControles.Controls.Add(Btn("Cambiar Velocidad", btnCambiarVelocidad_Click));
            flujoControles.Controls.Add(Btn("Deshacer Último Paso", btnUndo_Click));
            flujoControles.Controls.Add(Btn("Reiniciar Todo", btnReset_Click));

            AddSeccion("Gestión de Datos");
            flujoControles.Controls.Add(Btn("Ver Datos de Vuelos", btnMostrarDatos_Click));
            flujoControles.Controls.Add(Btn("Añadir Vuelo", btnAnadirVuelo_Click));
            flujoControles.Controls.Add(Btn("Guardar Fichero", btnGuardar_Click));
            flujoControles.Controls.Add(Btn("Cargar Fichero", btnCargar_Click));


        }



        // ── Configuración e Inicialización 3D ──────────────────────────

        private void InicializarEntorno3D()
        {
            // 1. Contenedor WPF dentro de WinForms
            host3D = new ElementHost { Dock = DockStyle.Fill };
            this.Controls.Add(host3D);

            gridWPF = new System.Windows.Controls.Grid();

            // 2. Viewport de Helix
            viewport3D = new HelixViewport3D();
            viewport3D.Children.Add(new DefaultLights());

            // Desactivar TODA la interacción nativa de Helix:
            // usaremos nuestra propia órbita esférica que siempre gira alrededor de (0,0,0)
            viewport3D.IsRotationEnabled = false;
            viewport3D.IsMoveEnabled     = false;
            viewport3D.IsZoomEnabled     = false;

            // Cámara inicial en coordenadas esféricas (anguloH=0, anguloV=1.2, dist=600)
            camaraReal = new PerspectiveCamera { FieldOfView = 45 };
            viewport3D.Camera = camaraReal;
            ActualizarCamaraEsferica(); // posicionar cámara

            gridWPF.Children.Add(viewport3D);

            canvasWPF = new System.Windows.Controls.Canvas();
            lblTooltipWPF = new System.Windows.Controls.TextBlock
            {
                Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(200, 0, 0, 0)),
                Foreground = System.Windows.Media.Brushes.White,
                Padding = new System.Windows.Thickness(8),
                Visibility = System.Windows.Visibility.Collapsed
            };
            canvasWPF.Children.Add(lblTooltipWPF);
            gridWPF.Children.Add(canvasWPF);

            host3D.Child = gridWPF;

            // Handlers WPF para órbita (botón IZQUIERDO) y zoom hacia el cursor
            viewport3D.PreviewMouseLeftButtonDown += (s, e) =>
            {
                _orbitando = true;
                _orbitPos  = e.GetPosition(viewport3D);
                viewport3D.CaptureMouse();
                e.Handled = true;
            };
            viewport3D.PreviewMouseMove += (s, e) =>
            {
                var pos = e.GetPosition(viewport3D);

                // Lógica del Tooltip
                var result = System.Windows.Media.VisualTreeHelper.HitTest(viewport3D, pos);
                bool hitPlane = false;
                if (result is System.Windows.Media.Media3D.RayMeshGeometry3DHitTestResult meshHit)
                {
                    var visual = meshHit.VisualHit as ModelVisual3D;
                    for(int i=0; i<MAX_VUELOS && i<listaVuelos.Count; i++) {
                        if (aviones3D[i] == visual || esferas3D[i] == visual) {
                            var fp = listaVuelos.GetFlightPlan(i);
                            if (fp != null) {
                                lblTooltipWPF.Text = $"{fp.GetId()}\nVel: {fp.GetVelocidad():F0} km/h\nFL{fp.GetFlightLevel()}";
                                System.Windows.Controls.Canvas.SetLeft(lblTooltipWPF, pos.X + 15);
                                System.Windows.Controls.Canvas.SetTop(lblTooltipWPF, pos.Y + 15);
                                lblTooltipWPF.Visibility = System.Windows.Visibility.Visible;
                                hitPlane = true;
                            }
                            break;
                        }
                    }
                }
                if (!hitPlane) lblTooltipWPF.Visibility = System.Windows.Visibility.Collapsed;

                if (!_orbitando) return;
                double dx = pos.X - _orbitPos.X;
                double dy = pos.Y - _orbitPos.Y;
                _orbitPos = pos;

                const double sens = 0.005;
                targetAnguloHorizontal -= dx * sens;
                targetAnguloVertical   -= dy * sens;

                e.Handled = true;
            };
            viewport3D.PreviewMouseLeftButtonUp += (s, e) =>
            {
                _orbitando = false;
                viewport3D.ReleaseMouseCapture();
                e.Handled = true;
            };
            viewport3D.PreviewMouseWheel += Viewport_PreviewMouseWheel;
        }

        // ── Órbita esférica alrededor de (0,0,0) ─────────────────────────
        private bool _orbitando = false;
        private System.Windows.Point _orbitPos;

        private void ActualizarCamaraEsferica()
        {
            // Permitir paso libre por los polos, solo evitamos la singularidad matemática exacta (Gimbal Lock)
            if (Math.Abs(Math.Sin(anguloVertical)) < 0.001) anguloVertical += 0.001;

            // Z-Up Spherical Math:
            // anguloVertical (0 = Polo Norte (+Z), PI = Polo Sur (-Z))
            double x = distanciaCamara * Math.Sin(anguloVertical) * Math.Cos(anguloHorizontal);
            double y = distanciaCamara * Math.Sin(anguloVertical) * Math.Sin(anguloHorizontal);
            double z = distanciaCamara * Math.Cos(anguloVertical);

            camaraReal.Position     = new Point3D(x, y, z);
            camaraReal.LookDirection = new Vector3D(-x, -y, -z); 
            
            // Al dar la vuelta al mundo por los polos, invertimos el vector "Arriba" para que los controles no se inviertan
            double upSign = Math.Sin(anguloVertical) >= 0 ? 1 : -1;
            camaraReal.UpDirection  = new Vector3D(0, 0, upSign);
        }

        private void Viewport_PreviewMouseWheel(object sender, System.Windows.Input.MouseWheelEventArgs e)
        {
            e.Handled = true;
            if (camaraReal == null) return;

            // Modificar la distancia destino (zoom) con la rueda (rápido)
            double step = targetDistanciaCamara * 0.25 * (e.Delta > 0 ? 1.0 : -1.0);
            
            // Zoom hacia el cursor
            if (e.Delta > 0)
            {
                var result = System.Windows.Media.VisualTreeHelper.HitTest(viewport3D, e.GetPosition(viewport3D));
                if (result is System.Windows.Media.Media3D.RayMeshGeometry3DHitTestResult meshHit)
                {
                    var p = meshHit.PointHit;
                    double r = Math.Sqrt(p.X * p.X + p.Y * p.Y + p.Z * p.Z);
                    if (r > 10.0)
                    {
                        double angV = Math.Acos(p.Z / r);
                        double angH = Math.Atan2(p.Y, p.X);

                        while (angH - targetAnguloHorizontal > Math.PI) angH -= 2 * Math.PI;
                        while (angH - targetAnguloHorizontal < -Math.PI) angH += 2 * Math.PI;

                        double zoomFraction = step / targetDistanciaCamara;
                        targetAnguloHorizontal += (angH - targetAnguloHorizontal) * zoomFraction;
                        targetAnguloVertical   += (angV - targetAnguloVertical) * zoomFraction;
                    }
                }
            }

            targetDistanciaCamara -= step;

            // Límites de zoom (distanciaMinima y distanciaMaxima)
            if (targetDistanciaCamara < RADIO_TIERRA + 15.0) targetDistanciaCamara = RADIO_TIERRA + 15.0;
            if (targetDistanciaCamara > 3000.0) targetDistanciaCamara = 3000.0;
        }

        // (Custom mouse camera control removed in favor of native Helix Toolkit camera)

        private void DibujarTierra()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string rutaTextura = Path.Combine(baseDir, "earth_texture.jpg");

            SphereVisual3D esfera;
            if (File.Exists(rutaTextura))
            {
                var img = new BitmapImage();
                img.BeginInit();
                img.UriSource = new Uri(rutaTextura, UriKind.Absolute);
                img.CacheOption = BitmapCacheOption.OnLoad;
                img.EndInit();
                var mat = new DiffuseMaterial(new ImageBrush(img));
                esfera = new SphereVisual3D
                {
                    Center = new Point3D(0, 0, 0),
                    Radius = RADIO_TIERRA,
                    Material = mat,
                    BackMaterial = mat,
                    ThetaDiv = 120,
                    PhiDiv = 120
                };
            }
            else
            {
                esfera = new SphereVisual3D
                {
                    Center = new Point3D(0, 0, 0),
                    Radius = RADIO_TIERRA,
                    Fill = System.Windows.Media.Brushes.DarkBlue
                };
            }
            viewport3D.Children.Add(esfera);

            for (int lat = -80; lat <= 80; lat += 15)
            {
                var linea = new LinesVisual3D
                {
                    Color = System.Windows.Media.Colors.DarkCyan,
                    Thickness = 0.5
                };
                for (int lon = -180; lon <= 180; lon += 5)
                    linea.Points.Add(Geo3D(RADIO_TIERRA + 0.2, lat, lon));
                viewport3D.Children.Add(linea);
            }
        }

        /// <summary>Crea la geometría procedural de un avión (sin OBJ externo).</summary>
        private Model3DGroup CrearGeometriaAvion(System.Windows.Media.Color colorAvion)
        {
            var grupo = new Model3DGroup();
            var mat = MaterialHelper.CreateMaterial(colorAvion);

            void AddBox(Point3D centro, double sx, double sy, double sz)
            {
                var mb2 = new System.Windows.Media.Media3D.MeshGeometry3D();
                // 8 vértices del cubo
                double hx = sx / 2, hy = sy / 2, hz = sz / 2;
                var p = new Point3D[]
                {
                    new(-hx,-hy,-hz), new( hx,-hy,-hz), new( hx, hy,-hz), new(-hx, hy,-hz),
                    new(-hx,-hy, hz), new( hx,-hy, hz), new( hx, hy, hz), new(-hx, hy, hz)
                };
                int[] idx = {0,2,1,0,3,2, 4,5,6,4,6,7, 0,1,5,0,5,4, 2,3,7,2,7,6, 1,2,6,1,6,5, 3,0,4,3,4,7};
                foreach (var pt in p) mb2.Positions.Add(new Point3D(centro.X+pt.X, centro.Y+pt.Y, centro.Z+pt.Z));
                foreach (var ix in idx) mb2.TriangleIndices.Add(ix);
                grupo.Children.Add(new GeometryModel3D(mb2, mat));
            }

            // Cuerpo principal (Z = cola a morro, pero estándar es Morro = -Z)
            AddBox(new Point3D(0, 0, 0), 1.0, 1.0, 10.0);
            // Alas (anchas en X)
            AddBox(new Point3D(0, 0, -1.0),  12.0, 0.3, 2.5);
            // Cola horizontal
            AddBox(new Point3D(0, 0, 3.5), 5.0, 0.3, 1.5);
            // Cola vertical
            AddBox(new Point3D(0, 1.0, 3.5), 0.3, 2.0, 1.5);
            // Morro (Hacia adelante en -Z)
            AddBox(new Point3D(0, 0, -4.2),  0.8, 0.6, 1.0);

            return grupo;
        }

        private void CargarModelosAviones()
        {
            // Generación procedural — no necesita archivos externos
            modeloAvion1 = CrearGeometriaAvion(System.Windows.Media.Colors.White);
            modeloAvion2 = CrearGeometriaAvion(System.Windows.Media.Colors.LightGray);
            modeloAvion3 = CrearGeometriaAvion(System.Windows.Media.Colors.LightBlue);
        }

        private void InicializarAviones3D()
        {
            var matProteccionRoja = MaterialHelper.CreateMaterial(
                System.Windows.Media.Color.FromArgb(40, 255, 60, 60)); // Reducida opacidad roja
            var matProteccionVerde = MaterialHelper.CreateMaterial(
                System.Windows.Media.Color.FromArgb(40, 60, 255, 60)); // Verde por defecto

            for (int i = 0; i < MAX_VUELOS; i++)
            {
                aviones3D[i] = new ModelVisual3D();
                if (modeloCompartidoPersonalizado != null)
                {
                    aviones3D[i].Content = modeloCompartidoPersonalizado;
                }
                else
                {
                    Model3DGroup modelo = (i % 3 == 0) ? modeloAvion1 : (i % 3 == 1) ? modeloAvion2 : modeloAvion3;
                    if (modelo != null) aviones3D[i].Content = modelo.Clone();
                }

                var tgInicial = new Transform3DGroup();
                tgInicial.Children.Add(new TranslateTransform3D(99999, 99999, 99999));
                aviones3D[i].Transform = tgInicial;
                viewport3D.Children.Add(aviones3D[i]);

                esferas3D[i] = new SphereVisual3D
                {
                    Center = new Point3D(99999, 99999, 99999),
                    Radius = 5.0,
                    Material = matProteccionVerde,
                    BackMaterial = matProteccionVerde,
                    ThetaDiv = 18,
                    PhiDiv = 18
                };
                viewport3D.Children.Add(esferas3D[i]);
            }
        }

        private void DibujarRutas3D()
        {
            System.Windows.Media.Color[] paleta =
            {
                System.Windows.Media.Colors.Yellow,
                System.Windows.Media.Colors.Orange,
                System.Windows.Media.Colors.Cyan,
                System.Windows.Media.Colors.Magenta,
                System.Windows.Media.Colors.SpringGreen,
                System.Windows.Media.Colors.Gold,
                System.Windows.Media.Colors.DeepSkyBlue,
                System.Windows.Media.Colors.White,
                System.Windows.Media.Colors.Coral,
                System.Windows.Media.Colors.Red,
                System.Windows.Media.Colors.LimeGreen,
                System.Windows.Media.Colors.Violet
            };

            for (int i = 0; i < MAX_VUELOS; i++)
            {
                if (rutas3D[i] != null)
                    viewport3D.Children.Remove(rutas3D[i]);
                rutas3D[i] = null;
            }

            int n = listaVuelos.Count;
            for (int i = 0; i < n && i < MAX_VUELOS; i++)
            {
                var fp = listaVuelos.GetFlightPlan(i);
                var color = paleta[i % paleta.Length];
                double altMax = (fp.GetFlightLevel() / 10.0);

                var linea = new LinesVisual3D { Color = color, Thickness = 1.5 };
                int segs = 60;
                double lat1 = fp.GetCurrentPosition().GetLatitud();
                double lon1 = fp.GetCurrentPosition().GetLongitud();
                double lat2 = fp.GetFinalPosition().GetLatitud();
                double lon2 = fp.GetFinalPosition().GetLongitud();

                double dLon = lon2 - lon1;
                while (dLon > 180) dLon -= 360;
                while (dLon < -180) dLon += 360;

                for (int s = 0; s <= segs; s++)
                {
                    double t = (double)s / segs;
                    double lA = lat1 + (lat2 - lat1) * t;
                    double lO = lon1 + dLon * t;
                    
                    while (lO > 180) lO -= 360;
                    while (lO < -180) lO += 360;

                    double h = altMax;
                    linea.Points.Add(Geo3D(RADIO_TIERRA + 0.5 + h, lA, lO));
                }
                viewport3D.Children.Add(linea);
                rutas3D[i] = linea;
            }
        }

        private Point3D Geo3D(double radio, double lat, double lon)
        {
            double latR = lat * Math.PI / 180.0;
            double lonR = (lon + 180.0) * Math.PI / 180.0;
            return new Point3D(
                radio * Math.Cos(latR) * Math.Cos(lonR),
                radio * Math.Cos(latR) * Math.Sin(lonR),
                radio * Math.Sin(latR));
        }


        // ── Timers y Animación ─────────────────────────────────────────
        private void InicializarTimers()
        {
            simulacionTimer = new System.Windows.Forms.Timer { Interval = 1000 };
            simulacionTimer.Tick += SimulacionTimer_Tick;

            animacion3DTimer = new System.Windows.Forms.Timer { Interval = 40 };
            animacion3DTimer.Tick += Animacion3D_Tick;
            animacion3DTimer.Start();
        }

        private void Animacion3D_Tick(object sender, EventArgs e)
        {
            // ── Interpolación suave (Lerp / Damping) de la cámara ──
            if (Math.Abs(targetAnguloHorizontal - anguloHorizontal) > 0.0001 ||
                Math.Abs(targetAnguloVertical - anguloVertical) > 0.0001 ||
                Math.Abs(targetDistanciaCamara - distanciaCamara) > 0.01)
            {
                // Velocidad de interpolación (mayor fricción para ser más rápido y fluido)
                double lerpFactor = 0.35; 
                anguloHorizontal += (targetAnguloHorizontal - anguloHorizontal) * lerpFactor;
                anguloVertical   += (targetAnguloVertical - anguloVertical) * lerpFactor;
                distanciaCamara  += (targetDistanciaCamara - distanciaCamara) * lerpFactor;
                ActualizarCamaraEsferica();
            }

            int n = listaVuelos.Count;

            // ── Efectos de Explosión ──
            for (int i = explosionesActivas.Count - 1; i >= 0; i--)
            {
                var exp = explosionesActivas[i];
                exp.Edad += 0.015; // Más lento, dura casi 3 segundos
                if (exp.Edad >= 1.0)
                {
                    viewport3D.Children.Remove(exp.Visual);
                    explosionesActivas.RemoveAt(i);
                }
                else
                {
                    // Expansión masiva
                    exp.Visual.Radius = 2.0 + (exp.Edad * 35.0);
                    
                    // Decoloración (De amarillo intenso a rojo transparente)
                    byte alpha = (byte)(255 * (1.0 - exp.Edad));
                    byte red = 255;
                    byte green = (byte)(200 * (1.0 - exp.Edad)); // Empieza amarillo/naranja
                    exp.Material.Brush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(alpha, red, green, 0));
                }
            }

            for (int i = 0; i < n && i < MAX_VUELOS; i++)
            {
                var fp = listaVuelos.GetFlightPlan(i);
                
                bool haLlegado = fp.GetCurrentPosition().Distancia(fp.GetFinalPosition()) < 0.05;
                if (avionesEstrellados.Contains(fp.GetId()) || haLlegado)
                {
                    var tgOculto = new Transform3DGroup();
                    tgOculto.Children.Add(new TranslateTransform3D(999999, 999999, 999999));
                    aviones3D[i].Transform = tgOculto;
                    esferas3D[i].Center = new Point3D(999999, 999999, 999999);
                    if (rutas3D[i] != null) 
                    {
                        viewport3D.Children.Remove(rutas3D[i]);
                        rutas3D[i] = null; // Asegurarse de no intentar borrarlo dos veces
                    }
                    continue;
                }

                double lat1 = fp.GetCurrentPosition().GetLatitud();
                double lon1 = fp.GetCurrentPosition().GetLongitud();
                double lat2 = fp.GetFinalPosition().GetLatitud();
                double lon2 = fp.GetFinalPosition().GetLongitud();
                double altMax = fp.GetFlightLevel() / 10.0;

                Point3D pos = Geo3D(RADIO_TIERRA + 0.5 + altMax, lat1, lon1);
                esferas3D[i].Center = pos;
                // Escalar el radio visual a las unidades 3D y dividir entre 2 para que las esferas se toquen en la colisión
                esferas3D[i].Radius = (DistanciaColisionEfectiva / 2.0) * (RADIO_TIERRA / 6371.0);
                
                // Actualizar color
                var matColor = avionesEnPeligro[i] 
                    ? MaterialHelper.CreateMaterial(System.Windows.Media.Color.FromArgb(40, 255, 60, 60)) 
                    : MaterialHelper.CreateMaterial(System.Windows.Media.Color.FromArgb(40, 60, 255, 60));
                esferas3D[i].Material = matColor;
                esferas3D[i].BackMaterial = matColor;

                if (aviones3D[i].Content != null)
                {
                    Point3D pos2 = Geo3D(RADIO_TIERRA + 0.5 + altMax, lat2, lon2);
                    Vector3D avance = pos2 - pos;
                    
                    if (avance.Length < 0.001)
                    {
                        avance = new Vector3D(1, 0, 0); // Vuelo terminado o estático, orientación por defecto
                    }
                    else
                    {
                        avance.Normalize();
                    }
                    
                    Vector3D cielo = new Vector3D(pos.X, pos.Y, pos.Z);
                    cielo.Normalize();
                    
                    Vector3D right = Vector3D.CrossProduct(avance, cielo);
                    if (right.LengthSquared > 0) right.Normalize();
                    else right = new Vector3D(1, 0, 0);

                    Vector3D trueUp = Vector3D.CrossProduct(right, avance);
                    trueUp.Normalize();

                    // Matriz estándar para modelos 3D:
                    // Eje X local = Derecha (right)
                    // Eje Y local = Arriba (trueUp)
                    // Eje Z local = Atrás (-avance)
                    var tg = new Transform3DGroup();
                    tg.Children.Add(new MatrixTransform3D(new Matrix3D(
                        right.X, right.Y, right.Z, 0,
                        trueUp.X, trueUp.Y, trueUp.Z, 0,
                        -avance.X, -avance.Y, -avance.Z, 0,
                        0, 0, 0, 1)));
                    tg.Children.Add(new TranslateTransform3D(pos.X, pos.Y, pos.Z));
                    aviones3D[i].Transform = tg;
                }
            }

            for (int i = n; i < MAX_VUELOS; i++)
            {
                var tgOculto = new Transform3DGroup();
                tgOculto.Children.Add(new TranslateTransform3D(999999, 999999, 999999));
                aviones3D[i].Transform = tgOculto;

                esferas3D[i].Center = new Point3D(999999, 999999, 999999);
            }
        }

        private void SimulacionTimer_Tick(object sender, EventArgs e)
        {
            PushSnapshot();
            
            // Sub-stepping para evitar que los aviones se "salten" la colisión si van muy rápido
            double tiempoTotal = ciclo;
            int steps = 30; // 30 pasos intermedios
            double stepTime = tiempoTotal / steps;
            
            for (int s = 0; s < steps; s++)
            {
                listaVuelos.Mover(stepTime);
                ComprobarConflictos();
                if (hayConflicto) break; // Si chocan, paramos de avanzar en este tick
            }
            

        }



        private void ComprobarConflictos()
        {
            ActualizarPeligro();
            hayConflicto = false;
            int n = listaVuelos.Count;
            for (int i = 0; i < n; i++)
            {
                for (int j = i + 1; j < n; j++)
                {
                    var a = listaVuelos.GetFlightPlan(i);
                    var b = listaVuelos.GetFlightPlan(j);
                    
                    // Si ya se estrellaron o llegaron a destino, ignoramos para que la simulación de otros siga
                    bool aLlegado = a.GetCurrentPosition().Distancia(a.GetFinalPosition()) < 0.05;
                    bool bLlegado = b.GetCurrentPosition().Distancia(b.GetFinalPosition()) < 0.05;
                    if (avionesEstrellados.Contains(a.GetId()) || avionesEstrellados.Contains(b.GetId()) || aLlegado || bLlegado)
                        continue;

                    if (a.Conflicto(b, DistanciaColisionEfectiva))
                    {
                        hayConflicto = true;
                        simulacionTimer.Stop(); // Detiene el movimiento (pueden reanudar si quieren ver los demás)
                        SetEstado($"COLISIÓN: {a.GetId()} - {b.GetId()}", System.Drawing.Color.OrangeRed);
                        
                        // Registrar aviones chocados
                        avionesEstrellados.Add(a.GetId());
                        avionesEstrellados.Add(b.GetId());
                        
                        // Crear explosión visual
                        double latMid = (a.GetCurrentPosition().GetLatitud() + b.GetCurrentPosition().GetLatitud()) / 2.0;
                        double lonMid = (a.GetCurrentPosition().GetLongitud() + b.GetCurrentPosition().GetLongitud()) / 2.0;
                        double altMid = (a.GetFlightLevel() + b.GetFlightLevel()) / 20.0;
                        GenerarExplosion(Geo3D(RADIO_TIERRA + 0.5 + altMid, latMid, lonMid));
                    }
                }
            }
        }

        private void GenerarExplosion(Point3D posicion)
        {
            var mat = new DiffuseMaterial(new SolidColorBrush(System.Windows.Media.Color.FromArgb(255, 255, 100, 0))); // Naranja inicial
            var esfera = new SphereVisual3D
            {
                Center = posicion,
                Radius = 2.0,
                Material = mat,
                BackMaterial = mat,
                ThetaDiv = 20,
                PhiDiv = 20
            };
            viewport3D.Children.Add(esfera);
            explosionesActivas.Add(new Explosion3D { Visual = esfera, Material = mat, Edad = 0 });
        }

        private void PushSnapshot()
        {
            undoStack.Push(new SnapshotList(listaVuelos));
        }

        private void SetEstado(string msg, System.Drawing.Color col)
        {
            lblEstado.Text = msg;
            lblEstado.ForeColor = col;
        }

        // ── Eventos de los Botones ─────────────────────────────────────
        private void btnMoverCiclo_Click(object sender, EventArgs e)
        {
            PushSnapshot();
            double tiempoTotal = ciclo;
            int steps = 30;
            double stepTime = tiempoTotal / steps;
            
            for (int s = 0; s < steps; s++)
            {
                listaVuelos.Mover(stepTime);
                ComprobarConflictos();
                if (hayConflicto) break;
            }
            if (!hayConflicto) SetEstado("Ciclo movido", System.Drawing.Color.LightGreen);
            

        }

        private void ActualizarPeligro()
        {
            Array.Clear(avionesEnPeligro, 0, avionesEnPeligro.Length);
            int n = listaVuelos.Count;
            for (int i = 0; i < n; i++)
            {
                if (avionesEstrellados.Contains(listaVuelos.GetFlightPlan(i).GetId())) continue;
                for (int j = i + 1; j < n; j++)
                {
                    if (avionesEstrellados.Contains(listaVuelos.GetFlightPlan(j).GetId())) continue;
                    
                    if (FlightPlan.PredecirConflicto(listaVuelos.GetFlightPlan(i), listaVuelos.GetFlightPlan(j), DistanciaColisionEfectiva))
                    {
                        avionesEnPeligro[i] = true;
                        avionesEnPeligro[j] = true;
                    }
                }
                

            }
        }

        private void btnIniciarAuto_Click(object sender, EventArgs e)
        {
            int n = listaVuelos.Count;
            ActualizarPeligro();
            bool conflicto = Array.IndexOf(avionesEnPeligro, true) >= 0;

            if (conflicto)
            {
                var r = MessageBox.Show(
                    "Se predice un conflicto inminente entre vuelos.\n\n" +
                    "• Pulsa 'Sí' para ajustar las velocidades automáticamente y evitar el choque.\n" +
                    "• Pulsa 'No' para seguir igualmente y observar la colisión.\n" +
                    "• Pulsa 'Cancelar' para detener la simulación.",
                    "⚠ Conflicto predictivo", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning);
                
                if (r == DialogResult.Cancel)
                {
                    return; // No iniciamos la simulación
                }
                else if (r == DialogResult.Yes)
                {
                    PushSnapshot();
                    for (int i = 0; i < n; i++)
                        for (int j = i + 1; j < n; j++)
                            FlightPlan.AjustarVelocidadParaEvitarConflicto(
                                listaVuelos.GetFlightPlan(i),
                                listaVuelos.GetFlightPlan(j),
                                DistanciaColisionEfectiva);
                    
                    ActualizarPeligro(); // Recalcular colores tras ajustar
                }
            }
            simulacionTimer.Start();
            SetEstado("Simulación en curso…", System.Drawing.Color.LightGreen);
        }

        private void btnDetenerAuto_Click(object sender, EventArgs e)
        {
            simulacionTimer.Stop();
            SetEstado("Simulación detenida", System.Drawing.Color.LightYellow);
        }

        private void btnComprobarConflicto_Click(object sender, EventArgs e)
        {
            int n = listaVuelos.Count;
            bool ok = true;
            for (int i = 0; i < n; i++)
                for (int j = i + 1; j < n; j++)
                    if (FlightPlan.PredecirConflicto(
                            listaVuelos.GetFlightPlan(i),
                            listaVuelos.GetFlightPlan(j),
                            DistanciaColisionEfectiva))
                    {
                        ok = false;
                        MessageBox.Show(
                            $"Conflicto predicho: {listaVuelos.GetFlightPlan(i).GetId()} ↔ {listaVuelos.GetFlightPlan(j).GetId()}",
                            "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
            if (ok)
                MessageBox.Show("No se predicen conflictos.", "OK", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void btnCambiarVelocidad_Click(object sender, EventArgs e)
        {
            simulacionTimer.Stop();
            using (var dialog = new CambiarVelocidadDialog(listaVuelos))
            {
                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    var fp = listaVuelos.GetFlightById(dialog.VueloIdSeleccionado);
                    if (fp != null)
                    {
                        double oldVel = fp.GetVelocidad();
                        fp.SetVelocidad(dialog.NuevaVelocidad);
                        SetEstado($"Manual: {fp.GetId()} vel. a {dialog.NuevaVelocidad}", System.Drawing.Color.LightGreen);
                        ActualizarPeligro();

                        if (MessageBox.Show("¿Desea generar un archivo de reporte con los datos de contacto de la compañía?", "Exportar Cambio", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                        {
                            string compName = fp.CompanyName ?? "Unknown";
                            string phone = "-";
                            string email = "-";

                            BaseDeDatos db = new BaseDeDatos();
                            db.Iniciar();
                            var dtCompanies = db.ObtenerCompanies();
                            foreach (System.Data.DataRow row in dtCompanies.Rows)
                            {
                                if (row["Nombre"].ToString() == compName)
                                {
                                    phone = row["Telefono"].ToString();
                                    email = row["Email"].ToString();
                                    break;
                                }
                            }
                            db.Cerrar();

                            using (SaveFileDialog sfd = new SaveFileDialog { Filter = "Text file (*.txt)|*.txt", Title = "Guardar Reporte" })
                            {
                                if (sfd.ShowDialog() == DialogResult.OK)
                                {
                                    string content = $"--- CAMBIO DE VELOCIDAD ---\n" +
                                                     $"Vuelo: {fp.GetId()}\n" +
                                                     $"Velocidad Anterior: {oldVel} km/h\n" +
                                                     $"Nueva Velocidad: {dialog.NuevaVelocidad} km/h\n\n" +
                                                     $"--- DATOS COMPAÑÍA ---\n" +
                                                     $"Compañía: {compName}\n" +
                                                     $"Teléfono: {phone}\n" +
                                                     $"Email: {email}\n";
                                    System.IO.File.WriteAllText(sfd.FileName, content);
                                    MessageBox.Show("Reporte guardado exitosamente.", "Éxito", MessageBoxButtons.OK, MessageBoxIcon.Information);
                                }
                            }
                        }
                    }
                }
            }
        }

        private void btnUndo_Click(object sender, EventArgs e)
        {
            if (undoStack.Count == 0)
            {
                MessageBox.Show("No hay pasos que deshacer.", "Deshacer", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            var snap = undoStack.Pop();
            int n = Math.Min(snap.Posiciones.Length, listaVuelos.Count);
            for (int i = 0; i < n; i++)
            {
                listaVuelos.GetFlightPlan(i).SetCurrentPosition(snap.Posiciones[i]);
                listaVuelos.GetFlightPlan(i).SetVelocidad(snap.Velocidades[i]);
            }
            hayConflicto = false;
            SetEstado("Paso deshecho", System.Drawing.Color.LightYellow);
        }

        private void btnReset_Click(object sender, EventArgs e)
        {
            simulacionTimer.Stop();
            int n = listaVuelos.Count;
            for (int i = 0; i < n; i++) listaVuelos.GetFlightPlan(i).ResetPosition();
            undoStack.Clear();
            hayConflicto = false;
            avionesEstrellados.Clear();
            foreach (var exp in explosionesActivas) viewport3D.Children.Remove(exp.Visual);
            explosionesActivas.Clear();
            DibujarRutas3D();
            SetEstado("Simulación reiniciada", System.Drawing.Color.LightGreen);
        }

        private void btnMostrarDatos_Click(object sender, EventArgs e)
        {
            int n = listaVuelos.Count;
            var fps = new FlightPlan[n];
            for (int i = 0; i < n; i++) fps[i] = listaVuelos.GetFlightPlan(i);
            new DataGridForm(fps).ShowDialog();
        }

        private void btnAnadirVuelo_Click(object sender, EventArgs e)
        {
            using var dlg = new PlanesDeVuelo();
            if (dlg.ShowDialog() == DialogResult.OK)
            {
                bool añadido = false;
                if (dlg.VueloResultado != null)
                {
                    if (listaVuelos.AddFlightPlan(dlg.VueloResultado) == 0) añadido = true;
                }
                else if (dlg.VuelosMultiples != null)
                {
                    foreach (var v in dlg.VuelosMultiples)
                        if (listaVuelos.AddFlightPlan(v) == 0) añadido = true;
                }

                if (añadido)
                {
                    DibujarRutas3D();
                    SetEstado("Vuelo(s) añadido(s) ✓", System.Drawing.Color.LightGreen);
                }
                else
                {
                    MessageBox.Show("No se añadieron vuelos (quizás la lista está llena).", "Aviso",
                                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        private void btnGuardar_Click(object sender, EventArgs e)
        {
            using var sfd = new SaveFileDialog { Filter = "Texto|*.txt", Title = "Guardar simulación" };
            if (sfd.ShowDialog() != DialogResult.OK) return;

            using var sw = new StreamWriter(sfd.FileName);
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            sw.WriteLine(ciclo.ToString(inv));
            sw.WriteLine(distanciaSeguridad.ToString(inv));
            int n = listaVuelos.Count;
            sw.WriteLine(n.ToString(inv));
            for (int i = 0; i < n; i++)
            {
                var fp = listaVuelos.GetFlightPlan(i);
                sw.WriteLine(fp.GetId() + ";" + (fp.CompanyName ?? "Unknown"));
                sw.WriteLine(fp.GetCurrentPosition().GetLatitud().ToString(inv));
                sw.WriteLine(fp.GetCurrentPosition().GetLongitud().ToString(inv));
                sw.WriteLine(fp.GetFinalPosition().GetLatitud().ToString(inv));
                sw.WriteLine(fp.GetFinalPosition().GetLongitud().ToString(inv));
                sw.WriteLine(fp.GetVelocidad().ToString(inv));
                sw.WriteLine(fp.GetFlightLevel().ToString(inv));
            }
            MessageBox.Show("Simulación guardada.", "OK", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void btnCargar_Click(object sender, EventArgs e)
        {
            using var ofd = new OpenFileDialog { Filter = "Texto|*.txt", Title = "Cargar simulación" };
            if (ofd.ShowDialog() != DialogResult.OK) return;
            try
            {
                string[] ls = File.ReadAllLines(ofd.FileName);
                int idx = 0;
                var inv = System.Globalization.CultureInfo.InvariantCulture;
                
                // Función de ayuda para extraer números tolerando comas si es un archivo antiguo
                string S() => ls[idx++].Trim();
                double N() => double.Parse(S().Replace(',', '.'), inv);

                ciclo = (int)N();
                distanciaSeguridad = (float)N();
                int n = (int)N();

                // No reasignamos listaVuelos para no romper la referencia original, solo la vaciamos
                listaVuelos.Clear();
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
                    listaVuelos.AddFlightPlan(new FlightPlan(id, cLat, cLon, fLat, fLon, vel, fl, compName));
                }

                simulacionTimer.Stop();
                undoStack.Clear();
                hayConflicto = false;
                avionesEstrellados.Clear();
                foreach (var exp in explosionesActivas) viewport3D.Children.Remove(exp.Visual);
                explosionesActivas.Clear();
                DibujarRutas3D();
                SetEstado("Fichero cargado ✓", System.Drawing.Color.LightGreen);
                MessageBox.Show("Simulación cargada.", "OK", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al cargar: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ── CORRECCIÓN INTEGRAL DE CARGA Y REDISEÑO INICIAL ───────────────────
        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);

            // Esto se ejecuta exactamente cuando el formulario ya se ha dibujado 
            // maximizado en pantalla completa. Forzamos al ElementHost a medir, 
            // adaptar sus dimensiones al espacio vacío restante y redibujar el layout 3D.
            if (host3D != null && panelControles != null)
            {
                host3D.Width = this.ClientSize.Width - panelControles.Width;
                host3D.Height = this.ClientSize.Height;
                host3D.Refresh();
            }
            if (viewport3D != null)
            {
                viewport3D.UpdateLayout();
            }
        }

        private void EspacioAereo_Load(object sender, EventArgs e)
        {
            InicializarVoz();
        }

        // ── Voz ────────────────────────────────────────────────────────
        private void InicializarVoz()
        {
            try
            {
                recognizer = new SpeechRecognitionEngine();
                
                var choicesIds = new Choices();
                for (int i = 0; i < listaVuelos.Count; i++)
                {
                    string id = listaVuelos.GetFlightPlan(i).GetId();
                    string spokenId = id.Split('-')[0]; // "V1-Peligro" -> "V1"
                    choicesIds.Add(new SemanticResultValue(spokenId, id));
                }
                
                var choicesVerbos = new Choices(new string[] { "cambiar", "reducir", "aumentar", "poner" });
                
                var choicesNumeros = new Choices();
                for (int i = 100; i <= 1000; i += 10) choicesNumeros.Add(i.ToString());

                var gbVelocidad = new GrammarBuilder();
                gbVelocidad.Append("Vuelo");
                gbVelocidad.Append(choicesIds);
                gbVelocidad.Append(choicesVerbos);
                gbVelocidad.Append("velocidad a");
                gbVelocidad.Append(choicesNumeros);

                var gbRumbo = new GrammarBuilder();
                gbRumbo.Append("Vuelo");
                gbRumbo.Append(choicesIds);
                gbRumbo.Append(new Choices(new string[] { "cambiar rumbo a", "desviar a", "ir a" }));
                
                var choicesCiudades = new Choices();
                if (dictCiudades.Count > 0)
                {
                    foreach (var city in dictCiudades.Keys) choicesCiudades.Add(city);
                }
                else
                {
                    choicesCiudades.Add("Madrid");
                }
                gbRumbo.Append(choicesCiudades);

                var masterChoices = new Choices(new GrammarBuilder[] { gbVelocidad, gbRumbo });
                var grammar = new Grammar(new GrammarBuilder(masterChoices));
                recognizer.LoadGrammar(grammar);

                recognizer.SpeechRecognized += Recognizer_SpeechRecognized;
                recognizer.SpeechHypothesized += Recognizer_SpeechHypothesized;
                recognizer.SetInputToDefaultAudioDevice();
            }
            catch (Exception ex)
            {
                lblVozInfo.Text = "No se pudo cargar el micro: " + ex.Message;
                btnVoz.Enabled = false;
            }
        }

        private void BtnVoz_MouseDown(object sender, System.Windows.Forms.MouseEventArgs e)
        {
            if (recognizer == null) return;
            btnVoz.BackColor = System.Drawing.Color.Red;
            btnVoz.Text = "🔴 ESCUCHANDO...";
            try { recognizer.RecognizeAsync(RecognizeMode.Multiple); } catch { }
        }

        private void BtnVoz_MouseUp(object sender, System.Windows.Forms.MouseEventArgs e)
        {
            if (recognizer == null) return;
            btnVoz.BackColor = System.Drawing.Color.FromArgb(33, 38, 45);
            btnVoz.Text = "🎙  HABLAR CON LOS PILOTOS";
            lblVozInfo.Text = "Mantén pulsado para hablar.\nEj: \"Vuelo [ID] cambiar velocidad a [Número]\"\nEj: \"Vuelo [ID] cambiar rumbo a [Ciudad]\"";
            try { recognizer.RecognizeAsyncCancel(); } catch { }
        }

        private void Recognizer_SpeechHypothesized(object sender, SpeechHypothesizedEventArgs e)
        {
            lblVozInfo.Text = $"Escuchando: {e.Result.Text}...";
        }

        private void Recognizer_SpeechRecognized(object sender, SpeechRecognizedEventArgs e)
        {
            lblVozInfo.Text = "Mantén pulsado para hablar.\nEj: \"Vuelo [ID] cambiar velocidad a [Número]\"\nEj: \"Vuelo [ID] cambiar rumbo a [Ciudad]\"";
            if (e.Result.Confidence > 0.6f)
            {
                string text = e.Result.Text;
                string flightId = e.Result.Words[1].Text;

                if (text.Contains("velocidad a"))
                {
                    string numStr = e.Result.Words[e.Result.Words.Count - 1].Text;
                    if (double.TryParse(numStr, out double nuevaVel))
                    {
                        vozPendingType = "Velocidad";
                        vozPendingFlightId = flightId;
                        vozPendingSpeed = nuevaVel;
                        lblConfirmacionVoz.Text = $"Se ajustará el vuelo {flightId} a velocidad {nuevaVel}.";
                        panelConfirmacionVoz.Visible = true;
                    }
                }
                else if (text.Contains("rumbo a ") || text.Contains("desviar a ") || text.Contains("ir a "))
                {
                    string keyword = text.Contains("rumbo a ") ? "rumbo a " : (text.Contains("desviar a ") ? "desviar a " : "ir a ");
                    string ciudad = text.Substring(text.IndexOf(keyword) + keyword.Length).Trim();
                    
                    if (dictCiudades.ContainsKey(ciudad))
                    {
                        vozPendingType = "Rumbo";
                        vozPendingFlightId = flightId;
                        vozPendingDestino = dictCiudades[ciudad];
                        lblConfirmacionVoz.Text = $"Se desviará el vuelo {flightId} hacia {ciudad}.";
                        panelConfirmacionVoz.Visible = true;
                    }
                }
            }
            else
            {
                SetEstado("Comando de voz no entendido.", System.Drawing.Color.Yellow);
            }
        }
    }
}
