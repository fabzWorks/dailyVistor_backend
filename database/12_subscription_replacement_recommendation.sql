-- Select the project database before running this migration.
SET @add_cancellation_replacement = IF(
  EXISTS (
    SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
    WHERE TABLE_SCHEMA = DATABASE()
      AND TABLE_NAME = 'Subscription'
      AND COLUMN_NAME = 'cancellation_replacement_provider_id'
  ),
  'SELECT ''Cancellation replacement column already exists'' AS migration_result',
  'ALTER TABLE `Subscription` ADD COLUMN `cancellation_replacement_provider_id` INT DEFAULT NULL AFTER `cancellation_effective_at`'
);

PREPARE add_cancellation_replacement FROM @add_cancellation_replacement;
EXECUTE add_cancellation_replacement;
DEALLOCATE PREPARE add_cancellation_replacement;
