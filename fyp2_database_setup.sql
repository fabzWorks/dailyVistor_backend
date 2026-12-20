-- =====================================================
-- FILE: fyp2_database_setup.sql
-- PURPOSE: MySQL schema ya demo environment ke setup statements yahan se run hote hain.
-- SCREEN / FEATURE: — fyp2_database_setup
-- PARENT / CALLER: MySQL client se setup, seed ya migration run hoti hai
-- RELATED FRONTEND: —
-- BACKEND CONTROLLER: —
-- BACKEND REPOSITORY: —
-- DATABASE TABLES: Shift, Address, ServiceProvider, Service, User
-- API ENDPOINTS: —
-- FUNCTIONALITIES: CREATE DATABASE, USE, SET, DROP TABLE Shift, DROP TABLE Address, DROP TABLE Service Provider, DROP TABLE Service, DROP TABLE User, CREATE TABLE User, CREATE TABLE Service, CREATE TABLE Service Provider, CREATE TABLE Shift, CREATE TABLE Address, INSERT Service, INSERT User
-- COMMON CHANGES: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- OFFLINE INDEX: PROJECT_OFFLINE_GUIDE.md. Ctrl + Shift + F se SEARCH ID dhoondo.
-- =====================================================

-- FYP2 database aur uski tables tayyar karne ki SQL script.

-- ==========================================================
-- FYP2 Database Setup & Seed Data Script
-- Run this anytime to reset/restore your database offline:
-- Command: mysql -u root -ptest1234 < fyp2_database_setup.sql
-- ==========================================================

-- =====================================================
-- START TASK: CREATE DATABASE
-- SEARCH ID: BACKEND_FYP2_DATABASE_SETUP_CREATE_DATABASE
-- =====================================================
-- PURPOSE: CREATE DATABASE ka schema ya demo data qadam chalana.
-- DATA SOURCE: Script ki current MySQL connection aur schema context.
-- WORKING: MySQL is block ke CREATE DATABASE statement ko isi script ka current schema aur variables ke sath chalata hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
CREATE DATABASE IF NOT EXISTS FYP2;
-- =====================================================
-- END TASK: CREATE DATABASE
-- SEARCH ID: BACKEND_FYP2_DATABASE_SETUP_CREATE_DATABASE
-- =====================================================
-- =====================================================
-- START TASK: USE
-- SEARCH ID: BACKEND_FYP2_DATABASE_SETUP_USE
-- =====================================================
-- PURPOSE: USE ka schema ya demo data qadam chalana.
-- DATA SOURCE: Script ki current MySQL connection aur schema context.
-- WORKING: MySQL is block ke USE statement ko isi script ka current schema aur variables ke sath chalata hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
USE FYP2;
-- =====================================================
-- END TASK: USE
-- SEARCH ID: BACKEND_FYP2_DATABASE_SETUP_USE
-- =====================================================

