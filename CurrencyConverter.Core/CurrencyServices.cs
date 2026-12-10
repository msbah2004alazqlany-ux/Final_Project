using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace CurrencyConverter.Core
{
    public interface IRateRepository
    {
        IReadOnlyList<DailyRates> GetAll();
        DailyRates Get(DateTime date);
        DailyRates Latest { get; }
        int ImportFiles(IEnumerable<string> filePaths);
        void Reload();
    }

    public sealed class CurrencyArchive
    {
        private readonly SortedList<DateTime, DailyRates> _days = new SortedList<DateTime, DailyRates>();

        public int Count => _days.Count;
        public DailyRates Latest => _days.Count == 0 ? null : _days.Values[_days.Count - 1];
        public IReadOnlyList<DailyRates> Days => _days.Values.ToList().AsReadOnly();

        public DailyRates Get(DateTime date)
        {
            return _days.TryGetValue(date.Date, out var dailyRates) ? dailyRates : null;
        }

        public void Upsert(DailyRates dailyRates)
        {
            if (dailyRates == null) throw new ArgumentNullException(nameof(dailyRates));
            _days[dailyRates.Date.Date] = dailyRates;
        }

        public void Clear() => _days.Clear();
    }

    public sealed class RateImportException : Exception
    {
        public RateImportException(string message) : base(message) { }
        public RateImportException(string message, Exception innerException) : base(message, innerException) { }
    }

    public sealed class JsonRateRepository : IRateRepository
    {
        private readonly string _directory;
        private readonly CurrencyArchive _archive = new CurrencyArchive();

        public JsonRateRepository(string directory)
        {
            _directory = directory ?? throw new ArgumentNullException(nameof(directory));
            Directory.CreateDirectory(_directory);
        }

        public IReadOnlyList<DailyRates> GetAll() => _archive.Days;
        public DailyRates Get(DateTime date) => _archive.Get(date);
        public DailyRates Latest => _archive.Latest;

        public void Reload()
        {
            var parsed = new List<DailyRates>();
            foreach (var path in Directory.GetFiles(_directory, "*.json").OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
            {
                try
                {
                    parsed.Add(ParseFile(path));
                }
                catch (Exception ex)
                {
                    throw new RateImportException("Could not read " + Path.GetFileName(path) + ": " + ex.Message, ex);
                }
            }

            _archive.Clear();
            foreach (var dailyRates in parsed.OrderBy(item => item.Date))
                _archive.Upsert(dailyRates);
        }

        public int ImportFiles(IEnumerable<string> filePaths)
        {
            var paths = (filePaths ?? Enumerable.Empty<string>()).Where(File.Exists).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (paths.Count == 0)
                throw new RateImportException("Select at least one existing JSON file.");

            var parsed = new List<DailyRates>();
            foreach (var path in paths)
            {
                try
                {
                    parsed.Add(ParseFile(path));
                }
                catch (Exception ex)
                {
                    throw new RateImportException("Import cancelled. " + Path.GetFileName(path) + ": " + ex.Message, ex);
                }
            }

            foreach (var dailyRates in parsed)
            {
                var targetPath = Path.Combine(_directory, dailyRates.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + ".json");
                var dto = new RateFileDto
                {
                    Date = dailyRates.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    Base = dailyRates.BaseCurrency,
                    Rates = dailyRates.Rates.ToDictionary(item => item.Key, item => item.Value, StringComparer.OrdinalIgnoreCase)
                };
                File.WriteAllText(targetPath, JsonConvert.SerializeObject(dto, Formatting.Indented));
                _archive.Upsert(dailyRates);
            }

            return parsed.Count;
        }

        private static DailyRates ParseFile(string path)
        {
            var text = File.ReadAllText(path);
            var dto = JsonConvert.DeserializeObject<RateFileDto>(text);
            if (dto == null) throw new FormatException("The JSON document is empty or invalid.");
            if (!DateTime.TryParseExact(dto.Date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
                throw new FormatException("The date must use yyyy-MM-dd.");
            if (!string.Equals(dto.Base, "USD", StringComparison.OrdinalIgnoreCase))
                throw new FormatException("The base currency must be USD.");
            if (dto.Rates == null || dto.Rates.Count == 0)
                throw new FormatException("The rates object is missing or empty.");

            var normalized = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
            foreach (var item in dto.Rates)
            {
                var code = (item.Key ?? string.Empty).Trim().ToUpperInvariant();
                if (code.Length != 3 || !code.All(char.IsLetter))
                    throw new FormatException("Currency codes must contain three letters.");
                if (item.Value <= 0m)
                    throw new FormatException("Every rate must be positive.");
                if (normalized.ContainsKey(code))
                    throw new FormatException("Currency codes cannot be duplicated.");
                normalized.Add(code, item.Value);
            }

            if (!normalized.TryGetValue("USD", out var usdRate) || usdRate != 1m)
                throw new FormatException("USD must be present with a rate of exactly 1.");

            return new DailyRates(date, dto.Base, normalized);
        }

        private sealed class RateFileDto
        {
            [JsonProperty("date")] public string Date { get; set; }
            [JsonProperty("base")] public string Base { get; set; }
            [JsonProperty("rates")] public Dictionary<string, decimal> Rates { get; set; }
        }
    }

    public sealed class CurrencyConverterService
    {
        public decimal GetUnitRate(DailyRates rates, string fromCurrency, string toCurrency)
        {
            if (rates == null) throw new ArgumentNullException(nameof(rates));
            var source = rates.GetRate(fromCurrency);
            var target = rates.GetRate(toCurrency);
            if (source <= 0m) throw new InvalidOperationException("The source currency rate must be positive.");
            return target / source;
        }

        public decimal Convert(decimal amount, string fromCurrency, string toCurrency, DailyRates rates)
        {
            if (amount < 0m) throw new ArgumentOutOfRangeException(nameof(amount), "Amount cannot be negative.");
            return amount * GetUnitRate(rates, fromCurrency, toCurrency);
        }
    }

    public sealed class HistoricalAnalysisService
    {
        public AnalysisSummary Analyze(IEnumerable<DailyRates> days, DateTime start, DateTime end, string currencyCode)
        {
            if (start.Date > end.Date)
                throw new ArgumentException("Start date must not be later than end date.");
            var code = (currencyCode ?? string.Empty).Trim().ToUpperInvariant();
            if (code.Length == 0 || code == "USD")
                throw new ArgumentException("Choose a supported currency other than USD.", nameof(currencyCode));

            var points = (days ?? Enumerable.Empty<DailyRates>())
                .Where(item => item.Date.Date >= start.Date && item.Date.Date <= end.Date)
                .Where(item => item.TryGetRate(code, out _))
                .OrderBy(item => item.Date)
                .Select(item => new RatePoint(item.Date, item.GetRate(code)))
                .ToList();

            if (points.Count == 0)
                return null;
            return new AnalysisSummary(code, points);
        }
    }

    public sealed class FavouritePairCollection
    {
        private readonly List<CurrencyPair> _pairs = new List<CurrencyPair>();
        public IReadOnlyList<CurrencyPair> Items => _pairs.AsReadOnly();

        public bool Add(string fromCurrency, string toCurrency)
        {
            var pair = new CurrencyPair(fromCurrency, toCurrency);
            if (_pairs.Contains(pair)) return false;
            _pairs.Add(pair);
            return true;
        }

        public bool RemoveAt(int index)
        {
            if (index < 0 || index >= _pairs.Count) return false;
            _pairs.RemoveAt(index);
            return true;
        }

        public void Clear() => _pairs.Clear();
    }
}
