-- Select the project database before running this migration.
SET @simple_ad_column = IF(EXISTS (
  SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
  WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'ServiceProvider' AND COLUMN_NAME = 'simple_ad_active'
), 'SELECT ''simple_ad_active already exists'' AS migration_result',
   'ALTER TABLE `ServiceProvider` ADD COLUMN `simple_ad_active` TINYINT(1) NOT NULL DEFAULT 0');
PREPARE simple_ad_migration FROM @simple_ad_column;
EXECUTE simple_ad_migration;
DEALLOCATE PREPARE simple_ad_migration;

SET @notification_types = (
  SELECT COLUMN_TYPE FROM INFORMATION_SCHEMA.COLUMNS
  WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Notification' AND COLUMN_NAME = 'type'
);
SET @simple_ad_type = IF(LOCATE('''SIMPLE_AD''', @notification_types) > 0,
  'SELECT ''SIMPLE_AD already exists'' AS migration_result',
  CONCAT('ALTER TABLE `Notification` MODIFY COLUMN `type` ',
    LEFT(@notification_types, CHAR_LENGTH(@notification_types) - 1),
    ',''SIMPLE_AD'') NOT NULL DEFAULT ''VISIT'''));
PREPARE simple_ad_migration FROM @simple_ad_type;
EXECUTE simple_ad_migration;
DEALLOCATE PREPARE simple_ad_migration;
