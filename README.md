# Currency Converter Application

**Student:** Musbah Mohammed Musbah Al-Askalani  
**Student ID:** 1320222402  
**Department:** Management Information Systems, Al-Aqsa University — Gaza (Faculty of Administration and Finance)

An offline Windows Forms application for browsing JSON exchange-rate files, converting amounts, managing temporary favorite currency pairs, and analyzing historical rates. The interface is Arabic and right-to-left.

## Requirements

- Windows 10 or later
- Visual Studio 2022 with the .NET desktop development workload
- .NET Framework 4.8 targeting pack/runtime
- .NET 8 SDK for the included core-check project
- Internet is not required while using the application. Visual Studio may need internet access once to restore the Newtonsoft.Json NuGet package.

## Open, build, and run

1. Open `CurrencyConverter.sln` in Visual Studio.
2. Restore NuGet packages if prompted.
3. Set `CurrencyConverter.WinForms` as the startup project.
4. Build the solution and start the application.
5. Sign in with username `Admin` and password `123`.

The JSON files are included under `CurrencyConverter.WinForms/Data`. A compiled Windows build is also included under `WindowsRelease`; extract the folder and launch `CurrencyConverter.exe`. The application copies the JSON files beside the executable during build. Use **استيراد JSON** on the currency-rates page to load additional daily JSON files. Imported files are validated before they update the archive.

For command-line users, run `build.bat`, then `run.bat`. The separate core logic checks can be run with .NET 8 using:

```text
dotnet run --project CurrencyConverter.CoreChecks/CurrencyConverter.CoreChecks.csproj --configuration Release
```

## Project layout

- `CurrencyConverter.Core` — JSON archive, validation, conversion, favorites, and historical analysis.
- `CurrencyConverter.WinForms` — the Windows Forms application and nine daily JSON files.
- `CurrencyConverter.CoreChecks` — executable checks for the core logic.
- `DOCUMENTATION.md` — Arabic project documentation, acceptance cases, class/data-structure notes, and discussion preparation.
