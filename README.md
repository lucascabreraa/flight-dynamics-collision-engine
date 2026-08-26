# 3D Flight Dynamics & Airspace Conflict Detection Engine

<div align="center">

![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?style=for-the-badge&logo=dotnet)
![C#](https://img.shields.io/badge/C%23-Windows_Forms-239120?style=for-the-badge&logo=csharp)
![SQLite](https://img.shields.io/badge/SQLite-003B57?style=for-the-badge&logo=sqlite)
![Platform](https://img.shields.io/badge/Platform-Windows-0078D4?style=for-the-badge&logo=windows)

**A real-time 3D airspace simulator with dynamic flight tracking, conflict prediction and detection, interactive airport management, and voice command support.**

</div>

---

## Features

- **Real-time 3D visualization** — Interactive globe with live aircraft movement powered by HelixToolkit
- **Conflict detection & prediction** — Automatic detection of airspace conflicts between flights with configurable safety margins
- **Automatic conflict resolution** — Speed adjustment algorithm to avoid predicted collisions
- **Flight plan management** — Create, modify, and delete flight plans with origin/destination coordinates, altitude (FL), and speed
- **Airport management** — JSON-based airport database with search and selection support
- **Company management** — Register and manage airline companies linked to flights
- **Voice commands** — Speech recognition support via System.Speech
- **User authentication** — Secure login and registration system backed by SQLite
- **Multiple aircraft models** — 3D models including commercial aircraft, B-2 stealth bomber, UFO, eagle, and missile
- **Configurable parameters** — Adjustable simulation speed, conflict distance thresholds, and more

---

## Project Structure

```
3DFlightDynamics/
├── FlightLib/                  # Core flight logic library
│   ├── FlightPlan.cs           # Flight plan model & movement engine
│   ├── FlightPlanlist.cs       # Flight list manager (CSV loader)
│   └── Position.cs             # Geospatial position & distance calculations
│
├── InterfazGrafica/            # Windows Forms UI application
│   ├── EspacioAereo.cs         # Main 3D airspace view & simulation loop
│   ├── PlanesDeVuelo.cs        # Flight plan management panel
│   ├── Principal.cs            # Main dashboard window
│   ├── login.cs                # Authentication screen
│   ├── baseDeDatos.cs          # SQLite database layer
│   ├── CompanyManagerForm.cs   # Airline company management
│   ├── SelectorModelos.cs      # 3D model selector
│   ├── Parametros.cs           # Simulation parameter settings
│   ├── Modelos/                # 3D object files (.obj, .mtl, textures)
│   └── database/               # SQLite runtime libraries
│
├── files/
│   ├── aeropuertos.json        # Airport database
│   └── espacio_aereo_prueba.txt # Sample airspace/flight data
│
└── 3DFlightDynamics.sln        # Visual Studio solution
```

---

## Getting Started

### Prerequisites

- [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- Windows 10/11 (Windows Forms + WPF required)
- Visual Studio 2022 (recommended) or any .NET 8 compatible IDE

### Build & Run

```bash
# Clone the repository
git clone https://github.com/YOUR_USERNAME/3DFlightDynamics.git
cd 3DFlightDynamics

# Restore NuGet packages and build
dotnet restore
dotnet build

# Run the application
dotnet run --project InterfazGrafica
```

Or simply open `3DFlightDynamics.sln` in **Visual Studio 2022** and press **F5**.

### First Launch

1. The SQLite database is created automatically on first run
2. Register a new user account from the login screen
3. Load a flight plan from `files/espacio_aereo_prueba.txt` or create one manually

---

## Dependencies

| Package | Version | Purpose |
|---|---|---|
| [HelixToolkit.Wpf](https://github.com/helix-toolkit/helix-toolkit) | 3.1.2 | 3D rendering engine |
| [System.Data.SQLite.Core](https://system.data.sqlite.org/) | 1.0.119 | SQLite database access |
| [System.Speech](https://www.nuget.org/packages/System.Speech) | 10.0.8 | Voice command recognition |

---

## Security Notes

- The `.db` database file is excluded from version control via `.gitignore`
- User passwords are stored in the local SQLite database — **not synced to the repo**
- Each user runs their own local database instance

---

## License

This project was developed as an academic project. All rights reserved by the authors.
