-- =====================================================
-- FILE: 01_schema_all_tables.sql
-- PURPOSE: MySQL schema ya demo environment ke setup statements yahan se run hote hain.
-- SCREEN / FEATURE: — 01_schema_all_tables
-- PARENT / CALLER: MySQL client se setup, seed ya migration run hoti hai
-- RELATED FRONTEND: —
-- BACKEND CONTROLLER: —
-- BACKEND REPOSITORY: —
-- DATABASE TABLES: Rating, Notification, Payment, OutOfStation, Alternate, Attendance, Subscription, ServiceRequest, ProviderPrice, Product, Shift, ServiceProvider, Service, Address, User
-- API ENDPOINTS: —
-- FUNCTIONALITIES: CREATE DATABASE, USE, SET, DROP TABLE Rating, DROP TABLE Notification, DROP TABLE Payment, DROP TABLE Out Of Station, DROP TABLE Alternate, DROP TABLE Attendance, DROP TABLE Subscription, DROP TABLE Service Request, DROP TABLE Provider Price, DROP TABLE Product, DROP TABLE Shift, DROP TABLE Service Provider
-- COMMON CHANGES: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- OFFLINE INDEX: PROJECT_OFFLINE_GUIDE.md. Ctrl + Shift + F se SEARCH ID dhoondo.
-- =====================================================

-- App chalane ke liye MySQL ki tables aur unke relations banata hai.

-- ====================================================================================
-- FYP 2 - SMART VISITOR SYSTEM
-- Complete Database Schema Setup (All 15 Tables)
-- ====================================================================================
-- This script safely drops existing tables (in foreign key order) and recreates
-- all 15 tables with exact data types, constraints, and relationships.
-- ====================================================================================

-- =====================================================
-- START TASK: CREATE DATABASE
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_CREATE_DATABASE
-- =====================================================
-- PURPOSE: CREATE DATABASE ka schema ya demo data qadam chalana.
-- DATA SOURCE: Script ki current MySQL connection aur schema context.
-- WORKING: MySQL is block ke CREATE DATABASE statement ko isi script ka current schema aur variables ke sath chalata hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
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
-- =====================================================
-- END TASK: USE
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_USE
-- =====================================================

-- =====================================================
-- START TASK: SET
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_SET
-- =====================================================
-- PURPOSE: SET ka schema ya demo data qadam chalana.
-- DATA SOURCE: Script ki current MySQL connection aur schema context.
-- WORKING: MySQL is block ke SET statement ko isi script ka current schema aur variables ke sath chalata hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
SET @OLD_FOREIGN_KEY_CHECKS = @@FOREIGN_KEY_CHECKS;
SET FOREIGN_KEY_CHECKS = 0;
-- =====================================================
-- END TASK: SET
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_SET
-- =====================================================

