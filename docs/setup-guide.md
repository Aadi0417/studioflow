# StudioFlow setup

## Requirements

- .NET 10 SDK
- A running MySQL server

## Database

The default connection is configured in `src/ParkEase.App/appsettings.json` for a local MySQL server (`root`, blank password) and the `studioflow_db` database. Set `STUDIOFLOW_DB_CONNECTION` or edit that setting if your local credentials differ.

The app creates its tables and adds the StudioFlow demo rooms and rates on first launch. `database/schema.sql` is also available when you want to create the schema manually; the application initializer supplies the sample data and correctly hashed demo accounts.

## Launch

Run from the project directory:

```bash
dotnet run --project src/ParkEase.App/ParkEase.App.csproj
```

Demo logins are `admin` / `Admin@123` for the Studio Manager and `operator` / `Operator@123` for the Studio Host. The login screen offers one-click demo sign-in.
