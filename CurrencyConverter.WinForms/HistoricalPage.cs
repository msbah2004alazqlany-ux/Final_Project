using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using CurrencyConverter.Core;

namespace CurrencyConverter.WinForms
{
    public sealed class HistoricalPage : ContentPage
    {
        private readonly SessionState _session;
        private readonly HistoricalAnalysisService _analysis = new HistoricalAnalysisService();
        private readonly ComboBox _start = UiTheme.ComboBox();
        private readonly ComboBox _end = UiTheme.ComboBox();
        private readonly ComboBox _currency = UiTheme.ComboBox();
        private readonly Button _drawButton = UiTheme.Button("عرض الرسم");
        private readonly LineChartControl _chart = new LineChartControl();
        private readonly Label _count = UiTheme.Label("عدد الأيام المتوفرة: —");
        private readonly Label _minimum = UiTheme.Label("أدنى سعر: —");
        private readonly Label _maximum = UiTheme.Label("أعلى سعر: —");
        private readonly Label _average = UiTheme.Label("المتوسط: —");
        private readonly Label _message = UiTheme.Label("", 9.5f);

        public HistoricalPage(SessionState session) : base("التحليل التاريخي مقابل الدولار")
        {
            _session = session;
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Padding = new Padding(8),
                BackColor = Color.White,
                RightToLeft = RightToLeft.Yes
            };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 94));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var filter = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = true,
                Padding = new Padding(4),
                RightToLeft = RightToLeft.Yes
            };
            _start.Width = 145;
            _end.Width = 145;
            _currency.Width = 115;
            AddFilter(filter, "من تاريخ", _start);
            AddFilter(filter, "إلى تاريخ", _end);
            AddFilter(filter, "العملة", _currency);
            _drawButton.Width = 130;
            _drawButton.Margin = new Padding(6, 8, 6, 4);
            filter.Controls.Add(_drawButton);

            var stats = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                Padding = new Padding(4),
                RightToLeft = RightToLeft.Yes
            };
            stats.Controls.Add(_count);
            stats.Controls.Add(_minimum);
            stats.Controls.Add(_maximum);
            stats.Controls.Add(_average);

            _chart.Dock = DockStyle.Fill;
            _message.Dock = DockStyle.Bottom;
            _message.Height = 30;
            layout.Controls.Add(filter, 0, 0);
            layout.Controls.Add(stats, 0, 1);
            layout.Controls.Add(_chart, 0, 2);
            Body.Controls.Add(layout);
            Body.Controls.Add(_message);
            _message.BringToFront();

            _drawButton.Click += (sender, args) => DrawAnalysis(true);
            _start.SelectedIndexChanged += (sender, args) => DrawAnalysis(false);
            _end.SelectedIndexChanged += (sender, args) => DrawAnalysis(false);
            _currency.SelectedIndexChanged += (sender, args) => DrawAnalysis(false);
            RefreshPage();
        }

        public override void RefreshPage()
        {
            var days = _session.Rates.GetAll();
            _start.Items.Clear();
            _end.Items.Clear();
            foreach (var day in days)
            {
                var option = new DateOption(day.Date);
                _start.Items.Add(option);
                _end.Items.Add(new DateOption(day.Date));
            }

            _currency.Items.Clear();
            var currencies = days.SelectMany(day => day.Rates.Keys).Where(code => !string.Equals(code, "USD", StringComparison.OrdinalIgnoreCase))
                .Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(code => code).ToArray();
            _currency.Items.AddRange(currencies);

            if (_start.Items.Count > 0)
            {
                _start.SelectedIndex = 0;
                _end.SelectedIndex = _end.Items.Count - 1;
            }
            if (_currency.Items.Count > 0)
                _currency.SelectedItem = _currency.Items.Contains("ILS") ? "ILS" : _currency.Items[0];
            DrawAnalysis(false);
        }

        private static void AddFilter(FlowLayoutPanel panel, string label, Control field)
        {
            var item = new FlowLayoutPanel
            {
                AutoSize = true,
                WrapContents = false,
                FlowDirection = FlowDirection.RightToLeft,
                Margin = new Padding(4),
                RightToLeft = RightToLeft.Yes
            };
            var text = UiTheme.Label(label, 9.5f, true);
            text.Margin = new Padding(4, 12, 4, 4);
            item.Controls.Add(text);
            item.Controls.Add(field);
            panel.Controls.Add(item);
        }

        private void DrawAnalysis(bool showErrors)
        {
            if (!(_start.SelectedItem is DateOption from) || !(_end.SelectedItem is DateOption to) || _currency.SelectedItem == null)
            {
                ResetResults("اختر تاريخ البداية والنهاية والعملة.");
                return;
            }
            if (from.Date > to.Date)
            {
                ResetResults("تاريخ البداية يجب أن يسبق تاريخ النهاية.");
                if (showErrors) MessageBox.Show(_message.Text, "تحقق من الفترة", MessageBoxButtons.OK, MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button1, MessageBoxOptions.RtlReading);
                return;
            }

            try
            {
                var result = _analysis.Analyze(_session.Rates.GetAll(), from.Date, to.Date, _currency.SelectedItem.ToString());
                if (result == null)
                {
                    ResetResults("لا توجد بيانات للعملة المختارة ضمن هذه الفترة.");
                    return;
                }
                _chart.Points = result.Points;
                _count.Text = "عدد الأيام المتوفرة: " + result.Count;
                _minimum.Text = "أدنى سعر: " + result.Minimum.ToString("0.0000", CultureInfo.InvariantCulture);
                _maximum.Text = "أعلى سعر: " + result.Maximum.ToString("0.0000", CultureInfo.InvariantCulture);
                _average.Text = "المتوسط الحسابي: " + result.Average.ToString("0.0000", CultureInfo.InvariantCulture);
                _message.Text = string.Empty;
            }
            catch (Exception ex)
            {
                ResetResults(ex.Message);
                if (showErrors) MessageBox.Show(ex.Message, "تعذر عرض التحليل", MessageBoxButtons.OK, MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button1, MessageBoxOptions.RtlReading);
            }
        }

        private void ResetResults(string message)
        {
            _chart.Points = Array.Empty<RatePoint>();
            _count.Text = "عدد الأيام المتوفرة: —";
            _minimum.Text = "أدنى سعر: —";
            _maximum.Text = "أعلى سعر: —";
            _average.Text = "المتوسط الحسابي: —";
            _message.Text = message;
        }

        private sealed class DateOption
        {
            public DateTime Date { get; }
            public DateOption(DateTime date) { Date = date.Date; }
            public override string ToString() => Date.ToString("dd-MM-yyyy", CultureInfo.InvariantCulture);
        }
    }

    public sealed class LineChartControl : Control
    {
        private IReadOnlyList<RatePoint> _points = Array.Empty<RatePoint>();

        public IReadOnlyList<RatePoint> Points
        {
            get => _points;
            set { _points = value ?? Array.Empty<RatePoint>(); Invalidate(); }
        }

        public LineChartControl()
        {
            BackColor = Color.White;
            DoubleBuffered = true;
            RightToLeft = RightToLeft.Yes;
            MinimumSize = new Size(500, 260);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var graphics = e.Graphics;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.Clear(Color.White);
            if (_points.Count == 0)
            {
                using (var brush = new SolidBrush(UiTheme.Text))
                using (var font = new Font("Segoe UI", 10f))
                    graphics.DrawString("لا توجد بيانات لعرضها", font, brush, new RectangleF(0, 0, Width, Height),
                        new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center });
                return;
            }

            const float left = 70, right = 24, top = 22, bottom = 48;
            var plot = new RectangleF(left, top, Math.Max(50, Width - left - right), Math.Max(50, Height - top - bottom));
            var min = _points.Min(point => point.Value);
            var max = _points.Max(point => point.Value);
            if (min == max) { min -= 0.5m; max += 0.5m; }
            var spread = max - min;
            var paddedMin = min - spread * 0.12m;
            var paddedMax = max + spread * 0.12m;
            var range = paddedMax - paddedMin;

            using (var gridPen = new Pen(Color.FromArgb(229, 236, 241), 1f))
            using (var axisPen = new Pen(Color.FromArgb(125, 142, 155), 1.2f))
            using (var linePen = new Pen(UiTheme.Blue, 2.4f))
            using (var markerBrush = new SolidBrush(UiTheme.Blue))
            using (var labelBrush = new SolidBrush(UiTheme.Text))
            using (var font = new Font("Segoe UI", 8.5f))
            {
                for (var i = 0; i <= 4; i++)
                {
                    var y = plot.Bottom - plot.Height * i / 4f;
                    graphics.DrawLine(gridPen, plot.Left, y, plot.Right, y);
                    var value = paddedMin + range * i / 4m;
                    graphics.DrawString(value.ToString("0.0000", CultureInfo.InvariantCulture), font, labelBrush, 4, y - 9);
                }
                graphics.DrawLine(axisPen, plot.Left, plot.Top, plot.Left, plot.Bottom);
                graphics.DrawLine(axisPen, plot.Left, plot.Bottom, plot.Right, plot.Bottom);

                var coords = new List<PointF>();
                for (var i = 0; i < _points.Count; i++)
                {
                    var x = _points.Count == 1 ? plot.Left + plot.Width / 2f : plot.Left + plot.Width * i / (_points.Count - 1f);
                    var y = plot.Bottom - (float)((_points[i].Value - paddedMin) / range) * plot.Height;
                    coords.Add(new PointF(x, y));
                }
                if (coords.Count > 1) graphics.DrawLines(linePen, coords.ToArray());
                for (var i = 0; i < coords.Count; i++)
                {
                    graphics.FillEllipse(markerBrush, coords[i].X - 4, coords[i].Y - 4, 8, 8);
                    var dateText = _points[i].Date.ToString("dd-MM", CultureInfo.InvariantCulture);
                    graphics.DrawString(dateText, font, labelBrush, coords[i].X - 24, plot.Bottom + 10);
                }
            }
        }
    }
}
