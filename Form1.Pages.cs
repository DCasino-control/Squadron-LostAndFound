using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using LostAndFound.Data;
using LostAndFound.Models;

namespace LostAndFound
{
    // All screens that live inside pnlMain. The header (pnlDashboardHeader) is shared,
    // only its title and subtitle change, so every page has the same design.
    public partial class Form1
    {
        private enum AppPage
        {
            Dashboard,
            ReportLost,
            PostFound,
            SearchMatch,
            ClaimReturn
        }

        private const string AppTitle = "Campus Lost and Found System";

        // page containers
        private Panel pageReportLost;
        private Panel pagePostFound;
        private Panel pageSearchMatch;
        private Panel pageClaimReturn;

        // dashboard list
        private ListView lvDashboard;

        // report forms (lost + found share the same layout)
        private ReportFormControls lostForm;
        private ReportFormControls foundForm;

        // search and match
        private TextBox txtSearch;
        private RoundedDropdown ddSearchType;
        private RoundedDropdown ddSearchStatus;
        private ListView lvSearch;
        private ListView lvMatches;

        // claim and return
        private ListView lvClaims;
        private Label lblSelectedItem;
        private TextBox txtClaimantName;
        private TextBox txtClaimantId;
        private TextBox txtVerifyNotes;

        private class ReportFormControls
        {
            public TextBox ItemName;
            public RoundedDropdown Category;
            public DateTimePicker Date;
            public TextBox Location;
            public TextBox Extra;
            public TextBox Description;
        }

        // ------------------------------------------------------------
        // BUILD
        // ------------------------------------------------------------
        private void BuildPages()
        {
            BuildDashboardList();

            pageReportLost = MakePage();
            lostForm = BuildReportForm(pageReportLost, true);

            pagePostFound = MakePage();
            foundForm = BuildReportForm(pagePostFound, false);

            pageSearchMatch = MakePage();
            BuildSearchPage(pageSearchMatch);

            pageClaimReturn = MakePage();
            BuildClaimPage(pageClaimReturn);
        }

        private Panel MakePage()
        {
            Panel page = new Panel();
            page.Location = new Point(0, 100);
            page.Size = new Size(924, 561);
            page.BackColor = Theme.PageBack;
            page.Visible = false;
            pnlMain.Controls.Add(page);
            page.BringToFront();
            return page;
        }

        // Same rounded white card with the light border and soft shadow as the dashboard cards.
        private Panel MakeCard(Control parent, int x, int y, int w, int h)
        {
            Panel card = new Panel();
            card.Location = new Point(x, y);
            card.Size = new Size(w, h);
            card.BackColor = Color.White;
            parent.Controls.Add(card);
            StyleRoundedPanel(card);
            return card;
        }

        private Label AddFieldLabel(Control parent, string text, int x, int y)
        {
            Label label = new Label();
            label.Text = text;
            label.AutoSize = true;
            label.Font = new Font("Segoe UI Semibold", 9.75F, FontStyle.Bold);
            label.ForeColor = Theme.LabelText;
            label.BackColor = Color.Transparent;
            label.Location = new Point(x, y);
            parent.Controls.Add(label);
            return label;
        }

        private Label AddSectionTitle(Control parent, string text, int x, int y)
        {
            Label label = new Label();
            label.Text = text;
            label.AutoSize = true;
            label.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            label.ForeColor = Theme.Burgundy;
            label.BackColor = Color.Transparent;
            label.Location = new Point(x, y);
            parent.Controls.Add(label);
            return label;
        }

        // Rounded text box (same look as the login screen).
        private TextBox AddTextInput(Control parent, int x, int y, int w, int h, bool multiline)
        {
            RoundedTextBoxBorder border = new RoundedTextBoxBorder();
            border.Parent = parent;
            border.Location = new Point(x, y);
            border.Size = new Size(w, h);

            TextBox box = new TextBox();
            box.Parent = border;
            box.BorderStyle = BorderStyle.None;
            box.BackColor = Color.White;
            box.ForeColor = Color.FromArgb(35, 35, 35);
            box.Font = new Font("Segoe UI", 10.5F, FontStyle.Regular);

            if (multiline)
            {
                box.Multiline = true;
                box.ScrollBars = ScrollBars.Vertical;
                box.Location = new Point(8, 8);
                box.Size = new Size(w - 16, h - 16);
            }
            else
            {
                box.Width = w - 16;
                box.Location = new Point(8, (h - box.Height) / 2);
            }
            return box;
        }

