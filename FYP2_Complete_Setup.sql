-- =====================================================================================
-- FYP2 (DailyVisitor / SmartEntry) - COMPLETE DATABASE SETUP FOR MYSQL WORKBENCH
-- One script. Creates the FYP2 database, ALL 14 tables the backend code actually uses,
-- and seeds demo data. Safe to re-run: it DROPS and recreates everything.
--
-- How to run in MySQL Workbench:
--   File > Open SQL Script > pick this file > click the lightning bolt (Execute All)
-- =====================================================================================

DROP DATABASE IF EXISTS FYP2;
CREATE DATABASE FYP2 CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
USE FYP2;

SET FOREIGN_KEY_CHECKS = 0;

-- 1. USER ---------------------------------------------------------------------------
CREATE TABLE `User` (
  user_id             INT AUTO_INCREMENT PRIMARY KEY,
  user_name           VARCHAR(100) NOT NULL,
  user_email          VARCHAR(150) NOT NULL UNIQUE,
  user_password       VARCHAR(255) NOT NULL,
  gender              VARCHAR(10),
  contact_no          VARCHAR(20),
  role                ENUM('RESIDENT','PROVIDER') NOT NULL,
  alert_radius_meters INT NOT NULL DEFAULT 200,          -- used by /api/user/{id}/radius
  created_at          DATETIME DEFAULT CURRENT_TIMESTAMP
) ENGINE=InnoDB;

-- 2. SERVICE ------------------------------------------------------------------------
CREATE TABLE Service (
  service_id INT AUTO_INCREMENT PRIMARY KEY,
  service    VARCHAR(100) NOT NULL UNIQUE
) ENGINE=InnoDB;

-- 3. SERVICE PROVIDER ---------------------------------------------------------------
CREATE TABLE ServiceProvider (
  provider_id       INT AUTO_INCREMENT PRIMARY KEY,
  user_id           INT NOT NULL UNIQUE,
  service_radius_km INT NOT NULL,
  service_id        INT NOT NULL,
  CONSTRAINT fk_sp_user    FOREIGN KEY (user_id)    REFERENCES `User`(user_id) ON DELETE CASCADE,
  CONSTRAINT fk_sp_service FOREIGN KEY (service_id) REFERENCES Service(service_id) ON DELETE RESTRICT
) ENGINE=InnoDB;

-- 4. SHIFT --------------------------------------------------------------------------
CREATE TABLE Shift (
  shift_id    INT AUTO_INCREMENT PRIMARY KEY,
  provider_id INT NOT NULL,
  start_time  TIME NOT NULL,
  end_time    TIME NOT NULL,
  days        VARCHAR(100) NOT NULL,
  day         VARCHAR(100) GENERATED ALWAYS AS (days) VIRTUAL,   -- alias column read by provider search
  label       VARCHAR(100),
  CONSTRAINT fk_shift_provider FOREIGN KEY (provider_id) REFERENCES ServiceProvider(provider_id) ON DELETE CASCADE
) ENGINE=InnoDB;

-- 5. ADDRESS ------------------------------------------------------------------------
CREATE TABLE Address (
  address_id    INT AUTO_INCREMENT PRIMARY KEY,
  user_id       INT NOT NULL,
  latitude      DECIMAL(10,8) NOT NULL,
  longitude     DECIMAL(11,8) NOT NULL,
  country       VARCHAR(100),
  province      VARCHAR(100),
  city          VARCHAR(100),
  area          VARCHAR(255),
  address_line  VARCHAR(255) DEFAULT NULL,
  location_type VARCHAR(50),
  created_at    DATETIME DEFAULT CURRENT_TIMESTAMP,
  CONSTRAINT fk_addr_user FOREIGN KEY (user_id) REFERENCES `User`(user_id) ON DELETE CASCADE
) ENGINE=InnoDB;

