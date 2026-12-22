using System;

namespace LostAndFound.Models
{
    /// <summary>Search options. Any property left null/empty is ignored.</summary>
    public class ReportFilter
    {
        public string Keyword { get; set; }
        public string ReportType { get; set; }
        public string Category { get; set; }
        public string Location { get; set; }
        public string Status { get; set; }
        public DateTime? DateFrom { get; set; }
        public DateTime? DateTo { get; set; }

        public bool Matches(ItemReport r)
        {
            if (!r.ContainsKeyword(Keyword)) return false;
            if (!Same(ReportType, r.ReportType)) return false;
            if (!Same(Category, r.Category)) return false;
            if (!Same(Status, r.Status)) return false;
            if (!string.IsNullOrWhiteSpace(Location) &&
                r.Location.IndexOf(Location.Trim(), StringComparison.OrdinalIgnoreCase) < 0) return false;
            if (DateFrom.HasValue && r.ReportDate < DateFrom.Value.Date) return false;
            if (DateTo.HasValue && r.ReportDate > DateTo.Value.Date) return false;
            return true;
        }

        private static bool Same(string wanted, string actual)
        {
            return string.IsNullOrWhiteSpace(wanted) ||
                   string.Equals(wanted.Trim(), actual, StringComparison.OrdinalIgnoreCase);
        }
    }

    /// <summary>Numbers shown on the four dashboard cards.</summary>
    public class DashboardCounts
    {
        public int Total { get; set; }
        public int Open { get; set; }
        public int Matched { get; set; }
        public int Returned { get; set; }
    }
}
