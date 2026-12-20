-- =====================================================
-- FILE: 02_seed_demo_data.sql
-- PURPOSE: Database mein demo/reference records insert karta hai.
-- SCREEN / FEATURE: — 02_seed_demo_data
-- PARENT / CALLER: MySQL client se setup, seed ya migration run hoti hai
-- RELATED FRONTEND: —
-- BACKEND CONTROLLER: —
-- BACKEND REPOSITORY: —
-- DATABASE TABLES: Rating, Notification, Payment, OutOfStation, Alternate, Attendance, Subscription, ServiceRequest, ProviderPrice, Product, Shift, ServiceProvider, Service, Address, User
-- API ENDPOINTS: —
-- FUNCTIONALITIES: USE, SET, TRUNCATE Rating, TRUNCATE Notification, TRUNCATE Payment, TRUNCATE Out Of Station, TRUNCATE Alternate, TRUNCATE Attendance, TRUNCATE Subscription, TRUNCATE Service Request, TRUNCATE Provider Price, TRUNCATE Product, TRUNCATE Shift, TRUNCATE Service Provider, TRUNCATE Service
-- COMMON CHANGES: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- OFFLINE INDEX: PROJECT_OFFLINE_GUIDE.md. Ctrl + Shift + F se SEARCH ID dhoondo.
-- =====================================================

-- Local demo ke liye tables mein sample data insert karta hai.

-- ====================================================================================
-- FYP 2 - SMART VISITOR SYSTEM
-- Complete Seed Data Script (All 15 Tables)
-- ====================================================================================

-- =====================================================
-- START TASK: USE
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_USE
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
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_USE
-- =====================================================

-- =====================================================
-- START TASK: SET
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_SET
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
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_SET
-- =====================================================

