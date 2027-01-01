-- Allows Notification rows for nearby-resident new visitor banners.
ALTER TABLE `Notification`
  MODIFY COLUMN `type` ENUM(
    'REQUEST',
    'VISIT',
    'ARRIVAL',
    'COMPLETION',
    'ALTERNATE',
    'OUT_OF_STATION',
    'PAYMENT',
    'NEW_VISITOR',
    'TOP_RATED_VISITOR'
  ) NOT NULL DEFAULT 'VISIT';
