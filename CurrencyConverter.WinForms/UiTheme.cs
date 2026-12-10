using System.Drawing;
using System.Windows.Forms;

namespace CurrencyConverter.WinForms
{
    internal static class UiTheme
    {
        public static readonly Color Navy = Color.FromArgb(24, 61, 96);
        public static readonly Color Blue = Color.FromArgb(39, 119, 168);
        public static readonly Color Background = Color.FromArgb(242, 247, 250);
        public static readonly Color Text = Color.FromArgb(45, 58, 68);
        public static readonly Color Border = Color.FromArgb(214, 224, 232);

        public static Label Label(string text, float size = 10f, bool bold = false)
        {
            return new Label
            {
                Text = text,
                AutoSize = true,
                Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular),
                ForeColor = Text,
                RightToLeft = RightToLeft.Yes,
                TextAlign = ContentAlignment.MiddleRight,
                Margin = new Padding(6)
            };
        }

        public static Button Button(string text, bool primary = true)
        {
            return new Button
            {
                Text = text,
                AutoSize = false,
                Height = 40,
                MinimumSize = new Size(100, 38),
                BackColor = primary ? Blue : Color.White,
                ForeColor = primary ? Color.White : Navy,
                FlatStyle = FlatStyle.Flat,
                FlatAppearance = { BorderColor = primary ? Blue : Border, BorderSize = 1 },
                Font = new Font("Segoe UI", 9.5f, FontStyle.Regular),
                Cursor = Cursors.Hand,
                RightToLeft = RightToLeft.Yes,
                Margin = new Padding(5)
            };
        }

        public static TextBox TextBox(bool readOnly = false)
        {
            return new TextBox
            {
                ReadOnly = readOnly,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 10f),
                Height = 34,
                RightToLeft = RightToLeft.Yes,
                TextAlign = HorizontalAlignment.Right,
                Margin = new Padding(5)
            };
        }

        public static ComboBox ComboBox()
        {
            return new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 10f),
                IntegralHeight = false,
                Height = 34,
                RightToLeft = RightToLeft.Yes,
                Margin = new Padding(5)
            };
        }

        public static DataGridView Grid()
        {
            return new DataGridView
            {
                AutoGenerateColumns = false,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                ReadOnly = true,
                MultiSelect = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                EnableHeadersVisualStyles = false,
                ColumnHeadersHeight = 38,
                RowTemplate = { Height = 34 },
                RightToLeft = RightToLeft.Yes,
                Font = new Font("Segoe UI", 9.5f),
                ColumnHeadersDefaultCellStyle = { BackColor = Navy, ForeColor = Color.White, Alignment = DataGridViewContentAlignment.MiddleCenter, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) },
                DefaultCellStyle = { Alignment = DataGridViewContentAlignment.MiddleCenter, SelectionBackColor = Color.FromArgb(217, 233, 245), SelectionForeColor = Text, BackColor = Color.White, ForeColor = Text }
            };
        }

        public static void StylePage(Form form, string title)
        {
            form.Text = title;
            form.BackColor = Background;
            form.RightToLeft = RightToLeft.Yes;
            form.RightToLeftLayout = true;
            form.FormBorderStyle = FormBorderStyle.None;
            form.ShowInTaskbar = false;
            form.Font = new Font("Segoe UI", 9.5f);
        }
    }
}
