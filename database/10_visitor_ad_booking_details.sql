-- Lets an area notification open the new visitor's public service and booking details.
-- Run once on an existing database after 09_recommendation_notification_details.sql.
ALTER TABLE `Notification`
  MODIFY COLUMN `type` ENUM('REQUEST', 'VISIT', 'ARRIVAL', 'COMPLETION', 'ALTERNATE', 'OUT_OF_STATION', 'PAYMENT', 'NEW_VISITOR', 'TOP_RATED_VISITOR', 'RECOMMENDATION') NOT NULL DEFAULT 'VISIT',
  ADD COLUMN `provider_id` INT DEFAULT NULL AFTER `recommendation_id`,
  ADD KEY `idx_notif_provider` (`provider_id`),
  ADD CONSTRAINT `fk_notif_provider`
    FOREIGN KEY (`provider_id`) REFERENCES `ServiceProvider` (`provider_id`) ON DELETE SET NULL;