-- Clean existing data
-- =====================================================
-- START TASK: TRUNCATE RATING
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_TRUNCATE_RATING
-- =====================================================
-- PURPOSE: TRUNCATE Rating ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context Rating hai.
-- WORKING: Statement matching schema ya rows ko remove karta hai. Is script ki seed/reset sequence mein related keys ka order zaroori hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
TRUNCATE TABLE `Rating`;
-- =====================================================
-- END TASK: TRUNCATE RATING
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_TRUNCATE_RATING
-- =====================================================
-- =====================================================
-- START TASK: TRUNCATE NOTIFICATION
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_TRUNCATE_NOTIFICATION
-- =====================================================
-- PURPOSE: TRUNCATE Notification ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context Notification hai.
-- WORKING: Statement matching schema ya rows ko remove karta hai. Is script ki seed/reset sequence mein related keys ka order zaroori hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
TRUNCATE TABLE `Notification`;
-- =====================================================
-- END TASK: TRUNCATE NOTIFICATION
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_TRUNCATE_NOTIFICATION
-- =====================================================
-- =====================================================
-- START TASK: TRUNCATE PAYMENT
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_TRUNCATE_PAYMENT
-- =====================================================
-- PURPOSE: TRUNCATE Payment ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context Payment hai.
-- WORKING: Statement matching schema ya rows ko remove karta hai. Is script ki seed/reset sequence mein related keys ka order zaroori hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
TRUNCATE TABLE `Payment`;
-- =====================================================
-- END TASK: TRUNCATE PAYMENT
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_TRUNCATE_PAYMENT
-- =====================================================
-- =====================================================
-- START TASK: TRUNCATE OUT OF STATION
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_TRUNCATE_OUT_OF_STATION
-- =====================================================
-- PURPOSE: TRUNCATE OutOfStation ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context OutOfStation hai.
-- WORKING: Statement matching schema ya rows ko remove karta hai. Is script ki seed/reset sequence mein related keys ka order zaroori hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
TRUNCATE TABLE `OutOfStation`;
-- =====================================================
-- END TASK: TRUNCATE OUT OF STATION
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_TRUNCATE_OUT_OF_STATION
-- =====================================================
-- =====================================================
-- START TASK: TRUNCATE ALTERNATE
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_TRUNCATE_ALTERNATE
-- =====================================================
-- PURPOSE: TRUNCATE Alternate ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context Alternate hai.
-- WORKING: Statement matching schema ya rows ko remove karta hai. Is script ki seed/reset sequence mein related keys ka order zaroori hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
TRUNCATE TABLE `Alternate`;
-- =====================================================
-- END TASK: TRUNCATE ALTERNATE
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_TRUNCATE_ALTERNATE
-- =====================================================
-- =====================================================
-- START TASK: TRUNCATE ATTENDANCE
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_TRUNCATE_ATTENDANCE
-- =====================================================
-- PURPOSE: TRUNCATE Attendance ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context Attendance hai.
-- WORKING: Statement matching schema ya rows ko remove karta hai. Is script ki seed/reset sequence mein related keys ka order zaroori hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
TRUNCATE TABLE `Attendance`;
-- =====================================================
-- END TASK: TRUNCATE ATTENDANCE
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_TRUNCATE_ATTENDANCE
-- =====================================================
-- =====================================================
-- START TASK: TRUNCATE SUBSCRIPTION
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_TRUNCATE_SUBSCRIPTION
-- =====================================================
-- PURPOSE: TRUNCATE Subscription ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context Subscription hai.
-- WORKING: Statement matching schema ya rows ko remove karta hai. Is script ki seed/reset sequence mein related keys ka order zaroori hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
TRUNCATE TABLE `Subscription`;
-- =====================================================
-- END TASK: TRUNCATE SUBSCRIPTION
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_TRUNCATE_SUBSCRIPTION
-- =====================================================
-- =====================================================
-- START TASK: TRUNCATE SERVICE REQUEST
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_TRUNCATE_SERVICE_REQUEST
-- =====================================================
-- PURPOSE: TRUNCATE ServiceRequest ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context ServiceRequest hai.
-- WORKING: Statement matching schema ya rows ko remove karta hai. Is script ki seed/reset sequence mein related keys ka order zaroori hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
TRUNCATE TABLE `ServiceRequest`;
-- =====================================================
-- END TASK: TRUNCATE SERVICE REQUEST
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_TRUNCATE_SERVICE_REQUEST
-- =====================================================
-- =====================================================
-- START TASK: TRUNCATE PROVIDER PRICE
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_TRUNCATE_PROVIDER_PRICE
-- =====================================================
-- PURPOSE: TRUNCATE ProviderPrice ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context ProviderPrice hai.
-- WORKING: Statement matching schema ya rows ko remove karta hai. Is script ki seed/reset sequence mein related keys ka order zaroori hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
TRUNCATE TABLE `ProviderPrice`;
-- =====================================================
-- END TASK: TRUNCATE PROVIDER PRICE
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_TRUNCATE_PROVIDER_PRICE
-- =====================================================
-- =====================================================
-- START TASK: TRUNCATE PRODUCT
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_TRUNCATE_PRODUCT
-- =====================================================
-- PURPOSE: TRUNCATE Product ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context Product hai.
-- WORKING: Statement matching schema ya rows ko remove karta hai. Is script ki seed/reset sequence mein related keys ka order zaroori hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
TRUNCATE TABLE `Product`;
-- =====================================================
-- END TASK: TRUNCATE PRODUCT
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_TRUNCATE_PRODUCT
-- =====================================================
-- =====================================================
-- START TASK: TRUNCATE SHIFT
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_TRUNCATE_SHIFT
-- =====================================================
-- PURPOSE: TRUNCATE Shift ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context Shift hai.
-- WORKING: Statement matching schema ya rows ko remove karta hai. Is script ki seed/reset sequence mein related keys ka order zaroori hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
TRUNCATE TABLE `Shift`;
-- =====================================================
-- END TASK: TRUNCATE SHIFT
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_TRUNCATE_SHIFT
-- =====================================================
-- =====================================================
-- START TASK: TRUNCATE SERVICE PROVIDER
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_TRUNCATE_SERVICE_PROVIDER
-- =====================================================
-- PURPOSE: TRUNCATE ServiceProvider ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context ServiceProvider hai.
-- WORKING: Statement matching schema ya rows ko remove karta hai. Is script ki seed/reset sequence mein related keys ka order zaroori hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
TRUNCATE TABLE `ServiceProvider`;
-- =====================================================
-- END TASK: TRUNCATE SERVICE PROVIDER
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_TRUNCATE_SERVICE_PROVIDER
-- =====================================================
-- =====================================================
-- START TASK: TRUNCATE SERVICE
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_TRUNCATE_SERVICE
-- =====================================================
-- PURPOSE: TRUNCATE Service ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context Service hai.
-- WORKING: Statement matching schema ya rows ko remove karta hai. Is script ki seed/reset sequence mein related keys ka order zaroori hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
TRUNCATE TABLE `Service`;
-- =====================================================
-- END TASK: TRUNCATE SERVICE
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_TRUNCATE_SERVICE
-- =====================================================
-- =====================================================
-- START TASK: TRUNCATE ADDRESS
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_TRUNCATE_ADDRESS
-- =====================================================
-- PURPOSE: TRUNCATE Address ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context Address hai.
-- WORKING: Statement matching schema ya rows ko remove karta hai. Is script ki seed/reset sequence mein related keys ka order zaroori hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
TRUNCATE TABLE `Address`;
-- =====================================================
-- END TASK: TRUNCATE ADDRESS
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_TRUNCATE_ADDRESS
-- =====================================================
-- =====================================================
-- START TASK: TRUNCATE USER
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_TRUNCATE_USER
-- =====================================================
-- PURPOSE: TRUNCATE User ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context User hai.
-- WORKING: Statement matching schema ya rows ko remove karta hai. Is script ki seed/reset sequence mein related keys ka order zaroori hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
TRUNCATE TABLE `User`;
-- =====================================================
-- END TASK: TRUNCATE USER
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_TRUNCATE_USER
-- =====================================================