-- =====================================================
-- START TASK: SET
-- SEARCH ID: BACKEND_FYP2_DATABASE_SETUP_SET
-- =====================================================
-- PURPOSE: SET ka schema ya demo data qadam chalana.
-- DATA SOURCE: Script ki current MySQL connection aur schema context.
-- WORKING: MySQL is block ke SET statement ko isi script ka current schema aur variables ke sath chalata hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
SET FOREIGN_KEY_CHECKS = 0;
-- =====================================================
-- END TASK: SET
-- SEARCH ID: BACKEND_FYP2_DATABASE_SETUP_SET
-- =====================================================
-- =====================================================
-- START TASK: DROP TABLE SHIFT
-- SEARCH ID: BACKEND_FYP2_DATABASE_SETUP_DROP_TABLE_SHIFT
-- =====================================================
-- PURPOSE: DROP TABLE Shift ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context Shift hai.
-- WORKING: Statement matching schema ya rows ko remove karta hai. Is script ki seed/reset sequence mein related keys ka order zaroori hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
DROP TABLE IF EXISTS Shift;
-- =====================================================
-- END TASK: DROP TABLE SHIFT
-- SEARCH ID: BACKEND_FYP2_DATABASE_SETUP_DROP_TABLE_SHIFT
-- =====================================================
-- =====================================================
-- START TASK: DROP TABLE ADDRESS
-- SEARCH ID: BACKEND_FYP2_DATABASE_SETUP_DROP_TABLE_ADDRESS
-- =====================================================
-- PURPOSE: DROP TABLE Address ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context Address hai.
-- WORKING: Statement matching schema ya rows ko remove karta hai. Is script ki seed/reset sequence mein related keys ka order zaroori hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
DROP TABLE IF EXISTS Address;
-- =====================================================
-- END TASK: DROP TABLE ADDRESS
-- SEARCH ID: BACKEND_FYP2_DATABASE_SETUP_DROP_TABLE_ADDRESS
-- =====================================================
-- =====================================================
-- START TASK: DROP TABLE SERVICE PROVIDER
-- SEARCH ID: BACKEND_FYP2_DATABASE_SETUP_DROP_TABLE_SERVICE_PROVIDER
-- =====================================================
-- PURPOSE: DROP TABLE ServiceProvider ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context ServiceProvider hai.
-- WORKING: Statement matching schema ya rows ko remove karta hai. Is script ki seed/reset sequence mein related keys ka order zaroori hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
DROP TABLE IF EXISTS ServiceProvider;
-- =====================================================
-- END TASK: DROP TABLE SERVICE PROVIDER
-- SEARCH ID: BACKEND_FYP2_DATABASE_SETUP_DROP_TABLE_SERVICE_PROVIDER
-- =====================================================
-- =====================================================
-- START TASK: DROP TABLE SERVICE
-- SEARCH ID: BACKEND_FYP2_DATABASE_SETUP_DROP_TABLE_SERVICE
-- =====================================================
-- PURPOSE: DROP TABLE Service ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context Service hai.
-- WORKING: Statement matching schema ya rows ko remove karta hai. Is script ki seed/reset sequence mein related keys ka order zaroori hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
DROP TABLE IF EXISTS Service;
-- =====================================================
-- END TASK: DROP TABLE SERVICE
-- SEARCH ID: BACKEND_FYP2_DATABASE_SETUP_DROP_TABLE_SERVICE
-- =====================================================
-- =====================================================
-- START TASK: DROP TABLE USER
-- SEARCH ID: BACKEND_FYP2_DATABASE_SETUP_DROP_TABLE_USER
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
-- SEARCH ID: BACKEND_FYP2_DATABASE_SETUP_DROP_TABLE_USER
-- =====================================================
-- =====================================================
-- START TASK: SET
-- SEARCH ID: BACKEND_FYP2_DATABASE_SETUP_SET_2
-- =====================================================
-- PURPOSE: SET ka schema ya demo data qadam chalana.
-- DATA SOURCE: Script ki current MySQL connection aur schema context.
-- WORKING: MySQL is block ke SET statement ko isi script ka current schema aur variables ke sath chalata hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
SET FOREIGN_KEY_CHECKS = 1;
-- =====================================================
-- END TASK: SET
-- SEARCH ID: BACKEND_FYP2_DATABASE_SETUP_SET_2
-- =====================================================

-- 1. USER TABLE
-- =====================================================
-- START TASK: CREATE TABLE USER
-- SEARCH ID: BACKEND_FYP2_DATABASE_SETUP_CREATE_TABLE_USER
-- =====================================================
-- PURPOSE: CREATE TABLE User ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context User hai.
-- WORKING: Columns aur constraints table ka contract banate hain.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
CREATE TABLE `User` (
    user_id INT AUTO_INCREMENT PRIMARY KEY,
    user_name VARCHAR(100) NOT NULL,
    user_email VARCHAR(150) NOT NULL UNIQUE,
    user_password VARCHAR(255) NOT NULL,
    gender VARCHAR(10),
    contact_no VARCHAR(20),
    role ENUM('RESIDENT','PROVIDER') NOT NULL,
    user_image VARCHAR(255) DEFAULT NULL,
    created_at DATETIME DEFAULT CURRENT_TIMESTAMP
) ENGINE=InnoDB;
-- =====================================================
-- END TASK: CREATE TABLE USER
-- SEARCH ID: BACKEND_FYP2_DATABASE_SETUP_CREATE_TABLE_USER
-- =====================================================

-- 2. SERVICE TABLE
-- =====================================================
-- START TASK: CREATE TABLE SERVICE
-- SEARCH ID: BACKEND_FYP2_DATABASE_SETUP_CREATE_TABLE_SERVICE
-- =====================================================
-- PURPOSE: CREATE TABLE Service ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context Service hai.
-- WORKING: Columns aur constraints table ka contract banate hain.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
CREATE TABLE Service (
    service_id INT AUTO_INCREMENT PRIMARY KEY,
    service VARCHAR(100) NOT NULL UNIQUE
) ENGINE=InnoDB;
-- =====================================================
-- END TASK: CREATE TABLE SERVICE
-- SEARCH ID: BACKEND_FYP2_DATABASE_SETUP_CREATE_TABLE_SERVICE
-- =====================================================

