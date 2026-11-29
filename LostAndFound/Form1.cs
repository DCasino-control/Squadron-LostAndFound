
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Drawing.Drawing2D;

namespace LostAndFound
{
    public partial class Form1 : Form
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(
            IntPtr hwnd, int attribute, ref int value, int size);

        private Panel pnlItemFilterBorder;
        private Panel pnlStatusFilterBorder;

        private void SetTitleBarColor()
        {
            int color = ColorTranslator.ToWin32(
                Color.FromArgb(165, 42, 42));

            DwmSetWindowAttribute(
                this.Handle, 35, ref color, sizeof(int));
        }

        public Form1()
        {
            InitializeComponent();

            cmbItemFilter.Items.Clear();
            cmbItemFilter.Items.AddRange(new object[]
            {
                "All items", "Lost items", "Found items", "My items"
            });

            cmbStatusFilter.Items.Clear();
            cmbStatusFilter.Items.AddRange(new object[]
            {
                "Any status", "Open", "Matched", "Claimed"
            });

            StyleComboBox(cmbItemFilter);
            StyleComboBox(cmbStatusFilter);

            CreateRoundedComboBox(
                cmbItemFilter, out pnlItemFilterBorder);

            CreateRoundedComboBox(
                cmbStatusFilter, out pnlStatusFilterBorder);

            if (cmbItemFilter.Items.Count > 0)
                cmbItemFilter.SelectedIndex = 0;

            if (cmbStatusFilter.Items.Count > 0)
                cmbStatusFilter.SelectedIndex = 0;

            StyleRoundedPanel(pnlItems);
            ApplyRoundedPanelRegion(pnlItems, 10);

            SetTitleBarColor();

            StyleTotalItemsPanel();
            StyleOpenPanel();
            StyleMatchedPanel();
            StyleClaimedPanel();

            StyleHeaderLine();

            RoundButton(btnDashboard, 8);
            RoundButton(btnReportLost, 8);
            RoundButton(btnPostFound, 8);
            RoundButton(btnSearchMatch, 8);
            RoundButton(btnClaimReturn, 8);
            RoundButton(btnLogout, 8);

            SetActiveButton(btnDashboard);

            btnDashboard.Click += btnDashboard_Click;
            btnReportLost.Click += btnReportLost_Click;
            btnPostFound.Click += btnPostFound_Click;
            btnSearchMatch.Click += btnSearchMatch_Click;
            btnClaimReturn.Click += btnClaimReturn_Click;
        }

        private void StyleComboBox(ComboBox combo)
        {
            combo.DrawMode = DrawMode.OwnerDrawFixed;
            combo.DropDownStyle = ComboBoxStyle.DropDownList;
            combo.FlatStyle = FlatStyle.Flat;

            combo.BackColor = Color.White;
            combo.ForeColor = Color.FromArgb(70, 70, 70);
            combo.Font = new Font("Segoe UI", 10.5F);
            combo.ItemHeight = 28;

            combo.DrawItem += (sender, e) =>
            {
                e.DrawBackground();

                if (e.Index >= 0)
                {
                    bool selected =
                        (e.State & DrawItemState.Selected) ==
                        DrawItemState.Selected;

                    Color itemColor = selected
                        ? Color.FromArgb(165, 42, 42)
                        : Color.FromArgb(70, 70, 70);

                    using (SolidBrush brush = new SolidBrush(itemColor))
                    {
                        e.Graphics.DrawString(
                            combo.Items[e.Index].ToString(),
                            combo.Font,
                            brush,
                            e.Bounds.X + 10,
                            e.Bounds.Y + 5
                        );
                    }
                }

                e.DrawFocusRectangle();
            };
        }

        // Creates a rounded outline around a ComboBox.
        private void CreateRoundedComboBox(
            ComboBox combo, out Panel borderPanel)
        {
            Control originalParent = combo.Parent;

            Point originalLocation = combo.Location;
            Size originalSize = combo.Size;
            AnchorStyles originalAnchor = combo.Anchor;

            Panel newBorderPanel = new Panel();

            newBorderPanel.Location = originalLocation;
            newBorderPanel.Size = originalSize;
            newBorderPanel.Anchor = originalAnchor;
            newBorderPanel.BackColor = Color.White;

            borderPanel = newBorderPanel;

            // Move the ComboBox inside the border panel.
            originalParent.Controls.Remove(combo);
            originalParent.Controls.Add(newBorderPanel);
            newBorderPanel.Controls.Add(combo);

            // Leave space around the ComboBox for the outline.
            combo.Location = new Point(3, 3);
            combo.Size = new Size(
                Math.Max(1, originalSize.Width - 6),
                Math.Max(1, originalSize.Height - 6)
            );

            combo.Anchor = AnchorStyles.Top |
                           AnchorStyles.Left |
                           AnchorStyles.Right;

            // Draw the rounded border.
            newBorderPanel.Paint += (sender, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

                Rectangle bounds = new Rectangle(
                    0, 0,
                    newBorderPanel.Width - 1,
                    newBorderPanel.Height - 1
                );

                using (GraphicsPath path =
                    CreateRoundedPath(bounds, 8))
                using (Pen border = new Pen(
                    Color.FromArgb(214, 204, 204), 1.5F))
                {
                    e.Graphics.DrawPath(border, path);
                }
            };

            ApplyRoundedPanelRegion(newBorderPanel, 8);

            newBorderPanel.Resize += (sender, e) =>
            {
                ApplyRoundedPanelRegion(newBorderPanel, 8);

                combo.Location = new Point(3, 3);
                combo.Size = new Size(
                    Math.Max(1, newBorderPanel.Width - 6),
                    Math.Max(1, newBorderPanel.Height - 6)
                );

                newBorderPanel.Invalidate();
            };

            // Keep the ComboBox behind the border panel's sibling controls.
            combo.SendToBack();
            newBorderPanel.BringToFront();
            newBorderPanel.Invalidate();
        }