-- =====================================================
-- START TASK: SET
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_SET_2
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
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_SET_2
-- =====================================================

-- ====================================================================================
-- 1. MASTER SERVICES (EXACTLY 3 SERVICES: Milk Delivery, Garbage Collection, Newspaper Delivery)
-- ====================================================================================
-- =====================================================
-- START TASK: INSERT SERVICE
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_INSERT_SERVICE
-- =====================================================
-- PURPOSE: INSERT Service ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context Service hai.
-- WORKING: Column list ke order mein demo/reference rows save hoti hain. Linked ID values ko parent seed rows se match rakho.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
INSERT INTO `Service` (`service_id`, `service`) VALUES
(1, 'Milk Delivery'),
(2, 'Garbage Collection'),
(3, 'Newspaper Delivery');
-- =====================================================
-- END TASK: INSERT SERVICE
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_INSERT_SERVICE
-- =====================================================

-- ====================================================================================
-- 2. MASTER PRODUCTS
-- ====================================================================================
-- =====================================================
-- START TASK: INSERT PRODUCT
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_INSERT_PRODUCT
-- =====================================================
-- PURPOSE: INSERT Product ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context Product hai.
-- WORKING: Column list ke order mein demo/reference rows save hoti hain. Linked ID values ko parent seed rows se match rakho.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
INSERT INTO `Product` (`product_id`, `service_id`, `product_name`, `unit`, `language`) VALUES
-- Milk Products
(1,  1, 'Cow Milk', 'L', NULL),
(24, 1, 'Buffalo Milk', 'L', NULL),
(2,  1, 'Goat Milk', 'L', NULL),
(3,  1, 'Camel Milk', 'L', NULL),
(4,  1, 'Cheese', 'kg', NULL),
(5,  1, 'Butter / Ghee', 'kg', NULL),
(25, 1, 'Yogurt', 'kg', NULL),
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
(12, 3, 'Geo', 'copy', 'UR');
-- =====================================================
-- END TASK: INSERT PRODUCT
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_INSERT_PRODUCT
-- =====================================================

