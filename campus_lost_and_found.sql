-- =====================================================================
-- Campus Lost and Found System (UM Tagum College)
-- Database script for MariaDB / MySQL
-- Built from the lf-backend models: User (Student/Professor/Guard),
-- Item (LostItem/FoundItem), Claim, and the demo seed data.
-- Demo password for every seeded account: "password"
-- (stored as scrypt "salt:hash", same format as src/utils/password.js)
-- =====================================================================

DROP DATABASE IF EXISTS lost_and_found;
CREATE DATABASE lost_and_found
  CHARACTER SET utf8mb4
  COLLATE utf8mb4_unicode_ci;
USE lost_and_found;

-- ---------------------------------------------------------------------
-- Lookup: item categories (constants.js CATEGORIES)
-- ---------------------------------------------------------------------
CREATE TABLE categories (
  category_name VARCHAR(30) PRIMARY KEY
) ENGINE=INNODB;

INSERT INTO categories (category_name) VALUES
  ('Umbrella'), ('Towel'), ('Bag'), ('Phone'),
  ('ID / Wallet'), ('Clothing'), ('Other');

-- ---------------------------------------------------------------------
-- Users (one table for Student / Professor / Guard)
--   login_id : Student ID for students, Employee ID for professors/guards
--   extra    : Course (Student), Department (Professor), Post location (Guard)
-- ---------------------------------------------------------------------
CREATE TABLE users (
  user_id         VARCHAR(10)  PRIMARY KEY,                 -- U-001
  ROLE            ENUM('Student','Professor','Guard') NOT NULL,
  login_id        VARCHAR(30)  NOT NULL,
  NAME            VARCHAR(100) NOT NULL,
  extra           VARCHAR(100) NULL,
  contact_number  VARCHAR(30)  NOT NULL,
  email           VARCHAR(100) NOT NULL,
  password_hash   VARCHAR(200) NOT NULL,
  created_at      TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
  UNIQUE KEY uq_users_login (ROLE, login_id)
) ENGINE=INNODB;

-- ---------------------------------------------------------------------
-- Items (LostItem and FoundItem in one table, split by item_type)
--   Lost  rows use date_lost
--   Found rows use date_found and stored_at
-- ---------------------------------------------------------------------
CREATE TABLE items (
  item_id      VARCHAR(10)  PRIMARY KEY,                    -- L-001 / F-001
  item_type    ENUM('lost','found') NOT NULL,
  DESCRIPTION  VARCHAR(255) NOT NULL,
  category     VARCHAR(30)  NOT NULL,
  location     VARCHAR(150) NOT NULL,
  date_lost    DATE         NULL,
  date_found   DATE         NULL,
  stored_at    VARCHAR(150) NULL,
  STATUS       ENUM('Open','Matched','Claimed') NOT NULL DEFAULT 'Open',
  posted_by    VARCHAR(10)  NOT NULL,
  photo        MEDIUMTEXT   NULL,                           -- data URL (max about 1 MB)
  created_at   TIMESTAMP    NOT NULL DEFAULT CURRENT_TIMESTAMP,
  CONSTRAINT fk_items_category FOREIGN KEY (category)  REFERENCES categories(category_name),
  CONSTRAINT fk_items_user     FOREIGN KEY (posted_by) REFERENCES users(user_id),
  CONSTRAINT chk_items_dates CHECK (
    (item_type = 'lost'  AND date_lost  IS NOT NULL AND date_found IS NULL AND stored_at IS NULL) OR
    (item_type = 'found' AND date_found IS NOT NULL AND date_lost  IS NULL AND stored_at IS NOT NULL)
  ),
  INDEX idx_items_type_status (item_type, STATUS),
  INDEX idx_items_posted_by (posted_by)
) ENGINE=INNODB;

-- ---------------------------------------------------------------------
-- Claims (owner links a lost report to a found item)
--   claimant_id = the owner (poster of the lost item)
-- ---------------------------------------------------------------------
CREATE TABLE claims (
  claim_id       VARCHAR(10) PRIMARY KEY,                   -- C-001
  claim_date     DATE        NOT NULL,
  claim_status   ENUM('Pending','Approved','Rejected') NOT NULL DEFAULT 'Pending',
  lost_item_id   VARCHAR(10) NOT NULL,
  found_item_id  VARCHAR(10) NOT NULL,
  claimant_id    VARCHAR(10) NOT NULL,
  CONSTRAINT fk_claims_lost     FOREIGN KEY (lost_item_id)  REFERENCES items(item_id),
  CONSTRAINT fk_claims_found    FOREIGN KEY (found_item_id) REFERENCES items(item_id),
  CONSTRAINT fk_claims_claimant FOREIGN KEY (claimant_id)   REFERENCES users(user_id),
  INDEX idx_claims_status (claim_status),
  INDEX idx_claims_found (found_item_id)
) ENGINE=INNODB;

