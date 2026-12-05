using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace NanoBlox.UI
{
    public sealed class DoubleBufferedPanel : Panel
    {
        public DoubleBufferedPanel()
        {
            this.DoubleBuffered = true;
            this.SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
        }
    }

    public static class DarkTheme
    {
        public static readonly Color Bg = Color.FromArgb(11, 14, 20);
        public static readonly Color Sidebar = Color.FromArgb(16, 20, 29);
        public static readonly Color Card = Color.FromArgb(22, 27, 38);
        public static readonly Color CardHover = Color.FromArgb(30, 37, 52);
        public static readonly Color InputBg = Color.FromArgb(14, 18, 26);
        public static readonly Color Border = Color.FromArgb(36, 44, 61);
        public static readonly Color BorderActive = Color.FromArgb(59, 130, 246);
        public static readonly Color Accent = Color.FromArgb(59, 130, 246);
        public static readonly Color AccentHover = Color.FromArgb(37, 99, 235);
        public static readonly Color Success = Color.FromArgb(16, 185, 129);
        public static readonly Color SuccessHover = Color.FromArgb(5, 150, 105);
        public static readonly Color Warning = Color.FromArgb(245, 158, 11);
        public static readonly Color WarningHover = Color.FromArgb(217, 119, 6);
        public static readonly Color Danger = Color.FromArgb(239, 68, 68);
        public static readonly Color DangerHover = Color.FromArgb(220, 38, 38);
        public static readonly Color Text = Color.FromArgb(243, 244, 246);
        public static readonly Color Muted = Color.FromArgb(148, 163, 184);
        public static readonly Color SubtleText = Color.FromArgb(100, 116, 139);

        public static readonly Font UiFont = new Font("Segoe UI", 9.5f, FontStyle.Regular);
        public static readonly Font UiBold = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        public static readonly Font TitleFont = new Font("Segoe UI", 13.5f, FontStyle.Bold);
        public static readonly Font SectionFont = new Font("Segoe UI", 10.5f, FontStyle.Bold);
        public static readonly Font SmallFont = new Font("Segoe UI", 8.5f, FontStyle.Regular);
        public static readonly Font SmallBold = new Font("Segoe UI", 8.5f, FontStyle.Bold);
        public static readonly Font MonoFont = new Font("Consolas", 9f, FontStyle.Regular);

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        public static void EnableDarkTitleBar(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero)
            {
                return;
            }
            try
            {
                int useImmersiveDarkMode = 1;
                if (DwmSetWindowAttribute(hwnd, 20, ref useImmersiveDarkMode, sizeof(int)) != 0)
                {
                    DwmSetWindowAttribute(hwnd, 19, ref useImmersiveDarkMode, sizeof(int));
                }
            }
            catch
            {
            }
        }

        public static Button CreateButton(string text, Color backColor, int x, int y, int width, int height)
        {
            Button btn = new Button();
            btn.Text = text;
            btn.Location = new Point(x, y);
            btn.Size = new Size(width, height);
            btn.BackColor = backColor;
            btn.ForeColor = Text;
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 1;
            btn.FlatAppearance.BorderColor = Border;
            btn.Font = UiBold;
            btn.Cursor = Cursors.Hand;
            btn.UseVisualStyleBackColor = false;
            btn.UseMnemonic = false;

            Color hover = GetHoverColor(backColor);
            AttachHoverEffect(btn, backColor, hover);
            return btn;
        }

        public static void AttachHoverEffect(Button btn, Color normalBg, Color hoverBg)
        {
            btn.MouseEnter += delegate(object s, EventArgs e)
            {
                if (btn.Enabled) btn.BackColor = hoverBg;
            };
            btn.MouseLeave += delegate(object s, EventArgs e)
            {
                btn.BackColor = normalBg;
            };
        }

        private static Color GetHoverColor(Color c)
        {
            if (c == Accent) return AccentHover;
            if (c == Success) return SuccessHover;
            if (c == Warning) return WarningHover;
            if (c == Danger) return DangerHover;
            return Color.FromArgb(
                Math.Min(255, c.R + 14),
                Math.Min(255, c.G + 16),
                Math.Min(255, c.B + 22));
        }

        public static Panel CreateCard(int x, int y, int width, int height)
        {
            DoubleBufferedPanel p = new DoubleBufferedPanel();
            p.Location = new Point(x, y);
            p.Size = new Size(width, height);
            p.BackColor = Card;
            p.ForeColor = Text;
            p.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (Pen pen = new Pen(Border, 1))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, p.Width - 1, p.Height - 1);
                }
            };
            return p;
        }

        public static Panel CreateAccentCard(int x, int y, int width, int height, Color accentTopColor)
        {
            DoubleBufferedPanel p = new DoubleBufferedPanel();
            p.Location = new Point(x, y);
            p.Size = new Size(width, height);
            p.BackColor = Card;
            p.ForeColor = Text;
            p.Paint += delegate(object sender, PaintEventArgs e)
            {
                using (Pen pen = new Pen(Border, 1))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, p.Width - 1, p.Height - 1);
                }
                using (SolidBrush brush = new SolidBrush(accentTopColor))
                {
                    e.Graphics.FillRectangle(brush, 1, 1, p.Width - 2, 3);
                }
            };
            return p;
        }

        public static Label CreateLabel(string text, int x, int y, Font font, Color color)
        {
            Label lbl = new Label();
            lbl.Text = text;
            lbl.Location = new Point(x, y);
            lbl.AutoSize = true;
            lbl.Font = font;
            lbl.ForeColor = color;
            lbl.BackColor = Color.Transparent;
            lbl.UseMnemonic = false;
            return lbl;
        }

        public static Label CreatePillLabel(string text, Color bgColor, Color fgColor, int x, int y, int width, int height)
        {
            Label lbl = new Label();
            lbl.Text = text;
            lbl.Location = new Point(x, y);
            lbl.Size = new Size(width, height);
            lbl.BackColor = bgColor;
            lbl.ForeColor = fgColor;
            lbl.Font = SmallBold;
            lbl.TextAlign = ContentAlignment.MiddleCenter;
            return lbl;
        }

        public static CheckBox CreateCheckBox(string text, int x, int y, int width)
        {
            CheckBox cb = new CheckBox();
            cb.Text = text;
            cb.Location = new Point(x, y);
            cb.Size = new Size(width, 22);
            cb.Font = UiFont;
            cb.ForeColor = Text;
            cb.BackColor = Color.Transparent;
            cb.Cursor = Cursors.Hand;
            cb.UseMnemonic = false;
            return cb;
        }

        public static ComboBox CreateComboBox(int x, int y, int width, string[] items)
        {
            ComboBox cb = new ComboBox();
            cb.Location = new Point(x, y);
            cb.Size = new Size(width, 26);
            cb.DropDownStyle = ComboBoxStyle.DropDownList;
            cb.FlatStyle = FlatStyle.Flat;
            cb.BackColor = InputBg;
            cb.ForeColor = Text;
            cb.Font = UiFont;
            if (items != null)
            {
                cb.Items.AddRange(items);
            }
            return cb;
        }

        public static TextBox CreateTextBox(int x, int y, int width, int height)
        {
            TextBox tb = new TextBox();
            tb.Location = new Point(x, y);
            tb.Size = new Size(width, height);
            tb.BackColor = InputBg;
            tb.ForeColor = Text;
            tb.BorderStyle = BorderStyle.FixedSingle;
            tb.Font = UiFont;
            return tb;
        }
    }
}
