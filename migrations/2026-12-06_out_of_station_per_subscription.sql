-- =====================================================
-- FILE: 2026-12-06_out_of_station_per_subscription.sql
-- PURPOSE: Existing database par feature-specific schema patch lagata hai.
-- SCREEN / FEATURE: — 2026-12-06_out_of_station_per_subscription
-- PARENT / CALLER: MySQL client se setup, seed ya migration run hoti hai
-- RELATED FRONTEND: —
-- BACKEND CONTROLLER: —
-- BACKEND REPOSITORY: —
-- DATABASE TABLES: OutOfStation, Subscription
-- API ENDPOINTS: —
-- FUNCTIONALITIES: USE, SET, SET Out Of Station, PREPARE, EXECUTE, DEALLOCATE
-- COMMON CHANGES: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- OFFLINE INDEX: PROJECT_OFFLINE_GUIDE.md. Ctrl + Shift + F se SEARCH ID dhoondo.
-- =====================================================

-- Time-away decisions ko individual subscriptions se link karta hai.

-- ====================================================================================
-- Migration: 2026-12-06_out_of_station_per_subscription.sql
-- Purpose: Scope OutOfStation records per Subscription so Residents can redirect/pause
--          individual subscriptions (e.g. Milk only, not Newspaper) and Providers can
--          transfer/pause individual resident deliveries independently.
-- Safe & idempotent: Checks INFORMATION_SCHEMA before adding column/index/FK.
-- ====================================================================================
-- =====================================================
-- START TASK: USE
-- SEARCH ID: BACKEND_2026_12_06_OUT_OF_STATION_PER_SUBSCRIPTION_USE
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
-- SEARCH ID: BACKEND_2026_12_06_OUT_OF_STATION_PER_SUBSCRIPTION_USE
-- =====================================================

-- =====================================================
-- START TASK: SET
-- SEARCH ID: BACKEND_2026_12_06_OUT_OF_STATION_PER_SUBSCRIPTION_SET
-- =====================================================
-- PURPOSE: SET ka schema ya demo data qadam chalana.
-- DATA SOURCE: Script ki current MySQL connection aur schema context.
-- WORKING: MySQL is block ke SET statement ko isi script ka current schema aur variables ke sath chalata hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
SET @col_exists = (
    SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS
    WHERE TABLE_SCHEMA = DATABASE()
      AND TABLE_NAME = 'OutOfStation'
      AND COLUMN_NAME = 'subscription_id'
);
-- =====================================================
-- END TASK: SET
-- SEARCH ID: BACKEND_2026_12_06_OUT_OF_STATION_PER_SUBSCRIPTION_SET
-- =====================================================

-- =====================================================
-- START TASK: SET OUT OF STATION
-- SEARCH ID: BACKEND_2026_12_06_OUT_OF_STATION_PER_SUBSCRIPTION_SET_OUT_OF_STATION
-- =====================================================
-- PURPOSE: SET OutOfStation ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context OutOfStation, Subscription hai.
-- WORKING: MySQL is block ke SET statement ko isi script ka current schema aur variables ke sath chalata hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
SET @add_col_sql = IF(
    @col_exists = 0,
    'ALTER TABLE `OutOfStation` ADD COLUMN `subscription_id` INT DEFAULT NULL AFTER `user_role`, ADD KEY `idx_oos_sub` (`subscription_id`), ADD CONSTRAINT `fk_oos_sub` FOREIGN KEY (`subscription_id`) REFERENCES `Subscription` (`subscription_id`) ON DELETE CASCADE;',
    'SELECT ''subscription_id already exists on OutOfStation'' AS info;'
);
-- =====================================================
-- END TASK: SET OUT OF STATION
-- SEARCH ID: BACKEND_2026_12_06_OUT_OF_STATION_PER_SUBSCRIPTION_SET_OUT_OF_STATION
-- =====================================================

-- =====================================================
-- START TASK: PREPARE
-- SEARCH ID: BACKEND_2026_12_06_OUT_OF_STATION_PER_SUBSCRIPTION_PREPARE
-- =====================================================
-- PURPOSE: PREPARE ka schema ya demo data qadam chalana.
-- DATA SOURCE: Script ki current MySQL connection aur schema context.
-- WORKING: MySQL is block ke PREPARE statement ko isi script ka current schema aur variables ke sath chalata hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
PREPARE stmt FROM @add_col_sql;
-- =====================================================
-- END TASK: PREPARE
-- SEARCH ID: BACKEND_2026_12_06_OUT_OF_STATION_PER_SUBSCRIPTION_PREPARE
-- =====================================================
-- =====================================================
-- START TASK: EXECUTE
-- SEARCH ID: BACKEND_2026_12_06_OUT_OF_STATION_PER_SUBSCRIPTION_EXECUTE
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
-- SEARCH ID: BACKEND_2026_12_06_OUT_OF_STATION_PER_SUBSCRIPTION_EXECUTE
-- =====================================================
-- =====================================================
-- START TASK: DEALLOCATE
-- SEARCH ID: BACKEND_2026_12_06_OUT_OF_STATION_PER_SUBSCRIPTION_DEALLOCATE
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
-- SEARCH ID: BACKEND_2026_12_06_OUT_OF_STATION_PER_SUBSCRIPTION_DEALLOCATE
-- =====================================================
