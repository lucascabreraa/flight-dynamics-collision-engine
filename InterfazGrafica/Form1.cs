using System;
using System.Drawing;
using System.Windows.Forms;
using System.Windows.Forms.Integration;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using HelixToolkit.Wpf;

namespace InterfazGrafica
{
    public partial class Form1 : Form
    {
        private ElementHost host;
        private HelixViewport3D viewport;
        private const double RADIO_TIERRA = 200.0;
        private System.Windows.Forms.Timer temporizadorAnimacion;

        // --- CONTENEDORES PARA 10 AVIONES ---
        private ModelVisual3D[] listaAviones = new ModelVisual3D[10];
        private SphereVisual3D[] listaEsferasProteccion = new SphereVisual3D[10];

        private double[] progresosVuelos = new double[10];
        private double[] velocidadesVuelos = new double[10];
        private double[] alturasMaxVuelos = new double[10];
        private System.Windows.Media.Color[] coloresRutas = new System.Windows.Media.Color[10];

        // --- BASE DE DATOS DE COORDENADAS (10 RUTAS) ---
        private double lat1 = 40.49, lon1 = -3.56, latEnd1 = 41.30, lonEnd1 = 2.08;
        private double lat2 = 49.00, lon2 = 2.55, latEnd2 = 27.93, lonEnd2 = -15.38;
        private double lat3 = 51.47, lon3 = -0.45, latEnd3 = 41.80, lonEnd3 = 12.25;
        private double lat4 = 38.77, lon4 = -9.13, latEnd4 = 50.03, lonEnd4 = 8.56;
        private double lat5 = 52.31, lon5 = 4.76, latEnd5 = 31.60, lonEnd5 = -8.03;
        private double lat6 = 30.12, lon6 = 31.40, latEnd6 = 25.25, lonEnd6 = 55.36;
        private double lat7 = 35.54, lon7 = 139.78, latEnd7 = -33.94, lonEnd7 = 151.17;
        private double lat8 = 40.64, lon8 = -73.77, latEnd8 = 51.47, lonEnd8 = -0.45;
        private double lat9 = -33.97, lon9 = 18.60, latEnd9 = -1.32, lonEnd9 = 36.92;
        private double lat10 = 33.94, lon10 = -118.40, latEnd10 = 35.54, lonEnd10 = 139.78;

        public Form1()
        {
            this.Text = "Radar Global 3D - Movimiento Fluido Corregido";
            this.Width = 1200;
            this.Height = 800;
            this.StartPosition = FormStartPosition.CenterScreen;

            InicializarDatosVuelos();
            InicializarEntorno3D();
            DibujarEscenario();
            ConfigurarCamaraGlobal();
            ConfigurarAnimacion();
        }

        private void InicializarDatosVuelos()
        {
            progresosVuelos[0] = 0.0; velocidadesVuelos[0] = 0.0030; alturasMaxVuelos[0] = 6.0; coloresRutas[0] = Colors.Yellow;
            progresosVuelos[1] = 0.2; velocidadesVuelos[1] = 0.0015; alturasMaxVuelos[1] = 12.0; coloresRutas[1] = Colors.Orange;
            progresosVuelos[2] = 0.4; velocidadesVuelos[2] = 0.0022; alturasMaxVuelos[2] = 10.0; coloresRutas[2] = Colors.Cyan;
            progresosVuelos[3] = 0.6; velocidadesVuelos[3] = 0.0018; alturasMaxVuelos[3] = 11.0; coloresRutas[3] = Colors.Magenta;
            progresosVuelos[4] = 0.1; velocidadesVuelos[4] = 0.0012; alturasMaxVuelos[4] = 14.0; coloresRutas[4] = Colors.SpringGreen;
            progresosVuelos[5] = 0.0; velocidadesVuelos[5] = 0.0014; alturasMaxVuelos[5] = 18.0; coloresRutas[5] = Colors.Gold;
            progresosVuelos[6] = 0.3; velocidadesVuelos[6] = 0.0010; alturasMaxVuelos[6] = 22.0; coloresRutas[6] = Colors.DeepSkyBlue;
            progresosVuelos[7] = 0.5; velocidadesVuelos[7] = 0.0008; alturasMaxVuelos[7] = 25.0; coloresRutas[7] = Colors.White;
            progresosVuelos[8] = 0.7; velocidadesVuelos[8] = 0.0016; alturasMaxVuelos[8] = 16.0; coloresRutas[8] = Colors.Coral;
            progresosVuelos[9] = 0.2; velocidadesVuelos[9] = 0.0007; alturasMaxVuelos[9] = 28.0; coloresRutas[9] = Colors.Red;
        }