        private RoundedDropdown AddDropdown(Control parent, string[] options, int x, int y, int w)
        {
            RoundedDropdown dd = new RoundedDropdown();
            dd.Parent = parent;
            dd.Location = new Point(x, y);
            dd.Size = new Size(w, 38);
            dd.Options = options;
            return dd;
        }

        private Button AddActionButton(Control parent, string text, int x, int y, int w, int h, bool primary)
        {
            Button button = new Button();
            button.Text = text;
            button.Location = new Point(x, y);
            button.Size = new Size(w, h);
            button.Font = new Font("Segoe UI", 9.75F, FontStyle.Bold);
            button.Cursor = Cursors.Hand;
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;

            if (primary)
            {
                button.BackColor = Theme.Brand;
                button.ForeColor = Color.White;
                button.FlatAppearance.MouseOverBackColor = Theme.BrandHover;
                button.FlatAppearance.MouseDownBackColor = Theme.BrandHover;
            }
            else
            {
                button.BackColor = Theme.SoftRose;
                button.ForeColor = Theme.Burgundy;
                button.FlatAppearance.MouseOverBackColor = Color.FromArgb(238, 218, 218);
                button.FlatAppearance.MouseDownBackColor = Color.FromArgb(238, 218, 218);
            }

            parent.Controls.Add(button);
            RoundButton(button, 8);
            return button;
        }

