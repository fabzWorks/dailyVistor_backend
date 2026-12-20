-- =====================================================
-- FILE: FYP2_Clean_Simple_Schema.sql
-- PURPOSE: MySQL schema ya demo environment ke setup statements yahan se run hote hain.
-- SCREEN / FEATURE: — FYP2_Clean_Simple_Schema
-- PARENT / CALLER: MySQL client se setup, seed ya migration run hoti hai
-- RELATED FRONTEND: —
-- BACKEND CONTROLLER: —
-- BACKEND REPOSITORY: —
-- DATABASE TABLES: Product, Service, ProviderPrice, ServiceProvider, Subscription, User, Attendance, Alternate, OutOfStation, Payment, Notification
-- API ENDPOINTS: —
-- FUNCTIONALITIES: USE, DROP, DELIMITER, PREPARE, EXECUTE, DEALLOCATE, END, CALL, CREATE TABLE Product, CREATE TABLE Provider Price, CREATE TABLE Subscription, CREATE TABLE Attendance, CREATE TABLE Alternate, CREATE TABLE Out Of Station, CREATE TABLE Payment
-- COMMON CHANGES: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- OFFLINE INDEX: PROJECT_OFFLINE_GUIDE.md. Ctrl + Shift + F se SEARCH ID dhoondo.
-- =====================================================

-- MySQL tables ka simple schema version.

-- ====================================================================================
-- FYP2 - DailyVisitor: Complete, Clean & Super Simple Schema (14 Tables Total)
-- 6 Existing Working Tables + 8 Modular New Tables
-- Covers 100% of Figma Logic & Screens with Zero Redundancy
-- ====================================================================================

-- =====================================================
-- START TASK: USE
-- SEARCH ID: BACKEND_FYP2_CLEAN_SIMPLE_SCHEMA_USE
-- =====================================================
-- PURPOSE: USE ka schema ya demo data qadam chalana.
-- DATA SOURCE: Script ki current MySQL connection aur schema context.
-- WORKING: MySQL is block ke USE statement ko isi script ka current schema aur variables ke sath chalata hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
USE `FYP2`;
-- =====================================================
-- END TASK: USE
-- SEARCH ID: BACKEND_FYP2_CLEAN_SIMPLE_SCHEMA_USE
-- =====================================================

-- ------------------------------------------------------------------------------------
-- STEP 1: Safe additions to existing tables (No tables dropped, no data deleted)
-- ------------------------------------------------------------------------------------
-- =====================================================
-- START TASK: DROP
-- SEARCH ID: BACKEND_FYP2_CLEAN_SIMPLE_SCHEMA_DROP
-- =====================================================
-- PURPOSE: DROP ka schema ya demo data qadam chalana.
-- DATA SOURCE: Script ki current MySQL connection aur schema context.
-- WORKING: Statement matching schema ya rows ko remove karta hai. Is script ki seed/reset sequence mein related keys ka order zaroori hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
DROP PROCEDURE IF EXISTS AddColumnIfMissing;
-- =====================================================
-- END TASK: DROP
-- SEARCH ID: BACKEND_FYP2_CLEAN_SIMPLE_SCHEMA_DROP
-- =====================================================
-- =====================================================
-- START TASK: DELIMITER
-- SEARCH ID: BACKEND_FYP2_CLEAN_SIMPLE_SCHEMA_DELIMITER
-- =====================================================
-- PURPOSE: DELIMITER ka schema ya demo data qadam chalana.
-- DATA SOURCE: Script ki current MySQL connection aur schema context.
-- WORKING: MySQL is block ke DELIMITER statement ko isi script ka current schema aur variables ke sath chalata hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
DELIMITER //
CREATE PROCEDURE AddColumnIfMissing(
    IN tblName VARCHAR(64),
    IN colName VARCHAR(64),
    IN colDef VARCHAR(255)
)
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM information_schema.COLUMNS
        WHERE TABLE_SCHEMA = DATABASE()
          AND TABLE_NAME = tblName
          AND COLUMN_NAME = colName
    ) THEN
        SET @sql = CONCAT('ALTER TABLE `', tblName, '` ADD COLUMN `', colName, '` ', colDef);