-- 6. PRODUCT ------------------------------------------------------------------------
CREATE TABLE Product (
  product_id   INT AUTO_INCREMENT PRIMARY KEY,
  service_id   INT NOT NULL,
  product_name VARCHAR(100) NOT NULL,
  unit         VARCHAR(20) NOT NULL,
  language     VARCHAR(10) DEFAULT NULL,
  CONSTRAINT fk_product_service FOREIGN KEY (service_id) REFERENCES Service(service_id) ON DELETE CASCADE
) ENGINE=InnoDB;

-- 7. PROVIDER PRICE -----------------------------------------------------------------
CREATE TABLE ProviderPrice (
  price_id    INT AUTO_INCREMENT PRIMARY KEY,
  provider_id INT NOT NULL,
  product_id  INT NOT NULL,
  price       DECIMAL(10,2) NOT NULL,
  UNIQUE KEY uk_provider_product (provider_id, product_id),
  CONSTRAINT fk_price_provider FOREIGN KEY (provider_id) REFERENCES ServiceProvider(provider_id) ON DELETE CASCADE,
  CONSTRAINT fk_price_product  FOREIGN KEY (product_id)  REFERENCES Product(product_id) ON DELETE RESTRICT
) ENGINE=InnoDB;

-- 8. SERVICE REQUEST (missing from the original scripts) ----------------------------
CREATE TABLE ServiceRequest (
  request_id    INT AUTO_INCREMENT PRIMARY KEY,
  resident_id   INT NOT NULL,
  provider_id   INT NOT NULL,
  service_id    INT NOT NULL,
  start_date    DATE NOT NULL,
  address_id    INT DEFAULT NULL,
  selected_days VARCHAR(255) NOT NULL,
  from_time     TIME NOT NULL,
  to_time       TIME NOT NULL,
  status        VARCHAR(20) NOT NULL DEFAULT 'PENDING',     -- PENDING / ACCEPTED / REJECTED
  notes         VARCHAR(500) DEFAULT NULL,
  groups_json   LONGTEXT DEFAULT NULL,                      -- per-day-group details: days, time window, products + quantities
  created_at    DATETIME DEFAULT CURRENT_TIMESTAMP,
  CONSTRAINT fk_sr_resident FOREIGN KEY (resident_id) REFERENCES `User`(user_id) ON DELETE CASCADE,
  CONSTRAINT fk_sr_provider FOREIGN KEY (provider_id) REFERENCES ServiceProvider(provider_id) ON DELETE CASCADE,
  CONSTRAINT fk_sr_service  FOREIGN KEY (service_id)  REFERENCES Service(service_id) ON DELETE RESTRICT
) ENGINE=InnoDB;

-- 9. SUBSCRIPTION -------------------------------------------------------------------
CREATE TABLE Subscription (
  subscription_id INT AUTO_INCREMENT PRIMARY KEY,
  request_id      INT DEFAULT NULL,
  resident_id     INT NOT NULL,
  provider_id     INT NOT NULL,
  service_id      INT NOT NULL,
  address_id      INT DEFAULT NULL,
  start_date      DATE DEFAULT NULL,
  product_details VARCHAR(255) NOT NULL DEFAULT 'Daily Service',
  schedule        VARCHAR(100) NOT NULL DEFAULT 'Daily',
  visit_time      VARCHAR(20)  NOT NULL DEFAULT '07:00 AM',
  visit_end_time  VARCHAR(20)  NOT NULL DEFAULT '08:00 AM',
  daily_rate      DECIMAL(10,2) NOT NULL DEFAULT 200.00,
  groups_json     LONGTEXT DEFAULT NULL,                    -- copied from the accepted ServiceRequest (per-day details)
  status          ENUM('ACTIVE','PAUSED','COMPLETED') NOT NULL DEFAULT 'ACTIVE',
  cancellation_requested_at DATETIME DEFAULT NULL,
  created_at      DATETIME DEFAULT CURRENT_TIMESTAMP,
  CONSTRAINT fk_sub_resident FOREIGN KEY (resident_id) REFERENCES `User`(user_id) ON DELETE CASCADE,
  CONSTRAINT fk_sub_provider FOREIGN KEY (provider_id) REFERENCES ServiceProvider(provider_id) ON DELETE CASCADE,
  CONSTRAINT fk_sub_service  FOREIGN KEY (service_id)  REFERENCES Service(service_id) ON DELETE RESTRICT
) ENGINE=InnoDB;

