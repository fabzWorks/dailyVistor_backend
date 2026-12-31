USE DailyVisitorDB;
CREATE TABLE IF NOT EXISTS Complaint (complaint_id INT AUTO_INCREMENT PRIMARY KEY, subscription_id INT NOT NULL,
  description VARCHAR(500) NOT NULL, photo MEDIUMTEXT NULL, status VARCHAR(20) NOT NULL DEFAULT 'OPEN', created_at DATETIME DEFAULT CURRENT_TIMESTAMP,
  FOREIGN KEY (subscription_id) REFERENCES Subscription(subscription_id) ON DELETE CASCADE);
CREATE TABLE IF NOT EXISTS ProviderHoliday (holiday_id INT AUTO_INCREMENT PRIMARY KEY, provider_id INT NOT NULL,
  start_date DATE NOT NULL, end_date DATE NOT NULL, reason VARCHAR(200) NOT NULL,
  FOREIGN KEY (provider_id) REFERENCES ServiceProvider(provider_id) ON DELETE CASCADE);
CREATE TABLE IF NOT EXISTS EmergencyContact (user_id INT PRIMARY KEY, name VARCHAR(100) NOT NULL, phone VARCHAR(20) NOT NULL,
  FOREIGN KEY (user_id) REFERENCES `User`(user_id) ON DELETE CASCADE);
CREATE TABLE IF NOT EXISTS DeliveryProof (proof_id INT AUTO_INCREMENT PRIMARY KEY, subscription_id INT NOT NULL,
  photo MEDIUMTEXT NOT NULL, delivered_at DATETIME NOT NULL,
  FOREIGN KEY (subscription_id) REFERENCES Subscription(subscription_id) ON DELETE CASCADE);
