using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using CurrencyConverter.Core;

namespace CurrencyConverter.WinForms
{
    public sealed class SessionState
    {
        public IRateRepository Rates { get; }
        public FavouritePairCollection Favorites { get; } = new FavouritePairCollection();

        public SessionState(string dataDirectory)
        {
            var repository = new JsonRateRepository(dataDirectory);
            repository.Reload();
            Rates = repository;
        }
    }

    public sealed class LoginForm : Form
    {
        private readonly TextBox _userName = UiTheme.TextBox();
        private readonly TextBox _password = UiTheme.TextBox();
        private readonly Button _loginButton = UiTheme.Button("تسجيل الدخول");

        public LoginForm()
        {
            Text = "Currency Converter Application";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = false;
            Width = 620;
            Height = 420;
            BackColor = UiTheme.Background;
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;
            Font = new Font("Segoe UI", 10f);

            var card = new Panel
            {
                Width = 430,
                Height = 290,
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Anchor = AnchorStyles.None,
                Padding = new Padding(24),
                RightToLeft = RightToLeft.Yes
            };
            card.Location = new Point((ClientSize.Width - card.Width) / 2, (ClientSize.Height - card.Height) / 2);
            Controls.Add(card);

            var title = UiTheme.Label("نظام تحويل العملات", 18f, true);
            title.Dock = DockStyle.Top;
            title.Height = 48;
            title.TextAlign = ContentAlignment.MiddleCenter;
            card.Controls.Add(title);

            var fields = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 3,
                Padding = new Padding(4, 16, 4, 2),
                RightToLeft = RightToLeft.Yes
            };
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32));
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 68));
            fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
            card.Controls.Add(fields);

            _userName.Dock = DockStyle.Fill;
            _password.Dock = DockStyle.Fill;
            _password.UseSystemPasswordChar = true;
            _loginButton.Dock = DockStyle.Fill;
            _loginButton.Margin = new Padding(3, 8, 3, 4);
            fields.Controls.Add(UiTheme.Label("اسم المستخدم"), 0, 0);
            fields.Controls.Add(_userName, 1, 0);
            fields.Controls.Add(UiTheme.Label("كلمة المرور"), 0, 1);
            fields.Controls.Add(_password, 1, 1);
            fields.Controls.Add(_loginButton, 0, 2);
            fields.SetColumnSpan(_loginButton, 2);

            AcceptButton = _loginButton;
            _loginButton.Click += LoginButton_Click;
        }

        private void LoginButton_Click(object sender, EventArgs e)
        {
            if (!string.Equals(_userName.Text.Trim(), "Admin", StringComparison.Ordinal) ||
                !string.Equals(_password.Text, "123", StringComparison.Ordinal))
            {
                MessageBox.Show("اسم المستخدم أو كلمة المرور غير صحيحة.", "تعذر تسجيل الدخول", MessageBoxButtons.OK, MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button1, MessageBoxOptions.RtlReading);
                _password.Clear();
                _password.Focus();
                return;
            }

            try
            {
                var dataDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data");
                var session = new SessionState(dataDirectory);
                using (var main = new MainForm(session))
                {
                    Hide();
                    main.ShowDialog(this);
                    if (main.LoggedOut)
                    {
                        session.Favorites.Clear();
                        _password.Clear();
                        Show();
                        Activate();
                        _userName.Focus();
                    }
                    else
                    {
                        Close();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("تعذر تحميل البيانات: " + ex.Message, "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error,
                    MessageBoxDefaultButton.Button1, MessageBoxOptions.RtlReading);
            }
        }
    }
}
