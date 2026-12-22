using System;

namespace LostAndFound.Models
{
    /// <summary>
    /// A suggested pairing of one lost report and one found report. It is only a suggestion until
    /// the administrator reviews it (Pending -> Confirmed or Rejected).
    /// </summary>
    public class PotentialMatch
    {
        /// <summary>Pairs scoring below this are not suggested.</summary>
        public const int MinimumScore = 50;

        private int _matchID;
        private string _reviewStatus = MatchReviewStatuses.Pending;
        private DateTime? _reviewedDate;

        public PotentialMatch(LostItemReport lostReport, FoundItemReport foundReport)
        {
            if (lostReport == null || foundReport == null)
                throw new BusinessRuleException("A match needs both a lost report and a found report.");

            LostReport = lostReport;
            FoundReport = foundReport;
            Score = CalculateScore(lostReport, foundReport);
        }

        public int MatchID { get { return _matchID; } }
        public LostItemReport LostReport { get; private set; }
        public FoundItemReport FoundReport { get; private set; }
        public int Score { get; private set; }
        public string ReviewStatus { get { return _reviewStatus; } }
        public DateTime? ReviewedDate { get { return _reviewedDate; } }

        public bool IsPending { get { return _reviewStatus == MatchReviewStatuses.Pending; } }
        public bool IsLikely { get { return Score >= MinimumScore; } }

        /// <summary>Confirm links both reports (status Matched); reject just closes the suggestion.</summary>
        public void Review(bool confirm)
        {
            if (!IsPending)
                throw new BusinessRuleException("This match has already been reviewed.");

            if (confirm)
            {
                if (!LostReport.IsOpen || !FoundReport.IsOpen)
                    throw new BusinessRuleException("One of these reports is no longer open, so the match cannot be confirmed.");

                LostReport.UpdateStatus(ReportStatus.Matched);
                FoundReport.UpdateStatus(ReportStatus.Matched);
                LostReport.LinkTo(FoundReport.ReportID);
                FoundReport.LinkTo(LostReport.ReportID);
            }

            _reviewStatus = confirm ? MatchReviewStatuses.Confirmed : MatchReviewStatuses.Rejected;
            _reviewedDate = DateTime.Now;
        }

        /// <summary>0-100: same category 40, shared word in the name 40, shared word in the place 10, dates within a week 10.</summary>
        public static int CalculateScore(LostItemReport lost, FoundItemReport found)
        {
            int score = 0;
            if (string.Equals(lost.Category, found.Category, StringComparison.OrdinalIgnoreCase)) score += 40;
            if (SharesWord(lost.ItemName, found.ItemName)) score += 40;
            if (SharesWord(lost.Location, found.Location)) score += 10;
            if (Math.Abs((lost.ReportDate - found.ReportDate).TotalDays) <= 7) score += 10;
            return score;
        }

        private static bool SharesWord(string a, string b)
        {
            char[] separators = { ' ', ',', '.', '-', '/', '(', ')' };
            string[] first = a.ToLower().Split(separators, StringSplitOptions.RemoveEmptyEntries);
            string[] second = b.ToLower().Split(separators, StringSplitOptions.RemoveEmptyEntries);

            foreach (string x in first)
            {
                if (x.Length < 3) continue;
                foreach (string y in second)
                    if (x == y) return true;
            }
            return false;
        }

        internal void AssignId(int matchId) { _matchID = matchId; }

        internal void Restore(int matchId, string reviewStatus, DateTime? reviewedDate)
        {
            _matchID = matchId;
            _reviewStatus = reviewStatus;
            _reviewedDate = reviewedDate;
        }
    }
}