        private void StyleTotalItemsPanel()
        {
            StyleRoundedPanel(pnlTotalItems);
        }

        private void StyleOpenPanel()
        {
            StyleRoundedPanel(pnlOpen);
        }

        private void StyleMatchedPanel()
        {
            StyleRoundedPanel(pnlMatched);
        }

        private void StyleClaimedPanel()
        {
            StyleRoundedPanel(pnlClaimed);
        }

        private void StyleRoundedPanel(Panel panel)
        {
            panel.Resize += (s, e) =>
            {
                ApplyRoundedPanelRegion(panel, 10);
            };

            panel.BackColor = Color.White;
            panel.BorderStyle = BorderStyle.None;

            panel.Parent.Paint += (sender, e) =>
            {
                e.Graphics.SmoothingMode =
                    SmoothingMode.AntiAlias;

                Rectangle shadowBounds = new Rectangle(
                    panel.Left,
                    panel.Top + 2,
                    panel.Width,
                    panel.Height
                );

                using (GraphicsPath shadowPath =
                    CreateRoundedPath(shadowBounds, 10))
                {
                    using (Pen shadow = new Pen(
                        Color.FromArgb(4, 80, 20, 20), 6))
                    {
                        e.Graphics.DrawPath(shadow, shadowPath);
                    }

                    using (Pen shadow = new Pen(
                        Color.FromArgb(6, 80, 20, 20), 4))
                    {
                        e.Graphics.DrawPath(shadow, shadowPath);
                    }

                    using (Pen shadow = new Pen(
                        Color.FromArgb(8, 80, 20, 20), 2))
                    {
                        e.Graphics.DrawPath(shadow, shadowPath);
                    }
                }
            };

            panel.Paint += (sender, e) =>
            {
                e.Graphics.SmoothingMode =
                    SmoothingMode.AntiAlias;

                Rectangle bounds = new Rectangle(
                    0, 0, panel.Width - 1, panel.Height - 1);

                using (GraphicsPath path =
                    CreateRoundedPath(bounds, 10))
                using (Pen border = new Pen(
                    Color.FromArgb(228, 220, 220), 1))
                {
                    e.Graphics.DrawPath(border, path);
                }
            };

            panel.Resize += (sender, e) =>
            {
                ApplyRoundedPanelRegion(panel, 10);
                panel.Parent.Invalidate();
                panel.Invalidate();
            };

            ApplyRoundedPanelRegion(panel, 10);
            panel.Parent.Invalidate();
            panel.Invalidate();
        }

        private void StyleHeaderLine()
        {
            pnlHeaderLine.BackColor =
                Color.FromArgb(228, 220, 220);

            pnlHeaderLine.BorderStyle = BorderStyle.None;
            pnlHeaderLine.Visible = true;
            pnlHeaderLine.BringToFront();
        }

