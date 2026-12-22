using System;

namespace LostAndFound.Models
{
    /// <summary>
    /// Someone claiming a found item. Flow: create the claim -> Verify() the owner ->
    /// CompleteReturn() hands the item back. An unverified claim can never return an item.
    /// </summary>
    public class Claim
    {
        private int _claimID;
        private string _claimantName;
        private string _claimantIdNumber;
        private string _verificationStatus = VerificationStatuses.Pending;
        private string _verificationNotes;
        private DateTime? _returnDate;

        public Claim(FoundItemReport foundReport, string claimantName, string claimantIdNumber, DateTime claimDate)
        {
            if (foundReport == null || foundReport.ReportID <= 0)
                throw new BusinessRuleException("Please select the found item being claimed.");

            FoundReport = foundReport;
            ClaimantName = claimantName;
            ClaimantIdNumber = claimantIdNumber;
            ClaimDate = claimDate;
        }

        public int ClaimID { get { return _claimID; } }
        public FoundItemReport FoundReport { get; private set; }
        public int FoundReportID { get { return FoundReport.ReportID; } }
        public DateTime ClaimDate { get; private set; }
        public string VerificationStatus { get { return _verificationStatus; } }
        public string VerificationNotes { get { return _verificationNotes; } }
        public DateTime? ReturnDate { get { return _returnDate; } }

        public string ClaimantName
        {
            get { return _claimantName; }
            set { _claimantName = Validation.Text(value, "Claimant name", 100); }
        }

        public string ClaimantIdNumber
        {
            get { return _claimantIdNumber; }
            set { _claimantIdNumber = Validation.Text(value, "Claimant ID number", 50); }
        }

        /// <summary>Records that the claimant proved ownership. The notes say how.</summary>
        public void Verify(string notes)
        {
            _verificationNotes = Validation.Text(notes, "Verification notes", 500);
            _verificationStatus = VerificationStatuses.Verified;
        }

        public void Reject(string notes)
        {
            _verificationNotes = Validation.Text(notes, "Verification notes", 500);
            _verificationStatus = VerificationStatuses.Rejected;
        }

        /// <summary>Marks the found item as Returned. Only allowed after Verify().</summary>
        public void CompleteReturn()
        {
            if (_verificationStatus != VerificationStatuses.Verified)
                throw new BusinessRuleException("The claim must be verified before the item is returned.");
            if (_returnDate.HasValue || FoundReport.Status == ReportStatus.Returned)
                throw new BusinessRuleException("This item has already been returned.");

            FoundReport.UpdateStatus(ReportStatus.Returned);
            _returnDate = DateTime.Now;
        }

        internal void AssignId(int claimId) { _claimID = claimId; }
    }
}