-- =====================================================
-- END TASK: DELIMITER
-- SEARCH ID: BACKEND_FYP2_CLEAN_SIMPLE_SCHEMA_DELIMITER
-- =====================================================
        -- =====================================================
        -- START TASK: PREPARE
        -- SEARCH ID: BACKEND_FYP2_CLEAN_SIMPLE_SCHEMA_PREPARE
        -- =====================================================
        -- PURPOSE: PREPARE ka schema ya demo data qadam chalana.
        -- DATA SOURCE: Script ki current MySQL connection aur schema context.
        -- WORKING: MySQL is block ke PREPARE statement ko isi script ka current schema aur variables ke sath chalata hai.
        -- RELATED FILES: —.
        -- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
        -- =====================================================
        PREPARE stmt FROM @sql;
        -- =====================================================
        -- END TASK: PREPARE
        -- SEARCH ID: BACKEND_FYP2_CLEAN_SIMPLE_SCHEMA_PREPARE
        -- =====================================================
        -- =====================================================
        -- START TASK: EXECUTE
        -- SEARCH ID: BACKEND_FYP2_CLEAN_SIMPLE_SCHEMA_EXECUTE
        -- =====================================================
        -- PURPOSE: EXECUTE ka schema ya demo data qadam chalana.
        -- DATA SOURCE: Script ki current MySQL connection aur schema context.
        -- WORKING: MySQL is block ke EXECUTE statement ko isi script ka current schema aur variables ke sath chalata hai.
        -- RELATED FILES: —.
        -- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
        -- =====================================================
        EXECUTE stmt;
        -- =====================================================
        -- END TASK: EXECUTE
        -- SEARCH ID: BACKEND_FYP2_CLEAN_SIMPLE_SCHEMA_EXECUTE
        -- =====================================================
        -- =====================================================
        -- START TASK: DEALLOCATE
        -- SEARCH ID: BACKEND_FYP2_CLEAN_SIMPLE_SCHEMA_DEALLOCATE
        -- =====================================================
        -- PURPOSE: DEALLOCATE ka schema ya demo data qadam chalana.
        -- DATA SOURCE: Script ki current MySQL connection aur schema context.
        -- WORKING: MySQL is block ke DEALLOCATE statement ko isi script ka current schema aur variables ke sath chalata hai.
        -- RELATED FILES: —.
        -- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
        -- =====================================================
        DEALLOCATE PREPARE stmt;
        -- =====================================================
        -- END TASK: DEALLOCATE
        -- SEARCH ID: BACKEND_FYP2_CLEAN_SIMPLE_SCHEMA_DEALLOCATE
        -- =====================================================
    -- =====================================================
    -- START TASK: END
    -- SEARCH ID: BACKEND_FYP2_CLEAN_SIMPLE_SCHEMA_END
    -- =====================================================
    -- PURPOSE: END ka schema ya demo data qadam chalana.
    -- DATA SOURCE: Script ki current MySQL connection aur schema context.
    -- WORKING: MySQL is block ke END statement ko isi script ka current schema aur variables ke sath chalata hai.
    -- RELATED FILES: —.
    -- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
    -- =====================================================
    END IF;
END //
DELIMITER ;
    -- =====================================================
    -- END TASK: END
    -- SEARCH ID: BACKEND_FYP2_CLEAN_SIMPLE_SCHEMA_END
    -- =====================================================

