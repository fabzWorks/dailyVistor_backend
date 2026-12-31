CREATE TABLE IF NOT EXISTS `ExtraServiceRequest` (
  `extra_service_request_id` INT NOT NULL AUTO_INCREMENT,
  `subscription_id` INT NOT NULL,
  `service_date` DATE NOT NULL,
  `items_json` JSON NOT NULL,
  `total_amount` DECIMAL(10, 2) NOT NULL DEFAULT 0.00,
  `status` ENUM('PENDING', 'ACCEPTED', 'DECLINED') NOT NULL DEFAULT 'PENDING',
  `is_paid` TINYINT(1) NOT NULL DEFAULT 0,
  `created_at` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `responded_at` DATETIME DEFAULT NULL,
  PRIMARY KEY (`extra_service_request_id`),
  KEY `idx_extra_service_subscription_date` (`subscription_id`, `service_date`),
  KEY `idx_extra_service_status` (`status`),
  CONSTRAINT `fk_extra_service_subscription` FOREIGN KEY (`subscription_id`)
    REFERENCES `Subscription` (`subscription_id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
