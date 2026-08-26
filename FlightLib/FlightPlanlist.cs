using System;
using System.IO;

namespace FlightLib
{
    public class FlightPlanlist
    {
        const int MAX = 20;
        FlightPlan[] vector = new FlightPlan[MAX];
        int number = 0;

        public int Count => number;

        public void Clear()
        {
            for (int i = 0; i < number; i++) vector[i] = null;
            number = 0;
        }

        public int AddFlightPlan(FlightPlan p)
        {
            if (number == MAX) return -1;
            vector[number++] = p;
            return 0;
        }

        // Alias antiguo (mantiene compatibilidad)
        public int AddFlightPLan(FlightPlan p) => AddFlightPlan(p);

        public FlightPlan GetFlightPlan(int i)
            => (i >= 0 && i < number) ? vector[i] : null;

        public FlightPlan GetFlightById(string id)
        {
            for (int i = 0; i < number; i++)
            {
                if (vector[i].GetId().Equals(id, StringComparison.OrdinalIgnoreCase))
                    return vector[i];
            }
            return null;
        }

        public void Mover(double tiempoMin)
        {
            for (int i = 0; i < number; i++) vector[i].Mover(tiempoMin);
        }

        public void EscribeConsola()
        {
            for (int i = 0; i < number; i++) vector[i].EscribeConsola();
        }

        /// <summary>
        /// Carga vuelos desde un fichero CSV con formato:
        ///   id ; latOrigen ; lonOrigen ; latDestino ; lonDestino ; velocidad(km/h) ; FL
        /// La línea del FL es opcional (si se omite se usa FL000).
        /// </summary>
        public int Load(string filePath)
        {
            if (!File.Exists(filePath))
            {
                Console.WriteLine("Archivo no encontrado: " + filePath);
                return -1;
            }

            foreach (string linea in File.ReadAllLines(filePath))
            {
                string l = linea.Trim();
                if (l == "" || l.StartsWith("#")) continue;

                string[] p = l.Split(';');
                if (p.Length < 6)
                {
                    Console.WriteLine("Línea inválida: " + l);
                    continue;
                }

                string id = p[0].Trim();
                double cpLat = double.Parse(p[1].Trim());
                double cpLon = double.Parse(p[2].Trim());
                double fpLat = double.Parse(p[3].Trim());
                double fpLon = double.Parse(p[4].Trim());
                double vel = double.Parse(p[5].Trim());
                int fl = p.Length >= 7 ? int.Parse(p[6].Trim()) : 0;
                string companyName = p.Length >= 8 ? p[7].Trim() : "Unknown";

                int res = AddFlightPlan(new FlightPlan(id, cpLat, cpLon, fpLat, fpLon, vel, fl, companyName));
                if (res != 0)
                {
                    Console.WriteLine("Lista llena.");
                    return -2;
                }
            }
            return 0;
        }
    }
}
