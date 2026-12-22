/* =====================================================================
   lostfounddb  -  MySQL database for the Campus Lost and Found System
   Works on MySQL 8 and on XAMPP (MariaDB). Open it in SQLyog to browse.

   You do NOT have to run this by hand: the app runs it automatically
   the first time it starts. You can also run it yourself in SQLyog
   (File > Open SQL Script, then press F9). It is safe to run again -
   it only creates what is missing.

   TABLES (4)
     users             people who can sign in
     itemreports       every lost report and every found report
     potentialmatches  suggested lost <-> found pairs, reviewed by an admin
     claims            someone claiming (and getting back) a found item

   RELATIONSHIPS
     itemreports.MatchedReportID    -> itemreports.ReportID   (confirmed pair)
     potentialmatches.LostReportID  -> itemreports.ReportID
     potentialmatches.FoundReportID -> itemreports.ReportID
     claims.FoundReportID           -> itemreports.ReportID
   ===================================================================== */

CREATE DATABASE IF NOT EXISTS lostfounddb CHARACTER SET utf8mb4 COLLATE utf8mb4_general_ci;

USE lostfounddb;

/* ---------- 1. users ------------------------------------------------- */
CREATE TABLE IF NOT EXISTS users
(
    UserID        INT           NOT NULL AUTO_INCREMENT,
    IdNumber      VARCHAR(30)   NOT NULL,          -- student / employee ID used to log in
    PasswordHash  VARCHAR(200)  NOT NULL,          -- never the plain password
    FullName      VARCHAR(100)  NOT NULL,
    Role          VARCHAR(20)   NOT NULL,
    CourseOrDept  VARCHAR(100)  NOT NULL,          -- course, department or post location
    Contact       VARCHAR(30)   NOT NULL,
    Email         VARCHAR(100)  NOT NULL,
    CreatedAt     DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP,

    PRIMARY KEY (UserID),
    CONSTRAINT UQ_users_IdNumber UNIQUE (IdNumber),
    CONSTRAINT CK_users_Role     CHECK (Role IN ('Student', 'Professor', 'Guard'))
);

/* ---------- 2. itemreports ------------------------------------------- */
/* One table for both kinds of report. ReportType says which kind it is:
     Lost  -> Location = last seen place,    ReporterContact filled,  StorageLocation empty
     Found -> Location = place it was found, StorageLocation filled,  ReporterContact empty */
CREATE TABLE IF NOT EXISTS itemreports
(
    ReportID         INT           NOT NULL AUTO_INCREMENT,
    ReportType       VARCHAR(10)   NOT NULL,
    ItemName         VARCHAR(100)  NOT NULL,
    Category         VARCHAR(50)   NOT NULL,
    Description      VARCHAR(500)  NOT NULL,
    ReportDate       DATE          NOT NULL,       -- date lost / date found
    Location         VARCHAR(150)  NOT NULL,
    ReporterContact  VARCHAR(100)  NULL,           -- Lost reports only
    StorageLocation  VARCHAR(150)  NULL,           -- Found reports only
    Status           VARCHAR(10)   NOT NULL,
    ReportedBy       VARCHAR(100)  NULL,           -- name of the user who filed it
    MatchedReportID  INT           NULL,           -- the paired report after a match is confirmed
    CreatedAt        DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP,

    PRIMARY KEY (ReportID),
    CONSTRAINT FK_itemreports_Matched FOREIGN KEY (MatchedReportID) REFERENCES itemreports (ReportID),
    CONSTRAINT CK_itemreports_Type   CHECK (ReportType IN ('Lost', 'Found')),
    CONSTRAINT CK_itemreports_Status CHECK (
           (ReportType = 'Lost'  AND Status IN ('Lost',  'Matched', 'Returned'))
        OR (ReportType = 'Found' AND Status IN ('Found', 'Matched', 'Returned'))),
    CONSTRAINT CK_itemreports_Details CHECK (
           (ReportType = 'Lost'  AND ReporterContact IS NOT NULL AND StorageLocation IS NULL)
        OR (ReportType = 'Found' AND StorageLocation  IS NOT NULL AND ReporterContact IS NULL))
);

/* ---------- 3. potentialmatches -------------------------------------- */
CREATE TABLE IF NOT EXISTS potentialmatches
(
    MatchID       INT           NOT NULL AUTO_INCREMENT,
    LostReportID  INT           NOT NULL,
    FoundReportID INT           NOT NULL,
    Score         INT           NOT NULL,          -- 0 to 100, higher = more alike
    ReviewStatus  VARCHAR(10)   NOT NULL DEFAULT 'Pending',
    ReviewedDate  DATETIME      NULL,
    CreatedAt     DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP,

    PRIMARY KEY (MatchID),
    CONSTRAINT FK_potentialmatches_Lost  FOREIGN KEY (LostReportID)  REFERENCES itemreports (ReportID),
    CONSTRAINT FK_potentialmatches_Found FOREIGN KEY (FoundReportID) REFERENCES itemreports (ReportID),
    CONSTRAINT UQ_potentialmatches_Pair  UNIQUE (LostReportID, FoundReportID),   -- a pair is suggested only once
    CONSTRAINT CK_potentialmatches_Score  CHECK (Score BETWEEN 0 AND 100),
    CONSTRAINT CK_potentialmatches_Status CHECK (ReviewStatus IN ('Pending', 'Confirmed', 'Rejected'))
);

/* ---------- 4. claims ------------------------------------------------- */
CREATE TABLE IF NOT EXISTS claims
(
    ClaimID            INT           NOT NULL AUTO_INCREMENT,
    FoundReportID      INT           NOT NULL,
    ClaimantName       VARCHAR(100)  NOT NULL,
    ClaimantIdNumber   VARCHAR(50)   NOT NULL,
    ClaimDate          DATETIME      NOT NULL,
    VerificationStatus VARCHAR(10)   NOT NULL,
    VerificationNotes  VARCHAR(500)  NOT NULL,     -- how the owner proved it is theirs
    ReturnDate         DATETIME      NULL,         -- filled when the item is handed back

    PRIMARY KEY (ClaimID),
    CONSTRAINT FK_claims_Found  FOREIGN KEY (FoundReportID) REFERENCES itemreports (ReportID),
    CONSTRAINT CK_claims_Status CHECK (VerificationStatus IN ('Pending', 'Verified', 'Rejected'))
);
