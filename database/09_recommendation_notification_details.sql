-- Recommendation notifications point to a row containing the visitor and booking details.
-- Run once on an existing database after 06_recommendations.sql.
ALTER TABLE `Notification`
  MODIFY COLUMN `type` ENUM('REQUEST', 'VISIT', 'ARRIVAL', 'COMPLETION', 'ALTERNATE', 'OUT_OF_STATION', 'PAYMENT', 'NEW_VISITOR', 'TOP_RATED_VISITOR', 'RECOMMENDATION') NOT NULL DEFAULT 'VISIT',
  ADD COLUMN `recommendation_id` INT DEFAULT NULL AFTER `type`,
  ADD KEY `idx_notif_recommendation` (`recommendation_id`),
  ADD CONSTRAINT `fk_notif_recommendation`
    FOREIGN KEY (`recommendation_id`) REFERENCES `Recommendation` (`recommendation_id`) ON DELETE SET NULL;
