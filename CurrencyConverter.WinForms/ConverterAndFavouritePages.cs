using System;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using CurrencyConverter.Core;

namespace CurrencyConverter.WinForms
{
    public sealed class ConverterPage : ContentPage
    {
        private readonly SessionState _session;
        private readonly CurrencyConverterService _converter = new CurrencyConverterService();
        private readonly ComboBox _from = UiTheme.ComboBox();
        private readonly ComboBox _to = UiTheme.ComboBox();
        private readonly TextBox _amount = UiTheme.TextBox();
        private readonly TextBox _result = UiTheme.TextBox(true);
        private readonly Label _latestDate = UiTheme.Label("", 9.5f);
        private readonly Label _unitRate = UiTheme.Label("", 9.5f);

        public ConverterPage(SessionState session, CurrencyPair preset) : base("تحويل العملات")
        {
            _session = session;
            _amount.Text = "100";
            var latest = _session.Rates.Latest;
            var currencies = latest == null ? Array.Empty<string>() : latest.Rates.Keys.OrderBy(code => code).ToArray();
            _from.Items.AddRange(currencies);
            _to.Items.AddRange(currencies);
            if (currencies.Length > 0)
            {
                _from.SelectedItem = preset != null && _from.Items.Contains(preset.FromCurrency) ? preset.FromCurrency : "USD";
                if (_from.SelectedIndex < 0) _from.SelectedIndex = 0;
                _to.SelectedItem = preset != null && _to.Items.Contains(preset.ToCurrency) ? preset.ToCurrency : "ILS";
                if (_to.SelectedIndex < 0) _to.SelectedIndex = Math.Min(1, _to.Items.Count - 1);
            }

            var content = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                ColumnCount = 2,
                RowCount = 8,
                Padding = new Padding(18),
                BackColor = System.Drawing.Color.White,
                RightToLeft = RightToLeft.Yes
            };
            content.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170));
            content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (var i = 0; i < 8; i++) content.RowStyles.Add(new RowStyle(SizeType.Absolute, i < 6 ? 48 : 38));

            _amount.TextAlign = HorizontalAlignment.Right;
            _result.TextAlign = HorizontalAlignment.Right;
            var swap = UiTheme.Button("تبديل العملتين", false);
            var calculate = UiTheme.Button("تحويل");
            var favorite = UiTheme.Button("إضافة للمفضلة", false);
            var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, WrapContents = false, RightToLeft = RightToLeft.Yes };
            actions.Controls.Add(calculate);
            actions.Controls.Add(favorite);

            AddRow(content, 0, "أحدث تاريخ للأسعار", _latestDate);
            AddRow(content, 1, "من عملة", _from);
            AddRow(content, 2, "المبلغ", _amount);
            AddRow(content, 3, "", swap);
            AddRow(content, 4, "إلى عملة", _to);
            AddRow(content, 5, "المبلغ بعد التحويل", _result);
            AddRow(content, 6, "", actions);
            AddRow(content, 7, "", _unitRate);
            Body.Controls.Add(content);

            _latestDate.Text = latest == null ? "لا توجد أسعار محمّلة" : latest.Date.ToString("dd-MM-yyyy", CultureInfo.InvariantCulture);
            _from.SelectedIndexChanged += (sender, args) => Recalculate();
            _to.SelectedIndexChanged += (sender, args) => Recalculate();
            _amount.TextChanged += (sender, args) => Recalculate();
            swap.Click += (sender, args) => SwapCurrencies();
            calculate.Click += (sender, args) => Recalculate(true);
            favorite.Click += AddFavorite;
            Recalculate();
        }

        public override void RefreshPage() => Recalculate();

        private static void AddRow(TableLayoutPanel table, int row, string label, Control control)
        {
            var labelControl = UiTheme.Label(label, 10f, !string.IsNullOrWhiteSpace(label));
            labelControl.Dock = DockStyle.Fill;
            control.Dock = DockStyle.Fill;
            table.Controls.Add(labelControl, 0, row);
            table.Controls.Add(control, 1, row);
        }

        private void SwapCurrencies()
        {
            if (_from.SelectedItem == null || _to.SelectedItem == null) return;
            var source = _from.SelectedItem.ToString();
            _from.SelectedItem = _to.SelectedItem;
            _to.SelectedItem = source;
            Recalculate();
        }

        private void Recalculate(bool showValidation = false)
        {
            var latest = _session.Rates.Latest;
            if (latest == null || _from.SelectedItem == null || _to.SelectedItem == null)
            {
                _result.Text = string.Empty;
                _unitRate.Text = "لا توجد أسعار متاحة للتحويل.";
                return;
            }

            if (!TryReadAmount(out var amount))
            {
                _result.Text = string.Empty;
                _unitRate.Text = "أدخل مبلغاً رقمياً غير سالب.";
                if (showValidation) MessageBox.Show("أدخل مبلغاً رقمياً غير سالب.", "تحقق من المبلغ", MessageBoxButtons.OK,
                    MessageBoxIcon.Warning, MessageBoxDefaultButton.Button1, MessageBoxOptions.RtlReading);
                return;
            }

            try
            {
                var source = _from.SelectedItem.ToString();
                var target = _to.SelectedItem.ToString();
                var unitRate = _converter.GetUnitRate(latest, source, target);
                var converted = _converter.Convert(amount, source, target, latest);
                _result.Text = converted.ToString("N4", CultureInfo.CurrentCulture) + " " + target;
                _unitRate.Text = "1 " + source + " = " + unitRate.ToString("0.0000", CultureInfo.InvariantCulture) + " " + target +
                                 "    |    تاريخ السعر: " + latest.Date.ToString("dd-MM-yyyy", CultureInfo.InvariantCulture);
            }
            catch (Exception ex)
            {
                _result.Text = string.Empty;
                _unitRate.Text = "تعذر حساب التحويل.";
                if (showValidation) MessageBox.Show(ex.Message, "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button1, MessageBoxOptions.RtlReading);
            }
        }

        private bool TryReadAmount(out decimal amount)
        {
            var styles = NumberStyles.Number;
            var parsed = decimal.TryParse(_amount.Text, styles, CultureInfo.CurrentCulture, out amount) ||
                         decimal.TryParse(_amount.Text, styles, CultureInfo.InvariantCulture, out amount);
            return parsed && amount >= 0m;
        }

        private void AddFavorite(object sender, EventArgs e)
        {
            if (_from.SelectedItem == null || _to.SelectedItem == null) return;
            var added = _session.Favorites.Add(_from.SelectedItem.ToString(), _to.SelectedItem.ToString());
            MessageBox.Show(added ? "تمت إضافة زوج العملات إلى المفضلة." : "هذا الزوج موجود في المفضلة بالفعل.", "المفضلة",
                MessageBoxButtons.OK, MessageBoxIcon.Information, MessageBoxDefaultButton.Button1, MessageBoxOptions.RtlReading);
        }
    }

    public sealed class FavouritesPage : ContentPage
    {
        private readonly SessionState _session;
        private readonly DataGridView _grid = UiTheme.Grid();
        public event Action<string, string> UsePairRequested;

        public FavouritesPage(SessionState session) : base("التحويلات المفضلة")
        {
            _session = session;
            _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "From", HeaderText = "من عملة", SortMode = DataGridViewColumnSortMode.NotSortable });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "To", HeaderText = "إلى عملة", SortMode = DataGridViewColumnSortMode.NotSortable });

            var use = UiTheme.Button("استخدام الزوج");
            var remove = UiTheme.Button("حذف المحدد", false);
            var actions = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 54, FlowDirection = FlowDirection.RightToLeft, WrapContents = false, RightToLeft = RightToLeft.Yes };
            actions.Controls.Add(use);
            actions.Controls.Add(remove);
            _grid.Dock = DockStyle.Fill;
            var layout = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8), BackColor = System.Drawing.Color.White };
            layout.Controls.Add(_grid);
            layout.Controls.Add(actions);
            actions.BringToFront();
            Body.Controls.Add(layout);

            use.Click += (sender, args) => UseSelectedPair();
            remove.Click += (sender, args) => RemoveSelectedPair();
            _grid.CellDoubleClick += (sender, args) => { if (args.RowIndex >= 0) UseSelectedPair(); };
            RefreshPage();
        }

        public override void RefreshPage()
        {
            _grid.Rows.Clear();
            foreach (var pair in _session.Favorites.Items)
                _grid.Rows.Add(pair.FromCurrency, pair.ToCurrency);
        }

        private void UseSelectedPair()
        {
            if (_grid.CurrentRow == null || _grid.CurrentRow.Index < 0) return;
            var row = _grid.CurrentRow;
            var from = Convert.ToString(row.Cells[0].Value);
            var to = Convert.ToString(row.Cells[1].Value);
            if (!string.IsNullOrWhiteSpace(from) && !string.IsNullOrWhiteSpace(to))
                UsePairRequested?.Invoke(from, to);
        }

        private void RemoveSelectedPair()
        {
            if (_grid.CurrentRow == null || _grid.CurrentRow.Index < 0) return;
            _session.Favorites.RemoveAt(_grid.CurrentRow.Index);
            RefreshPage();
        }
    }
}
