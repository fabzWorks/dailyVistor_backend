-- Run once against the existing project database. Safe to re-run.
-- Daily, weekly and monthly service requests/subscriptions are stored in the
-- existing tables. Payment period keys use yyyy-MM, Wyyyy-MM-dd or Dyyyy-MM-dd.
USE `dailyVisitor_final`;

SET @sql := IF(
  (SELECT COUNT(*) FROM information_schema.COLUMNS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'ServiceRequest' AND COLUMN_NAME = 'request_type') = 0,
  'ALTER TABLE `ServiceRequest` ADD COLUMN `request_type` VARCHAR(30) NOT NULL DEFAULT ''SUBSCRIPTION''',
  'SELECT ''ServiceRequest.request_type already exists'''
);
PREPARE migration_stmt FROM @sql; EXECUTE migration_stmt; DEALLOCATE PREPARE migration_stmt;

SET @sql := IF(
  (SELECT COUNT(*) FROM information_schema.COLUMNS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'ServiceRequest' AND COLUMN_NAME = 'billing_cycle') = 0,
  'ALTER TABLE `ServiceRequest` ADD COLUMN `billing_cycle` VARCHAR(20) NOT NULL DEFAULT ''MONTHLY''',
  'SELECT ''ServiceRequest.billing_cycle already exists'''
);
PREPARE migration_stmt FROM @sql; EXECUTE migration_stmt; DEALLOCATE PREPARE migration_stmt;

SET @sql := IF(
  (SELECT COUNT(*) FROM information_schema.COLUMNS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'ServiceRequest' AND COLUMN_NAME = 'total_amount') = 0,
  'ALTER TABLE `ServiceRequest` ADD COLUMN `total_amount` DECIMAL(10,2) DEFAULT NULL',
  'SELECT ''ServiceRequest.total_amount already exists'''
);
PREPARE migration_stmt FROM @sql; EXECUTE migration_stmt; DEALLOCATE PREPARE migration_stmt;

SET @sql := IF(
  (SELECT COUNT(*) FROM information_schema.COLUMNS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'ServiceRequest' AND COLUMN_NAME = 'payment_status') = 0,
  'ALTER TABLE `ServiceRequest` ADD COLUMN `payment_status` VARCHAR(32) NOT NULL DEFAULT ''NONE''',
  'SELECT ''ServiceRequest.payment_status already exists'''
);
PREPARE migration_stmt FROM @sql; EXECUTE migration_stmt; DEALLOCATE PREPARE migration_stmt;

SET @sql := IF(
  (SELECT COUNT(*) FROM information_schema.COLUMNS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'ServiceRequest' AND COLUMN_NAME = 'payment_method') = 0,
  'ALTER TABLE `ServiceRequest` ADD COLUMN `payment_method` VARCHAR(30) DEFAULT NULL',
  'SELECT ''ServiceRequest.payment_method already exists'''
);
PREPARE migration_stmt FROM @sql; EXECUTE migration_stmt; DEALLOCATE PREPARE migration_stmt;

SET @sql := IF(
  (SELECT COUNT(*) FROM information_schema.COLUMNS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'ServiceRequest' AND COLUMN_NAME = 'paid_at') = 0,
  'ALTER TABLE `ServiceRequest` ADD COLUMN `paid_at` DATETIME DEFAULT NULL',
  'SELECT ''ServiceRequest.paid_at already exists'''
);
PREPARE migration_stmt FROM @sql; EXECUTE migration_stmt; DEALLOCATE PREPARE migration_stmt;

SET @sql := IF(
  (SELECT COUNT(*) FROM information_schema.COLUMNS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'ServiceRequest' AND COLUMN_NAME = 'delivered_at') = 0,
  'ALTER TABLE `ServiceRequest` ADD COLUMN `delivered_at` DATETIME DEFAULT NULL',
  'SELECT ''ServiceRequest.delivered_at already exists'''
);
PREPARE migration_stmt FROM @sql; EXECUTE migration_stmt; DEALLOCATE PREPARE migration_stmt;

SET @sql := IF(
  (SELECT COUNT(*) FROM information_schema.COLUMNS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Subscription' AND COLUMN_NAME = 'billing_cycle') = 0,
  'ALTER TABLE `Subscription` ADD COLUMN `billing_cycle` VARCHAR(20) NOT NULL DEFAULT ''MONTHLY''',
  'SELECT ''Subscription.billing_cycle already exists'''
);
PREPARE migration_stmt FROM @sql; EXECUTE migration_stmt; DEALLOCATE PREPARE migration_stmt;

ALTER TABLE `Payment` MODIFY COLUMN `billing_month` VARCHAR(20) NOT NULL;

SELECT TABLE_NAME, COLUMN_NAME, COLUMN_TYPE, IS_NULLABLE, COLUMN_DEFAULT
FROM information_schema.COLUMNS
WHERE TABLE_SCHEMA = DATABASE()
  AND ((TABLE_NAME = 'ServiceRequest' AND COLUMN_NAME IN ('request_type','billing_cycle','total_amount','payment_status','payment_method','paid_at','delivered_at'))
    OR (TABLE_NAME = 'Subscription' AND COLUMN_NAME = 'billing_cycle')
    OR (TABLE_NAME = 'Payment' AND COLUMN_NAME = 'billing_month'))
ORDER BY TABLE_NAME, ORDINAL_POSITION;