-- 3. SERVICE PROVIDER TABLE
-- =====================================================
-- START TASK: CREATE TABLE SERVICE PROVIDER
-- SEARCH ID: BACKEND_FYP2_DATABASE_SETUP_CREATE_TABLE_SERVICE_PROVIDER
-- =====================================================
-- PURPOSE: CREATE TABLE ServiceProvider ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context ServiceProvider, User, Service hai.
-- WORKING: Columns aur constraints table ka contract banate hain. Key column(s): user_id, service_id. REFERENCES related table ki ID se record jorta hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
CREATE TABLE ServiceProvider (
    provider_id INT PRIMARY KEY AUTO_INCREMENT,
    user_id INT UNIQUE NOT NULL,
    service_radius_km INT NOT NULL,
    service_id INT NOT NULL,
    FOREIGN KEY (user_id)
        REFERENCES `User`(user_id)
        ON DELETE CASCADE,
    CONSTRAINT fk_service_provider_service
        FOREIGN KEY (service_id)
        REFERENCES Service(service_id)
        ON DELETE RESTRICT
) ENGINE=InnoDB;
-- =====================================================
-- END TASK: CREATE TABLE SERVICE PROVIDER
-- SEARCH ID: BACKEND_FYP2_DATABASE_SETUP_CREATE_TABLE_SERVICE_PROVIDER
-- =====================================================

-- 4. SHIFT TABLE
-- =====================================================
-- START TASK: CREATE TABLE SHIFT
-- SEARCH ID: BACKEND_FYP2_DATABASE_SETUP_CREATE_TABLE_SHIFT
-- =====================================================
-- PURPOSE: CREATE TABLE Shift ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context Shift, ServiceProvider hai.
-- WORKING: Columns aur constraints table ka contract banate hain. Key column(s): provider_id. REFERENCES related table ki ID se record jorta hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
CREATE TABLE Shift (
    shift_id INT PRIMARY KEY AUTO_INCREMENT,
    provider_id INT NOT NULL,
    start_time TIME NOT NULL,
    end_time TIME NOT NULL,
    days VARCHAR(100) NOT NULL,
    day VARCHAR(100) GENERATED ALWAYS AS (days) VIRTUAL,
    label VARCHAR(100),
    FOREIGN KEY (provider_id)
        REFERENCES ServiceProvider(provider_id)
        ON DELETE CASCADE
) ENGINE=InnoDB;
-- =====================================================
-- END TASK: CREATE TABLE SHIFT
-- SEARCH ID: BACKEND_FYP2_DATABASE_SETUP_CREATE_TABLE_SHIFT
-- =====================================================

-- 5. ADDRESS TABLE
-- =====================================================
-- START TASK: CREATE TABLE ADDRESS
-- SEARCH ID: BACKEND_FYP2_DATABASE_SETUP_CREATE_TABLE_ADDRESS
-- =====================================================
-- PURPOSE: CREATE TABLE Address ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context Address, User hai.
-- WORKING: Columns aur constraints table ka contract banate hain. Key column(s): user_id. REFERENCES related table ki ID se record jorta hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
CREATE TABLE Address (
    address_id INT PRIMARY KEY AUTO_INCREMENT,
    user_id INT NOT NULL,
    latitude DECIMAL(10,8) NOT NULL,
    longitude DECIMAL(11,8) NOT NULL,
    country VARCHAR(100),
    province VARCHAR(100),
    city VARCHAR(100),
    area VARCHAR(100),
    location_type VARCHAR(50),
    created_at DATETIME DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY (user_id)
        REFERENCES `User`(user_id)
        ON DELETE CASCADE
) ENGINE=InnoDB;
-- =====================================================
-- END TASK: CREATE TABLE ADDRESS
-- SEARCH ID: BACKEND_FYP2_DATABASE_SETUP_CREATE_TABLE_ADDRESS
-- =====================================================

-- ==========================================================
-- SEED DATA (Services, Resident, Providers, Addresses, Shifts)
-- ==========================================================

-- Services
-- =====================================================
-- START TASK: INSERT SERVICE
-- SEARCH ID: BACKEND_FYP2_DATABASE_SETUP_INSERT_SERVICE
-- =====================================================
-- PURPOSE: INSERT Service ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context Service hai.
-- WORKING: Column list ke order mein demo/reference rows save hoti hain. Linked ID values ko parent seed rows se match rakho.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
INSERT INTO Service (service_id, service) VALUES
(1, 'Milk Delivery'),
(2, 'Garbage Collector'),
(3, 'Newspaper Boy');
-- =====================================================
-- END TASK: INSERT SERVICE
-- SEARCH ID: BACKEND_FYP2_DATABASE_SETUP_INSERT_SERVICE
-- =====================================================