-- ====================================================================================
-- 3. USERS (Residents & Providers)
-- All accounts use password: Password123 or 12345678
-- ====================================================================================
-- =====================================================
-- START TASK: INSERT USER
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_INSERT_USER
-- =====================================================
-- PURPOSE: INSERT User ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context User hai.
-- WORKING: Column list ke order mein demo/reference rows save hoti hain. Linked ID values ko parent seed rows se match rakho.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
INSERT INTO `User` (`user_id`, `user_name`, `user_email`, `user_password`, `gender`, `contact_no`, `role`, `alert_radius_meters`, `created_at`) VALUES
-- Primary Residents
(1,  'Ali Demo',         'ali@gmail.com',         '12345678',    'Male',   '+923001234567', 'RESIDENT', 200, NOW()),
(2,  'Anum Demo',        'anum@example.test',     '12345678',    'Female', '+923012345678', 'RESIDENT', 200, NOW()),
(3,  'Usman Tariq',      'usman@gmail.com',       '12345678',    'Male',   '+923023456789', 'RESIDENT', 200, NOW()),
(4,  'Ayesha Khan',      'ayesha@gmail.com',      '12345678',    'Female', '+923034567890', 'RESIDENT', 250, NOW()),
-- Primary Providers
(5,  'Hamza Demo',       'hamza@example.test',    '12345678',    'Male',   '+923125551122', 'PROVIDER', 200, NOW()),
(6,  'Moiz Demo',        'moiz@gmail.com',        '12345678',    'Male',   '+923334447788', 'PROVIDER', 200, NOW()),
(7,  'Tariq Sanitation', 'tariq@gmail.com',       '12345678',    'Male',   '+923219988776', 'PROVIDER', 200, NOW()),
(8,  'Naveed Press',     'naveed@gmail.com',      '12345678',    'Male',   '+923456677889', 'PROVIDER', 200, NOW());
-- =====================================================
-- END TASK: INSERT USER
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_INSERT_USER
-- =====================================================

-- ====================================================================================
-- 4. ADDRESSES (Coordinates centered in Chakwal / Punjab)
-- ====================================================================================
-- =====================================================
-- START TASK: INSERT ADDRESS
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_INSERT_ADDRESS
-- =====================================================
-- PURPOSE: INSERT Address ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context Address hai.
-- WORKING: Column list ke order mein demo/reference rows save hoti hain. Linked ID values ko parent seed rows se match rakho.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
INSERT INTO `Address` (`address_id`, `user_id`, `latitude`, `longitude`, `country`, `province`, `city`, `area`, `address_line`, `location_type`) VALUES
(1, 1, 32.93240908, 72.85764602, 'Pakistan', 'Punjab', 'Chakwal', 'Sector B', 'House 402, Block A', 'Home'),
(2, 2, 32.93501200, 72.85903400, 'Pakistan', 'Punjab', 'Chakwal', 'Sector B', 'House 405, Block A', 'Home'),
(3, 3, 32.93120000, 72.85610000, 'Pakistan', 'Punjab', 'Chakwal', 'Sector B', 'House 210, Street 4', 'Home'),
(4, 4, 32.93650000, 72.86010000, 'Pakistan', 'Punjab', 'Chakwal', 'Sector B', 'House 512, Street 9', 'Home'),
(5, 5, 32.92500000, 72.84500000, 'Pakistan', 'Punjab', 'Chakwal', 'Dairy Area', 'Farm Outlet 12, Main Road', 'Shop'),
(6, 6, 32.92700000, 72.84700000, 'Pakistan', 'Punjab', 'Chakwal', 'Commercial Hub', 'Shop 4, Market Complex', 'Office'),
(7, 7, 32.92200000, 72.84200000, 'Pakistan', 'Punjab', 'Chakwal', 'Service Yard', 'Unit 8, Municipal Lane', 'Yard'),
(8, 8, 32.92900000, 72.84900000, 'Pakistan', 'Punjab', 'Chakwal', 'Press Area', 'Stall 15, Station Chowk', 'Kiosk');
-- =====================================================
-- END TASK: INSERT ADDRESS
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_INSERT_ADDRESS
-- =====================================================

