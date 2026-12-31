USE DailyVisitorDB;
-- Purane confirmed today orders ko Payment table mein laao (safe to re-run).
INSERT IGNORE INTO Payment (subscription_id, billing_month, present_days, daily_rate, total_amount, status, payment_method, payment_date, confirmed_by_provider)
SELECT s.subscription_id, CONCAT('D', DATE_FORMAT(q.start_date,'%Y-%m-%d')), 1, COALESCE(q.total_amount,0), COALESCE(q.total_amount,0), 'PAID', 'CASH', DATE(COALESCE(q.paid_at,q.created_at)), 1
FROM ServiceRequest q JOIN Subscription s ON s.request_id=q.request_id
WHERE q.request_type='ONE_TIME' AND q.payment_status='PAID';