-- Users (1 Resident, 3 Providers)
-- =====================================================
-- START TASK: INSERT USER
-- SEARCH ID: BACKEND_FYP2_DATABASE_SETUP_INSERT_USER
-- =====================================================
-- PURPOSE: INSERT User ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context User hai.
-- WORKING: Column list ke order mein demo/reference rows save hoti hain. Linked ID values ko parent seed rows se match rakho.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
INSERT INTO `User` (user_id, user_name, user_email, user_password, gender, contact_no, role, user_image, created_at) VALUES
(1, 'Jahanzaib', 'jahanzaib.resident@gmail.com', 'Password123!', 'Male', '+923001234567', 'RESIDENT', NULL, NOW()),
(2, 'Muhammad Rashid', 'rashid.milk@gmail.com', 'Password123!', 'Male', '+923125551122', 'PROVIDER', NULL, NOW()),
(3, 'Tariq Mehmood', 'tariq.garbage@gmail.com', 'Password123!', 'Male', '+923334447788', 'PROVIDER', NULL, NOW()),
(4, 'Hamza Naveed', 'hamza.news@gmail.com', 'Password123!', 'Male', '+923456669900', 'PROVIDER', NULL, NOW());
-- =====================================================
-- END TASK: INSERT USER
-- SEARCH ID: BACKEND_FYP2_DATABASE_SETUP_INSERT_USER
-- =====================================================

-- Addresses (Rawalpindi location)
-- =====================================================
-- START TASK: INSERT ADDRESS
-- SEARCH ID: BACKEND_FYP2_DATABASE_SETUP_INSERT_ADDRESS
-- =====================================================
-- PURPOSE: INSERT Address ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context Address hai.
-- WORKING: Column list ke order mein demo/reference rows save hoti hain. Linked ID values ko parent seed rows se match rakho.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
INSERT INTO Address (address_id, user_id, latitude, longitude, country, province, city, area, location_type, created_at) VALUES
(1, 1, 33.65411671, 73.08904356, 'Pakistan', 'Punjab', 'Rawalpindi', 'Gali # 14, Sector # 4, Khushboo Welfare Society, Shamsabad', 'Home', NOW()),
(2, 2, 33.65720000, 73.08650000, 'Pakistan', 'Punjab', 'Rawalpindi', 'Block B, Satellite Town, Near Commercial Market', 'Shop', NOW()),
(3, 3, 33.65150000, 73.09200000, 'Pakistan', 'Punjab', 'Rawalpindi', 'Main Road, Dhok Kala Khan', 'Office', NOW()),
(4, 4, 33.64950000, 73.08450000, 'Pakistan', 'Punjab', 'Rawalpindi', 'Murree Road, Near Arid Agriculture University', 'Distribution Hub', NOW());
-- =====================================================
-- END TASK: INSERT ADDRESS
-- SEARCH ID: BACKEND_FYP2_DATABASE_SETUP_INSERT_ADDRESS
-- =====================================================

-- Service Providers
-- =====================================================
-- START TASK: INSERT SERVICE PROVIDER
-- SEARCH ID: BACKEND_FYP2_DATABASE_SETUP_INSERT_SERVICE_PROVIDER
-- =====================================================
-- PURPOSE: INSERT ServiceProvider ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context ServiceProvider hai.
-- WORKING: Column list ke order mein demo/reference rows save hoti hain. Linked ID values ko parent seed rows se match rakho.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
INSERT INTO ServiceProvider (provider_id, user_id, service_radius_km, service_id) VALUES
(1, 2, 10, 1), -- Muhammad Rashid -> Milk Delivery (10 km radius)
(2, 3, 8, 2),  -- Tariq Mehmood -> Garbage Collector (8 km radius)
(3, 4, 12, 3); -- Hamza Naveed -> Newspaper Boy (12 km radius)
-- =====================================================
-- END TASK: INSERT SERVICE PROVIDER
-- SEARCH ID: BACKEND_FYP2_DATABASE_SETUP_INSERT_SERVICE_PROVIDER
-- =====================================================

-- Shifts
-- =====================================================
-- START TASK: INSERT SHIFT
-- SEARCH ID: BACKEND_FYP2_DATABASE_SETUP_INSERT_SHIFT
-- =====================================================
-- PURPOSE: INSERT Shift ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context Shift hai.
-- WORKING: Column list ke order mein demo/reference rows save hoti hain. Linked ID values ko parent seed rows se match rakho.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
INSERT INTO Shift (shift_id, provider_id, start_time, end_time, days, label) VALUES
(1, 1, '05:30:00', '08:00:00', 'Mon,Tue,Wed,Thu,Fri,Sat,Sun', 'Early Morning Milk Delivery'),
(2, 1, '17:00:00', '19:30:00', 'Mon,Tue,Wed,Thu,Fri,Sat,Sun', 'Evening Fresh Milk Delivery'),
(3, 2, '08:30:00', '11:30:00', 'Mon,Tue,Wed,Thu,Fri,Sat', 'Morning Waste Collection'),
(4, 3, '06:00:00', '09:00:00', 'Mon,Tue,Wed,Thu,Fri,Sat,Sun', 'Dawn Newspaper Distribution');
-- =====================================================
-- END TASK: INSERT SHIFT
-- SEARCH ID: BACKEND_FYP2_DATABASE_SETUP_INSERT_SHIFT
-- =====================================================