        private GraphicsPath CreateRoundedPath(
            Rectangle bounds, int radius)
        {
            GraphicsPath path = new GraphicsPath();

            int d = radius * 2;

            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(
                bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(
                bounds.Right - d,
                bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(
                bounds.X,
                bounds.Bottom - d, d, d, 90, 90);

            path.CloseFigure();

            return path;
        }

        private void ApplyRoundedPanelRegion(
            Panel panel, int radius)
        {
            if (panel.Width <= 0 || panel.Height <= 0)
                return;

            int w = panel.Width;
            int h = panel.Height;
            int d = radius * 2;

            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddArc(0, 0, d, d, 180, 90);
                path.AddArc(w - d, 0, d, d, 270, 90);
                path.AddArc(
                    w - d, h - d, d, d, 0, 90);
                path.AddArc(0, h - d, d, d, 90, 90);

                path.CloseFigure();

                panel.Region?.Dispose();
                panel.Region = new Region(path);
            }
        }

        private void Form1_Load(object sender, EventArgs e)
        {
        }

        private void panel1_Paint(object sender, PaintEventArgs e)
        {
        }

        private void lblSubtitle_Click(object sender, EventArgs e)
        {
        }

        private void SetActiveButton(Button activeButton)
        {
            Button[] buttons =
            {
                btnDashboard,
                btnReportLost,
                btnPostFound,
                btnSearchMatch,
                btnClaimReturn
            };

            foreach (Button button in buttons)
            {
                button.BackColor =
                    Color.FromArgb(125, 29, 29);

                button.ForeColor = Color.White;
            }

            activeButton.BackColor = Color.White;
            activeButton.ForeColor =
                Color.FromArgb(125, 29, 29);
        }

        private void btnDashboard_Click(object sender, EventArgs e)
        {
            SetActiveButton(btnDashboard);
        }

        private void btnReportLost_Click(object sender, EventArgs e)
        {
            SetActiveButton(btnReportLost);
        }

        private void btnPostFound_Click(object sender, EventArgs e)
        {
            SetActiveButton(btnPostFound);
        }

        private void btnSearchMatch_Click(object sender, EventArgs e)
        {
            SetActiveButton(btnSearchMatch);
        }

        private void btnClaimReturn_Click(object sender, EventArgs e)
        {
            SetActiveButton(btnClaimReturn);
        }

        private void RoundButton(Button button, int radius)
        {
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.UseVisualStyleBackColor = false;

            button.Resize += (sender, e) =>
            {
                ApplyRoundedRegion(button, radius);
            };

            ApplyRoundedRegion(button, radius);
        }

        private void ApplyRoundedRegion(
            Button button, int radius)
        {
            if (button.Width <= 0 || button.Height <= 0)
                return;

            GraphicsPath regionPath = new GraphicsPath();

            int w = button.Width;
            int h = button.Height;
            int d = radius * 2;

            regionPath.AddArc(0, 0, d, d, 180, 90);
            regionPath.AddArc(w - d, 0, d, d, 270, 90);
            regionPath.AddArc(
                w - d, h - d, d, d, 0, 90);
            regionPath.AddArc(0, h - d, d, d, 90, 90);

            regionPath.CloseFigure();

            button.Region?.Dispose();
            button.Region = new Region(regionPath);

            regionPath.Dispose();
        }

        private void button2_Click(object sender, EventArgs e)
        {
        }

        private void pnlSidebar_Paint(object sender, PaintEventArgs e)
        {
        }

        private void lblUserRole_Click(object sender, EventArgs e)
        {
        }

        private void label1_Click(object sender, EventArgs e)
        {
        }

        private void btnLogout_Click(object sender, EventArgs e)
        {
        }

        private void lblTotalItemsTitle_Click(object sender, EventArgs e)
        {
        }

        private void lblTotalItemsCount_Click(object sender, EventArgs e)
        {
        }

        private void label1_Click_1(object sender, EventArgs e)
        {
        }

        private void pnlMain_Paint(object sender, PaintEventArgs e)
        {
        }

        private void pnlDivider_Paint(object sender, PaintEventArgs e)
        {
        }

        private void lblBrand_Click(object sender, EventArgs e)
        {
        }

        private void pnlFooter_Paint(object sender, PaintEventArgs e)
        {
        }

        private void lblUserRole_Click_1(object sender, EventArgs e)
        {
        }

        private void pnlFooterLine_Paint(object sender, PaintEventArgs e)
        {
        }

        private void pnlOpen_Paint(object sender, PaintEventArgs e)
        {
        }

        private void lblDashboardTitle_Click(object sender, EventArgs e)
        {
        }

        private void lblDashboardSubtitle_Click(object sender, EventArgs e)
        {
        }

        private void pnlTotalItems_Paint(object sender, PaintEventArgs e)
        {
        }

        private void lblOpenCount_Click(object sender, EventArgs e)
        {
        }

        private void lblOpenTitle_Click(object sender, EventArgs e)
        {
        }

        private void pnlMatched_Paint(object sender, PaintEventArgs e)
        {
        }

        private void lblMatchedCount_Click(object sender, EventArgs e)
        {
        }

        private void pnlClaimed_Paint(object sender, PaintEventArgs e)
        {
        }

        private void label1_Click_2(object sender, EventArgs e)
        {
        }

        private void lblClaimedTitle_Click(object sender, EventArgs e)
        {
        }

        private void pnlHeaderLine_Paint(object sender, PaintEventArgs e)
        {
        }

        private void pnlDashboardHeader_Paint(object sender, PaintEventArgs e)
        {
        }

        private void comboBox1_SelectedIndexChanged(object sender, EventArgs e)
        {
        }
    }
}
