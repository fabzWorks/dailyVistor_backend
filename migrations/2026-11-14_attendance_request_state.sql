-- =====================================================
-- FILE: 2026-11-14_attendance_request_state.sql
-- PURPOSE: Existing database par feature-specific schema patch lagata hai.
-- SCREEN / FEATURE: — 2026-11-14_attendance_request_state
-- PARENT / CALLER: MySQL client se setup, seed ya migration run hoti hai
-- RELATED FRONTEND: —
-- BACKEND CONTROLLER: —
-- BACKEND REPOSITORY: —
-- DATABASE TABLES: Attendance
-- API ENDPOINTS: —
-- FUNCTIONALITIES: ALTER TABLE Attendance
-- COMMON CHANGES: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- OFFLINE INDEX: PROJECT_OFFLINE_GUIDE.md. Ctrl + Shift + F se SEARCH ID dhoondo.
-- =====================================================

-- Requested delivery values ko approved attendance values se alag rakhta hai.

-- ============================================================================
-- Attendance request state migration
-- Keeps the resident's proposed values separate from the approved delivery
-- values. Run this against an existing FYP2 database before using the
-- request-adjustment / respond-adjustment flow.
-- ============================================================================

-- =====================================================
-- START TASK: ALTER TABLE ATTENDANCE
-- SEARCH ID: BACKEND_2026_11_14_ATTENDANCE_REQUEST_STATE_ALTER_TABLE_ATTENDANCE
-- =====================================================
-- PURPOSE: ALTER TABLE Attendance ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context Attendance hai.
-- WORKING: Migration existing table ka contract update karti hai. Run order ka khayal rakho kyun ke baad wali queries naye columns/indexes par depend kar sakti hain.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
ALTER TABLE `Attendance`
  MODIFY COLUMN `visit_status` VARCHAR(20) DEFAULT 'SCHEDULED',
  ADD COLUMN `requested_quantity` DECIMAL(10,2) DEFAULT NULL AFTER `quantity`,
  ADD COLUMN `requested_is_skipped` TINYINT(1) DEFAULT NULL AFTER `requested_quantity`,
  ADD COLUMN `requested_notes` VARCHAR(255) DEFAULT NULL AFTER `requested_is_skipped`,
  ADD COLUMN `requested_at` DATETIME DEFAULT NULL AFTER `requested_notes`;
-- =====================================================
-- END TASK: ALTER TABLE ATTENDANCE
-- SEARCH ID: BACKEND_2026_11_14_ATTENDANCE_REQUEST_STATE_ALTER_TABLE_ATTENDANCE
-- =====================================================