-- 10. ATTENDANCE --------------------------------------------------------------------
-- visit_status also needs REQUESTED / COUNTER_OFFER (used by the adjustment workflow)
-- marked_by is written by request-adjustment / respond-adjustment
CREATE TABLE Attendance (
  attendance_id   INT AUTO_INCREMENT PRIMARY KEY,
  subscription_id INT NOT NULL,
  attendance_date DATE NOT NULL,
  status          ENUM('PRESENT','ABSENT','OUT_OF_STATION','PENDING') NOT NULL DEFAULT 'PENDING',
  visit_status    ENUM('UPCOMING','ARRIVED','APPROVED','COMPLETED','DECLINED','REQUESTED','COUNTER_OFFER') NOT NULL DEFAULT 'UPCOMING',
  is_skipped      TINYINT(1) NOT NULL DEFAULT 0,
  quantity        DECIMAL(10,2) DEFAULT NULL,
  notes           VARCHAR(255) DEFAULT NULL,
  marked_by       VARCHAR(20) DEFAULT NULL,
  updated_at      DATETIME DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
  UNIQUE KEY uk_sub_date (subscription_id, attendance_date),
  CONSTRAINT fk_att_sub FOREIGN KEY (subscription_id) REFERENCES Subscription(subscription_id) ON DELETE CASCADE
) ENGINE=InnoDB;

-- 11. ALTERNATE ---------------------------------------------------------------------
CREATE TABLE Alternate (
  alternate_id   INT AUTO_INCREMENT PRIMARY KEY,
  user_id        INT NOT NULL,
  user_role      ENUM('RESIDENT','PROVIDER') NOT NULL,
  name           VARCHAR(100) NOT NULL,
  phone          VARCHAR(20) NOT NULL,
  address        VARCHAR(255) DEFAULT NULL,
  location_note  VARCHAR(100) DEFAULT NULL,
  alternate_type ENUM('NEIGHBOUR','FAMILY','COLLEAGUE','BACKUP') NOT NULL DEFAULT 'NEIGHBOUR',
  status         ENUM('ACTIVE','PENDING') NOT NULL DEFAULT 'ACTIVE',
  created_at     DATETIME DEFAULT CURRENT_TIMESTAMP,
  CONSTRAINT fk_alt_user FOREIGN KEY (user_id) REFERENCES `User`(user_id) ON DELETE CASCADE
) ENGINE=InnoDB;

-- 12. OUT OF STATION ----------------------------------------------------------------
-- status needs CANCELLED (the DELETE endpoint sets it)
CREATE TABLE OutOfStation (
  oos_id       INT AUTO_INCREMENT PRIMARY KEY,
  user_id      INT NOT NULL,
  user_role    ENUM('RESIDENT','PROVIDER') NOT NULL,
  start_date   DATE NOT NULL,
  end_date     DATE NOT NULL,
  action       ENUM('PAUSE','ALTERNATE') NOT NULL DEFAULT 'PAUSE',
  alternate_id INT DEFAULT NULL,
  status       ENUM('ACTIVE','COMPLETED','CANCELLED') NOT NULL DEFAULT 'ACTIVE',
  created_at   DATETIME DEFAULT CURRENT_TIMESTAMP,
  CONSTRAINT fk_oos_user FOREIGN KEY (user_id) REFERENCES `User`(user_id) ON DELETE CASCADE,
  CONSTRAINT fk_oos_alt  FOREIGN KEY (alternate_id) REFERENCES Alternate(alternate_id) ON DELETE SET NULL
) ENGINE=InnoDB;



