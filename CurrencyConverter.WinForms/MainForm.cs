using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using CurrencyConverter.Core;

namespace CurrencyConverter.WinForms
{
    public sealed class MainForm : Form
    {
        private readonly SessionState _session;
        private readonly Panel _sidebar = new Panel();
        private readonly Panel _contentHost = new Panel();
        private readonly FlowLayoutPanel _navigation = new FlowLayoutPanel();
        private readonly ToolTip _toolTip = new ToolTip();
        private readonly Button _toggleButton = UiTheme.Button("☰ القائمة", false);
        private readonly Button[] _navButtons;
        private bool _collapsed;

        public bool LoggedOut { get; private set; }

        public MainForm(SessionState session)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            Text = "Currency Converter Application";
            StartPosition = FormStartPosition.CenterScreen;
            WindowState = FormWindowState.Maximized;
            MinimumSize = new Size(920, 620);
            BackColor = UiTheme.Background;
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;
            Font = new Font("Segoe UI", 9.5f);

            _sidebar.Dock = DockStyle.Right;
            _sidebar.Width = 230;
            _sidebar.BackColor = UiTheme.Navy;
            _sidebar.Padding = new Padding(8);
            _sidebar.RightToLeft = RightToLeft.Yes;

            _contentHost.Dock = DockStyle.Fill;
            _contentHost.BackColor = UiTheme.Background;
            _contentHost.Padding = new Padding(18);
            _contentHost.RightToLeft = RightToLeft.Yes;
            Controls.Add(_contentHost);
            Controls.Add(_sidebar);

            var brand = new Label
            {
                Text = "نظام تحويل العملات",
                Dock = DockStyle.Top,
                Height = 62,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 13f, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter,
                RightToLeft = RightToLeft.Yes
            };
            _sidebar.Controls.Add(brand);

            _toggleButton.Dock = DockStyle.Top;
            _toggleButton.Height = 42;
            _toggleButton.Margin = new Padding(2, 6, 2, 8);
            _toggleButton.Click += (sender, args) => ToggleSidebar();
            _sidebar.Controls.Add(_toggleButton);

            _navigation.Dock = DockStyle.Fill;
            _navigation.FlowDirection = FlowDirection.TopDown;
            _navigation.WrapContents = false;
            _navigation.AutoScroll = true;
            _navigation.BackColor = UiTheme.Navy;
            _navigation.RightToLeft = RightToLeft.Yes;
            _sidebar.Controls.Add(_navigation);

            _navButtons = new[]
            {
                MakeNavButton("الرئيسية", "⌂"),
                MakeNavButton("أسعار العملات", "¤"),
                MakeNavButton("تحويل العملات", "⇄"),
                MakeNavButton("المفضلة", "★"),
                MakeNavButton("التحليل التاريخي", "▥"),
                MakeNavButton("تسجيل الخروج", "↩")
            };
            foreach (var button in _navButtons)
                _navigation.Controls.Add(button);

            _navButtons[0].Click += (sender, args) => ShowPage(PageKind.Home);
            _navButtons[1].Click += (sender, args) => ShowPage(PageKind.Rates);
            _navButtons[2].Click += (sender, args) => ShowPage(PageKind.Converter);
            _navButtons[3].Click += (sender, args) => ShowPage(PageKind.Favourites);
            _navButtons[4].Click += (sender, args) => ShowPage(PageKind.History);
            _navButtons[5].Click += Logout;

            ShowPage(PageKind.Home);
        }

        private Button MakeNavButton(string label, string icon)
        {
            var button = UiTheme.Button(label);
            button.Width = 202;
            button.Height = 46;
            button.MinimumSize = new Size(0, 46);
            button.Margin = new Padding(0, 4, 0, 4);
            button.TextAlign = ContentAlignment.MiddleRight;
            button.Padding = new Padding(12, 0, 12, 0);
            button.Tag = new NavInfo(label, icon);
            return button;
        }

        private void ToggleSidebar()
        {
            _collapsed = !_collapsed;
            _sidebar.Width = _collapsed ? 76 : 230;
            foreach (Button button in _navButtons)
            {
                var info = (NavInfo)button.Tag;
                button.Width = _collapsed ? 54 : 202;
                button.Text = _collapsed ? info.Icon : info.Label;
                button.TextAlign = ContentAlignment.MiddleCenter;
                _toolTip.SetToolTip(button, info.Label);
            }
            _toggleButton.Text = _collapsed ? "☰" : "☰ القائمة";
        }

        private void ShowPage(PageKind kind, CurrencyPair pair = null)
        {
            var oldPages = _contentHost.Controls.OfType<Form>().ToArray();
            foreach (var oldForm in oldPages)
            {
                oldForm.Close();
                oldForm.Dispose();
            }
            _contentHost.Controls.Clear();

            ContentPage page;
            switch (kind)
            {
                case PageKind.Rates:
                    page = new RatesPage(_session);
                    break;
                case PageKind.Converter:
                    page = new ConverterPage(_session, pair);
                    break;
                case PageKind.Favourites:
                    var favouritesPage = new FavouritesPage(_session);
                    favouritesPage.UsePairRequested += (from, to) => ShowPage(PageKind.Converter, new CurrencyPair(from, to));
                    page = favouritesPage;
                    break;
                case PageKind.History:
                    page = new HistoricalPage(_session);
                    break;
                default:
                    page = new HomePage(_session);
                    break;
            }

            page.RefreshPage();
            page.TopLevel = false;
            page.Dock = DockStyle.Fill;
            page.FormBorderStyle = FormBorderStyle.None;
            _contentHost.Controls.Add(page);
            page.Show();
        }

        private void Logout(object sender, EventArgs e)
        {
            var answer = MessageBox.Show("هل تريد تسجيل الخروج؟", "تسجيل الخروج", MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button2, MessageBoxOptions.RtlReading);
            if (answer != DialogResult.Yes) return;
            LoggedOut = true;
            Close();
        }

        private enum PageKind { Home, Rates, Converter, Favourites, History }
        private sealed class NavInfo
        {
            public string Label { get; }
            public string Icon { get; }
            public NavInfo(string label, string icon) { Label = label; Icon = icon; }
        }
    }
}