-- =====================================================
-- START TASK: CALL
-- SEARCH ID: BACKEND_FYP2_CLEAN_SIMPLE_SCHEMA_CALL
-- =====================================================
-- PURPOSE: CALL ka schema ya demo data qadam chalana.
-- DATA SOURCE: Script ki current MySQL connection aur schema context.
-- WORKING: MySQL is block ke CALL statement ko isi script ka current schema aur variables ke sath chalata hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
CALL AddColumnIfMissing('Address', 'address_line', 'VARCHAR(255) DEFAULT NULL AFTER `area`');
CALL AddColumnIfMissing('ServiceProvider', 'rating', 'DECIMAL(2,1) NOT NULL DEFAULT 4.8');
CALL AddColumnIfMissing('ServiceRequest', 'address_id', 'INT DEFAULT NULL AFTER `start_date`');
CALL AddColumnIfMissing('ServiceRequest', 'notes', 'VARCHAR(500) DEFAULT NULL AFTER `status`');
-- =====================================================
-- END TASK: CALL
-- SEARCH ID: BACKEND_FYP2_CLEAN_SIMPLE_SCHEMA_CALL
-- =====================================================

-- =====================================================
-- START TASK: DROP
-- SEARCH ID: BACKEND_FYP2_CLEAN_SIMPLE_SCHEMA_DROP_2
-- =====================================================
-- PURPOSE: DROP ka schema ya demo data qadam chalana.
-- DATA SOURCE: Script ki current MySQL connection aur schema context.
-- WORKING: Statement matching schema ya rows ko remove karta hai. Is script ki seed/reset sequence mein related keys ka order zaroori hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
DROP PROCEDURE IF EXISTS AddColumnIfMissing;
-- =====================================================
-- END TASK: DROP
-- SEARCH ID: BACKEND_FYP2_CLEAN_SIMPLE_SCHEMA_DROP_2
-- =====================================================

-- ------------------------------------------------------------------------------------
-- STEP 2: Product Catalog & Provider Custom Rates
-- ------------------------------------------------------------------------------------