-- ====================================================================================
-- 5. SERVICE PROVIDERS
-- ====================================================================================
-- =====================================================
-- START TASK: INSERT SERVICE PROVIDER
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_INSERT_SERVICE_PROVIDER
-- =====================================================
-- PURPOSE: INSERT ServiceProvider ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context ServiceProvider hai.
-- WORKING: Column list ke order mein demo/reference rows save hoti hain. Linked ID values ko parent seed rows se match rakho.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
INSERT INTO `ServiceProvider` (`provider_id`, `user_id`, `service_id`, `service_radius_km`, `rating`) VALUES
(1, 5, 1, 10, 4.9), -- Hamza (Milk Delivery)
(2, 6, 1, 10, 4.8), -- Moiz (Milk Delivery)
(3, 7, 2, 8,  4.7), -- Tariq (Garbage Collection)
(4, 8, 3, 12, 4.9); -- Naveed (Newspaper Delivery)
-- =====================================================
-- END TASK: INSERT SERVICE PROVIDER
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_INSERT_SERVICE_PROVIDER
-- =====================================================

-- ====================================================================================
-- 6. PROVIDER CUSTOM PRICES (Rate Card)
-- ====================================================================================
-- =====================================================
-- START TASK: INSERT PROVIDER PRICE
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_INSERT_PROVIDER_PRICE
-- =====================================================
-- PURPOSE: INSERT ProviderPrice ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context ProviderPrice hai.
-- WORKING: Column list ke order mein demo/reference rows save hoti hain. Linked ID values ko parent seed rows se match rakho.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
INSERT INTO `ProviderPrice` (`provider_id`, `product_id`, `price`) VALUES
-- Hamza's Rates
(1, 1,  150.00), -- Cow Milk: Rs. 150/L
(1, 24, 180.00), -- Buffalo Milk: Rs. 180/L
(1, 2,  220.00), -- Goat Milk: Rs. 220/L
(1, 25, 140.00), -- Yogurt: Rs. 140/kg
-- Moiz's Rates
(2, 1,  155.00),
(2, 24, 185.00),
-- Tariq's Rates
(3, 6,  500.00), -- Monthly Garbage: Rs. 500
-- Naveed's Rates
(4, 7,  35.00),  -- Dawn: Rs. 35/copy
(4, 8,  30.00),  -- The News: Rs. 30/copy
(4, 9,  25.00);  -- Jang: Rs. 25/copy
-- =====================================================
-- END TASK: INSERT PROVIDER PRICE
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_INSERT_PROVIDER_PRICE
-- =====================================================

-- ====================================================================================
-- 7. SHIFTS
-- ====================================================================================
-- =====================================================
-- START TASK: INSERT SHIFT
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_INSERT_SHIFT
-- =====================================================
-- PURPOSE: INSERT Shift ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context Shift hai.
-- WORKING: Column list ke order mein demo/reference rows save hoti hain. Linked ID values ko parent seed rows se match rakho.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
INSERT INTO `Shift` (`shift_id`, `provider_id`, `start_time`, `end_time`, `days`, `label`) VALUES
(1, 1, '06:00:00', '12:00:00', 'Monday,Tuesday,Wednesday,Thursday,Friday,Saturday,Sunday', 'Morning Delivery Shift'),
(2, 2, '06:30:00', '11:30:00', 'Monday,Tuesday,Wednesday,Thursday,Friday,Saturday,Sunday', 'Morning Milk Route'),
(3, 3, '07:00:00', '13:00:00', 'Monday,Tuesday,Wednesday,Thursday,Friday,Saturday', 'Daily Waste Collection'),
(4, 4, '05:30:00', '09:30:00', 'Monday,Tuesday,Wednesday,Thursday,Friday,Saturday,Sunday', 'Early Morning Papers');
-- =====================================================
-- END TASK: INSERT SHIFT
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_INSERT_SHIFT
-- =====================================================

