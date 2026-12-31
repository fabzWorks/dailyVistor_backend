-- Add separate catalog products so providers can price each ghee type.
INSERT INTO `Product` (`product_id`, `service_id`, `product_name`, `unit`, `language`) VALUES
(28, 1, 'Cow Ghee', 'kg', NULL),
(29, 1, 'Buffalo Ghee', 'kg', NULL),
(30, 1, 'Camel Ghee', 'kg', NULL),
(31, 1, 'Goat Ghee', 'kg', NULL)
ON DUPLICATE KEY UPDATE `product_name` = VALUES(`product_name`), `unit` = VALUES(`unit`);
