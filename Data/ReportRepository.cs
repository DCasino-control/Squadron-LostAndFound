using LostAndFound.Models;
using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;

namespace LostAndFound.Data
{
    /// <summary>
    /// The only class the forms use to read and save reports, matches and claims.
    /// Rules (required fields, allowed statuses, ...) live in the Models; this class only
    /// moves their data in and out of SQL Server.
    /// </summary>
    public class ReportRepository
    {
        private static readonly ReportRepository _instance = new ReportRepository();
        public static ReportRepository Instance { get { return _instance; } }

        private const string ReportColumns =
            "ReportID, ReportType, ItemName, Category, Description, ReportDate, Location, " +
            "ReporterContact, StorageLocation, Status, ReportedBy, MatchedReportID";

        private ReportRepository() { }

        // =================================================================
        // REPORTS
        // =================================================================
        public void AddLostReport(LostItemReport report)
        {
            if (report == null) throw new BusinessRuleException("There is no lost item report to save.");
            report.RecordLostItem();
            Insert(report, report.ReporterContact, null);
        }

        public void AddFoundReport(FoundItemReport report)
        {
            if (report == null) throw new BusinessRuleException("There is no found item report to save.");
            report.RecordFoundItem();
            Insert(report, null, report.StorageLocation);
        }

        private static void Insert(ItemReport report, string reporterContact, string storageLocation)
        {
            using (MySqlConnection connection = Database.Open())
            using (MySqlCommand command = Database.Command(connection, null,
                "INSERT INTO itemreports (ReportType, ItemName, Category, Description, ReportDate, Location, " +
                "                         ReporterContact, StorageLocation, Status, ReportedBy) " +
                "VALUES (@type, @name, @category, @description, @date, @location, " +
                "        @contact, @storage, @status, @reportedBy)",
                Database.Param("@type", report.ReportType),
                Database.Param("@name", report.ItemName),
                Database.Param("@category", report.Category),
                Database.Param("@description", report.Description),
                Database.Param("@date", report.ReportDate),
                Database.Param("@location", report.Location),
                Database.Param("@contact", reporterContact),
                Database.Param("@storage", storageLocation),
                Database.Param("@status", report.Status),
                Database.Param("@reportedBy", report.ReportedBy)))
            {
                command.ExecuteNonQuery();
                report.AssignId((int)command.LastInsertedId);
            }
        }

        /// <summary>All reports, newest first.</summary>
        public List<ItemReport> GetAll()
        {
            return ReadReports("SELECT " + ReportColumns + " FROM itemreports ORDER BY ReportID DESC");
        }

        /// <summary>Reports that pass the filter, newest first.</summary>
        public List<ItemReport> Search(ReportFilter filter)
        {
            if (filter == null) return GetAll();
            return GetAll().Where(r => filter.Matches(r)).ToList();   // the list is small, so filter in C#
        }

        public DashboardCounts GetCounts()
        {
            using (MySqlConnection connection = Database.Open())
            using (MySqlCommand command = Database.Command(connection, null,
                "SELECT COUNT(*), " +
                "       IFNULL(SUM(CASE WHEN Status IN ('Lost', 'Found') THEN 1 ELSE 0 END), 0), " +
                "       IFNULL(SUM(CASE WHEN Status = 'Matched'  THEN 1 ELSE 0 END), 0), " +
                "       IFNULL(SUM(CASE WHEN Status = 'Returned' THEN 1 ELSE 0 END), 0) " +
                "FROM itemreports"))
            using (MySqlDataReader r = command.ExecuteReader())
            {
                r.Read();
                DashboardCounts counts = new DashboardCounts();
                counts.Total = Convert.ToInt32(r.GetValue(0));
                counts.Open = Convert.ToInt32(r.GetValue(1));
                counts.Matched = Convert.ToInt32(r.GetValue(2));
                counts.Returned = Convert.ToInt32(r.GetValue(3));
                return counts;
            }
        }