-- ------------------------------------------------------------------------------------
-- Drop Existing Tables (Reverse Dependency Order)
-- ------------------------------------------------------------------------------------
-- =====================================================
-- START TASK: DROP TABLE RATING
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_DROP_TABLE_RATING
-- =====================================================
-- PURPOSE: DROP TABLE Rating ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context Rating hai.
-- WORKING: Statement matching schema ya rows ko remove karta hai. Is script ki seed/reset sequence mein related keys ka order zaroori hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
DROP TABLE IF EXISTS `Rating`;
-- =====================================================
-- END TASK: DROP TABLE RATING
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_DROP_TABLE_RATING
-- =====================================================
-- =====================================================
-- START TASK: DROP TABLE NOTIFICATION
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_DROP_TABLE_NOTIFICATION
-- =====================================================
-- PURPOSE: DROP TABLE Notification ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context Notification hai.
-- WORKING: Statement matching schema ya rows ko remove karta hai. Is script ki seed/reset sequence mein related keys ka order zaroori hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
DROP TABLE IF EXISTS `Notification`;
-- =====================================================
-- END TASK: DROP TABLE NOTIFICATION
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_DROP_TABLE_NOTIFICATION
-- =====================================================
-- =====================================================
-- START TASK: DROP TABLE PAYMENT
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_DROP_TABLE_PAYMENT
-- =====================================================
-- PURPOSE: DROP TABLE Payment ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context Payment hai.
-- WORKING: Statement matching schema ya rows ko remove karta hai. Is script ki seed/reset sequence mein related keys ka order zaroori hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
DROP TABLE IF EXISTS `Payment`;
-- =====================================================
-- END TASK: DROP TABLE PAYMENT
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_DROP_TABLE_PAYMENT
-- =====================================================
-- =====================================================
-- START TASK: DROP TABLE OUT OF STATION
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_DROP_TABLE_OUT_OF_STATION
-- =====================================================
-- PURPOSE: DROP TABLE OutOfStation ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context OutOfStation hai.
-- WORKING: Statement matching schema ya rows ko remove karta hai. Is script ki seed/reset sequence mein related keys ka order zaroori hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
DROP TABLE IF EXISTS `OutOfStation`;
-- =====================================================
-- END TASK: DROP TABLE OUT OF STATION
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_DROP_TABLE_OUT_OF_STATION
-- =====================================================
-- =====================================================
-- START TASK: DROP TABLE ALTERNATE
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_DROP_TABLE_ALTERNATE
-- =====================================================
-- PURPOSE: DROP TABLE Alternate ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context Alternate hai.
-- WORKING: Statement matching schema ya rows ko remove karta hai. Is script ki seed/reset sequence mein related keys ka order zaroori hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
DROP TABLE IF EXISTS `Alternate`;
-- =====================================================
-- END TASK: DROP TABLE ALTERNATE
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_DROP_TABLE_ALTERNATE
-- =====================================================
-- =====================================================
-- START TASK: DROP TABLE ATTENDANCE
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_DROP_TABLE_ATTENDANCE
-- =====================================================
-- PURPOSE: DROP TABLE Attendance ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context Attendance hai.
-- WORKING: Statement matching schema ya rows ko remove karta hai. Is script ki seed/reset sequence mein related keys ka order zaroori hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
DROP TABLE IF EXISTS `Attendance`;
-- =====================================================
-- END TASK: DROP TABLE ATTENDANCE
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_DROP_TABLE_ATTENDANCE
-- =====================================================
-- =====================================================
-- START TASK: DROP TABLE SUBSCRIPTION
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_DROP_TABLE_SUBSCRIPTION
-- =====================================================
-- PURPOSE: DROP TABLE Subscription ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context Subscription hai.
-- WORKING: Statement matching schema ya rows ko remove karta hai. Is script ki seed/reset sequence mein related keys ka order zaroori hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
DROP TABLE IF EXISTS `Subscription`;
-- =====================================================
-- END TASK: DROP TABLE SUBSCRIPTION
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_DROP_TABLE_SUBSCRIPTION
-- =====================================================
-- =====================================================
-- START TASK: DROP TABLE SERVICE REQUEST
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_DROP_TABLE_SERVICE_REQUEST
-- =====================================================
-- PURPOSE: DROP TABLE ServiceRequest ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context ServiceRequest hai.
-- WORKING: Statement matching schema ya rows ko remove karta hai. Is script ki seed/reset sequence mein related keys ka order zaroori hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
DROP TABLE IF EXISTS `ServiceRequest`;
-- =====================================================
-- END TASK: DROP TABLE SERVICE REQUEST
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_DROP_TABLE_SERVICE_REQUEST
-- =====================================================
-- =====================================================
-- START TASK: DROP TABLE PROVIDER PRICE
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_DROP_TABLE_PROVIDER_PRICE
-- =====================================================
-- PURPOSE: DROP TABLE ProviderPrice ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context ProviderPrice hai.
-- WORKING: Statement matching schema ya rows ko remove karta hai. Is script ki seed/reset sequence mein related keys ka order zaroori hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
DROP TABLE IF EXISTS `ProviderPrice`;
-- =====================================================
-- END TASK: DROP TABLE PROVIDER PRICE
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_DROP_TABLE_PROVIDER_PRICE
-- =====================================================
-- =====================================================
-- START TASK: DROP TABLE PRODUCT
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_DROP_TABLE_PRODUCT
-- =====================================================
-- PURPOSE: DROP TABLE Product ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context Product hai.
-- WORKING: Statement matching schema ya rows ko remove karta hai. Is script ki seed/reset sequence mein related keys ka order zaroori hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
DROP TABLE IF EXISTS `Product`;
-- =====================================================
-- END TASK: DROP TABLE PRODUCT
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_DROP_TABLE_PRODUCT
-- =====================================================
-- =====================================================
-- START TASK: DROP TABLE SHIFT
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_DROP_TABLE_SHIFT
-- =====================================================
-- PURPOSE: DROP TABLE Shift ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context Shift hai.
-- WORKING: Statement matching schema ya rows ko remove karta hai. Is script ki seed/reset sequence mein related keys ka order zaroori hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
DROP TABLE IF EXISTS `Shift`;
-- =====================================================
-- END TASK: DROP TABLE SHIFT
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_DROP_TABLE_SHIFT
-- =====================================================
-- =====================================================
-- START TASK: DROP TABLE SERVICE PROVIDER
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_DROP_TABLE_SERVICE_PROVIDER
-- =====================================================
-- PURPOSE: DROP TABLE ServiceProvider ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context ServiceProvider hai.
-- WORKING: Statement matching schema ya rows ko remove karta hai. Is script ki seed/reset sequence mein related keys ka order zaroori hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
DROP TABLE IF EXISTS `ServiceProvider`;
-- =====================================================
-- END TASK: DROP TABLE SERVICE PROVIDER
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_DROP_TABLE_SERVICE_PROVIDER
-- =====================================================
-- =====================================================
-- START TASK: DROP TABLE SERVICE
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_DROP_TABLE_SERVICE
-- =====================================================
-- PURPOSE: DROP TABLE Service ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context Service hai.
-- WORKING: Statement matching schema ya rows ko remove karta hai. Is script ki seed/reset sequence mein related keys ka order zaroori hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
DROP TABLE IF EXISTS `Service`;
-- =====================================================
-- END TASK: DROP TABLE SERVICE
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_DROP_TABLE_SERVICE
-- =====================================================
-- =====================================================
-- START TASK: DROP TABLE ADDRESS
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_DROP_TABLE_ADDRESS
-- =====================================================
-- PURPOSE: DROP TABLE Address ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context Address hai.
-- WORKING: Statement matching schema ya rows ko remove karta hai. Is script ki seed/reset sequence mein related keys ka order zaroori hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
DROP TABLE IF EXISTS `Address`;
-- =====================================================
-- END TASK: DROP TABLE ADDRESS
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_DROP_TABLE_ADDRESS
-- =====================================================
-- =====================================================
-- START TASK: DROP TABLE USER
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_DROP_TABLE_USER
-- =====================================================
-- PURPOSE: DROP TABLE User ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context User hai.
-- WORKING: Statement matching schema ya rows ko remove karta hai. Is script ki seed/reset sequence mein related keys ka order zaroori hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
DROP TABLE IF EXISTS `User`;
-- =====================================================
-- END TASK: DROP TABLE USER
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_DROP_TABLE_USER
-- =====================================================