-- ---------------------------------------------------------------------
-- Optional: ID counters (the backend's seq: U, L, F, C -> U-005, L-004 ...)
-- ---------------------------------------------------------------------
CREATE TABLE id_sequences (
  prefix  CHAR(1) PRIMARY KEY,
  last_no INT NOT NULL
) ENGINE=INNODB;

INSERT INTO id_sequences (prefix, last_no) VALUES ('U',4), ('L',3), ('F',3), ('C',1);

-- =====================================================================
-- Seed data (same as the prototype / backend seed.js)
-- =====================================================================
INSERT INTO users (user_id, ROLE, login_id, NAME, extra, contact_number, email, password_hash) VALUES
  ('U-001','Student',  '2022-01457','Maria Santos',       'BSCS',        '0917 000 0001','maria@example.com',  '66ff541db51a4ca783be2777c85d04ce:3fa7770c3a8cb30ba53a0ff99a33ac6809629d30e5a5f048c7533a2d394941a5'),
  ('U-002','Professor','E-1001',    'Prof. Daniel Reyes', 'Engineering', '0917 000 0002','daniel@example.com', 'eaf3116190cdd12f78fdeac665820d2c:217d77eb9e77019b72ebfd7f2d3d2a50cd14cbc75905ffe978081fdb97a64d67'),
  ('U-003','Guard',    'E-2001',    'Ramon Dela Cruz',    'Main gate',   '0917 000 0003','ramon@example.com',  '7c6cadefd1c33ce8c65a085002d782c7:504d66453e715286585a161224f9dd9a0db1e26020311e08640d9ca6004bd181'),
  ('U-004','Student',  '2022-02001','Ana Villanueva',     'BSIT',        '0917 000 0004','ana@example.com',    '13717b9531c3fba1b9831e9ff29ffeaf:f29be03a9a8f4f49fec20eb5f3f09f5eb45462c6e222b25e75725b9e05e9f8cf');

INSERT INTO items (item_id, item_type, DESCRIPTION, category, location, date_lost, date_found, stored_at, STATUS, posted_by) VALUES
  ('L-001','lost', 'Black umbrella with a wooden handle','Umbrella','Engineering Building','2026-11-16',NULL,        NULL,                    'Open',   'U-001'),
  ('F-001','found','Black folding umbrella, wooden handle','Umbrella','Engineering lobby',   NULL,        '2026-11-17','Guard house, main gate','Open',   'U-003'),
  ('L-002','lost', 'Gray backpack with cat keychain',     'Bag',     'Cafeteria',           '2026-11-14',NULL,        NULL,                    'Claimed','U-004'),
  ('F-002','found','Gray backpack, cat keychain',         'Bag',     'Cafeteria',           NULL,        '2026-11-15','Guard house, main gate','Claimed','U-003'),
  ('L-003','lost', 'Maroon towel with stripes',           'Towel',   'Gymnasium',           '2026-11-18',NULL,        NULL,                    'Open',   'U-001'),
  ('F-003','found','Red towel with stripes',              'Towel',   'Gymnasium bleachers', NULL,        '2026-11-19','Gym office',            'Open',   'U-002');

INSERT INTO claims (claim_id, claim_date, claim_status, lost_item_id, found_item_id, claimant_id) VALUES
  ('C-001','2026-11-16','Approved','L-002','F-002','U-004');

-- =====================================================================
-- Handy views / sample queries
-- =====================================================================

-- Dashboard stats (Total / Open / Matched / Claimed)
CREATE VIEW v_stats AS
SELECT COUNT(*)                         AS total,
       SUM(STATUS = 'Open')             AS open_items,
       SUM(STATUS = 'Matched')          AS matched,
       SUM(STATUS = 'Claimed')          AS claimed
FROM items;

-- Claims with item and people details
CREATE VIEW v_claims AS
SELECT c.claim_id, c.claim_date, c.claim_status,
       c.lost_item_id,  l.description AS lost_description,
       c.found_item_id, f.description AS found_description,
       o.name AS owner_name, fu.name AS finder_name
FROM claims c
JOIN items l  ON l.item_id  = c.lost_item_id
JOIN items f  ON f.item_id  = c.found_item_id
JOIN users o  ON o.user_id  = c.claimant_id
JOIN users fu ON fu.user_id = f.posted_by;

-- Example: search found items by keyword / category / location
-- SELECT * FROM items
-- WHERE item_type = 'found'
--   AND (description LIKE '%umbrella%' OR category LIKE '%umbrella%')
--   AND location LIKE '%engineering%';

-- Example: contact card for "Contact finder"
-- SELECT name, role, contact_number, email FROM users WHERE user_id = 'U-003';