        private void InicializarEntorno3D()
        {
            host = new ElementHost { Dock = DockStyle.Fill };
            viewport = new HelixViewport3D
            {
                Background = System.Windows.Media.Brushes.Black,
                ShowCoordinateSystem = false,
                InfiniteSpin = true
            };

            viewport.Children.Add(new SunLight());
            host.Child = viewport;
            this.Controls.Add(host);
        }

        private void ConfigurarCamaraGlobal()
        {
            viewport.Camera.Position = new Point3D(500, -500, 400);
            viewport.Camera.LookDirection = new Vector3D(-500, 500, -400);
            viewport.Camera.UpDirection = new Vector3D(0, 0, 1);
        }

        private void DibujarEscenario()
        {
            string carpetaEjecutable = AppDomain.CurrentDomain.BaseDirectory;
            string rutaTexturaTierra = System.IO.Path.Combine(carpetaEjecutable, "earth_texture.jpg");

            if (System.IO.File.Exists(rutaTexturaTierra))
            {
                var mapImage = new BitmapImage();
                mapImage.BeginInit();
                mapImage.UriSource = new Uri(rutaTexturaTierra, UriKind.Absolute);
                mapImage.CacheOption = BitmapCacheOption.OnLoad;
                mapImage.EndInit();

                var materialTierra = new DiffuseMaterial(new ImageBrush(mapImage));
                var esferaTierra = new SphereVisual3D
                {
                    Center = new Point3D(0, 0, 0),
                    Radius = RADIO_TIERRA,
                    Material = materialTierra,
                    BackMaterial = materialTierra,
                    ThetaDiv = 120,
                    PhiDiv = 120
                };
                viewport.Children.Add(esferaTierra);
            }
            else
            {
                var esferaTierraPorDefecto = new SphereVisual3D { Center = new Point3D(0, 0, 0), Radius = RADIO_TIERRA, Fill = System.Windows.Media.Brushes.DarkBlue };
                viewport.Children.Add(esferaTierraPorDefecto);
            }

            DibujarRejillaGeografica(15, System.Windows.Media.Colors.DarkCyan);

            string directorioOriginal = Environment.CurrentDirectory;
            Model3DGroup modeloTipo1 = CargarModeloSeguro(carpetaEjecutable, "Avion1", "Avion1.obj");
            Model3DGroup modeloTipo2 = CargarModeloSeguro(carpetaEjecutable, "Avion2", "Avion2.obj");
            Model3DGroup modeloTipo3 = CargarModeloSeguro(carpetaEjecutable, "Avion3", "Avion3.obj");
            Environment.CurrentDirectory = directorioOriginal;

            var colorProteccion = System.Windows.Media.Color.FromArgb(15, 255, 0, 0); // Bajado un pelín a 15 para más sutileza
            var materialProteccion = MaterialHelper.CreateMaterial(colorProteccion);

            for (int i = 0; i < 10; i++)
            {
                listaAviones[i] = new ModelVisual3D();
                if (i % 3 == 0) listaAviones[i].Content = modeloTipo1?.Clone();
                else if (i % 3 == 1) listaAviones[i].Content = modeloTipo2?.Clone();
                else listaAviones[i].Content = modeloTipo3?.Clone();
                viewport.Children.Add(listaAviones[i]);

                // Modificado: Ponemos el Center nativo en (0,0,0) y dejaremos que se mueva 
                // con las mismas matrices de transformación que el avión para evitar tirones.
                listaEsferasProteccion[i] = new SphereVisual3D
                {
                    Center = new Point3D(0, 0, 0),
                    Radius = 6.0,
                    Material = materialProteccion,
                    BackMaterial = materialProteccion,
                    ThetaDiv = 18,
                    PhiDiv = 18
                };
                viewport.Children.Add(listaEsferasProteccion[i]);
            }

            DibujarRutaEsferica(lat1, lon1, latEnd1, lonEnd1, alturasMaxVuelos[0], coloresRutas[0]);
            DibujarRutaEsferica(lat2, lon2, latEnd2, lonEnd2, alturasMaxVuelos[1], coloresRutas[1]);
            DibujarRutaEsferica(lat3, lon3, latEnd3, lonEnd3, alturasMaxVuelos[2], coloresRutas[2]);
            DibujarRutaEsferica(lat4, lon4, latEnd4, lonEnd4, alturasMaxVuelos[3], coloresRutas[3]);
            DibujarRutaEsferica(lat5, lon5, latEnd5, lonEnd5, alturasMaxVuelos[4], coloresRutas[4]);
            DibujarRutaEsferica(lat6, lon6, latEnd6, lonEnd6, alturasMaxVuelos[5], coloresRutas[5]);
            DibujarRutaEsferica(lat7, lon7, latEnd7, lonEnd7, alturasMaxVuelos[6], coloresRutas[6]);
            DibujarRutaEsferica(lat8, lon8, latEnd8, lonEnd8, alturasMaxVuelos[7], coloresRutas[7]);
            DibujarRutaEsferica(lat9, lon9, latEnd9, lonEnd9, alturasMaxVuelos[8], coloresRutas[8]);
            DibujarRutaEsferica(lat10, lon10, latEnd10, lonEnd10, alturasMaxVuelos[9], coloresRutas[9]);
        }