-- 12A. TRUSTED ALTERNATE INVITATIONS -----------------------------------------------
CREATE TABLE AlternateInvitation (
  invitation_id INT AUTO_INCREMENT PRIMARY KEY,
  requester_id INT NOT NULL,
  invitee_id INT NOT NULL,
  status ENUM('PENDING','ACCEPTED','REJECTED') NOT NULL DEFAULT 'PENDING',
  created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
  responded_at DATETIME NULL,
  UNIQUE KEY uq_alternate_invitation (requester_id, invitee_id),
  KEY ix_invitee_status (invitee_id, status),
  CONSTRAINT fk_inv_requester FOREIGN KEY (requester_id) REFERENCES `User`(user_id) ON DELETE CASCADE,
  CONSTRAINT fk_inv_invitee FOREIGN KEY (invitee_id) REFERENCES `User`(user_id) ON DELETE CASCADE
) ENGINE=InnoDB;

-- 12B. PER-SERVICE OUT-OF-STATION DECISIONS -----------------------------------------
CREATE TABLE OutOfStationDecision (
  decision_id INT AUTO_INCREMENT PRIMARY KEY,
  oos_id INT NOT NULL,
  subscription_id INT NOT NULL,
  service_date DATE NOT NULL,
  action ENUM('SKIP','ALTERNATE') NOT NULL,
  alternate_id INT NULL,
  notes VARCHAR(255) NULL,
  created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
  UNIQUE KEY uq_oos_subscription_date (oos_id, subscription_id, service_date),
  CONSTRAINT fk_oos_decision_oos FOREIGN KEY (oos_id) REFERENCES OutOfStation(oos_id) ON DELETE CASCADE,
  CONSTRAINT fk_oos_decision_subscription FOREIGN KEY (subscription_id) REFERENCES Subscription(subscription_id) ON DELETE CASCADE,
  CONSTRAINT fk_oos_decision_alternate FOREIGN KEY (alternate_id) REFERENCES Alternate(alternate_id) ON DELETE SET NULL
) ENGINE=InnoDB;

-- 13. PAYMENT -----------------------------------------------------------------------
-- UNIQUE(subscription_id, billing_month) is required for ON DUPLICATE KEY UPDATE to work
CREATE TABLE Payment (
  payment_id            INT AUTO_INCREMENT PRIMARY KEY,
  subscription_id       INT NOT NULL,
  billing_month         VARCHAR(7) NOT NULL,
  present_days          INT NOT NULL DEFAULT 0,
  daily_rate            DECIMAL(10,2) NOT NULL DEFAULT 200.00,
  total_amount          DECIMAL(10,2) NOT NULL DEFAULT 0.00,
  status                ENUM('PAID','PENDING','OVERDUE') NOT NULL DEFAULT 'PENDING',
  payment_method        ENUM('CASH','ONLINE') DEFAULT 'CASH',
  payment_date          DATE DEFAULT NULL,
  confirmed_by_provider TINYINT(1) NOT NULL DEFAULT 0,
  created_at            DATETIME DEFAULT CURRENT_TIMESTAMP,
  UNIQUE KEY uk_sub_month (subscription_id, billing_month),
  CONSTRAINT fk_pay_sub FOREIGN KEY (subscription_id) REFERENCES Subscription(subscription_id) ON DELETE CASCADE
) ENGINE=InnoDB;

CREATE TABLE PaymentCycle (
  payment_cycle_id INT AUTO_INCREMENT PRIMARY KEY,
  subscription_id INT NOT NULL,
  period_start DATE NOT NULL,
  period_end DATE NOT NULL,
  present_days INT NOT NULL,
  total_amount DECIMAL(10,2) NOT NULL,
  status ENUM('DUE','PENDING','PAID') NOT NULL,
  is_final TINYINT(1) NOT NULL DEFAULT 0,
  paid_at DATETIME NULL,
  UNIQUE KEY uk_payment_cycle_start (subscription_id, period_start),
  CONSTRAINT fk_payment_cycle_subscription FOREIGN KEY (subscription_id)
    REFERENCES Subscription(subscription_id) ON DELETE CASCADE
) ENGINE=InnoDB;

