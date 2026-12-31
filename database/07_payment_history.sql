USE DailyVisitorDB;
CREATE TABLE IF NOT EXISTS PaymentHistory (history_id INT AUTO_INCREMENT PRIMARY KEY, subscription_id INT NOT NULL,
  amount DECIMAL(10,2) NOT NULL, period VARCHAR(20) NOT NULL, paid_at DATETIME NOT NULL,
  FOREIGN KEY (subscription_id) REFERENCES Subscription(subscription_id) ON DELETE CASCADE);
-- Old payments are copied once.
INSERT INTO PaymentHistory (subscription_id, amount, period, paid_at)
  SELECT subscription_id, total_amount, billing_month, COALESCE(payment_date, created_at) FROM Payment
  WHERE status='PAID' AND NOT EXISTS (SELECT 1 FROM PaymentHistory);
-- Every new paid amount is logged automatically.
DROP TRIGGER IF EXISTS trg_payment_insert;
CREATE TRIGGER trg_payment_insert AFTER INSERT ON Payment FOR EACH ROW
  INSERT INTO PaymentHistory (subscription_id, amount, period, paid_at)
  SELECT NEW.subscription_id, NEW.total_amount, NEW.billing_month, NOW() FROM DUAL WHERE NEW.status='PAID';
DROP TRIGGER IF EXISTS trg_payment_update;
CREATE TRIGGER trg_payment_update AFTER UPDATE ON Payment FOR EACH ROW
  INSERT INTO PaymentHistory (subscription_id, amount, period, paid_at)
  SELECT NEW.subscription_id, NEW.total_amount - IF(OLD.status='PAID', OLD.total_amount, 0), NEW.billing_month, NOW() FROM DUAL
  WHERE NEW.status='PAID' AND (OLD.status<>'PAID' OR NEW.total_amount<>OLD.total_amount);
