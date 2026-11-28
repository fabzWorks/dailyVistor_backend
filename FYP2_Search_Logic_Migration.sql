-- =====================================================================================
-- FYP2 - MIGRATION for an EXISTING database (does NOT drop any data)
-- Adds what the new provider-search logic needs:
--   * ServiceRequest.groups_json  -> the resident's per-day details (days, time, products, quantity)
--   * Subscription.groups_json    -> the same details, copied when the provider accepts
-- Safe to run more than once.
-- =====================================================================================
USE FYP2;

SET @has_sr := (SELECT COUNT(*) FROM information_schema.COLUMNS
                WHERE TABLE_SCHEMA = 'FYP2' AND TABLE_NAME = 'ServiceRequest' AND COLUMN_NAME = 'groups_json');
SET @sql_sr := IF(@has_sr = 0, 'ALTER TABLE ServiceRequest ADD COLUMN groups_json LONGTEXT DEFAULT NULL AFTER notes', 'SELECT ''ServiceRequest.groups_json already exists''');
PREPARE st FROM @sql_sr; EXECUTE st; DEALLOCATE PREPARE st;

SET @has_sub := (SELECT COUNT(*) FROM information_schema.COLUMNS
                 WHERE TABLE_SCHEMA = 'FYP2' AND TABLE_NAME = 'Subscription' AND COLUMN_NAME = 'groups_json');
SET @sql_sub := IF(@has_sub = 0, 'ALTER TABLE Subscription ADD COLUMN groups_json LONGTEXT DEFAULT NULL AFTER daily_rate', 'SELECT ''Subscription.groups_json already exists''');
PREPARE st FROM @sql_sub; EXECUTE st; DEALLOCATE PREPARE st;

-- IMPORTANT: a provider is only found for a product (e.g. Camel Milk) if a row exists in ProviderPrice.
-- Old accounts created before this update have NO ProviderPrice rows. Each provider should open
-- Profile > Edit Profile > "Products & prices" once and save. (New sign-ups save them automatically.)
SELECT sp.provider_id, u.user_name, COUNT(pp.price_id) AS products_saved
FROM ServiceProvider sp
JOIN `User` u ON u.user_id = sp.user_id
LEFT JOIN ProviderPrice pp ON pp.provider_id = sp.provider_id
GROUP BY sp.provider_id, u.user_name;
