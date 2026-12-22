using System;

namespace LostAndFound.Models
{
    /// <summary>
    /// ABSTRACTION: the shared idea of "a report about an item". You can never create a plain
    /// ItemReport - it is always a LostItemReport or a FoundItemReport.
    /// ENCAPSULATION: every field is private; properties validate before storing, and Status can
    /// only be changed through UpdateStatus().
    /// </summary>
    public abstract class ItemReport
    {
        private int _reportID;
        private int _matchedReportID;
        private string _itemName;
        private string _category;
        private string _description;
        private DateTime _reportDate;
        private string _status;

        protected ItemReport(string itemName, string category, string description, DateTime reportDate, string initialStatus)
        {
            ItemName = itemName;
            Category = category;
            Description = description;
            ReportDate = reportDate;
            _status = initialStatus;
        }

        public int ReportID { get { return _reportID; } }

        /// <summary>ID of the paired report once a match is confirmed, 0 when not matched.</summary>
        public int MatchedReportID { get { return _matchedReportID; } }

        public string ItemName
        {
            get { return _itemName; }
            set { _itemName = Validation.Text(value, "Item name", 100); }
        }

        public string Category
        {
            get { return _category; }
            set { _category = Validation.Text(value, "Category", 50); }
        }

        public string Description
        {
            get { return _description; }
            set { _description = Validation.Text(value, "Description", 500); }
        }

        public DateTime ReportDate
        {
            get { return _reportDate; }
            set
            {
                if (value.Date > DateTime.Today)
                    throw new BusinessRuleException("The date cannot be in the future.", "Date");
                _reportDate = value.Date;
            }
        }

        /// <summary>Name of the user who filed the report (optional).</summary>
        public string ReportedBy { get; set; }

        /// <summary>Read-only from outside. Change it with UpdateStatus().</summary>
        public string Status { get { return _status; } }

        /// <summary>True while the item is still waiting (Lost or Found).</summary>
        public bool IsOpen
        {
            get { return _status == ReportStatus.Lost || _status == ReportStatus.Found; }
        }

        /// <summary>"Lost" or "Found" - supplied by each child class.</summary>
        public abstract string ReportType { get; }

        /// <summary>Where the item was last seen (lost) or found (found).</summary>
        public abstract string Location { get; }

        protected abstract string[] AllowedStatuses { get; }

        /// <summary>POLYMORPHISM: each child class builds its own summary text.</summary>
        public abstract string GetReportSummary();

        /// <summary>Changes the status only if the new value is allowed for this report type.</summary>
        public virtual void UpdateStatus(string newStatus)
        {
            if (string.IsNullOrWhiteSpace(newStatus))
                throw new BusinessRuleException("Status is required.", "Status");
            if (Array.IndexOf(AllowedStatuses, newStatus) < 0)
                throw new BusinessRuleException("'" + newStatus + "' is not a valid status for a " + ReportType.ToLower() + " item report.", "Status");
            if (_status == ReportStatus.Returned && newStatus != ReportStatus.Returned)
                throw new BusinessRuleException("A returned item cannot be reopened.", "Status");
            _status = newStatus;
        }

        /// <summary>True when the text appears in the name, category, location or description.</summary>
        public bool ContainsKeyword(string keyword)
        {
            if (string.IsNullOrWhiteSpace(keyword)) return true;
            string haystack = (ItemName + " " + Category + " " + Location + " " + Description).ToLower();
            return haystack.Contains(keyword.Trim().ToLower());
        }

        // Called by the repository / match / claim classes only.
        internal void AssignId(int reportId) { _reportID = reportId; }
        internal void LinkTo(int otherReportId) { _matchedReportID = otherReportId; }

        /// <summary>Puts the values saved in the database back into a freshly built report.</summary>
        internal void Restore(int reportId, string status, int matchedReportId, string reportedBy)
        {
            _reportID = reportId;
            _status = status;
            _matchedReportID = matchedReportId;
            ReportedBy = reportedBy;
        }

        protected string IdText
        {
            get { return _reportID == 0 ? "(new)" : "#" + _reportID; }
        }
    }
}
