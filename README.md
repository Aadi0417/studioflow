# StudioFlow

**A creator studio operations manager** for podcast teams, audio producers, and video creators. StudioFlow coordinates room availability, walk-in sessions, timed billing, payments, maintenance, and daily utilization from a desktop app.

## What it does

- Shows a live room map across podcast, audio, video, and post-production spaces.
- Starts a studio session for a creator or team and recommends a compatible available room.
- Tracks the active session and calculates hourly charges when the team finishes.
- Records cash, UPI, or card settlement and creates a printable session receipt.
- Searches creator history, reviews transactions, exports reports, and manages room rates and maintenance.
- Uses operator and administrator roles, salted password hashing, and an audit log.

StudioFlow keeps the existing layered .NET architecture: Avalonia MVVM, Core entities and interfaces, service logic, EF Core persistence, and MySQL storage.

## Run it

Requirements: .NET 10 SDK and MySQL running locally. The default connection targets `studioflow_db` with the local `root` account and no password. Change `src/ParkEase.App/appsettings.json` or set `STUDIOFLOW_DB_CONNECTION` to use another connection.

From the project directory:

```bash
dotnet run --project src/ParkEase.App/ParkEase.App.csproj
```

On first launch, StudioFlow creates its database schema and seeds original sample rooms and rates.

## Demo accounts

| Role | Username | Password |
|---|---|---|
| Studio Manager | `admin` | `Admin@123` |
| Studio Host | `operator` | `Operator@123` |

The login screen also has demo sign-in buttons.

## Build and tests

```bash
dotnet build ParkEase.slnx
dotnet test tests/ParkEase.Tests/ParkEase.Tests.csproj
```

The app and project folders retain their original `ParkEase.*` names internally; **StudioFlow** is the product name and the domain shown to users.
