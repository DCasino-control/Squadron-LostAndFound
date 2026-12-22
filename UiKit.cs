using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace LostAndFound
{
    // ---------------------------------------------------------------
    // THEME: one place for the colors used by every screen so that
    // Login, Dashboard, Report Lost, Post Found, Search and Claim
    // all look the same.
    // ---------------------------------------------------------------
    internal static class Theme
    {
        public static readonly Color Burgundy = Color.FromArgb(125, 29, 29);   // sidebar / headings
        public static readonly Color Brand = Color.FromArgb(165, 42, 42);   // primary buttons
        public static readonly Color BrandHover = Color.FromArgb(125, 29, 29);
        public static readonly Color Border = Color.FromArgb(228, 220, 220); // card outlines
        public static readonly Color PageBack = Color.FromArgb(250, 250, 250);
        public static readonly Color LabelText = Color.FromArgb(70, 70, 70);
        public static readonly Color BodyText = Color.FromArgb(50, 50, 50);
        public static readonly Color MutedText = Color.FromArgb(120, 120, 120);
        public static readonly Color SoftRose = Color.FromArgb(246, 233, 233); // hover / selected rows
    }

    // ---------------------------------------------------------------
    // GENERIC ROUNDED DROPDOWN: same look as the role dropdown on the
    // login screen, but works with any list of options.
    // ---------------------------------------------------------------
    public class RoundedDropdown : Control
    {
        private string[] options = new string[0];
        private string selectedItem = "";
        private Form popup;
        private DateTime popupClosedAt = DateTime.MinValue;

        public event EventHandler SelectedItemChanged;

        public RoundedDropdown()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);

            Font = new Font("Segoe UI", 9F);
            BackColor = Color.White;
            ForeColor = Color.FromArgb(50, 50, 50);
            Cursor = Cursors.Hand;

            Click += (s, e) => TogglePopup();
        }

        public string[] Options
        {
            get { return options; }
            set
            {
                options = value ?? new string[0];
                selectedItem = options.Length > 0 ? options[0] : "";
                Invalidate();
            }
        }

        public string SelectedItem
        {
            get { return selectedItem; }
            set
            {
                if (Array.IndexOf(options, value) < 0) return;
                selectedItem = value;
                Invalidate();
            }
        }

        private void TogglePopup()
        {
            if (popup != null && !popup.IsDisposed)
            {
                popup.Close();
                return;
            }

            // The popup closes itself when it loses focus, which also happens when this
            // control is clicked. Ignore that click so the list does not close and reopen.
            if ((DateTime.Now - popupClosedAt).TotalMilliseconds < 250) return;

            popup = new Form();
            popup.FormBorderStyle = FormBorderStyle.None;
            popup.StartPosition = FormStartPosition.Manual;
            popup.ShowInTaskbar = false;
            popup.BackColor = Theme.Border;
            popup.Width = Width;
            popup.Height = Math.Min(options.Length, 8) * 34 + 2;
            popup.TopMost = true;
            popup.Location = PointToScreen(new Point(0, Height));

            Panel borderPanel = new Panel();
            borderPanel.Dock = DockStyle.Fill;
            borderPanel.BackColor = Theme.Border;
            borderPanel.Padding = new Padding(1);

            FlowLayoutPanel optionsPanel = new FlowLayoutPanel();
            optionsPanel.Dock = DockStyle.Fill;
            optionsPanel.FlowDirection = FlowDirection.TopDown;
            optionsPanel.WrapContents = false;
            optionsPanel.AutoScroll = options.Length > 8;
            optionsPanel.Padding = Padding.Empty;
            optionsPanel.Margin = Padding.Empty;
            optionsPanel.BackColor = Color.White;

            int optionWidth = options.Length > 8 ? Width - 2 - SystemInformation.VerticalScrollBarWidth : Width - 2;

            foreach (string text in options)
            {
                string value = text;
                Button option = new Button();
                option.Text = value;
                option.Width = optionWidth;
                option.Height = 34;
                option.FlatStyle = FlatStyle.Flat;
                option.FlatAppearance.BorderSize = 0;
                option.BackColor = value == selectedItem ? Theme.SoftRose : Color.White;
                option.ForeColor = Color.FromArgb(50, 50, 50);
                option.Font = new Font("Segoe UI", 9F);
                option.TextAlign = ContentAlignment.MiddleLeft;
                option.Padding = new Padding(12, 0, 0, 0);
                option.Margin = Padding.Empty;
                option.Cursor = Cursors.Hand;

                option.Click += (s, e) =>
                {
                    bool changed = selectedItem != value;
                    selectedItem = value;
                    Invalidate();
                    if (changed && SelectedItemChanged != null)
                        SelectedItemChanged(this, EventArgs.Empty);
                    popup.Close();
                };
                option.MouseEnter += (s, e) => { option.BackColor = Theme.SoftRose; };
                option.MouseLeave += (s, e) =>
                {
                    option.BackColor = value == selectedItem ? Theme.SoftRose : Color.White;
                };

                optionsPanel.Controls.Add(option);
            }

            borderPanel.Controls.Add(optionsPanel);
            popup.Controls.Add(borderPanel);
            popup.Deactivate += (s, e) =>
            {
                if (!popup.IsDisposed) popup.Close();
            };
            popup.FormClosed += (s, e) => { popupClosedAt = DateTime.Now; };
            popup.Show();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

            Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);

            using (GraphicsPath path = new GraphicsPath())
            using (SolidBrush background = new SolidBrush(Color.White))
            using (Pen border = new Pen(Theme.Border, 1.3f))
            using (SolidBrush textBrush = new SolidBrush(Color.FromArgb(50, 50, 50)))
            using (Pen arrowPen = new Pen(Color.FromArgb(50, 50, 50), 1.8f))
            {
                int d = 18;
                path.AddArc(rect.X, rect.Y, d, d, 180, 90);
                path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
                path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
                path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
                path.CloseFigure();

                e.Graphics.FillPath(background, path);
                e.Graphics.DrawPath(border, path);

                e.Graphics.DrawString(selectedItem, Font, textBrush,
                    new PointF(12, (Height - Font.Height) / 2f));

                float cx = Width - 22;
                float cy = Height / 2f;
                e.Graphics.DrawLine(arrowPen, cx - 5, cy - 2, cx, cy + 3);
                e.Graphics.DrawLine(arrowPen, cx, cy + 3, cx + 5, cy - 2);
            }
        }
    }
}
