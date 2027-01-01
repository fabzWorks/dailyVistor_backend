-- Adds notification type used by the resident Tasks/addrating scenario.
ALTER TABLE `Notification`
  MODIFY COLUMN `type` ENUM(
    'REQUEST',
    'VISIT',
    'ARRIVAL',
    'COMPLETION',
    'ALTERNATE',wa
    'OUT_OF_STATION',
    'PAYMENT',
    'NEW_VISITOR',
    'TOP_RATED_VISITOR'
  ) NOT NULL DEFAULT 'VISIT';
