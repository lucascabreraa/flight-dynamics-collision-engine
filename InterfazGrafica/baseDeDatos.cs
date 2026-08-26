using System;
using System.Data;
using System.Data.SQLite;
using System.IO;

namespace InterfazGrafica
{
    internal class BaseDeDatos
    {
        private SQLiteConnection cnx;

        // Acceso a la conexión
        public SQLiteConnection Cnx => cnx;

        // Inicio de conexión
        public void Iniciar()
        {
            string nombreArchivo = "miDB.db";
            string ruta = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "database", nombreArchivo);
            string rutaCompleta = Path.GetFullPath(ruta);

            // Crear carpeta si no existe la carpeta
            Directory.CreateDirectory(Path.GetDirectoryName(rutaCompleta));

            // Crear base de datos si no existe la base de datos
            bool nuevaBD = !File.Exists(rutaCompleta);
            if (nuevaBD)
                SQLiteConnection.CreateFile(rutaCompleta);

            try
            {
                cnx = new SQLiteConnection($"Data Source={rutaCompleta};Version=3;");
                cnx.Open();
                Console.WriteLine("Base de datos abierta.");

                // Crear tabla si no existe
                // Este punto es muy importante la verdad
                // Crear tabla de usuarios si no existe
                string sqlUsuarios =@"CREATE TABLE IF NOT EXISTS usuarios (nombre TEXT PRIMARY KEY,contrasena TEXT NOT NULL);";
                using (SQLiteCommand cmd = new SQLiteCommand(sqlUsuarios, cnx))
                    cmd.ExecuteNonQuery();

                // Crear tabla de compañías si no existe
                string sqlCompanies = @"CREATE TABLE IF NOT EXISTS companies (name TEXT PRIMARY KEY, phone TEXT, email TEXT);";
                using (SQLiteCommand cmd = new SQLiteCommand(sqlCompanies, cnx))
                    cmd.ExecuteNonQuery();
            }
            catch (SQLiteException ex)
            {
                Console.WriteLine("Error DB: " + ex.Message);
            }
        }


        // Tablas de la base de datos
        public void ListarTablas()
        {
            if (cnx == null || cnx.State != System.Data.ConnectionState.Open)
            {
                Console.WriteLine("La conexión no está abierta.");
                return;
            }

            string sql = "SELECT name FROM sqlite_master WHERE type='table';";
            SQLiteCommand cmd = new SQLiteCommand(sql, cnx);
            SQLiteDataReader reader = cmd.ExecuteReader();

            Console.WriteLine("Tablas en la base de datos:");
            while (reader.Read())
            {
                Console.WriteLine(reader.GetString(0));
            }
        }

        // DataTable con los nombres de los usuarios y sus respectivas contraseñas
        public DataTable PonerNombre()
        {
            DataTable dt = new DataTable();

            if (cnx == null || cnx.State != System.Data.ConnectionState.Open)
            {
                throw new InvalidOperationException("La conexión a la base de datos no está abierta.");
            }

            try
            {
                string sql = "SELECT nombre FROM usuarios";
                SQLiteDataAdapter adapter = new SQLiteDataAdapter(sql, cnx);
                adapter.Fill(dt);
            }
            catch (SQLiteException ex)
            {
                Console.WriteLine($"Error al leer usuarios: {ex.Message}");
            }

            return dt;
        }

        // CAquí se acab la conexión
        public void Cerrar()
        {
            if (cnx != null)
            {
                cnx.Close();
                cnx.Dispose();
            }
        }

        public bool CrearUsuario(string nombre, string contrasena)
        {
            if (cnx == null || cnx.State != ConnectionState.Open)
            {
                Console.WriteLine("La conexión no está abierta.");
                return false;
            }

            try
            {
                // Comprobamos si el usuario ya existe
                string checkSql = "SELECT COUNT(*) FROM usuarios WHERE nombre = @nombre";
                using (SQLiteCommand checkCmd = new SQLiteCommand(checkSql, cnx))
                {
                    checkCmd.Parameters.AddWithValue("@nombre", nombre);
                    long count = (long)checkCmd.ExecuteScalar();
                    if (count > 0)
                        return false; // Usuario ya existe
                }

                // Inserta el nuevo usuario
                string sql = "INSERT INTO usuarios (nombre, contrasena) VALUES (@nombre, @contrasena)";
                using (SQLiteCommand cmd = new SQLiteCommand(sql, cnx))
                {
                    cmd.Parameters.AddWithValue("@nombre", nombre);
                    cmd.Parameters.AddWithValue("@contrasena", contrasena);
                    cmd.ExecuteNonQuery();
                    return true;
                }
            }
            catch (SQLiteException ex)
            {
                Console.WriteLine($"Error al crear usuario: {ex.Message}");
                return false;
            }
        }

        public bool IniciarSesion(string nombre, string contrasena)
        {
            if (cnx == null || cnx.State != ConnectionState.Open)
            {
                Console.WriteLine("La conexión no está abierta.");
                return false;
            }

            try
            {
                string sql = "SELECT COUNT(*) FROM usuarios WHERE nombre = @nombre AND contrasena = @contrasena";
                using (SQLiteCommand cmd = new SQLiteCommand(sql, cnx))
                {
                    cmd.Parameters.AddWithValue("@nombre", nombre);
                    cmd.Parameters.AddWithValue("@contrasena", contrasena);
                    long count = (long)cmd.ExecuteScalar();
                    return count > 0;
                }
            }
            catch (SQLiteException ex)
            {
                Console.WriteLine($"Error al iniciar sesión: {ex.Message}");
                return false;
            }
        }

        // ── Gestión de Compañías ──────────────────────────────────────

        public DataTable ObtenerCompanies()
        {
            DataTable dt = new DataTable();
            if (cnx == null || cnx.State != ConnectionState.Open) return dt;
            try
            {
                string sql = "SELECT name AS Nombre, phone AS Telefono, email AS Email FROM companies";
                SQLiteDataAdapter adapter = new SQLiteDataAdapter(sql, cnx);
                adapter.Fill(dt);
            }
            catch (SQLiteException ex) { Console.WriteLine($"Error al leer compañías: {ex.Message}"); }
            return dt;
        }

        public bool InsertarCompany(string name, string phone, string email)
        {
            if (cnx == null || cnx.State != ConnectionState.Open) return false;
            try
            {
                // Verifica si existe para actualizar o insertar
                string sql = @"INSERT INTO companies (name, phone, email) VALUES (@name, @phone, @email)
                               ON CONFLICT(name) DO UPDATE SET phone=excluded.phone, email=excluded.email;";
                using (SQLiteCommand cmd = new SQLiteCommand(sql, cnx))
                {
                    cmd.Parameters.AddWithValue("@name", name);
                    cmd.Parameters.AddWithValue("@phone", phone);
                    cmd.Parameters.AddWithValue("@email", email);
                    cmd.ExecuteNonQuery();
                    return true;
                }
            }
            catch (SQLiteException ex)
            {
                Console.WriteLine($"Error al insertar compañía: {ex.Message}");
                return false;
            }
        }

        public bool EliminarCompany(string name)
        {
            if (cnx == null || cnx.State != ConnectionState.Open) return false;
            try
            {
                string sql = "DELETE FROM companies WHERE name = @name";
                using (SQLiteCommand cmd = new SQLiteCommand(sql, cnx))
                {
                    cmd.Parameters.AddWithValue("@name", name);
                    cmd.ExecuteNonQuery();
                    return true;
                }
            }
            catch (SQLiteException ex)
            {
                Console.WriteLine($"Error al eliminar compañía: {ex.Message}");
                return false;
            }
        }
    }
}
