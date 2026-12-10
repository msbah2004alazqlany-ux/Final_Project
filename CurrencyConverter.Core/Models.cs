using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace CurrencyConverter.Core
{
    public sealed class DailyRates
    {
        private readonly ReadOnlyDictionary<string, decimal> _rates;

        public DateTime Date { get; }
        public string BaseCurrency { get; }
        public IReadOnlyDictionary<string, decimal> Rates => _rates;

        public DailyRates(DateTime date, string baseCurrency, IDictionary<string, decimal> rates)
        {
            Date = date.Date;
            BaseCurrency = (baseCurrency ?? string.Empty).Trim().ToUpperInvariant();
            _rates = new ReadOnlyDictionary<string, decimal>(
                new Dictionary<string, decimal>(rates ?? throw new ArgumentNullException(nameof(rates)), StringComparer.OrdinalIgnoreCase));
        }

        public bool TryGetRate(string currencyCode, out decimal rate)
        {
            return _rates.TryGetValue((currencyCode ?? string.Empty).Trim().ToUpperInvariant(), out rate);
        }

        public decimal GetRate(string currencyCode)
        {
            if (!TryGetRate(currencyCode, out var rate))
                throw new KeyNotFoundException("The selected currency is not available for this date.");
            return rate;
        }
    }

    public sealed class CurrencyPair : IEquatable<CurrencyPair>
    {
        public string FromCurrency { get; }
        public string ToCurrency { get; }

        public CurrencyPair(string fromCurrency, string toCurrency)
        {
            FromCurrency = Normalize(fromCurrency);
            ToCurrency = Normalize(toCurrency);
            if (FromCurrency.Length == 0 || ToCurrency.Length == 0)
                throw new ArgumentException("Both currency codes are required.");
        }

        private static string Normalize(string value) => (value ?? string.Empty).Trim().ToUpperInvariant();

        public bool Equals(CurrencyPair other)
        {
            return other != null &&
                   StringComparer.OrdinalIgnoreCase.Equals(FromCurrency, other.FromCurrency) &&
                   StringComparer.OrdinalIgnoreCase.Equals(ToCurrency, other.ToCurrency);
        }

        public override bool Equals(object obj) => Equals(obj as CurrencyPair);
        public override int GetHashCode() => (FromCurrency.ToUpperInvariant() + "|" + ToCurrency.ToUpperInvariant()).GetHashCode();
    }

    public sealed class RatePoint
    {
        public DateTime Date { get; }
        public decimal Value { get; }

        public RatePoint(DateTime date, decimal value)
        {
            Date = date.Date;
            Value = value;
        }
    }

    public sealed class AnalysisSummary
    {
        public string CurrencyCode { get; }
        public IReadOnlyList<RatePoint> Points { get; }
        public decimal Minimum { get; }
        public decimal Maximum { get; }
        public decimal Average { get; }

        public int Count => Points.Count;

        public AnalysisSummary(string currencyCode, IEnumerable<RatePoint> points)
        {
            CurrencyCode = (currencyCode ?? string.Empty).Trim().ToUpperInvariant();
            var ordered = (points ?? Enumerable.Empty<RatePoint>()).OrderBy(point => point.Date).ToList();
            if (ordered.Count == 0)
                throw new ArgumentException("At least one rate point is required.", nameof(points));
            Points = ordered.AsReadOnly();
            Minimum = ordered.Min(point => point.Value);
            Maximum = ordered.Max(point => point.Value);
            Average = ordered.Average(point => point.Value);
        }
    }
}