-- ====================================================================================
-- 1. USER TABLE
-- Stores both Residents and Service Providers with authentication & radius
-- ====================================================================================
-- =====================================================
-- START TASK: CREATE TABLE USER
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_CREATE_TABLE_USER
-- =====================================================
-- PURPOSE: CREATE TABLE User ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context User hai.
-- WORKING: Columns aur constraints table ka contract banate hain. Key column(s): user_id.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
CREATE TABLE `User` (
  `user_id` INT NOT NULL AUTO_INCREMENT,
  `user_name` VARCHAR(100) NOT NULL,
  `user_email` VARCHAR(150) NOT NULL,
  `user_password` VARCHAR(255) NOT NULL,
  `gender` VARCHAR(10) DEFAULT NULL,
  `contact_no` VARCHAR(20) DEFAULT NULL,
  `role` ENUM('RESIDENT', 'PROVIDER') NOT NULL,
  `user_image` VARCHAR(255) DEFAULT NULL,
  `alert_radius_meters` INT DEFAULT 200,
  `created_at` DATETIME DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`user_id`),
  UNIQUE KEY `uk_user_email` (`user_email`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
-- =====================================================
-- END TASK: CREATE TABLE USER
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_CREATE_TABLE_USER
-- =====================================================

-- ====================================================================================
-- 2. ADDRESS TABLE
-- Physical location, lat/lng coordinates, city and area for geofencing
-- ====================================================================================
-- =====================================================
-- START TASK: CREATE TABLE ADDRESS
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_CREATE_TABLE_ADDRESS
-- =====================================================
-- PURPOSE: CREATE TABLE Address ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context Address, User hai.
-- WORKING: Columns aur constraints table ka contract banate hain. Key column(s): address_id, user_id. REFERENCES related table ki ID se record jorta hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
CREATE TABLE `Address` (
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
-- =====================================================
-- END TASK: CREATE TABLE ADDRESS
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_CREATE_TABLE_ADDRESS
-- =====================================================

-- ====================================================================================
-- 3. SERVICE TABLE
-- Master categories of daily recurring services (Milk, Newspaper, Garbage, etc.)
-- ====================================================================================
-- =====================================================
-- START TASK: CREATE TABLE SERVICE
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_CREATE_TABLE_SERVICE
-- =====================================================
-- PURPOSE: CREATE TABLE Service ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context Service hai.
-- WORKING: Columns aur constraints table ka contract banate hain. Key column(s): service_id.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
CREATE TABLE `Service` (
  `service_id` INT NOT NULL AUTO_INCREMENT,
  `service` VARCHAR(100) NOT NULL,
  PRIMARY KEY (`service_id`),
  UNIQUE KEY `uk_service_name` (`service`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
-- =====================================================
-- END TASK: CREATE TABLE SERVICE
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_CREATE_TABLE_SERVICE
-- =====================================================

-- ====================================================================================
-- 4. SERVICE PROVIDER TABLE
-- Provider profile linking a User to their primary Service, radius, and rating
-- ====================================================================================
-- =====================================================
-- START TASK: CREATE TABLE SERVICE PROVIDER
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_CREATE_TABLE_SERVICE_PROVIDER
-- =====================================================
-- PURPOSE: CREATE TABLE ServiceProvider ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context ServiceProvider, User, Service hai.
-- WORKING: Columns aur constraints table ka contract banate hain. Key column(s): provider_id, user_id, service_id. REFERENCES related table ki ID se record jorta hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
CREATE TABLE `ServiceProvider` (
  `provider_id` INT NOT NULL AUTO_INCREMENT,
  `user_id` INT NOT NULL,
  `service_id` INT NOT NULL,
  `service_radius_km` INT NOT NULL DEFAULT 5,
  `rating` DECIMAL(2, 1) NOT NULL DEFAULT 4.8,
  PRIMARY KEY (`provider_id`),
  UNIQUE KEY `uk_provider_user` (`user_id`),
  KEY `idx_provider_service` (`service_id`),
  CONSTRAINT `fk_sp_user` FOREIGN KEY (`user_id`)
    REFERENCES `User` (`user_id`) ON DELETE CASCADE,
  CONSTRAINT `fk_sp_service` FOREIGN KEY (`service_id`)
    REFERENCES `Service` (`service_id`) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
-- =====================================================
-- END TASK: CREATE TABLE SERVICE PROVIDER
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_CREATE_TABLE_SERVICE_PROVIDER
-- =====================================================

-- ====================================================================================
-- 5. SHIFT TABLE
-- Operating hours, delivery time windows, and active days for providers
-- ====================================================================================
-- =====================================================
-- START TASK: CREATE TABLE SHIFT
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_CREATE_TABLE_SHIFT
-- =====================================================
-- PURPOSE: CREATE TABLE Shift ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context Shift, ServiceProvider hai.
-- WORKING: Columns aur constraints table ka contract banate hain. Key column(s): shift_id, provider_id. REFERENCES related table ki ID se record jorta hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
CREATE TABLE `Shift` (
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
-- =====================================================
-- END TASK: CREATE TABLE SHIFT
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_CREATE_TABLE_SHIFT
-- =====================================================

-- ====================================================================================
-- 6. PRODUCT TABLE
-- Specific items offered under each service (Cow Milk, Buffalo Milk, Dawn, etc.)
-- ====================================================================================
-- =====================================================
-- START TASK: CREATE TABLE PRODUCT
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_CREATE_TABLE_PRODUCT
-- =====================================================
-- PURPOSE: CREATE TABLE Product ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context Product, Service hai.
-- WORKING: Columns aur constraints table ka contract banate hain. Key column(s): product_id, service_id. REFERENCES related table ki ID se record jorta hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
CREATE TABLE `Product` (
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
-- =====================================================
-- END TASK: CREATE TABLE PRODUCT
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_CREATE_TABLE_PRODUCT
-- =====================================================

-- ====================================================================================
-- 7. PROVIDER PRICE TABLE
-- Provider custom pricing rate card per product (e.g. Rs. 150/L)
-- ====================================================================================
-- =====================================================
-- START TASK: CREATE TABLE PROVIDER PRICE
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_CREATE_TABLE_PROVIDER_PRICE
-- =====================================================
-- PURPOSE: CREATE TABLE ProviderPrice ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context ProviderPrice, ServiceProvider, Product hai.
-- WORKING: Columns aur constraints table ka contract banate hain. Key column(s): price_id, provider_id, product_id. REFERENCES related table ki ID se record jorta hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
CREATE TABLE `ProviderPrice` (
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
-- =====================================================
-- END TASK: CREATE TABLE PROVIDER PRICE
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_CREATE_TABLE_PROVIDER_PRICE
-- =====================================================

-- ====================================================================================
-- 8. SERVICE REQUEST TABLE
-- Resident requests sent to providers (Pending, Accepted, Rejected)
-- ====================================================================================
-- =====================================================
-- START TASK: CREATE TABLE SERVICE REQUEST
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_CREATE_TABLE_SERVICE_REQUEST
-- =====================================================
-- PURPOSE: CREATE TABLE ServiceRequest ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context ServiceRequest, User, ServiceProvider, Service hai.
-- WORKING: Columns aur constraints table ka contract banate hain. Key column(s): request_id, resident_id, provider_id, service_id. REFERENCES related table ki ID se record jorta hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
CREATE TABLE `ServiceRequest` (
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
-- =====================================================
-- END TASK: CREATE TABLE SERVICE REQUEST
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_CREATE_TABLE_SERVICE_REQUEST
-- =====================================================

-- ====================================================================================
-- 9. SUBSCRIPTION TABLE
-- Active contract created when a provider accepts a ServiceRequest
-- ====================================================================================
-- =====================================================
-- START TASK: CREATE TABLE SUBSCRIPTION
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_CREATE_TABLE_SUBSCRIPTION
-- =====================================================
-- PURPOSE: CREATE TABLE Subscription ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context Subscription, ServiceRequest, User, ServiceProvider, Service hai.
-- WORKING: Columns aur constraints table ka contract banate hain. Key column(s): subscription_id, request_id, resident_id, provider_id, service_id. REFERENCES related table ki ID se record jorta hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
CREATE TABLE `Subscription` (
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
-- =====================================================
-- END TASK: CREATE TABLE SUBSCRIPTION
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_CREATE_TABLE_SUBSCRIPTION
-- =====================================================

-- ====================================================================================
-- 10. ATTENDANCE TABLE
-- Daily delivery log, handshake status, and single-day adjustment requests
-- ====================================================================================
-- =====================================================
-- START TASK: CREATE TABLE ATTENDANCE
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_CREATE_TABLE_ATTENDANCE
-- =====================================================
-- PURPOSE: CREATE TABLE Attendance ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context Attendance, Subscription hai.
-- WORKING: Columns aur constraints table ka contract banate hain. Key column(s): attendance_id, subscription_id. REFERENCES related table ki ID se record jorta hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
CREATE TABLE `Attendance` (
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
-- =====================================================
-- END TASK: CREATE TABLE ATTENDANCE
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_CREATE_TABLE_ATTENDANCE
-- =====================================================

-- ====================================================================================
-- 11. ALTERNATE TABLE
-- Trusted neighbours or peer colleagues assigned during out-of-station periods
-- ====================================================================================
-- =====================================================
-- START TASK: CREATE TABLE ALTERNATE
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_CREATE_TABLE_ALTERNATE
-- =====================================================
-- PURPOSE: CREATE TABLE Alternate ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context Alternate, User hai.
-- WORKING: Columns aur constraints table ka contract banate hain. Key column(s): alternate_id, user_id. REFERENCES related table ki ID se record jorta hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
CREATE TABLE `Alternate` (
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
  PRIMARY KEY (`alternate_id`),
  KEY `idx_alt_user` (`user_id`),
  CONSTRAINT `fk_alt_user` FOREIGN KEY (`user_id`)
    REFERENCES `User` (`user_id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
-- =====================================================
-- END TASK: CREATE TABLE ALTERNATE
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_CREATE_TABLE_ALTERNATE
-- =====================================================

-- ====================================================================================
-- 12. OUT OF STATION TABLE
-- Resident vacations or provider leave records (Pause or Redirect delivery)
-- ====================================================================================
-- =====================================================
-- START TASK: CREATE TABLE OUT OF STATION
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_CREATE_TABLE_OUT_OF_STATION
-- =====================================================
-- PURPOSE: CREATE TABLE OutOfStation ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context OutOfStation, User, Subscription, Alternate hai.
-- WORKING: Columns aur constraints table ka contract banate hain. Key column(s): oos_id, user_id, subscription_id, alternate_id. REFERENCES related table ki ID se record jorta hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
CREATE TABLE `OutOfStation` (
  `oos_id` INT NOT NULL AUTO_INCREMENT,
  `user_id` INT NOT NULL,
  `user_role` ENUM('RESIDENT', 'PROVIDER') NOT NULL,
  `subscription_id` INT DEFAULT NULL,
  `start_date` DATE NOT NULL,
  `end_date` DATE NOT NULL,
  `action` ENUM('PAUSE', 'ALTERNATE') NOT NULL DEFAULT 'PAUSE',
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
-- =====================================================
-- END TASK: CREATE TABLE OUT OF STATION
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_CREATE_TABLE_OUT_OF_STATION
-- =====================================================

-- ====================================================================================
-- 13. PAYMENT TABLE
-- Monthly / periodic settlement records for completed visits
-- ====================================================================================
-- =====================================================
-- START TASK: CREATE TABLE PAYMENT
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_CREATE_TABLE_PAYMENT
-- =====================================================
-- PURPOSE: CREATE TABLE Payment ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context Payment, Subscription hai.
-- WORKING: Columns aur constraints table ka contract banate hain. Key column(s): payment_id, subscription_id. REFERENCES related table ki ID se record jorta hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
CREATE TABLE `Payment` (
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
-- =====================================================
-- END TASK: CREATE TABLE PAYMENT
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_CREATE_TABLE_PAYMENT
-- =====================================================

-- ====================================================================================
-- 14. NOTIFICATION TABLE
-- In-app notifications sent to residents & providers for arrivals, payments, etc.
-- ====================================================================================
-- =====================================================
-- START TASK: CREATE TABLE NOTIFICATION
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_CREATE_TABLE_NOTIFICATION
-- =====================================================
-- PURPOSE: CREATE TABLE Notification ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context Notification, User hai.
-- WORKING: Columns aur constraints table ka contract banate hain. Key column(s): notification_id, user_id. REFERENCES related table ki ID se record jorta hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
CREATE TABLE `Notification` (
  `notification_id` INT NOT NULL AUTO_INCREMENT,
  `user_id` INT NOT NULL,
  `title` VARCHAR(100) NOT NULL,
  `message` VARCHAR(500) NOT NULL,
  `type` ENUM('REQUEST', 'VISIT', 'ARRIVAL', 'COMPLETION', 'ALTERNATE', 'OUT_OF_STATION', 'PAYMENT') NOT NULL DEFAULT 'VISIT',
  `is_read` TINYINT(1) NOT NULL DEFAULT 0,
  `created_at` DATETIME DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`notification_id`),
  KEY `idx_notif_user` (`user_id`),
  CONSTRAINT `fk_notif_user` FOREIGN KEY (`user_id`)
    REFERENCES `User` (`user_id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
-- =====================================================
-- END TASK: CREATE TABLE NOTIFICATION
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_CREATE_TABLE_NOTIFICATION
-- =====================================================

-- ====================================================================================
-- 15. RATING TABLE
-- Resident ratings and reviews submitted upon service completion
-- ====================================================================================
-- =====================================================
-- START TASK: CREATE TABLE RATING
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_CREATE_TABLE_RATING
-- =====================================================
-- PURPOSE: CREATE TABLE Rating ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context Rating, Subscription, ServiceProvider, User hai.
-- WORKING: Columns aur constraints table ka contract banate hain. Key column(s): rating_id, subscription_id, provider_id, resident_user_id. REFERENCES related table ki ID se record jorta hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
CREATE TABLE `Rating` (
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
-- =====================================================
-- END TASK: CREATE TABLE RATING
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_CREATE_TABLE_RATING
-- =====================================================

-- =====================================================
-- START TASK: SET
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_SET_2
-- =====================================================
-- PURPOSE: SET ka schema ya demo data qadam chalana.
-- DATA SOURCE: Script ki current MySQL connection aur schema context.
-- WORKING: MySQL is block ke SET statement ko isi script ka current schema aur variables ke sath chalata hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
SET FOREIGN_KEY_CHECKS = @OLD_FOREIGN_KEY_CHECKS;
-- =====================================================
-- END TASK: SET
-- SEARCH ID: BACKEND_01_SCHEMA_ALL_TABLES_SET_2
-- =====================================================