        private Model3DGroup CargarModeloSeguro(string baseDir, string subFolder, string fileName)
        {
            string carpetaAvion = System.IO.Path.Combine(baseDir, "Modelos3D", subFolder);
            string rutaArchivo = System.IO.Path.Combine(carpetaAvion, fileName);
            if (System.IO.File.Exists(rutaArchivo))
            {
                try
                {
                    Environment.CurrentDirectory = carpetaAvion;
                    var lectorObj = new ObjReader();
                    return lectorObj.Read(rutaArchivo);
                }
                catch (Exception ex) { MessageBox.Show($"Error cargando {fileName}: {ex.Message}"); }
            }
            return null;
        }

        private void DibujarRejillaGeografica(int intervaloGrados, System.Windows.Media.Color colorRejilla)
        {
            for (int lat = -80; lat <= 80; lat += intervaloGrados)
            {
                var lineaParalelo = new LinesVisual3D { Color = colorRejilla, Thickness = 0.5 };
                for (int lon = -180; lon <= 180; lon += 5) lineaParalelo.Points.Add(CalcularPuntoEnSuperficie(RADIO_TIERRA + 0.2, lat, lon));
                viewport.Children.Add(lineaParalelo);
            }
        }

        private void DibujarRutaEsferica(double lat1, double lon1, double lat2, double lon2, double alturaMaxArco, System.Windows.Media.Color color)
        {
            var linea = new LinesVisual3D { Color = color, Thickness = 1.5 };
            int segmentos = 80;
            for (int i = 0; i <= segmentos; i++)
            {
                double t = (double)i / segmentos;
                double latInterpolar = lat1 + (lat2 - lat1) * t;
                double lonInterpolar = lon1 + (lon2 - lon1) * t;
                double alturaArco = Math.Sin(t * Math.PI) * alturaMaxArco;
                linea.Points.Add(CalcularPuntoEnSuperficie(RADIO_TIERRA + 0.5 + alturaArco, latInterpolar, lonInterpolar));
            }
            viewport.Children.Add(linea);
        }

