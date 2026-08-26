using System;

namespace FlightLib
{
    public class FlightPlan
    {
        string id;
        Position currentPosition;
        Position initialPosition;
        Position finalPosition;
        double velocidad;   // km/h
        int flightLevel; // FL elegido por el usuario
        public string CompanyName { get; private set; }

        // ── Constructor principal ──────────────────────────────────────
        public FlightPlan(string id,
                          double cpLat, double cpLon,
                          double fpLat, double fpLon,
                          double velocidad,
                          int flightLevel = 0,
                          string companyName = "Unknown")
        {
            this.id = id;
            this.flightLevel = flightLevel;
            this.velocidad = velocidad;
            this.CompanyName = companyName;

            currentPosition = new Position(cpLat, cpLon, flightLevel);
            initialPosition = new Position(cpLat, cpLon, flightLevel);
            finalPosition = new Position(fpLat, fpLon, flightLevel);
        }

        // ── Setters ────────────────────────────────────────────────────
        public void SetVelocidad(double v) => velocidad = v;
        public void SetFlightLevel(int fl)
        {
            flightLevel = fl;
            currentPosition = new Position(currentPosition.GetLatitud(), currentPosition.GetLongitud(), fl);
            finalPosition = new Position(finalPosition.GetLatitud(), finalPosition.GetLongitud(), fl);
        }
        public void SetCurrentPosition(Position p)
        {
            if (p == null) return;
            currentPosition = new Position(p.GetLatitud(), p.GetLongitud(), p.GetFlightLevel());
        }
        public void CambiarDestino(double latitud, double longitud)
        {
            initialPosition = new Position(currentPosition.GetLatitud(), currentPosition.GetLongitud(), flightLevel);
            finalPosition = new Position(latitud, longitud, flightLevel);
        }

        // ── Getters ────────────────────────────────────────────────────
        public string GetId() => id;
        public Position GetCurrentPosition() => currentPosition;
        public Position GetFinalPosition() => finalPosition;
        public double GetVelocidad() => velocidad;
        public int GetFlightLevel() => flightLevel;

        // ── Movimiento ─────────────────────────────────────────────────
        /// <summary>
        /// Mueve el vuelo durante <paramref name="tiempoMin"/> minutos.
        /// </summary>
        public void Mover(double tiempoMin)
        {
            double dLat = finalPosition.GetLatitud() - currentPosition.GetLatitud();
            double dLon = finalPosition.GetLongitud() - currentPosition.GetLongitud();
            
            // Ajuste por el antimeridiano (camino más corto)
            while (dLon > 180) dLon -= 360;
            while (dLon < -180) dLon += 360;

            double dist = currentPosition.Distancia(finalPosition); // km

            if (dist < 0.01) return;

            double distRecorrida = tiempoMin * velocidad / 60.0; // km

            if (distRecorrida >= dist)
            {
                currentPosition = new Position(finalPosition.GetLatitud(),
                                               finalPosition.GetLongitud(),
                                               flightLevel);
                return;
            }

            double ratio = distRecorrida / dist;
            double newLat = currentPosition.GetLatitud() + dLat * ratio;
            double newLon = currentPosition.GetLongitud() + dLon * ratio;
            
            // Normalizar a [-180, 180]
            while (newLon > 180) newLon -= 360;
            while (newLon < -180) newLon += 360;

            currentPosition = new Position(newLat, newLon, flightLevel);
        }

        public bool EstaEnDestino() => currentPosition.Distancia(finalPosition) < 0.5; // < 0.5 km

        public double GetTiempoRestante()
        {
            double dist = currentPosition.Distancia(finalPosition);
            if (velocidad == 0) return double.MaxValue;
            return dist / velocidad * 60.0; // minutos
        }

