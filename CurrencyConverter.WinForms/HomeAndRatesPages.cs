using System;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using CurrencyConverter.Core;

namespace CurrencyConverter.WinForms
{
    public abstract class ContentPage : Form
    {
        protected readonly Panel Body = new Panel();
        public string PageTitle { get; }

        protected ContentPage(string pageTitle)
        {
            PageTitle = pageTitle;
            UiTheme.StylePage(this, pageTitle);
            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                BackColor = UiTheme.Background,
                RightToLeft = RightToLeft.Yes,
                Padding = new Padding(8)
            };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 62));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var heading = UiTheme.Label(pageTitle, 18f, true);
            heading.Dock = DockStyle.Fill;
            heading.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            heading.Padding = new Padding(4, 0, 10, 0);
            Body.Dock = DockStyle.Fill;
            Body.BackColor = UiTheme.Background;
            root.Controls.Add(heading, 0, 0);
            root.Controls.Add(Body, 0, 1);
            Controls.Add(root);
        }

        public abstract void RefreshPage();
    }

    public sealed class HomePage : ContentPage
    {
        private readonly SessionState _session;

        public HomePage(SessionState session) : base("الرئيسية")
        {
            _session = session;
            var content = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                Padding = new Padding(18),
                BackColor = System.Drawing.Color.White,
                RightToLeft = RightToLeft.Yes
            };
            var title = UiTheme.Label("مرحباً بك في نظام تحويل العملات", 17f, true);
            title.Margin = new Padding(8, 12, 8, 10);
            var desc = UiTheme.Label("استعرض أسعار العملات اليومية، وحوّل المبالغ، وتابع تغيّر الأسعار عبر الأيام المتاحة.", 11f);
            desc.MaximumSize = new System.Drawing.Size(900, 60);
            desc.Margin = new Padding(8, 4, 8, 18);
            var archive = UiTheme.Label("عدد ملفات الأسعار المحمّلة: " + _session.Rates.GetAll().Count, 10.5f);
            archive.Margin = new Padding(8, 4, 8, 10);
            var instructions = UiTheme.Label("استخدم القائمة الجانبية لفتح أسعار العملات أو التحويل أو المفضلة أو التحليل التاريخي.", 10.5f);
            instructions.MaximumSize = new System.Drawing.Size(900, 60);
            instructions.Margin = new Padding(8, 4, 8, 10);
            content.Controls.Add(title);
            content.Controls.Add(desc);
            content.Controls.Add(archive);
            content.Controls.Add(instructions);
            Body.Controls.Add(content);
        }

        public override void RefreshPage() { }
    }

    public sealed class RatesPage : ContentPage
    {
        private readonly SessionState _session;
        private readonly ComboBox _datePicker = UiTheme.ComboBox();
        private readonly Button _importButton = UiTheme.Button("استيراد JSON");
        private readonly DataGridView _grid = UiTheme.Grid();
        private readonly Label _status = UiTheme.Label("", 9.5f);

        public RatesPage(SessionState session) : base("أسعار العملات")
        {
            _session = session;
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Padding = new Padding(8),
                BackColor = System.Drawing.Color.White,
                RightToLeft = RightToLeft.Yes
            };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));

            var toolbar = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                Padding = new Padding(4),
                RightToLeft = RightToLeft.Yes
            };
            var dateLabel = UiTheme.Label("التاريخ", 10f, true);
            dateLabel.Margin = new Padding(8, 12, 8, 4);
            _datePicker.Width = 170;
            _importButton.Width = 155;
            toolbar.Controls.Add(dateLabel);
            toolbar.Controls.Add(_datePicker);
            toolbar.Controls.Add(_importButton);

            _grid.Columns.Add(CreateColumn("رمز العملة", "Code"));
            _grid.Columns.Add(CreateColumn("العملة", "Currency"));
            _grid.Columns.Add(CreateColumn("لكل دولار", "PerDollar"));
            _grid.Dock = DockStyle.Fill;
            _status.Dock = DockStyle.Fill;
            _status.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            layout.Controls.Add(toolbar, 0, 0);
            layout.Controls.Add(_grid, 0, 1);
            layout.Controls.Add(_status, 0, 2);
            Body.Controls.Add(layout);

            _datePicker.SelectedIndexChanged += (sender, args) => DisplaySelectedDay();
            _importButton.Click += ImportButton_Click;
            RefreshPage();
        }

        public override void RefreshPage()
        {
            var oldSelection = _datePicker.SelectedItem as string;
            _datePicker.Items.Clear();
            foreach (var day in _session.Rates.GetAll().OrderByDescending(day => day.Date))
                _datePicker.Items.Add(day.Date.ToString("dd-MM-yyyy", CultureInfo.InvariantCulture));

            if (_datePicker.Items.Count == 0)
            {
                _grid.Rows.Clear();
                _status.Text = "لا توجد ملفات أسعار في مجلد البيانات.";
                return;
            }

            var index = oldSelection == null ? -1 : _datePicker.Items.IndexOf(oldSelection);
            _datePicker.SelectedIndex = index >= 0 ? index : 0;
            DisplaySelectedDay();
        }

        private void DisplaySelectedDay()
        {
            if (_datePicker.SelectedItem == null) return;
            if (!DateTime.TryParseExact(_datePicker.SelectedItem.ToString(), "dd-MM-yyyy", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var date)) return;
            var dailyRates = _session.Rates.Get(date);
            _grid.Rows.Clear();
            if (dailyRates == null)
            {
                _status.Text = "لا تتوفر أسعار لهذا التاريخ.";
                return;
            }

            foreach (var item in dailyRates.Rates.OrderBy(item => item.Key))
                _grid.Rows.Add(item.Key, CurrencyNames.Arabic(item.Key), item.Value.ToString("0.0000", CultureInfo.InvariantCulture));
            _status.Text = "التاريخ: " + dailyRates.Date.ToString("dd-MM-yyyy", CultureInfo.InvariantCulture) +
                           "    عدد العملات: " + dailyRates.Rates.Count;
        }

        private void ImportButton_Click(object sender, EventArgs e)
        {
            using (var dialog = new OpenFileDialog
            {
                Filter = "JSON files (*.json)|*.json|All files (*.*)|*.*",
                Multiselect = true,
                Title = "استيراد ملفات أسعار JSON"
            })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    var imported = _session.Rates.ImportFiles(dialog.FileNames);
                    RefreshPage();
                    MessageBox.Show("تم استيراد " + imported + " ملف بنجاح.", "تم الاستيراد", MessageBoxButtons.OK,
                        MessageBoxIcon.Information, MessageBoxDefaultButton.Button1, MessageBoxOptions.RtlReading);
                }
                catch (RateImportException ex)
                {
                    MessageBox.Show(ex.Message, "تعذر استيراد الملفات", MessageBoxButtons.OK, MessageBoxIcon.Warning,
                        MessageBoxDefaultButton.Button1, MessageBoxOptions.RtlReading);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("تعذر حفظ الملفات: " + ex.Message, "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error,
                        MessageBoxDefaultButton.Button1, MessageBoxOptions.RtlReading);
                }
            }
        }

        private static DataGridViewTextBoxColumn CreateColumn(string header, string name)
        {
            return new DataGridViewTextBoxColumn
            {
                Name = name,
                HeaderText = header,
                SortMode = DataGridViewColumnSortMode.NotSortable,
                ReadOnly = true
            };
        }
    }

    internal static class CurrencyNames
    {
        private static readonly System.Collections.Generic.Dictionary<string, string> Names =
            new System.Collections.Generic.Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["USD"] = "دولار أمريكي",
                ["ILS"] = "شيكل إسرائيلي",
                ["JOD"] = "دينار أردني",
                ["EGP"] = "جنيه مصري",
                ["SAR"] = "ريال سعودي",
                ["AED"] = "درهم إماراتي",
                ["KWD"] = "دينار كويتي",
                ["QAR"] = "ريال قطري",
                ["BHD"] = "دينار بحريني",
                ["OMR"] = "ريال عماني",
                ["TRY"] = "ليرة تركية"
            };

        public static string Arabic(string code) => Names.TryGetValue(code, out var name) ? name : code;
    }
}