        private Point3D CalcularPuntoEnSuperficie(double radio, double latitud, double longitud)
        {
            double latRad = latitud * Math.PI / 180.0;
            double lonRad = (longitud + 180.0) * Math.PI / 180.0;
            double x = radio * Math.Cos(latRad) * Math.Cos(lonRad);
            double y = radio * Math.Cos(latRad) * Math.Sin(lonRad);
            double z = radio * Math.Sin(latRad);
            return new Point3D(x, y, z);
        }

        private void ConfigurarAnimacion()
        {
            temporizadorAnimacion = new System.Windows.Forms.Timer { Interval = 30 };
            temporizadorAnimacion.Tick += AnimarVuelos;
            temporizadorAnimacion.Start();
        }

        private void AnimarVuelos(object sender, EventArgs e)
        {
            for (int i = 0; i < 10; i++)
            {
                progresosVuelos[i] += velocidadesVuelos[i];
                if (progresosVuelos[i] > 1.0) progresosVuelos[i] = 0.0;
            }

            double escala = 0.0035;

            ActualizarPosicionYOrientacion(listaAviones[0], listaEsferasProteccion[0], lat1, lon1, latEnd1, lonEnd1, progresosVuelos[0], alturasMaxVuelos[0], escala, 0.0);
            ActualizarPosicionYOrientacion(listaAviones[1], listaEsferasProteccion[1], lat2, lon2, latEnd2, lonEnd2, progresosVuelos[1], alturasMaxVuelos[1], escala, 270.0);
            ActualizarPosicionYOrientacion(listaAviones[2], listaEsferasProteccion[2], lat3, lon3, latEnd3, lonEnd3, progresosVuelos[2], alturasMaxVuelos[2], escala, 180.0);
            ActualizarPosicionYOrientacion(listaAviones[3], listaEsferasProteccion[3], lat4, lon4, latEnd4, lonEnd4, progresosVuelos[3], alturasMaxVuelos[3], escala, 0.0);
            ActualizarPosicionYOrientacion(listaAviones[4], listaEsferasProteccion[4], lat5, lon5, latEnd5, lonEnd5, progresosVuelos[4], alturasMaxVuelos[4], escala, 270.0);
            ActualizarPosicionYOrientacion(listaAviones[5], listaEsferasProteccion[5], lat6, lon6, latEnd6, lonEnd6, progresosVuelos[5], alturasMaxVuelos[5], escala, 180.0);
            ActualizarPosicionYOrientacion(listaAviones[6], listaEsferasProteccion[6], lat7, lon7, latEnd7, lonEnd7, progresosVuelos[6], alturasMaxVuelos[6], escala, 0.0);
            ActualizarPosicionYOrientacion(listaAviones[7], listaEsferasProteccion[7], lat8, lon8, latEnd8, lonEnd8, progresosVuelos[7], alturasMaxVuelos[7], escala, 270.0);
            ActualizarPosicionYOrientacion(listaAviones[8], listaEsferasProteccion[8], lat9, lon9, latEnd9, lonEnd9, progresosVuelos[8], alturasMaxVuelos[8], escala, 180.0);
            ActualizarPosicionYOrientacion(listaAviones[9], listaEsferasProteccion[9], lat10, lon10, latEnd10, lonEnd10, progresosVuelos[9], alturasMaxVuelos[9], escala, 0.0);
        }

