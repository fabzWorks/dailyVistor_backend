-- Select the project database before running this migration.

SET @migration_sql = IF(EXISTS (
  SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'User' AND COLUMN_NAME = 'visitor_departure_at'
), 'SELECT ''visitor_departure_at already exists'' AS migration_result', 'ALTER TABLE `User` ADD COLUMN `visitor_departure_at` DATETIME DEFAULT NULL');
PREPARE departure_migration FROM @migration_sql;
EXECUTE departure_migration;
DEALLOCATE PREPARE departure_migration;

SET @migration_sql = IF(EXISTS (
  SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'User' AND COLUMN_NAME = 'visitor_closed_at'
), 'SELECT ''visitor_closed_at already exists'' AS migration_result', 'ALTER TABLE `User` ADD COLUMN `visitor_closed_at` DATETIME DEFAULT NULL');
PREPARE departure_migration FROM @migration_sql;
EXECUTE departure_migration;
DEALLOCATE PREPARE departure_migration;

SET @migration_sql = IF(EXISTS (
  SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'User' AND COLUMN_NAME = 'visitor_replacement_provider_id'
), 'SELECT ''visitor_replacement_provider_id already exists'' AS migration_result', 'ALTER TABLE `User` ADD COLUMN `visitor_replacement_provider_id` INT DEFAULT NULL');
PREPARE departure_migration FROM @migration_sql;
EXECUTE departure_migration;
DEALLOCATE PREPARE departure_migration;

SET @migration_sql = IF(EXISTS (
  SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Recommendation' AND COLUMN_NAME = 'service_start_on'
), 'SELECT ''service_start_on already exists'' AS migration_result', 'ALTER TABLE `Recommendation` ADD COLUMN `service_start_on` DATE DEFAULT NULL');
PREPARE departure_migration FROM @migration_sql;
EXECUTE departure_migration;
DEALLOCATE PREPARE departure_migration;