-- ====================================================================================
-- 8. SERVICE REQUESTS
-- ====================================================================================
-- =====================================================
-- START TASK: INSERT SERVICE REQUEST
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_INSERT_SERVICE_REQUEST
-- =====================================================
-- PURPOSE: INSERT ServiceRequest ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context ServiceRequest hai.
-- WORKING: Column list ke order mein demo/reference rows save hoti hain. Linked ID values ko parent seed rows se match rakho.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
INSERT INTO `ServiceRequest` (`request_id`, `resident_id`, `provider_id`, `service_id`, `start_date`, `address_id`, `selected_days`, `from_time`, `to_time`, `status`, `notes`) VALUES
(1, 1, 1, 1, CURRENT_DATE() - INTERVAL 15 DAY, 1, 'Monday,Tuesday,Wednesday,Thursday,Friday,Saturday,Sunday', '06:00:00', '08:00:00', 'ACCEPTED', 'Deliver at main door, ring once.'),
(2, 2, 1, 1, CURRENT_DATE() - INTERVAL 12 DAY, 2, 'Monday,Wednesday,Friday', '07:00:00', '09:00:00', 'ACCEPTED', 'Keep in milk cooler box outside.'),
(3, 3, 2, 1, CURRENT_DATE() - INTERVAL 8 DAY,  3, 'Monday,Tuesday,Wednesday,Thursday,Friday,Saturday,Sunday', '06:30:00', '08:30:00', 'ACCEPTED', 'Leave outside gate.'),
(4, 1, 4, 3, CURRENT_DATE() - INTERVAL 5 DAY,  1, 'Monday,Tuesday,Wednesday,Thursday,Friday,Saturday,Sunday', '06:00:00', '07:30:00', 'ACCEPTED', 'Slide under door.');
-- =====================================================
-- END TASK: INSERT SERVICE REQUEST
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_INSERT_SERVICE_REQUEST
-- =====================================================

-- ====================================================================================
-- 9. ACTIVE SUBSCRIPTIONS
-- ====================================================================================
-- =====================================================
-- START TASK: INSERT SUBSCRIPTION
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_INSERT_SUBSCRIPTION
-- =====================================================
-- PURPOSE: INSERT Subscription ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context Subscription hai.
-- WORKING: Column list ke order mein demo/reference rows save hoti hain. Linked ID values ko parent seed rows se match rakho.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
INSERT INTO `Subscription` (
  `subscription_id`, `request_id`, `resident_id`, `provider_id`, `service_id`, `address_id`,
  `start_date`, `schedule`, `visit_time`, `visit_end_time`, `daily_rate`, `product_details`, `status`
) VALUES
(1, 1, 1, 1, 1, 1, CURRENT_DATE() - INTERVAL 15 DAY, 'Daily', '06:00:00', '08:00:00', 150.00, 'Cow Milk (1L Daily)', 'ACTIVE'),
(2, 2, 2, 1, 1, 2, CURRENT_DATE() - INTERVAL 12 DAY, 'Monday,Wednesday,Friday', '07:00:00', '09:00:00', 180.00, 'Buffalo Milk (1L)', 'ACTIVE'),
(3, 3, 3, 2, 1, 3, CURRENT_DATE() - INTERVAL 8 DAY,  'Daily', '06:30:00', '08:30:00', 155.00, 'Cow Milk (1L Daily)', 'ACTIVE'),
(4, 4, 1, 4, 3, 1, CURRENT_DATE() - INTERVAL 5 DAY,  'Daily', '06:00:00', '07:30:00', 35.00,  'Dawn Newspaper (1 copy)', 'ACTIVE');
-- =====================================================
-- END TASK: INSERT SUBSCRIPTION
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_INSERT_SUBSCRIPTION
-- =====================================================

