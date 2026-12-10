using System;
using System.Globalization;
using System.IO;
using CurrencyConverter.Core;

var root = Path.Combine(Path.GetTempPath(), "CurrencyConverterChecks-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(root);
try
{
    File.WriteAllText(Path.Combine(root, "2026-12-01.json"), Json("2026-12-01", 3.2m));
    File.WriteAllText(Path.Combine(root, "2026-12-03.json"), Json("2026-12-03", 3.4m));
    var repository = new JsonRateRepository(root);
    repository.Reload();
    Check(repository.GetAll().Count == 2, "Loads two JSON records.");
    Check(repository.GetAll()[0].Date < repository.GetAll()[1].Date, "Sorts the archive by date.");
    Check(repository.Latest!.Date == new DateTime(2026, 12, 3), "Returns the newest record.");

    var converter = new CurrencyConverterService();
    Check(converter.Convert(100m, "USD", "ILS", repository.Get(new DateTime(2026, 12, 1))!) == 320m, "Converts USD to ILS.");
    Check(converter.Convert(32m, "ILS", "USD", repository.Get(new DateTime(2026, 12, 1))!) == 10m, "Converts ILS to USD.");

    var analysis = new HistoricalAnalysisService().Analyze(repository.GetAll(), new DateTime(2026, 12, 1), new DateTime(2026, 12, 3), "ILS");
    Check(analysis != null && analysis.Count == 2, "Does not create values for missing days.");
    Check(analysis!.Minimum == 3.2m && analysis.Maximum == 3.4m && analysis.Average == 3.3m, "Calculates historical statistics.");

    var favorites = new FavouritePairCollection();
    Check(favorites.Add("usd", "ils"), "Adds a favorite pair.");
    Check(!favorites.Add("USD", "ILS") && favorites.Items.Count == 1, "Prevents a duplicate ordered pair.");
    Check(favorites.Add("ILS", "USD"), "Keeps the reverse direction as a separate pair.");
    Check(favorites.RemoveAt(0) && favorites.Items.Count == 1, "Removes a selected pair.");
    favorites.Clear();
    Check(favorites.Items.Count == 0, "Clears the session favorites.");

    var invalidPath = Path.Combine(root, "invalid.json");
    File.WriteAllText(invalidPath, Json("2026-12-04", 0m));
    var failed = false;
    try { repository.ImportFiles(new[] { invalidPath }); }
    catch (RateImportException) { failed = true; }
    Check(failed && repository.GetAll().Count == 2, "Rejects invalid data without changing the archive.");

    var importedPath = Path.Combine(root, "extra.json");
    File.WriteAllText(importedPath, Json("2026-12-05", 3.5m));
    Check(repository.ImportFiles(new[] { importedPath }) == 1 && repository.GetAll().Count == 3, "Imports valid JSON data.");

    var packagedData = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../CurrencyConverter.WinForms/Data"));
    var acceptanceRepository = new JsonRateRepository(packagedData);
    acceptanceRepository.Reload();
    Check(acceptanceRepository.GetAll().Count == 9, "Loads all nine packaged daily files.");
    Check(acceptanceRepository.Get(new DateTime(2026, 12, 1))!.GetRate("ILS") == 3.2482m, "Matches the ILS rate for 2026-12-01.");
    Check(acceptanceRepository.Get(new DateTime(2026, 12, 5))!.GetRate("ILS") == 3.2839m, "Matches the ILS rate for 2026-12-05.");
    var acceptanceAnalysis = new HistoricalAnalysisService().Analyze(acceptanceRepository.GetAll(),
        new DateTime(2026, 12, 1), new DateTime(2026, 12, 5), "ILS");
    Check(acceptanceAnalysis!.Count == 5 && acceptanceAnalysis.Maximum == 3.2904m,
        "Matches the five-point ILS historical acceptance case.");

    Console.WriteLine("All core checks passed.");
}
finally
{
    Directory.Delete(root, true);
}

static string Json(string date, decimal ils) =>
    "{\"date\":\"" + date + "\",\"base\":\"USD\",\"rates\":{\"USD\":1.0,\"ILS\":" + ils.ToString(CultureInfo.InvariantCulture) + "}}";

static void Check(bool condition, string description)
{
    if (!condition) throw new InvalidOperationException("Check failed: " + description);
    Console.WriteLine("PASS: " + description);
}