        // --- MÉTODO CORREGIDO PARA EVITAR GIROS EXTRAÑOS DE PIVOTE ---
        private void ActualizarPosicionYOrientacion(ModelVisual3D avion, SphereVisual3D esfera, double lat1, double lon1, double lat2, double lon2, double progreso, double alturaMax, double escala, double anguloCorreccionGiro)
        {
            if (avion.Content == null) return;

            // 1. Coordenadas de posición actual
            double latAct = lat1 + (lat2 - lat1) * progreso;
            double lonAct = lon1 + (lon2 - lon1) * progreso;
            double alturaArco = Math.Sin(progreso * Math.PI) * alturaMax;
            Point3D posActual = CalcularPuntoEnSuperficie(RADIO_TIERRA + 0.5 + alturaArco, latAct, lonAct);

            // 2. Vector de avance basándonos en la siguiente posición matemática
            double pasoCalculo = 0.004;
            double siguienteProgreso = Math.Min(progreso + pasoCalculo, 1.0);
            double latSig = lat1 + (lat2 - lat1) * siguienteProgreso;
            double lonSig = lon1 + (lon2 - lon1) * siguienteProgreso;
            double alturaArcoSig = Math.Sin(siguienteProgreso * Math.PI) * alturaMax;
            Point3D posSiguiente = CalcularPuntoEnSuperficie(RADIO_TIERRA + 0.5 + alturaArcoSig, latSig, lonSig);

            Vector3D direccionAvance = posSiguiente - posActual;
            direccionAvance.Normalize();

            Vector3D vectorCielo = new Vector3D(posActual.X, posActual.Y, posActual.Z);
            vectorCielo.Normalize();

            Vector3D vectorAlas = Vector3D.CrossProduct(vectorCielo, direccionAvance);
            vectorAlas.Normalize();

            vectorCielo = Vector3D.CrossProduct(direccionAvance, vectorAlas);
            vectorCielo.Normalize();

            // ==========================================
            // CONSTRUCCIÓN ESTRICTA DE TRANSFORMACIONES
            // ==========================================

            // --- GRUPO 1: Transformaciones Locales (Antes de orientar o mover) ---
            // Esto escala el modelo y rota la guiñada (Yaw) usando el eje Z local original del objeto (0,0,1).
            // Al hacerse antes que nada, el pivote se mantiene perfectamente en el centro del avión.
            var transformacionesLocales = new Transform3DGroup();
            transformacionesLocales.Children.Add(new ScaleTransform3D(escala, escala, escala));

            if (anguloCorreccionGiro != 0.0)
            {
                transformacionesLocales.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0, 0, 1), anguloCorreccionGiro)));
            }

            // --- GRUPO 2: Orientación Espacial de la Ruta ---
            var matrizRotacionRuta = new Matrix3D(
                direccionAvance.X, direccionAvance.Y, direccionAvance.Z, 0,
                vectorAlas.X, vectorAlas.Y, vectorAlas.Z, 0,
                vectorCielo.X, vectorCielo.Y, vectorCielo.Z, 0,
                0, 0, 0, 1
            );
            var transformacionRuta = new MatrixTransform3D(matrizRotacionRuta);

            // --- GRUPO 3: Traslación Final a la Esfera Terrestre ---
            var transformacionTraslacion = new TranslateTransform3D(posActual.X, posActual.Y, posActual.Z);

            // Ensamblaje maestro en orden secuencial riguroso
            var grupoFinalAvion = new Transform3DGroup();
            grupoFinalAvion.Children.Add(transformacionesLocales); // 1º Escala y corrige el pivote centrado
            grupoFinalAvion.Children.Add(transformacionRuta);      // 2º Orienta hacia el rumbo de vuelo
            grupoFinalAvion.Children.Add(transformacionTraslacion); // 3º Lo ubica en la coordenada real del mapa

            // Se asigna la transformación limpia al avión
            avion.Transform = grupoFinalAvion;

            // Para la esfera, no aplicamos la corrección local de guiñada (ya que es simétrica), 
            // pero sí el rumbo y la posición exacta para sincronizarse al milímetro sin lag ni tirones matemáticos.
            if (esfera != null)
            {
                var grupoFinalEsfera = new Transform3DGroup();
                grupoFinalEsfera.Children.Add(transformacionRuta);
                grupoFinalEsfera.Children.Add(transformacionTraslacion);
                esfera.Transform = grupoFinalEsfera;
            }
        }

        private void Form1_Load(object sender, EventArgs e)
        {

        }
    }
}