        // =================================================================
        // MATCHING
        // =================================================================
        /// <summary>Pending suggestions for open lost/found pairs, best score first.</summary>
        public List<PotentialMatch> GetPendingMatches()
        {
            List<ItemReport> reports = GetAll();
            SaveNewSuggestions(reports);

            Dictionary<int, ItemReport> byId = reports.ToDictionary(r => r.ReportID);
            List<PotentialMatch> pending = new List<PotentialMatch>();

            using (MySqlConnection connection = Database.Open())
            using (MySqlCommand command = Database.Command(connection, null,
                "SELECT MatchID, LostReportID, FoundReportID, ReviewStatus, ReviewedDate " +
                "FROM potentialmatches WHERE ReviewStatus = 'Pending'"))
            using (MySqlDataReader r = command.ExecuteReader())
            {
                while (r.Read())
                {
                    ItemReport lost, found;
                    if (!byId.TryGetValue(r.GetInt32(1), out lost) || !byId.TryGetValue(r.GetInt32(2), out found))
                        continue;
                    if (!lost.IsOpen || !found.IsOpen) continue;      // one side is already matched or returned

                    PotentialMatch match = new PotentialMatch((LostItemReport)lost, (FoundItemReport)found);
                    match.Restore(r.GetInt32(0), r.GetString(3), r.IsDBNull(4) ? (DateTime?)null : r.GetDateTime(4));
                    pending.Add(match);
                }
            }

            return pending.OrderByDescending(m => m.Score).ToList();
        }

        // Scores every open lost/found pair that has not been suggested before and saves the likely ones.
        private static void SaveNewSuggestions(List<ItemReport> reports)
        {
            using (MySqlConnection connection = Database.Open())
            {
                HashSet<string> known = new HashSet<string>();
                using (MySqlCommand command = Database.Command(connection, null,
                    "SELECT LostReportID, FoundReportID FROM potentialmatches"))
                using (MySqlDataReader r = command.ExecuteReader())
                {
                    while (r.Read()) known.Add(r.GetInt32(0) + "-" + r.GetInt32(1));
                }

                foreach (LostItemReport lost in reports.OfType<LostItemReport>().Where(x => x.IsOpen))
                {
                    foreach (FoundItemReport found in reports.OfType<FoundItemReport>().Where(x => x.IsOpen))
                    {
                        if (known.Contains(lost.ReportID + "-" + found.ReportID)) continue;

                        PotentialMatch candidate = new PotentialMatch(lost, found);
                        if (!candidate.IsLikely) continue;

                        using (MySqlCommand insert = Database.Command(connection, null,
                            "INSERT INTO potentialmatches (LostReportID, FoundReportID, Score) VALUES (@lost, @found, @score)",
                            Database.Param("@lost", lost.ReportID),
                            Database.Param("@found", found.ReportID),
                            Database.Param("@score", candidate.Score)))
                        {
                            insert.ExecuteNonQuery();
                        }
                    }
                }
            }
        }

        /// <summary>Confirm links both reports (status Matched); reject just closes the suggestion.</summary>
        public void ReviewMatch(PotentialMatch match, bool confirm)
        {
            if (match == null) throw new BusinessRuleException("Please select a suggested match first.");

            match.Review(confirm);          // the model checks the rules and updates the objects

            using (MySqlConnection connection = Database.Open())
            using (MySqlTransaction transaction = connection.BeginTransaction())
            {
                if (confirm)
                {
                    SaveReportState(connection, transaction, match.LostReport);
                    SaveReportState(connection, transaction, match.FoundReport);
                }

                using (MySqlCommand command = Database.Command(connection, transaction,
                    "UPDATE potentialmatches SET ReviewStatus = @status, ReviewedDate = @date WHERE MatchID = @id",
                    Database.Param("@status", match.ReviewStatus),
                    Database.Param("@date", match.ReviewedDate),
                    Database.Param("@id", match.MatchID)))
                {
                    command.ExecuteNonQuery();
                }

                transaction.Commit();       // both reports and the match are saved together, or not at all
            }
        }

        // =================================================================
        // CLAIMS
        // =================================================================
        /// <summary>Found items that can still be handed back (Found or Matched), oldest first.</summary>
        public List<FoundItemReport> GetClaimableItems()
        {
            return ReadReports("SELECT " + ReportColumns + " FROM itemreports " +
                               "WHERE ReportType = 'Found' AND Status IN ('Found', 'Matched') ORDER BY ReportID")
                   .OfType<FoundItemReport>().ToList();
        }

