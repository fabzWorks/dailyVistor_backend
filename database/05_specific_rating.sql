-- Separate per-delivery rating storage with service-specific criteria.
CREATE TABLE IF NOT EXISTS `SpecificRating` (
  `specific_rating_id` INT NOT NULL AUTO_INCREMENT,
  `subscription_id` INT NOT NULL,
  `provider_id` INT NOT NULL,
  `resident_user_id` INT NOT NULL,
  `service_date` DATE NOT NULL,
  `service_type` VARCHAR(100) NOT NULL,
  `rating` DECIMAL(2, 1) NOT NULL,
  `time_rating` TINYINT UNSIGNED NOT NULL,
  `quality_rating` TINYINT UNSIGNED DEFAULT NULL,
  `quantity_rating` TINYINT UNSIGNED DEFAULT NULL,
  `behaviour_rating` TINYINT UNSIGNED NOT NULL,
  `review` VARCHAR(255) DEFAULT NULL,
  `created_at` DATETIME DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`specific_rating_id`),
  UNIQUE KEY `uq_specific_rating_subscription_date` (`subscription_id`, `service_date`),
  KEY `idx_specific_rating_provider` (`provider_id`),
  KEY `idx_specific_rating_resident` (`resident_user_id`),
  CONSTRAINT `fk_specific_rating_subscription` FOREIGN KEY (`subscription_id`)
    REFERENCES `Subscription` (`subscription_id`) ON DELETE CASCADE,
  CONSTRAINT `fk_specific_rating_provider` FOREIGN KEY (`provider_id`)
    REFERENCES `ServiceProvider` (`provider_id`) ON DELETE CASCADE,
  CONSTRAINT `fk_specific_rating_resident` FOREIGN KEY (`resident_user_id`)
    REFERENCES `User` (`user_id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
