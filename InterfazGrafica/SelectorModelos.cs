using System;
using System.Drawing;
using System.Windows.Forms;
using System.Windows.Forms.Integration;
using HelixToolkit.Wpf;
using System.Windows.Media.Media3D;
using System.Windows.Media;
using System.Linq;

namespace InterfazGrafica
{
    public class SelectorModelos : Form
    {
        public string ModeloSeleccionado { get; private set; } = "POR DEFECTO";
        
        private FlowLayoutPanel panelIzquierdo;
        private Panel panelDerecho;
        private Button btnAceptar;
        
        private ElementHost host3D;
        private HelixViewport3D viewport;
        private ModelVisual3D visualModeloActual;
        
        private System.Windows.Forms.Timer timerAnimacion;
        private double anguloRotacion = 0;
        private string[] modelosDisponibles;

        // Variables base para la rotación fija del modelo cargado
        private double baseRotX = 0;
        private double baseRotY = 0;

        public SelectorModelos(string modeloActual)
        {
            this.Text = "Selección de Modelo 3D";
            this.Size = new Size(900, 600);
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = System.Drawing.Color.FromArgb(13, 17, 23);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.ModeloSeleccionado = modeloActual;

            InicializarComponentes();
            CargarListaModelos();
            ConfigurarEscena3D();
            
            // Cargar modelo inicial
            CambiarModeloVisor(ModeloSeleccionado);
            
            // Iniciar timer de animación
            timerAnimacion = new System.Windows.Forms.Timer();
            timerAnimacion.Interval = 16; // ~60fps
            timerAnimacion.Tick += TimerAnimacion_Tick;
            timerAnimacion.Start();
        }

        private void InicializarComponentes()
        {
            // Panel Izquierdo para botones
            panelIzquierdo = new FlowLayoutPanel
            {
                Dock = DockStyle.Left,
                Width = 250,
                BackColor = System.Drawing.Color.FromArgb(22, 27, 34),
                Padding = new Padding(10),
                AutoScroll = true,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false
            };
            
            Label lblTitulo = new Label
            {
                Text = "SELECCIONA...",
                ForeColor = System.Drawing.Color.White,
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                AutoSize = true,
                Margin = new Padding(10, 10, 10, 20)
            };
            panelIzquierdo.Controls.Add(lblTitulo);

            // Panel Derecho para Visor 3D y botón Aceptar
            panelDerecho = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = System.Drawing.Color.FromArgb(13, 17, 23)
            };

            btnAceptar = new Button
            {
                Text = "CONFIRMAR SELECCIÓN",
                Height = 50,
                Dock = DockStyle.Bottom,
                BackColor = System.Drawing.Color.FromArgb(35, 134, 54), // Verde Github
                ForeColor = System.Drawing.Color.White,
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnAceptar.FlatAppearance.BorderSize = 0;
            btnAceptar.Click += (s, e) => { this.DialogResult = DialogResult.OK; this.Close(); };

            // Host para WPF 3D
            host3D = new ElementHost
            {
                Dock = DockStyle.Fill
            };
            
            panelDerecho.Controls.Add(host3D);
            panelDerecho.Controls.Add(btnAceptar);

            this.Controls.Add(panelDerecho);
            this.Controls.Add(panelIzquierdo);
        }

        private void ConfigurarEscena3D()
        {
            viewport = new HelixViewport3D();
            viewport.Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(13, 17, 23));
            viewport.ShowCoordinateSystem = false;
            viewport.ShowViewCube = false;
            
            // Luces para que parezca un escaparate
            var luces = new ModelVisual3D();
            var grupoLuces = new Model3DGroup();
            grupoLuces.Children.Add(new DirectionalLight(System.Windows.Media.Colors.White, new Vector3D(-1, -1, -1)));
            grupoLuces.Children.Add(new DirectionalLight(System.Windows.Media.Color.FromRgb(200, 200, 200), new Vector3D(1, 1, 1)));
            grupoLuces.Children.Add(new AmbientLight(System.Windows.Media.Color.FromRgb(80, 80, 80)));
            luces.Content = grupoLuces;
            viewport.Children.Add(luces);

            visualModeloActual = new ModelVisual3D();
            viewport.Children.Add(visualModeloActual);

            host3D.Child = viewport;
        }

        private void CargarListaModelos()
        {
            string modelosPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Modelos");
            if (System.IO.Directory.Exists(modelosPath))
            {
                var files = System.IO.Directory.GetFiles(modelosPath, "*.obj")
                                .Select(System.IO.Path.GetFileNameWithoutExtension)
                                .OrderBy(n => n.Equals("comercial", StringComparison.OrdinalIgnoreCase) ? 0 :
                                              n.Equals("B-2", StringComparison.OrdinalIgnoreCase) ? 1 : 2)
                                .ThenBy(n => n)
                                .ToArray();
                modelosDisponibles = new string[files.Length + 1];
                modelosDisponibles[0] = "POR DEFECTO";
                for (int i = 0; i < files.Length; i++)
                {
                    modelosDisponibles[i + 1] = files[i];
                }
            }
            else
            {
                modelosDisponibles = new string[] { "POR DEFECTO" };
            }

            foreach (string nombreModelo in modelosDisponibles)
            {
                Button btnModelo = new Button
                {
                    Text = nombreModelo.ToUpper(),
                    Width = 210,
                    Height = 45,
                    Margin = new Padding(5),
                    FlatStyle = FlatStyle.Flat,
                    Font = new Font("Segoe UI", 10, FontStyle.Bold),
                    Cursor = Cursors.Hand,
                    TextAlign = ContentAlignment.MiddleCenter
                };

                // Estilo inicial
                ActualizarEstiloBoton(btnModelo, nombreModelo == ModeloSeleccionado);

                btnModelo.Click += (s, e) => 
                {
                    ModeloSeleccionado = nombreModelo;
                    
                    // Actualizar estilos de todos los botones
                    foreach (Control c in panelIzquierdo.Controls)
                    {
                        if (c is Button b) ActualizarEstiloBoton(b, b.Text.Equals(nombreModelo, StringComparison.OrdinalIgnoreCase));
                    }

                    CambiarModeloVisor(nombreModelo);
                };

                panelIzquierdo.Controls.Add(btnModelo);
            }
        }

