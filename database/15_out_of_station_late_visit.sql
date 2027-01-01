-- Select the project database before running this migration.
SET @late_action_type = (
  SELECT COLUMN_TYPE FROM INFORMATION_SCHEMA.COLUMNS
  WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'OutOfStation' AND COLUMN_NAME = 'action'
);
SET @late_migration_sql = IF(LOCATE('''LATE''', @late_action_type) > 0,
  'SELECT ''LATE already exists'' AS migration_result',
  CONCAT('ALTER TABLE `OutOfStation` MODIFY COLUMN `action` ',
    LEFT(@late_action_type, CHAR_LENGTH(@late_action_type) - 1),
    ',''LATE'') NOT NULL DEFAULT ''PAUSE'''));
PREPARE late_migration FROM @late_migration_sql;
EXECUTE late_migration;
DEALLOCATE PREPARE late_migration;

SET @late_migration_sql = IF(EXISTS (
  SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
  WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'OutOfStation' AND COLUMN_NAME = 'late_visit_from'
), 'SELECT ''late_visit_from already exists'' AS migration_result',
   'ALTER TABLE `OutOfStation` ADD COLUMN `late_visit_from` TIME DEFAULT NULL');
PREPARE late_migration FROM @late_migration_sql;
EXECUTE late_migration;
DEALLOCATE PREPARE late_migration;

SET @late_migration_sql = IF(EXISTS (
  SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
  WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'OutOfStation' AND COLUMN_NAME = 'late_visit_to'
), 'SELECT ''late_visit_to already exists'' AS migration_result',
   'ALTER TABLE `OutOfStation` ADD COLUMN `late_visit_to` TIME DEFAULT NULL');
PREPARE late_migration FROM @late_migration_sql;
EXECUTE late_migration;
DEALLOCATE PREPARE late_migration;
