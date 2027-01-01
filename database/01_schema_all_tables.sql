-- FYP2 schema for fresh MySQL 8 databases.
-- Existing tables and catalog entries are kept when the script is rerun.
-- Existing installations with older table definitions require a separate upgrade.

CREATE DATABASE IF NOT EXISTS `FYP2`
  DEFAULT CHARACTER SET utf8mb4
  COLLATE utf8mb4_0900_ai_ci;
-- =====================================================
-- END TASK: CREATE DATABASE
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_CREATE_DATABASE
-- =====================================================

-- =====================================================
-- START TASK: USE
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_USE
-- =====================================================
-- PURPOSE: USE ka schema ya demo data qadam chalana.
-- DATA SOURCE: Script ki current MySQL connection aur schema context.
-- WORKING: MySQL is block ke USE statement ko isi script ka current schema aur variables ke sath chalata hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
USE `FYP2`;

CREATE TABLE IF NOT EXISTS `User` (
  `user_id` INT NOT NULL AUTO_INCREMENT,
  `user_name` VARCHAR(100) NOT NULL,
  `user_email` VARCHAR(150) NOT NULL,
  `user_password` VARCHAR(255) NOT NULL,
  `gender` VARCHAR(10) DEFAULT NULL,
  `contact_no` VARCHAR(20) DEFAULT NULL,
  `role` ENUM('RESIDENT', 'PROVIDER') NOT NULL,
  `user_image` VARCHAR(255) DEFAULT NULL,
  `alert_radius_meters` INT DEFAULT 200,
  `visitor_departure_at` DATETIME DEFAULT NULL,
  `visitor_closed_at` DATETIME DEFAULT NULL,
  `visitor_replacement_provider_id` INT DEFAULT NULL,
  `created_at` DATETIME DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`user_id`),
  UNIQUE KEY `uk_user_email` (`user_email`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `Address` (
  `address_id` INT NOT NULL AUTO_INCREMENT,
  `user_id` INT NOT NULL,
  `latitude` DECIMAL(10, 8) NOT NULL,
  `longitude` DECIMAL(11, 8) NOT NULL,
  `country` VARCHAR(100) DEFAULT 'Pakistan',
  `province` VARCHAR(100) DEFAULT 'Punjab',
  `city` VARCHAR(100) DEFAULT 'Chakwal',
  `area` VARCHAR(100) DEFAULT NULL,
  `address_line` VARCHAR(255) DEFAULT NULL,
  `location_type` VARCHAR(50) DEFAULT 'Home',
  `created_at` DATETIME DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`address_id`),
  KEY `idx_address_user` (`user_id`),
  CONSTRAINT `fk_address_user` FOREIGN KEY (`user_id`)
    REFERENCES `User` (`user_id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `Service` (
  `service_id` INT NOT NULL AUTO_INCREMENT,
  `service` VARCHAR(100) NOT NULL,
  PRIMARY KEY (`service_id`),
  UNIQUE KEY `uk_service_name` (`service`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `ServiceProvider` (
  `provider_id` INT NOT NULL AUTO_INCREMENT,
  `user_id` INT NOT NULL,
  `service_id` INT NOT NULL,
  `service_radius_km` INT NOT NULL DEFAULT 5,
  `rating` DECIMAL(2, 1) NOT NULL DEFAULT 4.8,
  `simple_ad_active` TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (`provider_id`),
  UNIQUE KEY `uk_provider_user` (`user_id`),
  KEY `idx_provider_service` (`service_id`),
  CONSTRAINT `fk_sp_user` FOREIGN KEY (`user_id`)
    REFERENCES `User` (`user_id`) ON DELETE CASCADE,
  CONSTRAINT `fk_sp_service` FOREIGN KEY (`service_id`)
    REFERENCES `Service` (`service_id`) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `Shift` (
  `shift_id` INT NOT NULL AUTO_INCREMENT,
  `provider_id` INT NOT NULL,
  `start_time` TIME NOT NULL,
  `end_time` TIME NOT NULL,
  `days` VARCHAR(100) NOT NULL,
  `label` VARCHAR(100) DEFAULT NULL,
  `day` VARCHAR(100) GENERATED ALWAYS AS (`days`) VIRTUAL,
  PRIMARY KEY (`shift_id`),
  KEY `idx_shift_provider` (`provider_id`),
  CONSTRAINT `fk_shift_provider` FOREIGN KEY (`provider_id`)
    REFERENCES `ServiceProvider` (`provider_id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `Product` (
  `product_id` INT NOT NULL AUTO_INCREMENT,
  `service_id` INT NOT NULL,
  `product_name` VARCHAR(100) NOT NULL,
  `unit` VARCHAR(20) NOT NULL, -- 'L', 'kg', 'copy', 'month', 'item'
  `language` VARCHAR(10) DEFAULT NULL, -- 'EN', 'UR' (for newspapers)
  `is_active` TINYINT(1) NOT NULL DEFAULT 1,
  PRIMARY KEY (`product_id`),
  KEY `idx_product_service` (`service_id`),
  CONSTRAINT `fk_product_service` FOREIGN KEY (`service_id`)
    REFERENCES `Service` (`service_id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `ProviderPrice` (
  `price_id` INT NOT NULL AUTO_INCREMENT,
  `provider_id` INT NOT NULL,
  `product_id` INT NOT NULL,
  `price` DECIMAL(10, 2) NOT NULL,
  PRIMARY KEY (`price_id`),
  UNIQUE KEY `uk_provider_product` (`provider_id`, `product_id`),
  KEY `idx_price_product` (`product_id`),
  CONSTRAINT `fk_pp_provider` FOREIGN KEY (`provider_id`)
    REFERENCES `ServiceProvider` (`provider_id`) ON DELETE CASCADE,
  CONSTRAINT `fk_pp_product` FOREIGN KEY (`product_id`)
    REFERENCES `Product` (`product_id`) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `ServiceRequest` (
  `request_id` INT NOT NULL AUTO_INCREMENT,
  `resident_id` INT NOT NULL,
  `provider_id` INT NOT NULL,
  `service_id` INT NOT NULL,
  `start_date` DATE NOT NULL,
  `address_id` INT DEFAULT NULL,
  `selected_days` VARCHAR(255) NOT NULL DEFAULT 'Monday,Tuesday,Wednesday,Thursday,Friday,Saturday,Sunday',
  `from_time` TIME NOT NULL,
  `to_time` TIME NOT NULL,
  `status` VARCHAR(50) DEFAULT 'PENDING', -- 'PENDING', 'ACCEPTED', 'REJECTED'
  `notes` VARCHAR(500) DEFAULT NULL,
  `created_at` DATETIME DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`request_id`),
  KEY `idx_sr_resident` (`resident_id`),
  KEY `idx_sr_provider` (`provider_id`),
  KEY `idx_sr_service` (`service_id`),
  CONSTRAINT `fk_sr_resident` FOREIGN KEY (`resident_id`)
    REFERENCES `User` (`user_id`) ON DELETE CASCADE,
  CONSTRAINT `fk_sr_provider` FOREIGN KEY (`provider_id`)
    REFERENCES `ServiceProvider` (`provider_id`) ON DELETE CASCADE,
  CONSTRAINT `fk_sr_service` FOREIGN KEY (`service_id`)
    REFERENCES `Service` (`service_id`) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `Subscription` (
  `subscription_id` INT NOT NULL AUTO_INCREMENT,
  `request_id` INT DEFAULT NULL,
  `resident_id` INT NOT NULL,
  `provider_id` INT NOT NULL,
  `service_id` INT NOT NULL,
  `address_id` INT DEFAULT NULL,
  `start_date` DATE NOT NULL,
  `schedule` VARCHAR(100) NOT NULL DEFAULT 'Daily',
  `visit_time` VARCHAR(20) NOT NULL DEFAULT '07:00 AM',
  `visit_end_time` VARCHAR(20) NOT NULL DEFAULT '08:00 AM',
  `daily_rate` DECIMAL(10, 2) NOT NULL DEFAULT 200.00,
  `product_details` TEXT,
  `status` ENUM('ACTIVE', 'PAUSED', 'COMPLETED', 'CANCELLED') NOT NULL DEFAULT 'ACTIVE',
  `cancellation_effective_at` DATETIME DEFAULT NULL,
  `cancellation_replacement_provider_id` INT DEFAULT NULL,
  `created_at` DATETIME DEFAULT CURRENT_TIMESTAMP,
  -- Recurring Plan Change Negotiation Fields
  `pending_product_details` TEXT,
  `pending_daily_rate` DECIMAL(10, 2) DEFAULT NULL,
  `plan_change_status` VARCHAR(30) DEFAULT 'NONE', -- 'NONE', 'REQUESTED', 'COUNTER_OFFER', 'APPROVED', 'DECLINED'
  `plan_change_notes` TEXT,
  `plan_change_requested_at` DATETIME DEFAULT NULL,
  -- Billing & Payment Ledger State Fields
  `last_payment_date` DATE DEFAULT NULL,
  `payment_request_status` VARCHAR(30) DEFAULT 'NONE', -- 'NONE', 'REQUESTED', 'PAID_PENDING_CONFIRMATION'
  `payment_requested_amount` DECIMAL(10, 2) DEFAULT 0.00,
  `payment_requested_at` DATETIME DEFAULT NULL,
  PRIMARY KEY (`subscription_id`),
  KEY `idx_sub_request` (`request_id`),
  KEY `idx_sub_resident` (`resident_id`),
  KEY `idx_sub_provider` (`provider_id`),
  KEY `idx_sub_service` (`service_id`),
  CONSTRAINT `fk_sub_request` FOREIGN KEY (`request_id`)
    REFERENCES `ServiceRequest` (`request_id`) ON DELETE SET NULL,
  CONSTRAINT `fk_sub_resident` FOREIGN KEY (`resident_id`)
    REFERENCES `User` (`user_id`) ON DELETE CASCADE,
  CONSTRAINT `fk_sub_provider` FOREIGN KEY (`provider_id`)
    REFERENCES `ServiceProvider` (`provider_id`) ON DELETE CASCADE,
  CONSTRAINT `fk_sub_service` FOREIGN KEY (`service_id`)
    REFERENCES `Service` (`service_id`) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `Attendance` (
  `attendance_id` INT NOT NULL AUTO_INCREMENT,
  `subscription_id` INT NOT NULL,
  `attendance_date` DATE NOT NULL,
  `status` ENUM('PRESENT', 'ABSENT', 'OUT_OF_STATION', 'PENDING') NOT NULL DEFAULT 'PENDING',
  `visit_status` VARCHAR(20) DEFAULT 'SCHEDULED', -- 'SCHEDULED', 'ARRIVED', 'ARRIVAL_APPROVED', 'COMPLETED', 'APPROVED', 'REQUESTED', 'COUNTER_OFFER', 'DECLINED'
  `marked_by` ENUM('PROVIDER', 'RESIDENT', 'SYSTEM', 'NEIGHBOUR') NOT NULL DEFAULT 'SYSTEM',
  `marked_at` DATETIME DEFAULT CURRENT_TIMESTAMP,
  `is_skipped` TINYINT(1) DEFAULT 0,
  `quantity` DECIMAL(10, 2) DEFAULT 1.00,
  -- Single-Day Resident Modification Request & Counter-Offer Fields
  `requested_quantity` DECIMAL(10, 2) DEFAULT NULL,
  `requested_is_skipped` TINYINT(1) DEFAULT NULL,
  `requested_notes` VARCHAR(255) DEFAULT NULL,
  `requested_at` DATETIME DEFAULT NULL,
  `notes` VARCHAR(255) DEFAULT NULL,
  `instructions` TEXT,
  `updated_at` DATETIME DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
  PRIMARY KEY (`attendance_id`),
  UNIQUE KEY `uk_sub_date` (`subscription_id`, `attendance_date`),
  KEY `idx_att_subscription` (`subscription_id`),
  CONSTRAINT `fk_att_subscription` FOREIGN KEY (`subscription_id`)
    REFERENCES `Subscription` (`subscription_id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `ExtraServiceRequest` (
  `extra_service_request_id` INT NOT NULL AUTO_INCREMENT,
  `subscription_id` INT NOT NULL,
  `service_date` DATE NOT NULL,
  `items_json` JSON NOT NULL,
  `total_amount` DECIMAL(10, 2) NOT NULL DEFAULT 0.00,
  `status` ENUM('PENDING', 'ACCEPTED', 'DECLINED') NOT NULL DEFAULT 'PENDING',
  `is_paid` TINYINT(1) NOT NULL DEFAULT 0,
  `created_at` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `responded_at` DATETIME DEFAULT NULL,
  PRIMARY KEY (`extra_service_request_id`),
  KEY `idx_extra_service_subscription_date` (`subscription_id`, `service_date`),
  KEY `idx_extra_service_status` (`status`),
  CONSTRAINT `fk_extra_service_subscription` FOREIGN KEY (`subscription_id`)
    REFERENCES `Subscription` (`subscription_id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `Alternate` (
  `alternate_id` INT NOT NULL AUTO_INCREMENT,
  `user_id` INT NOT NULL,
  `user_role` ENUM('RESIDENT', 'PROVIDER') NOT NULL,
  `name` VARCHAR(100) NOT NULL,
  `phone` VARCHAR(20) NOT NULL,
  `address` VARCHAR(255) DEFAULT NULL,
  `location_note` VARCHAR(100) DEFAULT NULL,
  `alternate_type` ENUM('NEIGHBOUR', 'FAMILY', 'COLLEAGUE', 'BACKUP') NOT NULL DEFAULT 'NEIGHBOUR',
  `status` ENUM('ACTIVE', 'PENDING') NOT NULL DEFAULT 'ACTIVE',
  `created_at` DATETIME DEFAULT CURRENT_TIMESTAMP,
  `linked_user_id` INT DEFAULT NULL,
  PRIMARY KEY (`alternate_id`),
  KEY `idx_alt_user` (`user_id`),
  CONSTRAINT `fk_alt_user` FOREIGN KEY (`user_id`)
    REFERENCES `User` (`user_id`) ON DELETE CASCADE,
  CONSTRAINT `fk_alternate_linked_user` FOREIGN KEY (`linked_user_id`)
    REFERENCES `User` (`user_id`) ON DELETE SET NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `AlternateInvitation` (
  invitation_id INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
  requester_id INT NOT NULL,
  invitee_id INT NOT NULL,
  status ENUM('PENDING','ACCEPTED','REJECTED','CANCELLED') NOT NULL DEFAULT 'PENDING',
  created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
  responded_at DATETIME NULL,
  UNIQUE KEY uq_alternate_invitation (requester_id, invitee_id),
  INDEX ix_invitee_status (invitee_id, status),
  CONSTRAINT fk_inv_requester FOREIGN KEY (requester_id) REFERENCES `User` (user_id) ON DELETE CASCADE,
  CONSTRAINT fk_inv_invitee FOREIGN KEY (invitee_id) REFERENCES `User` (user_id) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `OutOfStation` (
  `oos_id` INT NOT NULL AUTO_INCREMENT,
  `user_id` INT NOT NULL,
  `user_role` ENUM('RESIDENT', 'PROVIDER') NOT NULL,
  `subscription_id` INT DEFAULT NULL,
  `start_date` DATE NOT NULL,
  `end_date` DATE NOT NULL,
  `action` ENUM('PAUSE', 'ALTERNATE', 'LATE') NOT NULL DEFAULT 'PAUSE',
  `late_visit_from` TIME DEFAULT NULL,
  `late_visit_to` TIME DEFAULT NULL,
  `alternate_id` INT DEFAULT NULL,
  `alternate_user_id` INT DEFAULT NULL,
  `status` VARCHAR(20) NOT NULL DEFAULT 'ACTIVE',
  `created_at` DATETIME DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`oos_id`),
  KEY `idx_oos_user` (`user_id`),
  KEY `idx_oos_sub` (`subscription_id`),
  KEY `idx_oos_alt` (`alternate_id`),
  CONSTRAINT `fk_oos_user` FOREIGN KEY (`user_id`)
    REFERENCES `User` (`user_id`) ON DELETE CASCADE,
  CONSTRAINT `fk_oos_sub` FOREIGN KEY (`subscription_id`)
    REFERENCES `Subscription` (`subscription_id`) ON DELETE CASCADE,
  CONSTRAINT `fk_oos_alt` FOREIGN KEY (`alternate_id`)
    REFERENCES `Alternate` (`alternate_id`) ON DELETE SET NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `Payment` (
  `payment_id` INT NOT NULL AUTO_INCREMENT,
  `subscription_id` INT NOT NULL,
  `billing_month` VARCHAR(7) NOT NULL, -- e.g. '2026-11'
  `present_days` INT NOT NULL DEFAULT 0,
  `daily_rate` DECIMAL(10, 2) NOT NULL DEFAULT 200.00,
  `total_amount` DECIMAL(10, 2) NOT NULL DEFAULT 0.00,
  `status` ENUM('PAID', 'PENDING', 'OVERDUE') NOT NULL DEFAULT 'PENDING',
  `payment_method` ENUM('CASH', 'ONLINE') DEFAULT 'CASH',
  `payment_date` DATE DEFAULT NULL,
  `confirmed_by_provider` TINYINT(1) NOT NULL DEFAULT 0,
  `created_at` DATETIME DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`payment_id`),
  UNIQUE KEY `uk_sub_month` (`subscription_id`, `billing_month`),
  KEY `idx_pay_sub` (`subscription_id`),
  CONSTRAINT `fk_pay_sub` FOREIGN KEY (`subscription_id`)
    REFERENCES `Subscription` (`subscription_id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `Notification` (
  `notification_id` INT NOT NULL AUTO_INCREMENT,
  `user_id` INT NOT NULL,
  `title` VARCHAR(100) NOT NULL,
  `message` VARCHAR(500) NOT NULL,
  `type` ENUM('REQUEST', 'VISIT', 'ARRIVAL', 'COMPLETION', 'ALTERNATE', 'OUT_OF_STATION', 'PAYMENT', 'NEW_VISITOR', 'TOP_RATED_VISITOR', 'RECOMMENDATION', 'SIMPLE_AD') NOT NULL DEFAULT 'VISIT',
  `recommendation_id` INT DEFAULT NULL,
  `provider_id` INT DEFAULT NULL,
  `is_read` TINYINT(1) NOT NULL DEFAULT 0,
  `created_at` DATETIME DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`notification_id`),
  KEY `idx_notif_user` (`user_id`),
  KEY `idx_notif_recommendation` (`recommendation_id`),
  KEY `idx_notif_provider` (`provider_id`),
  CONSTRAINT `fk_notif_user` FOREIGN KEY (`user_id`)
    REFERENCES `User` (`user_id`) ON DELETE CASCADE,
  CONSTRAINT `fk_notif_provider` FOREIGN KEY (`provider_id`)
    REFERENCES `ServiceProvider` (`provider_id`) ON DELETE SET NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `Rating` (
  `rating_id` INT NOT NULL AUTO_INCREMENT,
  `subscription_id` INT NOT NULL,
  `provider_id` INT NOT NULL,
  `resident_user_id` INT NOT NULL,
  `rating` DECIMAL(2, 1) NOT NULL,
  `review` VARCHAR(255) DEFAULT NULL,
  `created_at` DATETIME DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`rating_id`),
  KEY `idx_rating_sub` (`subscription_id`),
  KEY `idx_rating_prov` (`provider_id`),
  KEY `idx_rating_user` (`resident_user_id`),
  CONSTRAINT `fk_rating_sub` FOREIGN KEY (`subscription_id`)
    REFERENCES `Subscription` (`subscription_id`) ON DELETE CASCADE,
  CONSTRAINT `fk_rating_prov` FOREIGN KEY (`provider_id`)
    REFERENCES `ServiceProvider` (`provider_id`) ON DELETE CASCADE,
  CONSTRAINT `fk_rating_user` FOREIGN KEY (`resident_user_id`)
    REFERENCES `User` (`user_id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `SpecificRating` (
  `specific_rating_id` INT NOT NULL AUTO_INCREMENT,
  `subscription_id` INT NOT NULL,
  `provider_id` INT NOT NULL,
  `resident_user_id` INT NOT NULL,
  `service_date` DATE NOT NULL,
  `service_type` VARCHAR(100) NOT NULL,
  `rating` DECIMAL(2, 1) NOT NULL,
  `time_rating` TINYINT UNSIGNED NOT NULL,
  `quality_rating` TINYINT UNSIGNED DEFAULT NULL,
  `quantity_rating` TINYINT UNSIGNED DEFAULT NULL,
  `behaviour_rating` TINYINT UNSIGNED NOT NULL,
  `review` VARCHAR(255) DEFAULT NULL,
  `created_at` DATETIME DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`specific_rating_id`),
  UNIQUE KEY `uq_specific_rating_subscription_date` (`subscription_id`, `service_date`),
  KEY `idx_specific_rating_provider` (`provider_id`),
  KEY `idx_specific_rating_resident` (`resident_user_id`),
  CONSTRAINT `fk_specific_rating_subscription` FOREIGN KEY (`subscription_id`)
    REFERENCES `Subscription` (`subscription_id`) ON DELETE CASCADE,
  CONSTRAINT `fk_specific_rating_provider` FOREIGN KEY (`provider_id`)
    REFERENCES `ServiceProvider` (`provider_id`) ON DELETE CASCADE,
  CONSTRAINT `fk_specific_rating_resident` FOREIGN KEY (`resident_user_id`)
    REFERENCES `User` (`user_id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `Recommendation` (
  `recommendation_id` INT NOT NULL AUTO_INCREMENT,
  `sender_user_id` INT NOT NULL,
  `recipient_user_id` INT NOT NULL,
  `provider_id` INT NOT NULL,
  `service_id` INT NOT NULL,
  `message` VARCHAR(255) DEFAULT NULL,
  `service_start_on` DATE DEFAULT NULL,
  `created_at` DATETIME DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`recommendation_id`),
  KEY `idx_recommendation_recipient` (`recipient_user_id`, `created_at`),
  KEY `idx_recommendation_sender` (`sender_user_id`),
  CONSTRAINT `fk_recommendation_sender` FOREIGN KEY (`sender_user_id`)
    REFERENCES `User` (`user_id`) ON DELETE CASCADE,
  CONSTRAINT `fk_recommendation_recipient` FOREIGN KEY (`recipient_user_id`)
    REFERENCES `User` (`user_id`) ON DELETE CASCADE,
  CONSTRAINT `fk_recommendation_provider` FOREIGN KEY (`provider_id`)
    REFERENCES `ServiceProvider` (`provider_id`) ON DELETE CASCADE,
  CONSTRAINT `fk_recommendation_service` FOREIGN KEY (`service_id`)
    REFERENCES `Service` (`service_id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

-- Default service and product catalog.
START TRANSACTION;

INSERT INTO `Service` (`service_id`, `service`) VALUES
(1, 'Milk Delivery'),
(2, 'Garbage Collection'),
(3, 'Newspaper Delivery')
ON DUPLICATE KEY UPDATE `service_id` = `Service`.`service_id`;

INSERT INTO `Product` (`product_id`, `service_id`, `product_name`, `unit`, `language`) VALUES
-- Milk Products
(1,  1, 'Cow Milk', 'L', NULL),
(24, 1, 'Buffalo Milk', 'L', NULL),
(2,  1, 'Goat Milk', 'L', NULL),
(3,  1, 'Camel Milk', 'L', NULL),
(4,  1, 'Cheese', 'kg', NULL),
(5,  1, 'Butter / Ghee', 'kg', NULL),
(25, 1, 'Yogurt', 'kg', NULL),
(28, 1, 'Cow Ghee', 'kg', NULL),
(29, 1, 'Buffalo Ghee', 'kg', NULL),
(30, 1, 'Camel Ghee', 'kg', NULL),
(31, 1, 'Goat Ghee', 'kg', NULL),
-- Garbage Products
(6,  2, 'Garbage Collection', 'month', NULL),
(26, 2, 'Recyclable Waste', 'bag', NULL),
(27, 2, 'Bulk Waste', 'item', NULL),
-- Newspaper Products
(7,  3, 'Dawn', 'copy', 'EN'),
(8,  3, 'The News', 'copy', 'EN'),
(9,  3, 'Jang', 'copy', 'UR'),
(10, 3, 'Express', 'copy', 'UR'),
(11, 3, 'Tribune', 'copy', 'EN'),
(12, 3, 'Geo', 'copy', 'UR')
ON DUPLICATE KEY UPDATE `product_id` = `Product`.`product_id`;

COMMIT;
