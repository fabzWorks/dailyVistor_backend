-- Select the project database before running this migration.

SET @milk_migration_sql = IF(EXISTS (
  SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
  WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'ExtraServiceRequest' AND COLUMN_NAME = 'neighbour_id'
), 'SELECT ''neighbour_id already exists'' AS migration_result',
   'ALTER TABLE `ExtraServiceRequest` ADD COLUMN `neighbour_id` INT DEFAULT NULL');
PREPARE milk_migration FROM @milk_migration_sql;
EXECUTE milk_migration;
DEALLOCATE PREPARE milk_migration;

SET @milk_migration_sql = IF(EXISTS (
  SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
  WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'ExtraServiceRequest' AND COLUMN_NAME = 'recipient_name'
), 'SELECT ''recipient_name already exists'' AS migration_result',
   'ALTER TABLE `ExtraServiceRequest` ADD COLUMN `recipient_name` VARCHAR(100) DEFAULT NULL');
PREPARE milk_migration FROM @milk_migration_sql;
EXECUTE milk_migration;
DEALLOCATE PREPARE milk_migration;

SET @milk_migration_sql = IF(EXISTS (
  SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
  WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'ExtraServiceRequest' AND COLUMN_NAME = 'recipient_address'
), 'SELECT ''recipient_address already exists'' AS migration_result',
   'ALTER TABLE `ExtraServiceRequest` ADD COLUMN `recipient_address` VARCHAR(255) DEFAULT NULL');
PREPARE milk_migration FROM @milk_migration_sql;
EXECUTE milk_migration;
DEALLOCATE PREPARE milk_migration;
