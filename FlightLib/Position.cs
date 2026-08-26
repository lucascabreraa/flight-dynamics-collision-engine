using System;

namespace FlightLib
{
    public class Position
    {
        // Coordenadas geográficas reales
        double latitud;   // grados decimales  (-90  a  +90)
        double longitud;  // grados decimales  (-180 a +180)
        int flightLevel; // FL en centenas de pies, ej: 350 = 35.000 ft


        public Position(double latitud, double longitud, int flightLevel = 0)
        {
            this.latitud = latitud;
            this.longitud = longitud;
            this.flightLevel = flightLevel;
        }


        public double GetLatitud() => latitud;
        public double GetLongitud() => longitud;
        public int GetFlightLevel() => flightLevel;

        // Alias legacy para no romper código existente
        public double GetX() => latitud;
        public double GetY() => longitud;


        public double Distancia(Position b)
        {
            const double R = 6371.0; // radio de la Tierra en km
            double dLat = (b.latitud - latitud) * Math.PI / 180.0;
            double dLon = (b.longitud - longitud) * Math.PI / 180.0;
            double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2)
                     + Math.Cos(latitud * Math.PI / 180.0)
                     * Math.Cos(b.latitud * Math.PI / 180.0)
                     * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
            return R * 2.0 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        }


        public double Distancia3D(Position b)
        {
            double dHoriz = Distancia(b);                  // km
            double dVert = Math.Abs(flightLevel - b.flightLevel) * 0.03048; // FL->ft->km (1 ft = 0.0003048 km)
            return Math.Sqrt(dHoriz * dHoriz + dVert * dVert);
        }
    }
}