-- ====================================================================================
-- 10. ATTENDANCE (History & Today's Schedule)
-- ====================================================================================
-- =====================================================
-- START TASK: INSERT ATTENDANCE
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_INSERT_ATTENDANCE
-- =====================================================
-- PURPOSE: INSERT Attendance ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context Attendance hai.
-- WORKING: Column list ke order mein demo/reference rows save hoti hain. Linked ID values ko parent seed rows se match rakho.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
INSERT INTO `Attendance` (
  `subscription_id`, `attendance_date`, `status`, `visit_status`, `marked_by`, `quantity`, `instructions`
) VALUES
-- Past 5 Days Attendance for Subscription #1 (Ali)
(1, CURRENT_DATE() - INTERVAL 5 DAY, 'PRESENT', 'APPROVED', 'RESIDENT', 1.00, 'Delivered successfully'),
(1, CURRENT_DATE() - INTERVAL 4 DAY, 'PRESENT', 'APPROVED', 'RESIDENT', 1.00, 'Delivered successfully'),
(1, CURRENT_DATE() - INTERVAL 3 DAY, 'PRESENT', 'APPROVED', 'RESIDENT', 1.00, 'Delivered successfully'),
(1, CURRENT_DATE() - INTERVAL 2 DAY, 'PRESENT', 'APPROVED', 'RESIDENT', 1.00, 'Delivered successfully'),
(1, CURRENT_DATE() - INTERVAL 1 DAY, 'PRESENT', 'APPROVED', 'RESIDENT', 1.00, 'Delivered on time'),
-- Today's Scheduled Delivery for Subscription #1
(1, CURRENT_DATE(), 'PENDING', 'SCHEDULED', 'SYSTEM', 1.00, 'Leave on porch'),
-- Today's Scheduled Delivery for Subscription #3
(3, CURRENT_DATE(), 'PENDING', 'SCHEDULED', 'SYSTEM', 1.00, 'Standard morning delivery');
-- =====================================================
-- END TASK: INSERT ATTENDANCE
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_INSERT_ATTENDANCE
-- =====================================================

-- ====================================================================================
-- 11. TRUSTED ALTERNATES / NEIGHBOURS
-- ====================================================================================
-- =====================================================
-- START TASK: INSERT ALTERNATE
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_INSERT_ALTERNATE
-- =====================================================
-- PURPOSE: INSERT Alternate ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context Alternate hai.
-- WORKING: Column list ke order mein demo/reference rows save hoti hain. Linked ID values ko parent seed rows se match rakho.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
INSERT INTO `Alternate` (`alternate_id`, `user_id`, `user_role`, `name`, `phone`, `address`, `location_note`, `alternate_type`, `status`) VALUES
(1, 1, 'RESIDENT', 'Dr. Asif Mehmood', '+923005551234', 'Flat 403, Block A, Chakwal', 'Next door neighbor', 'NEIGHBOUR', 'ACTIVE'),
(2, 1, 'RESIDENT', 'Kamran Khan',     '+923019988776', 'Flat 401, Block A, Chakwal', 'Opposite flat',      'NEIGHBOUR', 'ACTIVE'),
(3, 5, 'PROVIDER', 'Moiz Colleague',   '+923334447788', 'Shop 4, Market Complex',      'Backup Milk Partner', 'COLLEAGUE', 'ACTIVE');
-- =====================================================
-- END TASK: INSERT ALTERNATE
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_INSERT_ALTERNATE
-- =====================================================

-- ====================================================================================
-- 12. OUT OF STATION (Vacation Records)
-- ====================================================================================
-- =====================================================
-- START TASK: INSERT OUT OF STATION
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_INSERT_OUT_OF_STATION
-- =====================================================
-- PURPOSE: INSERT OutOfStation ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context OutOfStation hai.
-- WORKING: Column list ke order mein demo/reference rows save hoti hain. Linked ID values ko parent seed rows se match rakho.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
INSERT INTO `OutOfStation` (`oos_id`, `user_id`, `user_role`, `start_date`, `end_date`, `action`, `alternate_id`, `status`) VALUES
(1, 2, 'RESIDENT', CURRENT_DATE() + INTERVAL 2 DAY, CURRENT_DATE() + INTERVAL 7 DAY, 'ALTERNATE', 1, 'ACTIVE');
-- =====================================================
-- END TASK: INSERT OUT OF STATION
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_INSERT_OUT_OF_STATION
-- =====================================================

-- ====================================================================================
-- 13. PAYMENTS & LEDGER
-- ====================================================================================
-- =====================================================
-- START TASK: INSERT PAYMENT
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_INSERT_PAYMENT
-- =====================================================
-- PURPOSE: INSERT Payment ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context Payment hai.
-- WORKING: Column list ke order mein demo/reference rows save hoti hain. Linked ID values ko parent seed rows se match rakho.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
INSERT INTO `Payment` (
  `payment_id`, `subscription_id`, `billing_month`, `present_days`, `daily_rate`, `total_amount`, `status`, `payment_method`, `confirmed_by_provider`
) VALUES
(1, 1, DATE_FORMAT(CURRENT_DATE() - INTERVAL 1 MONTH, '%Y-%m'), 28, 150.00, 4200.00, 'PAID', 'CASH', 1);
-- =====================================================
-- END TASK: INSERT PAYMENT
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_INSERT_PAYMENT
-- =====================================================

-- ====================================================================================
-- 14. IN-APP NOTIFICATIONS
-- ====================================================================================
-- =====================================================
-- START TASK: INSERT NOTIFICATION
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_INSERT_NOTIFICATION
-- =====================================================
-- PURPOSE: INSERT Notification ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context Notification hai.
-- WORKING: Column list ke order mein demo/reference rows save hoti hain. Linked ID values ko parent seed rows se match rakho.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
INSERT INTO `Notification` (`notification_id`, `user_id`, `title`, `message`, `type`, `is_read`, `created_at`) VALUES
(1, 1, 'Delivery Completed ✓', 'Hamza marked your morning milk delivery as completed.', 'COMPLETION', 0, NOW()),
(2, 5, 'New Agreement Active',  'You are now connected with Ali Demo for daily milk delivery.', 'REQUEST', 1, NOW());
-- =====================================================
-- END TASK: INSERT NOTIFICATION
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_INSERT_NOTIFICATION
-- =====================================================

-- ====================================================================================
-- 15. RATINGS & REVIEWS
-- ====================================================================================
-- =====================================================
-- START TASK: INSERT RATING
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_INSERT_RATING
-- =====================================================
-- PURPOSE: INSERT Rating ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context Rating hai.
-- WORKING: Column list ke order mein demo/reference rows save hoti hain. Linked ID values ko parent seed rows se match rakho.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
INSERT INTO `Rating` (`rating_id`, `subscription_id`, `provider_id`, `resident_user_id`, `rating`, `review`, `created_at`) VALUES
(1, 1, 1, 1, 5.0, 'Always fresh milk delivered on time every morning! Highly recommended.', NOW());
-- =====================================================
-- END TASK: INSERT RATING
-- SEARCH ID: BACKEND_02_SEED_DEMO_DATA_INSERT_RATING
-- =====================================================