        public Position GetPositionAtTime(double tiempoMin)
        {
            double dLat = finalPosition.GetLatitud() - currentPosition.GetLatitud();
            double dLon = finalPosition.GetLongitud() - currentPosition.GetLongitud();
            
            // Ajuste por el antimeridiano (camino más corto)
            while (dLon > 180) dLon -= 360;
            while (dLon < -180) dLon += 360;

            double dist = currentPosition.Distancia(finalPosition);

            if (dist < 0.01)
                return new Position(currentPosition.GetLatitud(), currentPosition.GetLongitud(), flightLevel);

            double distRecorrida = tiempoMin * velocidad / 60.0;

            if (distRecorrida >= dist)
                return new Position(finalPosition.GetLatitud(), finalPosition.GetLongitud(), flightLevel);

            double ratio = distRecorrida / dist;
            double newLat = currentPosition.GetLatitud() + dLat * ratio;
            double newLon = currentPosition.GetLongitud() + dLon * ratio;
            
            // Normalizar a [-180, 180]
            while (newLon > 180) newLon -= 360;
            while (newLon < -180) newLon += 360;

            return new Position(newLat, newLon, flightLevel);
        }

        public void ResetPosition()
        {
            currentPosition = new Position(initialPosition.GetLatitud(),
                                           initialPosition.GetLongitud(),
                                           flightLevel);
        }

        // ── Conflicto ──────────────────────────────────────────────────
        public bool Conflicto(FlightPlan b, double distanciaSegKm)
        {
            double dVert = Math.Abs(flightLevel - b.flightLevel) * 0.03048; // 1 FL = 100 ft = 0.03048 km
            if (dVert >= 1.0) return false; // Separación vertical mayor a 1000m (1km) es segura
            return currentPosition.Distancia(b.currentPosition) < distanciaSegKm;
        }

        public static bool PredecirConflicto(FlightPlan fp1, FlightPlan fp2, double distanciaSegKm)
        {
            double dVert = Math.Abs(fp1.GetFlightLevel() - fp2.GetFlightLevel()) * 0.03048;
            if (dVert >= 1.0) return false; // Separación vertical segura (>= 1000m)

            double tSim = Math.Min(fp1.GetTiempoRestante(), fp2.GetTiempoRestante());
            if (tSim <= 0) return false;

            double dt = 1.0;

            Position p1_0 = fp1.GetPositionAtTime(0);
            Position p2_0 = fp2.GetPositionAtTime(0);
            Position p1_1 = fp1.GetPositionAtTime(dt);
            Position p2_1 = fp2.GetPositionAtTime(dt);

            double v1x = p1_1.GetLatitud() - p1_0.GetLatitud();
            double v1y = p1_1.GetLongitud() - p1_0.GetLongitud();
            double v2x = p2_1.GetLatitud() - p2_0.GetLatitud();
            double v2y = p2_1.GetLongitud() - p2_0.GetLongitud();

            double dx0 = p1_0.GetLatitud() - p2_0.GetLatitud();
            double dy0 = p1_0.GetLongitud() - p2_0.GetLongitud();
            double dvx = v1x - v2x;
            double dvy = v1y - v2y;

            double pvv = dvx * dvx + dvy * dvy;
            double tMin = (pvv < 1e-12) ? 0.0 : -(dx0 * dvx + dy0 * dvy) / pvv;
            if (tMin < 0) tMin = 0;
            if (tMin > tSim) tMin = tSim;

            Position pm1 = fp1.GetPositionAtTime(tMin);
            Position pm2 = fp2.GetPositionAtTime(tMin);

            return pm1.Distancia(pm2) < distanciaSegKm;
        }

        public static void AjustarVelocidadParaEvitarConflicto(FlightPlan v1, FlightPlan v2, double distanciaSegKm)
        {
            double factor = 0.95;
            for (int iter = 0; iter < 50 && PredecirConflicto(v1, v2, distanciaSegKm); iter++)
            {
                double nv = v2.GetVelocidad() * factor;
                if (nv < 1.0) { v2.SetVelocidad(1.0); break; }
                v2.SetVelocidad(nv);
            }
        }

        public void EscribeConsola()
        {
            Console.WriteLine("── Vuelo {0} ──", id);
            Console.WriteLine("  FL{0}   Vel: {1:F1} km/h", flightLevel, velocidad);
            Console.WriteLine("  Pos: ({0:F4}°, {1:F4}°)", currentPosition.GetLatitud(), currentPosition.GetLongitud());
            Console.WriteLine("  Dest:({0:F4}°, {1:F4}°)", finalPosition.GetLatitud(), finalPosition.GetLongitud());
            if (EstaEnDestino()) Console.WriteLine("  [EN DESTINO]");
        }
    }
}