-- 12 Master Products across the 3 services
-- =====================================================
-- START TASK: CREATE TABLE PRODUCT
-- SEARCH ID: BACKEND_FYP2_CLEAN_SIMPLE_SCHEMA_CREATE_TABLE_PRODUCT
-- =====================================================
-- PURPOSE: CREATE TABLE Product ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context Product, Service hai.
-- WORKING: Columns aur constraints table ka contract banate hain. Key column(s): product_id, service_id. REFERENCES related table ki ID se record jorta hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
CREATE TABLE IF NOT EXISTS `Product` (
  `product_id` INT NOT NULL AUTO_INCREMENT,
  `service_id` INT NOT NULL,
  `product_name` VARCHAR(100) NOT NULL,
  `unit` VARCHAR(20) NOT NULL,            -- 'L', 'kg', 'copy', 'visit'
  `language` VARCHAR(10) DEFAULT NULL,    -- 'EN', 'UR' (for newspapers)
  PRIMARY KEY (`product_id`),
  KEY `fk_product_service` (`service_id`),
  CONSTRAINT `fk_product_service` FOREIGN KEY (`service_id`)
    REFERENCES `Service` (`service_id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
-- =====================================================
-- END TASK: CREATE TABLE PRODUCT
-- SEARCH ID: BACKEND_FYP2_CLEAN_SIMPLE_SCHEMA_CREATE_TABLE_PRODUCT
-- =====================================================

-- Provider custom pricing per product (Rate card)
-- =====================================================
-- START TASK: CREATE TABLE PROVIDER PRICE
-- SEARCH ID: BACKEND_FYP2_CLEAN_SIMPLE_SCHEMA_CREATE_TABLE_PROVIDER_PRICE
-- =====================================================
-- PURPOSE: CREATE TABLE ProviderPrice ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context ProviderPrice, ServiceProvider, Product hai.
-- WORKING: Columns aur constraints table ka contract banate hain. Key column(s): price_id, provider_id, product_id. REFERENCES related table ki ID se record jorta hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
CREATE TABLE IF NOT EXISTS `ProviderPrice` (
  `price_id` INT NOT NULL AUTO_INCREMENT,
  `provider_id` INT NOT NULL,
  `product_id` INT NOT NULL,
  `price` DECIMAL(10,2) NOT NULL,         -- e.g. Rs. 110/L milk, Rs. 35/copy newspaper
  PRIMARY KEY (`price_id`),
  UNIQUE KEY `uk_provider_product` (`provider_id`, `product_id`),
  KEY `fk_price_product` (`product_id`),
  CONSTRAINT `fk_price_provider` FOREIGN KEY (`provider_id`)
    REFERENCES `ServiceProvider` (`provider_id`) ON DELETE CASCADE,
  CONSTRAINT `fk_price_product` FOREIGN KEY (`product_id`)
    REFERENCES `Product` (`product_id`) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
-- =====================================================
-- END TASK: CREATE TABLE PROVIDER PRICE
-- SEARCH ID: BACKEND_FYP2_CLEAN_SIMPLE_SCHEMA_CREATE_TABLE_PROVIDER_PRICE
-- =====================================================

-- ------------------------------------------------------------------------------------
-- STEP 3: Active Subscriptions
-- ------------------------------------------------------------------------------------

-- When provider accepts ServiceRequest, this active contract is created
-- =====================================================
-- START TASK: CREATE TABLE SUBSCRIPTION
-- SEARCH ID: BACKEND_FYP2_CLEAN_SIMPLE_SCHEMA_CREATE_TABLE_SUBSCRIPTION
-- =====================================================
-- PURPOSE: CREATE TABLE Subscription ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context Subscription, User, ServiceProvider hai.
-- WORKING: Columns aur constraints table ka contract banate hain. Key column(s): subscription_id, resident_id, provider_id. REFERENCES related table ki ID se record jorta hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
CREATE TABLE IF NOT EXISTS `Subscription` (
  `subscription_id` INT NOT NULL AUTO_INCREMENT,
  `request_id` INT DEFAULT NULL,
  `resident_id` INT NOT NULL,
  `provider_id` INT NOT NULL,
  `service_id` INT NOT NULL,
  `product_details` VARCHAR(255) NOT NULL DEFAULT 'Daily Service',  -- e.g. "Cow Milk 2L" or "Dawn 1 copy"
  `schedule` VARCHAR(100) NOT NULL DEFAULT 'Daily',                 -- 'Daily', 'Mon-Sat', 'Mon,Wed,Fri'
  `visit_time` VARCHAR(20) NOT NULL DEFAULT '07:00 AM',
  `visit_end_time` VARCHAR(20) NOT NULL DEFAULT '08:00 AM',
  `daily_rate` DECIMAL(10,2) NOT NULL DEFAULT 200.00,               -- Rate per Present day
  `status` ENUM('ACTIVE', 'PAUSED', 'COMPLETED') NOT NULL DEFAULT 'ACTIVE',
  `created_at` DATETIME DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`subscription_id`),
  KEY `fk_sub_resident` (`resident_id`),
  KEY `fk_sub_provider` (`provider_id`),
  CONSTRAINT `fk_sub_resident` FOREIGN KEY (`resident_id`)
    REFERENCES `User` (`user_id`) ON DELETE CASCADE,
  CONSTRAINT `fk_sub_provider` FOREIGN KEY (`provider_id`)
    REFERENCES `ServiceProvider` (`provider_id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
-- =====================================================
-- END TASK: CREATE TABLE SUBSCRIPTION
-- SEARCH ID: BACKEND_FYP2_CLEAN_SIMPLE_SCHEMA_CREATE_TABLE_SUBSCRIPTION
-- =====================================================

-- ------------------------------------------------------------------------------------
-- STEP 4: Attendance & Daily Deliveries
-- Handles:
--   1. Calendar-wise attendance (Green Present, Red Absent, Blue Out of Station)
--   2. Real-time visit workflow (Upcoming -> Arrived -> Approved -> Completed)
--   3. Resident daily quantity edit or skip for a specific day
-- ------------------------------------------------------------------------------------

-- =====================================================
-- START TASK: CREATE TABLE ATTENDANCE
-- SEARCH ID: BACKEND_FYP2_CLEAN_SIMPLE_SCHEMA_CREATE_TABLE_ATTENDANCE
-- =====================================================
-- PURPOSE: CREATE TABLE Attendance ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context Attendance, Subscription hai.
-- WORKING: Columns aur constraints table ka contract banate hain. Key column(s): attendance_id, subscription_id. REFERENCES related table ki ID se record jorta hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
CREATE TABLE IF NOT EXISTS `Attendance` (
  `attendance_id` INT NOT NULL AUTO_INCREMENT,
  `subscription_id` INT NOT NULL,
  `attendance_date` DATE NOT NULL,
  `status` ENUM('PRESENT', 'ABSENT', 'OUT_OF_STATION', 'PENDING') NOT NULL DEFAULT 'PENDING',
  `marked_by` ENUM('PROVIDER', 'RESIDENT', 'SYSTEM') NOT NULL DEFAULT 'SYSTEM',
  `marked_at` DATETIME DEFAULT CURRENT_TIMESTAMP,
  `visit_status` VARCHAR(20) DEFAULT 'SCHEDULED',
  `is_skipped` TINYINT(1) NOT NULL DEFAULT 0,
  `quantity` DECIMAL(10,2) DEFAULT NULL,
  `requested_quantity` DECIMAL(10,2) DEFAULT NULL,
  `requested_is_skipped` TINYINT(1) DEFAULT NULL,
  `requested_notes` VARCHAR(255) DEFAULT NULL,
  `requested_at` DATETIME DEFAULT NULL,
  `notes` VARCHAR(255) DEFAULT NULL,
  `updated_at` DATETIME DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
  PRIMARY KEY (`attendance_id`),
  UNIQUE KEY `uk_sub_date` (`subscription_id`, `attendance_date`),
  KEY `fk_att_sub` (`subscription_id`),
  CONSTRAINT `fk_att_sub` FOREIGN KEY (`subscription_id`)
    REFERENCES `Subscription` (`subscription_id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
-- =====================================================
-- END TASK: CREATE TABLE ATTENDANCE
-- SEARCH ID: BACKEND_FYP2_CLEAN_SIMPLE_SCHEMA_CREATE_TABLE_ATTENDANCE
-- =====================================================

-- ------------------------------------------------------------------------------------
-- STEP 5: Alternates (For BOTH Resident Neighbours & Visitor Backup Colleagues)
-- ------------------------------------------------------------------------------------

-- =====================================================
-- START TASK: CREATE TABLE ALTERNATE
-- SEARCH ID: BACKEND_FYP2_CLEAN_SIMPLE_SCHEMA_CREATE_TABLE_ALTERNATE
-- =====================================================
-- PURPOSE: CREATE TABLE Alternate ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context Alternate, User hai.
-- WORKING: Columns aur constraints table ka contract banate hain. Key column(s): alternate_id, user_id. REFERENCES related table ki ID se record jorta hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
CREATE TABLE IF NOT EXISTS `Alternate` (
  `alternate_id` INT NOT NULL AUTO_INCREMENT,
  `user_id` INT NOT NULL,                                              -- Resident or Provider
  `user_role` ENUM('RESIDENT', 'PROVIDER') NOT NULL,
  `name` VARCHAR(100) NOT NULL,
  `phone` VARCHAR(20) NOT NULL,
  `address` VARCHAR(255) DEFAULT NULL,
  `location_note` VARCHAR(100) DEFAULT NULL,                          -- e.g. "Next door (right)"
  `alternate_type` ENUM('NEIGHBOUR', 'FAMILY', 'COLLEAGUE', 'BACKUP') NOT NULL DEFAULT 'NEIGHBOUR',
  `status` ENUM('ACTIVE', 'PENDING') NOT NULL DEFAULT 'ACTIVE',
  `created_at` DATETIME DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`alternate_id`),
  KEY `fk_alt_user` (`user_id`),
  CONSTRAINT `fk_alt_user` FOREIGN KEY (`user_id`)
    REFERENCES `User` (`user_id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
-- =====================================================
-- END TASK: CREATE TABLE ALTERNATE
-- SEARCH ID: BACKEND_FYP2_CLEAN_SIMPLE_SCHEMA_CREATE_TABLE_ALTERNATE
-- =====================================================

-- ------------------------------------------------------------------------------------
-- STEP 6: Out Of Station (For BOTH Resident Vacations & Visitor Leave)
-- ------------------------------------------------------------------------------------

-- =====================================================
-- START TASK: CREATE TABLE OUT OF STATION
-- SEARCH ID: BACKEND_FYP2_CLEAN_SIMPLE_SCHEMA_CREATE_TABLE_OUT_OF_STATION
-- =====================================================
-- PURPOSE: CREATE TABLE OutOfStation ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context OutOfStation, User, Alternate hai.
-- WORKING: Columns aur constraints table ka contract banate hain. Key column(s): oos_id, user_id, alternate_id. REFERENCES related table ki ID se record jorta hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
CREATE TABLE IF NOT EXISTS `OutOfStation` (
  `oos_id` INT NOT NULL AUTO_INCREMENT,
  `user_id` INT NOT NULL,
  `user_role` ENUM('RESIDENT', 'PROVIDER') NOT NULL,
  `start_date` DATE NOT NULL,
  `end_date` DATE NOT NULL,
  `action` ENUM('PAUSE', 'ALTERNATE') NOT NULL DEFAULT 'PAUSE',
  `alternate_id` INT DEFAULT NULL,
  `status` VARCHAR(20) NOT NULL DEFAULT 'ACTIVE',
  `created_at` DATETIME DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`oos_id`),
  KEY `fk_oos_user` (`user_id`),
  KEY `fk_oos_alt` (`alternate_id`),
  CONSTRAINT `fk_oos_user` FOREIGN KEY (`user_id`)
    REFERENCES `User` (`user_id`) ON DELETE CASCADE,
  CONSTRAINT `fk_oos_alt` FOREIGN KEY (`alternate_id`)
    REFERENCES `Alternate` (`alternate_id`) ON DELETE SET NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
-- =====================================================
-- END TASK: CREATE TABLE OUT OF STATION
-- SEARCH ID: BACKEND_FYP2_CLEAN_SIMPLE_SCHEMA_CREATE_TABLE_OUT_OF_STATION
-- =====================================================

-- ------------------------------------------------------------------------------------
-- STEP 7: Monthly Billing / Payments (Present Days × Daily Rate)
-- ------------------------------------------------------------------------------------

-- =====================================================
-- START TASK: CREATE TABLE PAYMENT
-- SEARCH ID: BACKEND_FYP2_CLEAN_SIMPLE_SCHEMA_CREATE_TABLE_PAYMENT
-- =====================================================
-- PURPOSE: CREATE TABLE Payment ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context Payment, Subscription hai.
-- WORKING: Columns aur constraints table ka contract banate hain. Key column(s): payment_id, subscription_id. REFERENCES related table ki ID se record jorta hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
CREATE TABLE IF NOT EXISTS `Payment` (
  `payment_id` INT NOT NULL AUTO_INCREMENT,
  `subscription_id` INT NOT NULL,
  `billing_month` VARCHAR(7) NOT NULL,                               -- e.g. '2026-02'
  `present_days` INT NOT NULL DEFAULT 0,
  `daily_rate` DECIMAL(10,2) NOT NULL DEFAULT 200.00,
  `total_amount` DECIMAL(10,2) NOT NULL DEFAULT 0.00,                -- present_days * daily_rate
  `status` ENUM('PAID', 'PENDING', 'OVERDUE') NOT NULL DEFAULT 'PENDING',
  `payment_method` ENUM('CASH', 'ONLINE') DEFAULT 'CASH',
  `payment_date` DATE DEFAULT NULL,
  `confirmed_by_provider` TINYINT(1) NOT NULL DEFAULT 0,
  `created_at` DATETIME DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`payment_id`),
  UNIQUE KEY `uk_sub_month` (`subscription_id`, `billing_month`),
  KEY `fk_pay_sub` (`subscription_id`),
  CONSTRAINT `fk_pay_sub` FOREIGN KEY (`subscription_id`)
    REFERENCES `Subscription` (`subscription_id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
-- =====================================================
-- END TASK: CREATE TABLE PAYMENT
-- SEARCH ID: BACKEND_FYP2_CLEAN_SIMPLE_SCHEMA_CREATE_TABLE_PAYMENT
-- =====================================================

-- ------------------------------------------------------------------------------------
-- STEP 8: In-App Notifications
-- ------------------------------------------------------------------------------------

-- =====================================================
-- START TASK: CREATE TABLE NOTIFICATION
-- SEARCH ID: BACKEND_FYP2_CLEAN_SIMPLE_SCHEMA_CREATE_TABLE_NOTIFICATION
-- =====================================================
-- PURPOSE: CREATE TABLE Notification ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context Notification, User hai.
-- WORKING: Columns aur constraints table ka contract banate hain. Key column(s): notification_id, user_id. REFERENCES related table ki ID se record jorta hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
CREATE TABLE IF NOT EXISTS `Notification` (
  `notification_id` INT NOT NULL AUTO_INCREMENT,
  `user_id` INT NOT NULL,
  `title` VARCHAR(100) NOT NULL,
  `message` VARCHAR(500) NOT NULL,
  `is_read` TINYINT(1) NOT NULL DEFAULT 0,
  `created_at` DATETIME DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`notification_id`),
  KEY `fk_notif_user` (`user_id`),
  CONSTRAINT `fk_notif_user` FOREIGN KEY (`user_id`)
    REFERENCES `User` (`user_id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
-- =====================================================
-- END TASK: CREATE TABLE NOTIFICATION
-- SEARCH ID: BACKEND_FYP2_CLEAN_SIMPLE_SCHEMA_CREATE_TABLE_NOTIFICATION
-- =====================================================

-- ------------------------------------------------------------------------------------
-- STEP 9: Seed Product Catalog
-- ------------------------------------------------------------------------------------

-- =====================================================
-- START TASK: INSERT IGNORE PRODUCT
-- SEARCH ID: BACKEND_FYP2_CLEAN_SIMPLE_SCHEMA_INSERT_IGNORE_PRODUCT
-- =====================================================
-- PURPOSE: INSERT IGNORE Product ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context Product hai.
-- WORKING: Column list ke order mein demo/reference rows save hoti hain. Linked ID values ko parent seed rows se match rakho.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
INSERT IGNORE INTO `Product` (`product_id`, `service_id`, `product_name`, `unit`, `language`) VALUES
(1,  1, 'Cow Milk',           'L',     NULL),
(2,  1, 'Goat Milk',          'L',     NULL),
(3,  1, 'Camel Milk',         'L',     NULL),
(4,  1, 'Cheese',             'kg',    NULL),
(5,  1, 'Butter / Ghee',      'kg',    NULL),
(6,  2, 'Garbage Collection', 'visit', NULL),
(7,  3, 'Dawn',               'copy',  'EN'),
(8,  3, 'The News',           'copy',  'EN'),
(9,  3, 'Jang',               'copy',  'UR'),
(10, 3, 'Express',            'copy',  'UR'),
(11, 3, 'Tribune',            'copy',  'EN'),
(12, 3, 'Geo',                'copy',  'UR'),
(13, 5, 'Cow Milk',           'L',     NULL),
(14, 5, 'Goat Milk',          'L',     NULL),
(15, 5, 'Camel Milk',         'L',     NULL),
(16, 5, 'Cheese',             'kg',    NULL),
(17, 5, 'Butter / Ghee',      'kg',    NULL),
(18, 6, 'Dawn',               'copy',  'EN'),
(19, 6, 'The News',           'copy',  'EN'),
(20, 6, 'Jang',               'copy',  'UR'),
(21, 6, 'Express',            'copy',  'UR'),
(22, 6, 'Tribune',            'copy',  'EN'),
(23, 6, 'Geo',                'copy',  'UR');
-- =====================================================
-- END TASK: INSERT IGNORE PRODUCT
-- SEARCH ID: BACKEND_FYP2_CLEAN_SIMPLE_SCHEMA_INSERT_IGNORE_PRODUCT
-- =====================================================