-- 14. NOTIFICATION ------------------------------------------------------------------
CREATE TABLE Notification (
  notification_id INT AUTO_INCREMENT PRIMARY KEY,
  user_id         INT NOT NULL,
  title           VARCHAR(100) NOT NULL,
  message         VARCHAR(500) NOT NULL,
  type            VARCHAR(30) NOT NULL DEFAULT 'VISIT',   -- REQUEST, VISIT, ARRIVAL, COMPLETION, ALTERNATE, OUT_OF_STATION, PAYMENT
  payment_cycle_id INT DEFAULT NULL,
  is_read         TINYINT(1) NOT NULL DEFAULT 0,
  created_at      DATETIME DEFAULT CURRENT_TIMESTAMP,
  CONSTRAINT fk_notif_user FOREIGN KEY (user_id) REFERENCES `User`(user_id) ON DELETE CASCADE
) ENGINE=InnoDB;

SET FOREIGN_KEY_CHECKS = 1;

-- =====================================================================================
-- SEED DATA
-- =====================================================================================
INSERT INTO Service (service_id, service) VALUES
(1,'Milk Delivery'),(2,'Garbage Collector'),(3,'Newspaper Boy');

INSERT INTO `User` (user_id,user_name,user_email,user_password,gender,contact_no,role) VALUES
(1,'Jahanzaib','jahanzaib.resident@gmail.com','Password123!','Male','+923001234567','RESIDENT'),
(2,'Muhammad Rashid','rashid.milk@gmail.com','Password123!','Male','+923125551122','PROVIDER'),
(3,'Tariq Mehmood','tariq.garbage@gmail.com','Password123!','Male','+923334447788','PROVIDER'),
(4,'Hamza Naveed','hamza.news@gmail.com','Password123!','Male','+923456669900','PROVIDER'),
(5,'Ali Raza','ali.milk@gmail.com','Password123!','Male','+923217770011','PROVIDER'),
(6,'Sara Khan','sara.resident@gmail.com','Password123!','Female','+923009990022','RESIDENT');

INSERT INTO Address (address_id,user_id,latitude,longitude,country,province,city,area,location_type) VALUES
(1,1,33.65411671,73.08904356,'Pakistan','Punjab','Rawalpindi','Gali # 14, Sector # 4, Khushboo Welfare Society, Shamsabad','Home'),
(2,2,33.65720000,73.08650000,'Pakistan','Punjab','Rawalpindi','Block B, Satellite Town, Near Commercial Market','Shop'),
(3,3,33.65150000,73.09200000,'Pakistan','Punjab','Rawalpindi','Main Road, Dhok Kala Khan','Office'),
(4,4,33.64950000,73.08450000,'Pakistan','Punjab','Rawalpindi','Murree Road, Near Arid Agriculture University','Distribution Hub'),
(5,5,33.65600000,73.08800000,'Pakistan','Punjab','Rawalpindi','Street 9, Satellite Town','Shop'),
(6,6,33.65450000,73.08950000,'Pakistan','Punjab','Rawalpindi','Gali # 15, Sector # 4, Khushboo Welfare Society, Shamsabad','Home');

INSERT INTO ServiceProvider (provider_id,user_id,service_radius_km,service_id) VALUES
(1,2,10,1),(2,3,8,2),(3,4,12,3),(4,5,10,1);

INSERT INTO Shift (shift_id,provider_id,start_time,end_time,days,label) VALUES
(1,1,'05:30:00','08:00:00','Mon,Tue,Wed,Thu,Fri,Sat,Sun','Early Morning Milk Delivery'),
(2,1,'17:00:00','19:30:00','Mon,Tue,Wed,Thu,Fri,Sat,Sun','Evening Fresh Milk Delivery'),
(3,2,'08:30:00','11:30:00','Mon,Tue,Wed,Thu,Fri,Sat','Morning Waste Collection'),
(4,3,'06:00:00','09:00:00','Mon,Tue,Wed,Thu,Fri,Sat,Sun','Dawn Newspaper Distribution'),
(5,4,'06:00:00','18:00:00','Mon,Tue,Wed,Thu,Fri','Ali Weekday Milk Service');

