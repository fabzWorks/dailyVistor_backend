-- Select the project database before running this migration.
SET @add_cancellation_deadline = IF(
  EXISTS (
    SELECT 1
    FROM INFORMATION_SCHEMA.COLUMNS
    WHERE TABLE_SCHEMA = DATABASE()
      AND TABLE_NAME = 'Subscription'
      AND COLUMN_NAME = 'cancellation_effective_at'
  ),
  'SELECT ''Cancellation deadline column already exists'' AS migration_result',
  'ALTER TABLE `Subscription` ADD COLUMN `cancellation_effective_at` DATETIME DEFAULT NULL AFTER `status`'
);

PREPARE add_cancellation_deadline FROM @add_cancellation_deadline;
EXECUTE add_cancellation_deadline;
DEALLOCATE PREPARE add_cancellation_deadline;
