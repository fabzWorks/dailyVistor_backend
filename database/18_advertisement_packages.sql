-- Select the project database before running this migration.
CREATE TABLE IF NOT EXISTS `AdvertisementPackagePurchase` (
  `purchase_id` INT NOT NULL AUTO_INCREMENT,
  `provider_id` INT NOT NULL,
  `purchase_key` VARCHAR(36) NOT NULL,
  `package_name` VARCHAR(20) NOT NULL,
  `cost` DECIMAL(10,2) NOT NULL,
  `impression_limit` INT NOT NULL,
  `coverage_radius_km` INT NOT NULL,
  `impressions_used` INT NOT NULL DEFAULT 0,
  `active` TINYINT(1) NOT NULL DEFAULT 0,
  `purchased_at` DATETIME NOT NULL,
  PRIMARY KEY (`purchase_id`),
  UNIQUE KEY `uk_ad_purchase_retry` (`provider_id`, `purchase_key`),
  KEY `idx_ad_provider_active` (`provider_id`, `active`),
  CONSTRAINT `fk_ad_purchase_provider` FOREIGN KEY (`provider_id`)
    REFERENCES `ServiceProvider` (`provider_id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `AdvertisementImpression` (
  `impression_id` BIGINT NOT NULL AUTO_INCREMENT,
  `purchase_id` INT NOT NULL,
  `provider_id` INT NOT NULL,
  `resident_id` INT NOT NULL,
  `search_key` VARCHAR(36) NOT NULL,
  PRIMARY KEY (`impression_id`),
  UNIQUE KEY `uk_ad_impression_search` (`resident_id`, `search_key`, `provider_id`),
  CONSTRAINT `fk_impression_purchase` FOREIGN KEY (`purchase_id`)
    REFERENCES `AdvertisementPackagePurchase` (`purchase_id`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