        // List with a burgundy header row and soft-rose selection.
        private ListView MakeListView(Control parent, int x, int y, int w, int h,
                                      string[] headers, int[] widths)
        {
            ListView lv = new ListView();
            lv.Parent = parent;
            lv.Location = new Point(x, y);
            lv.Size = new Size(w, h);
            lv.View = View.Details;
            lv.FullRowSelect = true;
            lv.MultiSelect = false;
            lv.HideSelection = false;
            lv.BorderStyle = BorderStyle.None;
            lv.BackColor = Color.White;
            lv.Font = new Font("Segoe UI", 9F);
            lv.HeaderStyle = ColumnHeaderStyle.Nonclickable;
            lv.OwnerDraw = true;
            lv.Cursor = Cursors.Default;

            int used = 0;
            for (int i = 0; i < headers.Length; i++)
            {
                int colWidth = widths[i];
                if (i == headers.Length - 1)
                    colWidth = Math.Max(60, w - used - 22);
                lv.Columns.Add(headers[i], colWidth);
                used += colWidth;
            }

            lv.DrawColumnHeader += (s, e) =>
            {
                using (SolidBrush back = new SolidBrush(Theme.Burgundy))
                    e.Graphics.FillRectangle(back, e.Bounds);

                Rectangle textBounds = new Rectangle(e.Bounds.X + 8, e.Bounds.Y, e.Bounds.Width - 10, e.Bounds.Height);
                using (Font headerFont = new Font("Segoe UI Semibold", 9F, FontStyle.Bold))
                {
                    TextRenderer.DrawText(e.Graphics, e.Header.Text, headerFont, textBounds, Color.White,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
                }
            };

            lv.DrawItem += (s, e) => { };

            lv.DrawSubItem += (s, e) =>
            {
                Rectangle cell = e.Bounds;
                if (e.ColumnIndex == 0)
                    cell.Width = lv.Columns[0].Width;

                bool selected = e.Item.Selected;
                using (SolidBrush back = new SolidBrush(selected ? Theme.SoftRose : Color.White))
                    e.Graphics.FillRectangle(back, cell);

                using (Pen line = new Pen(Color.FromArgb(240, 234, 234)))
                    e.Graphics.DrawLine(line, cell.Left, cell.Bottom - 1, cell.Right, cell.Bottom - 1);

                Rectangle textBounds = new Rectangle(cell.X + 8, cell.Y, cell.Width - 10, cell.Height);
                TextRenderer.DrawText(e.Graphics, e.SubItem.Text, lv.Font, textBounds,
                    selected ? Theme.Burgundy : Theme.BodyText,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
            };

            return lv;
        }

        private static ListViewItem MakeRow(ItemReport r)
        {
            ListViewItem row = new ListViewItem(new string[]
            {
                "#" + r.ReportID,
                r.ReportType,
                r.ItemName,
                r.Category,
                r.Location,
                r.ReportDate.ToString("MMM dd, yyyy"),
                r.Status
            });
            row.Tag = r;
            return row;
        }

        // ------------------------------------------------------------
        // DASHBOARD (list inside the big white card)
        // ------------------------------------------------------------
        private void BuildDashboardList()
        {
            AddSectionTitle(pnlItems, "Recent Reports", 20, 14);

            lvDashboard = MakeListView(pnlItems, 20, 50, 854, 310,
                new string[] { "ID", "Type", "Item", "Category", "Location", "Date", "Status" },
                new int[] { 55, 65, 190, 170, 150, 110, 80 });
        }

        private void RefreshDashboard()
        {
            DashboardCounts counts = ReportRepository.Instance.GetCounts();
            lblTotalItemsCount.Text = counts.Total.ToString();
            lblOpenCount.Text = counts.Open.ToString();
            lblMatchedCount.Text = counts.Matched.ToString();
            label1.Text = counts.Returned.ToString();   // "Claimed" card

            lvDashboard.BeginUpdate();
            lvDashboard.Items.Clear();
            foreach (ItemReport r in ReportRepository.Instance.GetAll())   // newest first
                lvDashboard.Items.Add(MakeRow(r));
            lvDashboard.EndUpdate();
        }

        // ------------------------------------------------------------
        // REPORT LOST / POST FOUND (same layout, different labels)
        // ------------------------------------------------------------
        private ReportFormControls BuildReportForm(Panel page, bool lost)
        {
            Panel card = MakeCard(page, 15, 15, 894, 470);
            ReportFormControls f = new ReportFormControls();

            const int leftX = 30;
            const int rightX = 460;
            const int colW = 400;

            AddFieldLabel(card, "Item name", leftX, 25);
            f.ItemName = AddTextInput(card, leftX, 48, colW, 38, false);

            AddFieldLabel(card, "Category", rightX, 25);
            f.Category = AddDropdown(card, ItemCategories.All, rightX, 48, colW);

            AddFieldLabel(card, lost ? "Date lost" : "Date found", leftX, 100);
            f.Date = new DateTimePicker();
            f.Date.Parent = card;
            f.Date.Format = DateTimePickerFormat.Long;
            f.Date.Font = new Font("Segoe UI", 10.5F);
            f.Date.MaxDate = DateTime.Today;
            f.Date.Value = DateTime.Today;
            f.Date.Width = colW;
            f.Date.Location = new Point(leftX, 123 + (38 - f.Date.Height) / 2);

            AddFieldLabel(card, lost ? "Last seen location" : "Found location", rightX, 100);
            f.Location = AddTextInput(card, rightX, 123, colW, 38, false);

            AddFieldLabel(card, lost ? "Your contact (phone or email)" : "Storage location (where it is kept)", leftX, 175);
            f.Extra = AddTextInput(card, leftX, 198, colW, 38, false);

            AddFieldLabel(card, "Description", leftX, 250);
            f.Description = AddTextInput(card, leftX, 273, 830, 100, true);

            Button submit = AddActionButton(card, lost ? "Submit Lost Report" : "Post Found Item", leftX, 395, 200, 42, true);
            Button clear = AddActionButton(card, "Clear", leftX + 215, 395, 110, 42, false);

            submit.Click += (s, e) => SubmitReport(lost);
            clear.Click += (s, e) => ClearReportForm(f);

            return f;
        }

        private void ClearReportForm(ReportFormControls f)
        {
            f.ItemName.Clear();
            f.Category.SelectedItem = ItemCategories.All[0];
            f.Date.Value = DateTime.Today;
            f.Location.Clear();
            f.Extra.Clear();
            f.Description.Clear();
            f.ItemName.Focus();
        }

        private void SubmitReport(bool lost)
        {
            ReportFormControls f = lost ? lostForm : foundForm;

            string name = f.ItemName.Text.Trim();
            string location = f.Location.Text.Trim();
            string extra = f.Extra.Text.Trim();
            string description = f.Description.Text.Trim();

            string locationName = lost ? "Last seen location" : "Found location";
            string extraName = lost ? "Your contact" : "Storage location";

            if (!ValidateRequired(name, "Item name", 100, f.ItemName)) return;
            if (!ValidateRequired(location, locationName, 150, f.Location)) return;
            if (!ValidateRequired(extra, extraName, lost ? 100 : 150, f.Extra)) return;
            if (!ValidateRequired(description, "Description", 500, f.Description)) return;

            try
            {
                if (lost)
                {
                    LostItemReport report = new LostItemReport(name, f.Category.SelectedItem, description,
                                                               f.Date.Value.Date, location, extra);
                    report.ReportedBy = lblUserName.Text;
                    ReportRepository.Instance.AddLostReport(report);
                }
                else
                {
                    FoundItemReport report = new FoundItemReport(name, f.Category.SelectedItem, description,
                                                                 f.Date.Value.Date, location, extra);
                    report.ReportedBy = lblUserName.Text;
                    ReportRepository.Instance.AddFoundReport(report);
                }
            }
            catch (BusinessRuleException ex)
            {
                MessageBox.Show(this, ex.Message, AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            MessageBox.Show(this,
                lost ? "Your lost item report has been submitted."
                     : "The found item has been posted.",
                AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);

            ClearReportForm(f);
            RefreshAll();
        }

        private bool ValidateRequired(string value, string field, int maxLength, Control focusTarget)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                MessageBox.Show(this, field + " is required.", AppTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                focusTarget.Focus();
                return false;
            }
            if (value.Length > maxLength)
            {
                MessageBox.Show(this, field + " must not be longer than " + maxLength + " characters.",
                    AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                focusTarget.Focus();
                return false;
            }
            return true;
        }

        // ------------------------------------------------------------
        // SEARCH AND MATCH
        // ------------------------------------------------------------
        private void BuildSearchPage(Panel page)
        {
            Panel searchCard = MakeCard(page, 15, 15, 894, 225);

            txtSearch = AddTextInput(searchCard, 30, 20, 400, 38, false);
            ddSearchType = AddDropdown(searchCard, new string[] { "All", ReportTypes.Lost, ReportTypes.Found }, 445, 20, 130);
            ddSearchStatus = AddDropdown(searchCard,
                new string[] { "All", ReportStatus.Lost, ReportStatus.Found, ReportStatus.Matched, ReportStatus.Returned },
                590, 20, 140);
            Button search = AddActionButton(searchCard, "Search", 745, 20, 119, 38, true);

            lvSearch = MakeListView(searchCard, 30, 72, 834, 135,
                new string[] { "ID", "Type", "Item", "Category", "Location", "Date", "Status" },
                new int[] { 50, 60, 170, 160, 140, 110, 80 });

            search.Click += (s, e) => RefreshSearch();
            txtSearch.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    RefreshSearch();
                }
            };
            ddSearchType.SelectedItemChanged += (s, e) => RefreshSearch();
            ddSearchStatus.SelectedItemChanged += (s, e) => RefreshSearch();

            Panel matchCard = MakeCard(page, 15, 255, 894, 285);
            AddSectionTitle(matchCard, "Suggested Matches", 30, 14);

            lvMatches = MakeListView(matchCard, 30, 48, 834, 165,
                new string[] { "Lost item", "Found item", "Match score" },
                new int[] { 300, 300, 100 });

            Button confirm = AddActionButton(matchCard, "Confirm Match", 30, 228, 160, 40, true);
            Button reject = AddActionButton(matchCard, "Reject", 205, 228, 110, 40, false);

            confirm.Click += (s, e) => ReviewSelectedMatch(true);
            reject.Click += (s, e) => ReviewSelectedMatch(false);
        }

        private void RefreshSearch()
        {
            string type = ddSearchType.SelectedItem;
            string status = ddSearchStatus.SelectedItem;

            ReportFilter filter = new ReportFilter();
            filter.Keyword = txtSearch.Text.Trim();
            filter.ReportType = type == "All" ? null : type;
            filter.Status = status == "All" ? null : status;

            lvSearch.BeginUpdate();
            lvSearch.Items.Clear();
            foreach (ItemReport r in ReportRepository.Instance.Search(filter))
                lvSearch.Items.Add(MakeRow(r));
            lvSearch.EndUpdate();
        }

        private void RefreshMatches()
        {
            lvMatches.BeginUpdate();
            lvMatches.Items.Clear();

            foreach (PotentialMatch m in ReportRepository.Instance.GetPendingMatches())
            {
                ListViewItem row = new ListViewItem(new string[]
                {
                    m.LostReport.ItemName + " (#" + m.LostReport.ReportID + ")",
                    m.FoundReport.ItemName + " (#" + m.FoundReport.ReportID + ")",
                    m.Score + "%"
                });
                row.Tag = m;
                lvMatches.Items.Add(row);
            }

            lvMatches.EndUpdate();
        }

        private void ReviewSelectedMatch(bool confirm)
        {
            if (lvMatches.SelectedItems.Count == 0)
            {
                MessageBox.Show(this, "Please select a suggested match first.", AppTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            PotentialMatch m = (PotentialMatch)lvMatches.SelectedItems[0].Tag;

            try
            {
                ReportRepository.Instance.ReviewMatch(m, confirm);
            }
            catch (BusinessRuleException ex)
            {
                MessageBox.Show(this, ex.Message, AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (confirm)
                MessageBox.Show(this, "Match confirmed. Both reports are now marked as Matched.", AppTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Information);

            RefreshAll();
        }

        // ------------------------------------------------------------
        // CLAIM AND RETURN
        // ------------------------------------------------------------
        private void BuildClaimPage(Panel page)
        {
            Panel listCard = MakeCard(page, 15, 15, 560, 525);
            AddSectionTitle(listCard, "Found Items Waiting to Be Claimed", 20, 14);

            lvClaims = MakeListView(listCard, 20, 50, 520, 455,
                new string[] { "ID", "Item", "Category", "Kept at", "Status" },
                new int[] { 50, 150, 130, 110, 70 });
            lvClaims.SelectedIndexChanged += (s, e) => UpdateSelectedClaimLabel();

            Panel detailCard = MakeCard(page, 590, 15, 319, 525);
            AddSectionTitle(detailCard, "Claim Details", 30, 14);

            AddFieldLabel(detailCard, "Selected item", 30, 58);
            lblSelectedItem = new Label();
            lblSelectedItem.Parent = detailCard;
            lblSelectedItem.AutoSize = false;
            lblSelectedItem.Location = new Point(30, 80);
            lblSelectedItem.Size = new Size(259, 22);
            lblSelectedItem.Font = new Font("Segoe UI", 10.5F, FontStyle.Bold);
            lblSelectedItem.ForeColor = Theme.Brand;
            lblSelectedItem.BackColor = Color.Transparent;
            lblSelectedItem.Text = "None selected";

            AddFieldLabel(detailCard, "Claimant name", 30, 118);
            txtClaimantName = AddTextInput(detailCard, 30, 141, 259, 38, false);

            AddFieldLabel(detailCard, "Claimant ID number", 30, 193);
            txtClaimantId = AddTextInput(detailCard, 30, 216, 259, 38, false);

            AddFieldLabel(detailCard, "Verification notes", 30, 268);
            txtVerifyNotes = AddTextInput(detailCard, 30, 291, 259, 100, true);

            Button returnButton = AddActionButton(detailCard, "Verify and Return Item", 30, 410, 259, 42, true);
            returnButton.Click += (s, e) => ReturnSelectedItem();

            Label hint = new Label();
            hint.Parent = detailCard;
            hint.AutoSize = false;
            hint.Location = new Point(30, 462);
            hint.Size = new Size(259, 44);
            hint.Font = new Font("Segoe UI", 8.25F);
            hint.ForeColor = Theme.MutedText;
            hint.BackColor = Color.Transparent;
            hint.Text = "Ask for an ID and describe what proves the claimant is the owner before returning the item.";
        }

        private void RefreshClaims()
        {
            lvClaims.BeginUpdate();
            lvClaims.Items.Clear();

            foreach (FoundItemReport r in ReportRepository.Instance.GetClaimableItems())
            {
                ListViewItem row = new ListViewItem(new string[]
                {
                    "#" + r.ReportID, r.ItemName, r.Category, r.StorageLocation, r.Status
                });
                row.Tag = r;
                lvClaims.Items.Add(row);
            }

            lvClaims.EndUpdate();
            UpdateSelectedClaimLabel();
        }

        private void UpdateSelectedClaimLabel()
        {
            if (lblSelectedItem == null) return;

            if (lvClaims.SelectedItems.Count == 0)
                lblSelectedItem.Text = "None selected";
            else
                lblSelectedItem.Text = ((FoundItemReport)lvClaims.SelectedItems[0].Tag).ItemName;
        }

        private void ReturnSelectedItem()
        {
            if (lvClaims.SelectedItems.Count == 0)
            {
                MessageBox.Show(this, "Please select the found item being claimed.", AppTitle,
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string claimant = txtClaimantName.Text.Trim();

            if (!ValidateRequired(claimant, "Claimant name", 100, txtClaimantName)) return;
            if (!ValidateRequired(txtClaimantId.Text.Trim(), "Claimant ID number", 50, txtClaimantId)) return;
            if (!ValidateRequired(txtVerifyNotes.Text.Trim(), "Verification notes", 500, txtVerifyNotes)) return;

            FoundItemReport item = (FoundItemReport)lvClaims.SelectedItems[0].Tag;

            DialogResult answer = MessageBox.Show(this,
                "Return \"" + item.ItemName + "\" to " + claimant + "?",
                AppTitle, MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (answer != DialogResult.Yes) return;

            try
            {
                Claim claim = new Claim(item, claimant, txtClaimantId.Text.Trim(), DateTime.Now);
                claim.Verify(txtVerifyNotes.Text.Trim());
                ReportRepository.Instance.CompleteReturn(claim);
            }
            catch (BusinessRuleException ex)
            {
                MessageBox.Show(this, ex.Message, AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            txtClaimantName.Clear();
            txtClaimantId.Clear();
            txtVerifyNotes.Clear();

            MessageBox.Show(this, "The item has been marked as Returned.", AppTitle,
                MessageBoxButtons.OK, MessageBoxIcon.Information);

            RefreshAll();
        }

        // ------------------------------------------------------------
        // NAVIGATION
        // ------------------------------------------------------------
        private void ShowPage(AppPage page)
        {
            string title = "Dashboard";
            string subtitle = "Overview of lost and found items";
            Button active = btnDashboard;

            switch (page)
            {
                case AppPage.ReportLost:
                    title = "Report Lost Item";
                    subtitle = "Fill in the details of the item you lost";
                    active = btnReportLost;
                    break;
                case AppPage.PostFound:
                    title = "Post Found Item";
                    subtitle = "Record an item that was found on campus";
                    active = btnPostFound;
                    break;
                case AppPage.SearchMatch:
                    title = "Search and Match";
                    subtitle = "Search reports and review suggested matches";
                    active = btnSearchMatch;
                    break;
                case AppPage.ClaimReturn:
                    title = "Claim and Return";
                    subtitle = "Verify the owner and return found items";
                    active = btnClaimReturn;
                    break;
            }

            lblDashboardTitle.Text = title;
            lblDashboardSubtitle.Text = subtitle;

            bool dashboard = page == AppPage.Dashboard;
            pnlTotalItems.Visible = dashboard;
            pnlOpen.Visible = dashboard;
            pnlMatched.Visible = dashboard;
            pnlClaimed.Visible = dashboard;
            pnlItems.Visible = dashboard;

            pageReportLost.Visible = page == AppPage.ReportLost;
            pagePostFound.Visible = page == AppPage.PostFound;
            pageSearchMatch.Visible = page == AppPage.SearchMatch;
            pageClaimReturn.Visible = page == AppPage.ClaimReturn;

            SetActiveButton(active);
            RefreshAll();
        }

        private void RefreshAll()
        {
            RefreshDashboard();
            RefreshSearch();
            RefreshMatches();
            RefreshClaims();
        }

        // ------------------------------------------------------------
        // LOGOUT
        // ------------------------------------------------------------
        private void ConfirmLogout()
        {
            DialogResult answer = MessageBox.Show(this,
                "Are you sure you want to log out?",
                AppTitle, MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (answer != DialogResult.Yes) return;

            LoggedOut = true;
            DialogResult = DialogResult.OK;   // closes the dialog; Program.cs shows the login screen again
            Close();
        }
    }
}