        private void ActualizarEstiloBoton(Button btn, bool seleccionado)
        {
            if (seleccionado)
            {
                btn.BackColor = System.Drawing.Color.FromArgb(47, 129, 247); // Azul selecccion
                btn.ForeColor = System.Drawing.Color.White;
                btn.FlatAppearance.BorderSize = 0;
            }
            else
            {
                btn.BackColor = System.Drawing.Color.FromArgb(33, 38, 45); // Gris oscuro
                btn.ForeColor = System.Drawing.Color.FromArgb(201, 209, 217);
                btn.FlatAppearance.BorderSize = 1;
                btn.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(48, 54, 61);
            }
        }

        private void CambiarModeloVisor(string nombreModelo)
        {
            anguloRotacion = 0; // Reiniciar animación

            if (nombreModelo == "POR DEFECTO")
            {
                visualModeloActual.Content = GenerarModeloProceduralVistazo();
                baseRotX = 0;
                baseRotY = 0;
            }
            else
            {
                string path = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Modelos", nombreModelo + ".obj");
                try
                {
                    var importer = new HelixToolkit.Wpf.ModelImporter();
                    var loadedModel = importer.Load(path);

                    // Auto-escalado y centrado
                    var bounds = loadedModel.Bounds;
                    double maxDim = Math.Max(bounds.SizeX, Math.Max(bounds.SizeY, bounds.SizeZ));
                    
                    // Para el visor, queremos un tamaño específico independiente del mundo
                    double targetSize = 10.0; 
                    double scale = maxDim > 0 ? targetSize / maxDim : 1;
                    
                    var tgBase = new Transform3DGroup();
                    tgBase.Children.Add(new TranslateTransform3D(
                        -bounds.X - bounds.SizeX / 2.0, 
                        -bounds.Y - bounds.SizeY / 2.0, 
                        -bounds.Z - bounds.SizeZ / 2.0));
                    tgBase.Children.Add(new ScaleTransform3D(scale, scale, scale));
                    
                    loadedModel.Transform = tgBase;
                    visualModeloActual.Content = loadedModel;

                    // Lógica de orientación base (la misma de EspacioAereo.cs)
                    if (nombreModelo.Equals("Misil", StringComparison.OrdinalIgnoreCase))
                    {
                        baseRotX = 0;
                        baseRotY = 180;
                    }
                    else if (nombreModelo.Equals("eagle", StringComparison.OrdinalIgnoreCase) || 
                             nombreModelo.Equals("UFO", StringComparison.OrdinalIgnoreCase))
                    {
                        baseRotX = 0;
                        baseRotY = 0;
                    }
                    else if (nombreModelo.Equals("comercial", StringComparison.OrdinalIgnoreCase))
                    {
                        baseRotX = -90;
                        baseRotY = 90;
                    }
                    else
                    {
                        // B-2
                        baseRotX = -90;
                        baseRotY = 180;
                    }
                }
                catch (Exception)
                {
                    visualModeloActual.Content = null;
                }
            }

            // Ajustar cámara para enmarcar el objeto
            viewport.Camera.Position = new Point3D(0, 5, 20);
            viewport.Camera.LookDirection = new Vector3D(0, -5, -20);
            viewport.Camera.UpDirection = new Vector3D(0, 1, 0);
        }

        private Model3DGroup GenerarModeloProceduralVistazo()
        {
            var grupo = new Model3DGroup();
            var mat = MaterialHelper.CreateMaterial(System.Windows.Media.Colors.LightGray);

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

            // Cuerpo principal
            AddBox(new Point3D(0, 0, 0), 1.0, 1.0, 10.0);
            // Alas
            AddBox(new Point3D(0, 0, -1.0),  12.0, 0.3, 2.5);
            // Cola horizontal
            AddBox(new Point3D(0, 0, 3.5), 5.0, 0.3, 1.5);
            // Cola vertical
            AddBox(new Point3D(0, 1.0, 3.5), 0.3, 2.0, 1.5);
            // Morro
            AddBox(new Point3D(0, 0, -4.2),  0.8, 0.6, 1.0);

            return grupo;
        }

        private void TimerAnimacion_Tick(object sender, EventArgs e)
        {
            if (visualModeloActual.Content == null) return;

            anguloRotacion += 1.0; // Velocidad de giro
            if (anguloRotacion >= 360) anguloRotacion -= 360;

            var tgFinal = new Transform3DGroup();
            
            // 1. Aplicamos la corrección base del modelo para ponerlo "recto"
            if (baseRotX != 0) tgFinal.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(1, 0, 0), baseRotX)));
            if (baseRotY != 0) tgFinal.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0, 1, 0), baseRotY)));
            
            // 2. Aplicamos el giro continuo de exhibición (sobre su eje vertical Y)
            tgFinal.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0, 1, 0), anguloRotacion)));

            visualModeloActual.Transform = tgFinal;
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            timerAnimacion?.Stop();
            timerAnimacion?.Dispose();
            base.OnFormClosed(e);
        }
    }
}
