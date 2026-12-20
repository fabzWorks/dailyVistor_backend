-- =====================================================
-- FILE: alternate_invitations.sql
-- PURPOSE: Existing database par feature-specific schema patch lagata hai.
-- SCREEN / FEATURE: — alternate_invitations
-- PARENT / CALLER: MySQL client se setup, seed ya migration run hoti hai
-- RELATED FRONTEND: —
-- BACKEND CONTROLLER: —
-- BACKEND REPOSITORY: —
-- DATABASE TABLES: AlternateInvitation, User, Alternate
-- API ENDPOINTS: —
-- FUNCTIONALITIES: CREATE TABLE Alternate Invitation, SET, SET Alternate, PREPARE, EXECUTE, DEALLOCATE
-- COMMON CHANGES: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- OFFLINE INDEX: PROJECT_OFFLINE_GUIDE.md. Ctrl + Shift + F se SEARCH ID dhoondo.
-- =====================================================

-- Existing database mein alternate invitation fields aur table add karta hai.

-- =====================================================
-- START TASK: CREATE TABLE ALTERNATE INVITATION
-- SEARCH ID: BACKEND_ALTERNATE_INVITATIONS_CREATE_TABLE_ALTERNATE_INVITATION
-- =====================================================
-- PURPOSE: CREATE TABLE AlternateInvitation ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context AlternateInvitation, User hai.
-- WORKING: Columns aur constraints table ka contract banate hain. Key column(s): requester_id, invitee_id. REFERENCES related table ki ID se record jorta hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
CREATE TABLE IF NOT EXISTS AlternateInvitation (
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
);
-- =====================================================
-- END TASK: CREATE TABLE ALTERNATE INVITATION
-- SEARCH ID: BACKEND_ALTERNATE_INVITATIONS_CREATE_TABLE_ALTERNATE_INVITATION
-- =====================================================

-- =====================================================
-- START TASK: SET
-- SEARCH ID: BACKEND_ALTERNATE_INVITATIONS_SET
-- =====================================================
-- PURPOSE: SET ka schema ya demo data qadam chalana.
-- DATA SOURCE: Script ki current MySQL connection aur schema context.
-- WORKING: MySQL is block ke SET statement ko isi script ka current schema aur variables ke sath chalata hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
SET @link_column = (SELECT COUNT(*) FROM information_schema.columns
    WHERE table_schema = DATABASE() AND table_name = 'Alternate' AND column_name = 'linked_user_id');
-- =====================================================
-- END TASK: SET
-- SEARCH ID: BACKEND_ALTERNATE_INVITATIONS_SET
-- =====================================================
-- =====================================================
-- START TASK: SET ALTERNATE
-- SEARCH ID: BACKEND_ALTERNATE_INVITATIONS_SET_ALTERNATE
-- =====================================================
-- PURPOSE: SET Alternate ka schema ya demo data qadam chalana.
-- DATA SOURCE: Is statement ka table context Alternate, User hai.
-- WORKING: MySQL is block ke SET statement ko isi script ka current schema aur variables ke sath chalata hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
SET @link_migration = IF(@link_column = 0,
    'ALTER TABLE Alternate ADD COLUMN linked_user_id INT NULL, ADD CONSTRAINT fk_alternate_linked_user FOREIGN KEY (linked_user_id) REFERENCES `User` (user_id) ON DELETE SET NULL',
    'SELECT 1');
-- =====================================================
-- END TASK: SET ALTERNATE
-- SEARCH ID: BACKEND_ALTERNATE_INVITATIONS_SET_ALTERNATE
-- =====================================================
-- =====================================================
-- START TASK: PREPARE
-- SEARCH ID: BACKEND_ALTERNATE_INVITATIONS_PREPARE
-- =====================================================
-- PURPOSE: PREPARE ka schema ya demo data qadam chalana.
-- DATA SOURCE: Script ki current MySQL connection aur schema context.
-- WORKING: MySQL is block ke PREPARE statement ko isi script ka current schema aur variables ke sath chalata hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
PREPARE alternate_link_statement FROM @link_migration;
-- =====================================================
-- END TASK: PREPARE
-- SEARCH ID: BACKEND_ALTERNATE_INVITATIONS_PREPARE
-- =====================================================
-- =====================================================
-- START TASK: EXECUTE
-- SEARCH ID: BACKEND_ALTERNATE_INVITATIONS_EXECUTE
-- =====================================================
-- PURPOSE: EXECUTE ka schema ya demo data qadam chalana.
-- DATA SOURCE: Script ki current MySQL connection aur schema context.
-- WORKING: MySQL is block ke EXECUTE statement ko isi script ka current schema aur variables ke sath chalata hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
EXECUTE alternate_link_statement;
-- =====================================================
-- END TASK: EXECUTE
-- SEARCH ID: BACKEND_ALTERNATE_INVITATIONS_EXECUTE
-- =====================================================
-- =====================================================
-- START TASK: DEALLOCATE
-- SEARCH ID: BACKEND_ALTERNATE_INVITATIONS_DEALLOCATE
-- =====================================================
-- PURPOSE: DEALLOCATE ka schema ya demo data qadam chalana.
-- DATA SOURCE: Script ki current MySQL connection aur schema context.
-- WORKING: MySQL is block ke DEALLOCATE statement ko isi script ka current schema aur variables ke sath chalata hai.
-- RELATED FILES: —.
-- MODIFICATION GUIDE: Naye column ya reference ke liye table definitions aur seed INSERT column order dono check karo.
-- =====================================================
DEALLOCATE PREPARE alternate_link_statement;
-- =====================================================
-- END TASK: DEALLOCATE
-- SEARCH ID: BACKEND_ALTERNATE_INVITATIONS_DEALLOCATE
-- =====================================================