INSERT INTO Product (product_id,service_id,product_name,unit,language) VALUES
(1,1,'Cow Milk','L',NULL),(2,1,'Goat Milk','L',NULL),(3,1,'Camel Milk','L',NULL),
(4,1,'Cheese','kg',NULL),(5,1,'Butter / Ghee','kg',NULL),
(6,2,'Garbage Collection','visit',NULL),
(7,3,'Dawn','copy','EN'),(8,3,'The News','copy','EN'),(9,3,'Jang','copy','UR'),
(10,3,'Express','copy','UR'),(11,3,'Tribune','copy','EN'),(12,3,'Geo','copy','UR');

INSERT INTO ProviderPrice (provider_id,product_id,price) VALUES
(1,1,110.00),(1,2,150.00),(1,3,300.00),(1,4,900.00),(1,5,1400.00),
(2,6,50.00),
(3,7,35.00),(3,9,30.00),
-- Ali: cow / goat milk, cheese and ghee - NO camel milk, works Mon-Fri 06:00-18:00
(4,1,120.00),(4,2,160.00),(4,4,950.00),(4,5,1450.00);

-- Verify
SELECT 'Tables created:' AS info, COUNT(*) AS total FROM information_schema.tables WHERE table_schema='FYP2';
 -- .................................................................................
 USE FYP2;

ALTER TABLE AlternateInvitation MODIFY status
    ENUM('PENDING','ACCEPTED','REJECTED','CANCELLED') NOT NULL DEFAULT 'PENDING';

ALTER TABLE Alternate
    ADD COLUMN linked_user_id INT NULL,
    ADD CONSTRAINT fk_alternate_linked_user FOREIGN KEY (linked_user_id)
        REFERENCES `User`(user_id) ON DELETE SET NULL;

-- Link existing invite-based alternates where the profile identifies one accepted user.
UPDATE Alternate a
JOIN (
    SELECT existing.alternate_id, MIN(u.user_id) AS linked_user_id
    FROM Alternate existing
    JOIN (
        SELECT requester_id AS owner_id, invitee_id AS other_id FROM AlternateInvitation WHERE status = 'ACCEPTED'
        UNION
        SELECT invitee_id, requester_id FROM AlternateInvitation WHERE status = 'ACCEPTED'
    ) pair ON pair.owner_id = existing.user_id
    JOIN `User` u ON u.user_id = pair.other_id
        AND u.user_name = existing.name AND COALESCE(u.contact_no, '') = existing.phone
    GROUP BY existing.alternate_id
    HAVING COUNT(*) = 1
) matched ON matched.alternate_id = a.alternate_id
SET a.linked_user_id = matched.linked_user_id
WHERE a.linked_user_id IS NULL;
 -- ......................................................................................
 
 USE FYP2;

-- Run after FYP2_Alternate_Invitation_Status_Migration.sql.
ALTER TABLE OutOfStationDecision
    ADD COLUMN coverage_status ENUM('PENDING','ACCEPTED','REJECTED','CANCELLED') NULL,
    ADD COLUMN recipient_user_id INT NULL,
    ADD COLUMN responded_at DATETIME NULL,
    ADD INDEX ix_coverage_recipient (recipient_user_id, coverage_status, service_date),
    ADD CONSTRAINT fk_coverage_recipient FOREIGN KEY (recipient_user_id)
        REFERENCES `User`(user_id) ON DELETE SET NULL;

-- Preserve previously active linked assignments.
SET SQL_SAFE_UPDATES = 0;
UPDATE OutOfStationDecision d
JOIN Alternate a ON a.alternate_id = d.alternate_id
SET d.coverage_status = 'ACCEPTED', d.recipient_user_id = a.linked_user_id
WHERE d.action = 'ALTERNATE' AND a.linked_user_id IS NOT NULL;
-- ........................................................................................
 

 
USE FYP2;
 select * from User;


 