        /// <summary>Hands a verified claim's item back and closes the matching lost report too.</summary>
        public void CompleteReturn(Claim claim)
        {
            if (claim == null) throw new BusinessRuleException("Please select the found item being claimed.");

            claim.CompleteReturn();         // the model checks the rules and marks the found item Returned

            ItemReport lost = null;
            if (claim.FoundReport.MatchedReportID > 0)
            {
                lost = ReadReports("SELECT " + ReportColumns + " FROM itemreports WHERE ReportID = " +
                                   claim.FoundReport.MatchedReportID).FirstOrDefault();
                if (lost != null) lost.UpdateStatus(ReportStatus.Returned);
            }

            using (MySqlConnection connection = Database.Open())
            using (MySqlTransaction transaction = connection.BeginTransaction())
            {
                SaveReportState(connection, transaction, claim.FoundReport);
                if (lost != null) SaveReportState(connection, transaction, lost);

                using (MySqlCommand command = Database.Command(connection, transaction,
                    "INSERT INTO claims (FoundReportID, ClaimantName, ClaimantIdNumber, ClaimDate, " +
                    "                    VerificationStatus, VerificationNotes, ReturnDate) " +
                    "VALUES (@found, @name, @idNumber, @claimDate, @status, @notes, @returnDate)",
                    Database.Param("@found", claim.FoundReportID),
                    Database.Param("@name", claim.ClaimantName),
                    Database.Param("@idNumber", claim.ClaimantIdNumber),
                    Database.Param("@claimDate", claim.ClaimDate),
                    Database.Param("@status", claim.VerificationStatus),
                    Database.Param("@notes", claim.VerificationNotes),
                    Database.Param("@returnDate", claim.ReturnDate)))
                {
                    command.ExecuteNonQuery();
                    claim.AssignId((int)command.LastInsertedId);
                }

                transaction.Commit();
            }
        }

        // =================================================================
        // SHARED HELPERS
        // =================================================================
        private static void SaveReportState(MySqlConnection connection, MySqlTransaction transaction, ItemReport report)
        {
            using (MySqlCommand command = Database.Command(connection, transaction,
                "UPDATE itemreports SET Status = @status, MatchedReportID = @matched WHERE ReportID = @id",
                Database.Param("@status", report.Status),
                Database.Param("@matched", report.MatchedReportID == 0 ? (int?)null : report.MatchedReportID),
                Database.Param("@id", report.ReportID)))
            {
                command.ExecuteNonQuery();
            }
        }

        private static List<ItemReport> ReadReports(string sql)
        {
            List<ItemReport> reports = new List<ItemReport>();

            using (MySqlConnection connection = Database.Open())
            using (MySqlCommand command = Database.Command(connection, null, sql))
            using (MySqlDataReader r = command.ExecuteReader())
            {
                while (r.Read())
                    reports.Add(ReadReport(r));
            }

            return reports;
        }

        // Builds a LostItemReport or FoundItemReport from one row of ItemReports.
        private static ItemReport ReadReport(MySqlDataReader r)
        {
            string name = (string)r["ItemName"];
            string category = (string)r["Category"];
            string description = (string)r["Description"];
            DateTime date = (DateTime)r["ReportDate"];
            string location = (string)r["Location"];

            ItemReport report;
            if ((string)r["ReportType"] == ReportTypes.Lost)
                report = new LostItemReport(name, category, description, date, location, (string)r["ReporterContact"]);
            else
                report = new FoundItemReport(name, category, description, date, location, (string)r["StorageLocation"]);

            report.Restore(Convert.ToInt32(r["ReportID"]), (string)r["Status"],
                           r["MatchedReportID"] is DBNull ? 0 : Convert.ToInt32(r["MatchedReportID"]),
                           r["ReportedBy"] as string);
            return report;
        }

        // =================================================================
        // SAMPLE DATA
        // =================================================================
        /// <summary>Adds a few sample reports when the table is empty. Remove the call in Program.cs for a clean start.</summary>
        public void SeedSampleData()
        {
            if (GetCounts().Total > 0) return;

            Lost("Blue Water Bottle", "Water Bottles / Containers", -3, "Library", "0917 123 4567",
                 "Blue steel bottle with a white sticker on the side.");
            Found("Blue Tumbler Water Bottle", "Water Bottles / Containers", -2, "Library 2nd Floor", "Guard House",
                  "Blue bottle found on a reading table.");
            Found("Scientific Calculator", "Electronics", -1, "Room 204", "Guard House",
                  "Casio calculator with initials J.R. at the back.");
            Lost("Black Umbrella", "Personal Belongings", 0, "Main Gate", "0928 555 0101",
                 "Large black umbrella with a wooden handle.");
        }

        private void Lost(string name, string category, int daysAgo, string place, string contact, string description)
        {
            LostItemReport r = new LostItemReport(name, category, description, DateTime.Today.AddDays(daysAgo), place, contact);
            r.ReportedBy = "Maria Santos";
            AddLostReport(r);
        }

        private void Found(string name, string category, int daysAgo, string place, string storage, string description)
        {
            FoundItemReport r = new FoundItemReport(name, category, description, DateTime.Today.AddDays(daysAgo), place, storage);
            r.ReportedBy = "Guard";
            AddFoundReport(r);
        }
    }
}
