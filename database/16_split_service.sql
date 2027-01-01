-- Select the project database before running this migration.
CREATE TABLE IF NOT EXISTS `SplitService` (
  `split_service_id` INT NOT NULL,
  `initiator_id` INT NOT NULL,
  `provider_user_id` INT NOT NULL,
  `first_neighbour_id` INT NOT NULL,
  `second_neighbour_id` INT NOT NULL,
  `first_accepted` TINYINT(1) NOT NULL DEFAULT 0,
  `second_accepted` TINYINT(1) NOT NULL DEFAULT 0,
  `status` VARCHAR(24) NOT NULL DEFAULT 'NEIGHBOURS_PENDING',
  PRIMARY KEY (`split_service_id`),
  KEY `idx_split_provider` (`provider_user_id`),
  KEY `idx_split_first_neighbour` (`first_neighbour_id`),
  KEY `idx_split_second_neighbour` (`second_neighbour_id`),
  CONSTRAINT `fk_split_period` FOREIGN KEY (`split_service_id`)
    REFERENCES `OutOfStation` (`oos_id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

SET @split_migration_sql = IF(EXISTS (
  SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
  WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Notification' AND COLUMN_NAME = 'split_service_id'
), 'SELECT ''split_service_id already exists'' AS migration_result',
   'ALTER TABLE `Notification` ADD COLUMN `split_service_id` INT DEFAULT NULL');
PREPARE split_migration FROM @split_migration_sql;
EXECUTE split_migration;
DEALLOCATE PREPARE split_migration;
