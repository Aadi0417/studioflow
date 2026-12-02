# StudioFlow verification notes

The automated suite covers the StudioFlow session lifecycle, hourly billing policies, persistence initialization, and role checks. Its cases include creator-name normalization, duplicate active teams, room type compatibility, maintenance protection, repeat settlement prevention, and all three seeded studio types.

Run the suite from the project directory:

```bash
dotnet test tests/ParkEase.Tests/ParkEase.Tests.csproj
```

Verified during the conversion: **14 passed, 0 failed**. The full solution build also completed successfully with four Avalonia `Watermark` deprecation warnings.
