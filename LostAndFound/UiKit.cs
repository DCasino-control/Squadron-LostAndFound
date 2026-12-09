using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using LostAndFound.Models;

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
    // IN-MEMORY DATA (no database yet). Replace with repositories later.
    // ---------------------------------------------------------------
    internal class ItemRecord
    {
        public int Id;
        public string Type;          // ReportTypes.Lost / ReportTypes.Found
        public string Name;
        public string Category;
        public DateTime Date;
        public string Location;      // last seen (lost) / found at (found)
        public string Extra;         // reporter contact (lost) / storage location (found)
        public string Description;
        public string Status;        // Lost / Found / Matched / Returned
        public int MatchedWith;      // id of the paired report, 0 = none
        public string ReportedBy;
        public string ClaimedBy;
    }

    internal class MatchSuggestion
    {
        public ItemRecord Lost;
        public ItemRecord Found;
        public int Score;
    }

    internal static class ItemStore
    {
        public static readonly List<ItemRecord> Items = new List<ItemRecord>();
        private static readonly HashSet<string> rejectedPairs = new HashSet<string>();
        private static int nextId = 1;

        public static ItemRecord Add(string type, string name, string category, DateTime date,
                                     string location, string extra, string description, string reportedBy)
        {
            ItemRecord r = new ItemRecord();
            r.Id = nextId++;
            r.Type = type;
            r.Name = name;
            r.Category = category;
            r.Date = date;
            r.Location = location;
            r.Extra = extra;
            r.Description = description;
            r.ReportedBy = reportedBy;
            r.Status = type == ReportTypes.Lost ? ReportStatus.Lost : ReportStatus.Found;
            Items.Add(r);
            return r;
        }

        public static ItemRecord Find(int id)
        {
            foreach (ItemRecord r in Items)
                if (r.Id == id) return r;
            return null;
        }

        // Dashboard numbers
        public static int Total { get { return Items.Count; } }
        public static int Open { get { return Count(ReportStatus.Lost) + Count(ReportStatus.Found); } }
        public static int Matched { get { return Count(ReportStatus.Matched); } }
        public static int Claimed { get { return Count(ReportStatus.Returned); } }

        private static int Count(string status)
        {
            int n = 0;
            foreach (ItemRecord r in Items)
                if (r.Status == status) n++;
            return n;
        }

        // Suggest lost/found pairs that look alike. Only a suggestion until confirmed.
        public static List<MatchSuggestion> GetSuggestions()
        {
            List<MatchSuggestion> result = new List<MatchSuggestion>();

            foreach (ItemRecord lost in Items)
            {
                if (lost.Type != ReportTypes.Lost || lost.Status != ReportStatus.Lost) continue;

                foreach (ItemRecord found in Items)
                {
                    if (found.Type != ReportTypes.Found || found.Status != ReportStatus.Found) continue;
                    if (rejectedPairs.Contains(lost.Id + "-" + found.Id)) continue;

                    int score = 0;
                    if (string.Equals(lost.Category, found.Category, StringComparison.OrdinalIgnoreCase)) score += 40;
                    if (SharesWord(lost.Name, found.Name)) score += 40;
                    if (SharesWord(lost.Location, found.Location)) score += 10;
                    if (Math.Abs((lost.Date - found.Date).TotalDays) <= 7) score += 10;

                    if (score >= 50)
                    {
                        MatchSuggestion m = new MatchSuggestion();
                        m.Lost = lost;
                        m.Found = found;
                        m.Score = score;
                        result.Add(m);
                    }
                }
            }

            result.Sort((a, b) => b.Score.CompareTo(a.Score));
            return result;
        }

        private static bool SharesWord(string a, string b)
        {
            if (string.IsNullOrWhiteSpace(a) || string.IsNullOrWhiteSpace(b)) return false;
            char[] sep = { ' ', ',', '.', '-', '/', '(', ')' };
            string[] first = a.ToLower().Split(sep, StringSplitOptions.RemoveEmptyEntries);
            string[] second = b.ToLower().Split(sep, StringSplitOptions.RemoveEmptyEntries);
            foreach (string x in first)
            {
                if (x.Length < 3) continue;
                foreach (string y in second)
                    if (x == y) return true;
            }
            return false;
        }

        public static void ConfirmMatch(MatchSuggestion m)
        {
            m.Lost.Status = ReportStatus.Matched;
            m.Found.Status = ReportStatus.Matched;
            m.Lost.MatchedWith = m.Found.Id;
            m.Found.MatchedWith = m.Lost.Id;
        }

        public static void RejectMatch(MatchSuggestion m)
        {
            rejectedPairs.Add(m.Lost.Id + "-" + m.Found.Id);
        }

        // Found item goes back to its owner; the linked lost report (if any) is closed too.
        public static void ReturnItem(ItemRecord found, string claimantName)
        {
            found.Status = ReportStatus.Returned;
            found.ClaimedBy = claimantName;

            if (found.MatchedWith > 0)
            {
                ItemRecord lost = Find(found.MatchedWith);
                if (lost != null)
                {
                    lost.Status = ReportStatus.Returned;
                    lost.ClaimedBy = claimantName;
                }
            }
        }

        // Sample rows so the screens are not empty while testing.
        // Delete the call to SeedSampleData() in Program.cs when you do not want them.
        public static void SeedSampleData()
        {
            if (Items.Count > 0) return;

            Add(ReportTypes.Lost, "Blue Water Bottle", "Water Bottles / Containers", DateTime.Today.AddDays(-3),
                "Library", "0917 123 4567", "Blue steel bottle with a white sticker on the side.", "Maria Santos");
            Add(ReportTypes.Found, "Blue Tumbler Water Bottle", "Water Bottles / Containers", DateTime.Today.AddDays(-2),
                "Library 2nd Floor", "Guard House", "Blue bottle found on a reading table.", "Guard");
            Add(ReportTypes.Found, "Scientific Calculator", "Electronics", DateTime.Today.AddDays(-1),
                "Room 204", "Guard House", "Casio calculator with initials J.R. at the back.", "Guard");
            Add(ReportTypes.Lost, "Black Umbrella", "Personal Belongings", DateTime.Today,
                "Main Gate", "0928 555 0101", "Large black umbrella with a wooden handle.", "Maria Santos");
        }
    }

    // ---------------------------------------------------------------
    // USER ACCOUNTS (in memory). Demo account: ID 1234 / password 1234.
    // ---------------------------------------------------------------
    internal class UserAccount
    {
        public string IdNumber;
        public string Password;
        public string FullName;
        public string Role;
        public string CourseOrDept;
        public string Contact;
        public string Email;
    }

    internal static class UserStore
    {
        private static readonly List<UserAccount> users = new List<UserAccount>();

        static UserStore()
        {
            UserAccount demo = new UserAccount();
            demo.IdNumber = "1234";
            demo.Password = "1234";
            demo.FullName = "Maria Santos";
            demo.Role = "Student";
            demo.CourseOrDept = "BSIT";
            demo.Contact = "0917 123 4567";
            demo.Email = "maria@example.com";
            users.Add(demo);
        }

        public static bool Exists(string idNumber)
        {
            foreach (UserAccount u in users)
                if (string.Equals(u.IdNumber, idNumber, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        public static void Register(UserAccount account)
        {
            users.Add(account);
        }

        public static UserAccount Authenticate(string idNumber, string password, string role)
        {
            foreach (UserAccount u in users)
            {
                if (string.Equals(u.IdNumber, idNumber, StringComparison.OrdinalIgnoreCase) &&
                    u.Password == password && u.Role == role)
                    return u;
            }
            return null;
        }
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
