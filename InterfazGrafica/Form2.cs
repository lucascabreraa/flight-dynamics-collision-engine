using System;
using System.Drawing;
using System.Windows.Forms;
using System.Windows.Forms.Integration;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using HelixToolkit.Wpf;
using HelixToolkit.Geometry;

namespace InterfazGrafica
{
    public partial class Form2 : Form
    {
        private ElementHost host3D;
        private HelixViewport3D viewport3D;
        private PerspectiveCamera camaraReal;

        // Variables de estado de Ingeniería (Estilo CAD / SolidWorks)
        private System.Drawing.Point posicionInicialRaton;
        private bool estaBottonCentralPresionado = false;

        // Coordenadas esféricas puras fijadas en el origen (0,0,0)
        private double anguloHorizontal = 0;   // Órbita Izquierda / Derecha
        private double anguloVertical = 1.2;    // Órbita Arriba / Abajo
        private double RADIO_TIERRA= 12; // Radio (Zoom)

        public Form2()
        {
            InitializeComponent();
            this.Load += Form2_Load; // Asegurar la carga antes de inicializar
        }

        private void Form2_Load(object sender, EventArgs e)
        {
            InicializarEspacio3D();
        }

        private void InicializarEspacio3D()
        {
            // 1. Configurar el contenedor para integrar WPF en WinForms
            host3D = new ElementHost
            {
                Dock = DockStyle.Fill
            };
            this.Controls.Add(host3D);

            // 2. Crear el Viewport de Helix
            viewport3D = new HelixViewport3D();
            viewport3D.Children.Add(new DefaultLights());

            // Desactivar bindings nativos para eliminar el círculo gris y lógicas internas de Helix
            viewport3D.InputBindings.Clear();

            // 3. Construir la Tierra (Esfera Azul)
            Visual3D tierraVisual = CrearEsferaCentral();
            viewport3D.Children.Add(tierraVisual);

            // 4. Configurar e Inyectar la Cámara Controlada matemáticamente
            camaraReal = new PerspectiveCamera
            {
                FieldOfView = 45
            };
            viewport3D.Camera = camaraReal;
            ActualizarMatrizCamara(); // Establecer posición inicial

            // 5. Enlazar el Viewport al contenedor de WinForms
            host3D.Child = viewport3D;

            // 6. SOLUCIÓN AL FOCO: Suscribir los eventos del ratón al elementoHost
            host3D.MouseDown += ElementoHost_MouseDown;
            host3D.MouseMove += ElementoHost_MouseMove;
            host3D.MouseUp += ElementoHost_MouseUp;
            host3D.MouseWheel += ElementoHost_MouseWheel;

            // Forzar que al pasar el ratón por encima el control gane el foco de la rueda
            host3D.MouseEnter += (s, e) => host3D.Focus();
        }

        private Visual3D CrearEsferaCentral()
        {
            var meshBuilder = new MeshBuilder(false, true);
            meshBuilder.AddSphere(new System.Numerics.Vector3(0f, 0f, 0f), 2.5f); // Centro (0,0,0) Radio 2.5

            HelixToolkit.Geometry.MeshGeometry3D helixMesh = meshBuilder.ToMesh();

            var wpfMesh = new System.Windows.Media.Media3D.MeshGeometry3D();
            foreach (var posicion in helixMesh.Positions)
            {
                wpfMesh.Positions.Add(new Point3D(posicion.X, posicion.Y, posicion.Z));
            }
            foreach (var indice in helixMesh.TriangleIndices)
            {
                wpfMesh.TriangleIndices.Add(indice);
            }

            var materialAzul = MaterialHelper.CreateMaterial(Colors.DodgerBlue);
            var modelo3D = new GeometryModel3D
            {
                Geometry = wpfMesh,
                Material = materialAzul,
                BackMaterial = materialAzul
            };

            return new ModelVisual3D { Content = modelo3D };
        }

        private void ActualizarMatrizCamara()
        {
            // Bloqueo de seguridad para evitar inversiones de cámara en los polos (Gimbal Lock)
            if (anguloVertical < 0.1) anguloVertical = 0.1;
            if (anguloVertical > Math.PI - 0.1) anguloVertical = Math.PI - 0.1;

            // Conversión matemática de coordenadas esféricas a cartesianas (X, Y, Z)
            double x = RADIO_TIERRA* Math.Sin(anguloVertical) * Math.Sin(anguloHorizontal);
            double y = RADIO_TIERRA* Math.Cos(anguloVertical);
            double z = RADIO_TIERRA* Math.Sin(anguloVertical) * Math.Cos(anguloHorizontal);

            // Asignación directa a la cámara
            camaraReal.Position = new Point3D(x, y, z);
            camaraReal.LookDirection = new Vector3D(-x, -y, -z); // Mirar estrictamente a (0,0,0)
            camaraReal.UpDirection = new Vector3D(0, 1, 0);      // Vector "Arriba" estático
        }

        #region Control de Eventos de Ratón (Estilo SolidWorks / CAD sin pérdidas de Foco)

        private void ElementoHost_MouseDown(object sender, System.Windows.Forms.MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Middle)
            {
                estaBottonCentralPresionado = true;
                posicionInicialRaton = e.Location;

                // SOLUCIÓN CLAVE: Capturar el ratón para que los movimientos fuera de la ventana no rompan el cálculo
                host3D.Capture = true;
                host3D.Focus();
            }
        }

        private void ElementoHost_MouseMove(object sender, System.Windows.Forms.MouseEventArgs e)
        {
            if (!estaBottonCentralPresionado) return;

            // Calcular el desplazamiento exacto del píxel actual vs frame anterior
            int deltaX = e.X - posicionInicialRaton.X;
            int deltaY = e.Y - posicionInicialRaton.Y;
            posicionInicialRaton = e.Location;

            // Constante de velocidad controlada (Evita saltos bruscos)
            double sensibilidad = 0.005;

            // Modificar la matriz orbital de forma aditiva
            anguloHorizontal -= deltaX * sensibilidad;
            anguloVertical -= deltaY * sensibilidad;

            // Forzar refresco visual instantáneo de la cámara
            ActualizarMatrizCamara();
        }

        private void ElementoHost_MouseUp(object sender, System.Windows.Forms.MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Middle)
            {
                estaBottonCentralPresionado = false;

                // Liberar el ratón para que vuelva al comportamiento normal de Windows
                host3D.Capture = false;
            }
        }

        private void ElementoHost_MouseWheel(object sender, System.Windows.Forms.MouseEventArgs e)
        {
            double pasoZoom = 0.6;

            if (e.Delta > 0)
            {
                RADIO_TIERRA-= pasoZoom;
                if (RADIO_TIERRA< 4.5) RADIO_TIERRA= 4.5; // No atravesar la esfera
            }
            else
            {
                RADIO_TIERRA+= pasoZoom;
                if (RADIO_TIERRA> 35.0) RADIO_TIERRA= 35.0; // Límite máximo de alejamiento
            }

            ActualizarMatrizCamara();
        }

        #endregion
    }
}
