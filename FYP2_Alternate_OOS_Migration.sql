-- Run this against the existing FYP2 database. Does NOT drop existing data.
USE FYP2;

CREATE TABLE IF NOT EXISTS AlternateInvitation (
  invitation_id INT AUTO_INCREMENT PRIMARY KEY,
  requester_id INT NOT NULL,
  invitee_id INT NOT NULL,
  status ENUM('PENDING','ACCEPTED','REJECTED') NOT NULL DEFAULT 'PENDING',
  created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
  responded_at DATETIME NULL,
  UNIQUE KEY uq_alternate_invitation (requester_id, invitee_id),
  KEY ix_invitee_status (invitee_id, status),
  CONSTRAINT fk_inv_requester FOREIGN KEY (requester_id) REFERENCES `User`(user_id) ON DELETE CASCADE,
  CONSTRAINT fk_inv_invitee FOREIGN KEY (invitee_id) REFERENCES `User`(user_id) ON DELETE CASCADE
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS OutOfStationDecision (
  decision_id INT AUTO_INCREMENT PRIMARY KEY,
  oos_id INT NOT NULL,
  subscription_id INT NOT NULL,
  service_date DATE NOT NULL,
  action ENUM('SKIP','ALTERNATE') NOT NULL,
  alternate_id INT NULL,
  notes VARCHAR(255) NULL,
  created_at DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
  UNIQUE KEY uq_oos_subscription_date (oos_id, subscription_id, service_date),
  CONSTRAINT fk_oos_decision_oos FOREIGN KEY (oos_id) REFERENCES OutOfStation(oos_id) ON DELETE CASCADE,
  CONSTRAINT fk_oos_decision_subscription FOREIGN KEY (subscription_id) REFERENCES Subscription(subscription_id) ON DELETE CASCADE,
  CONSTRAINT fk_oos_decision_alternate FOREIGN KEY (alternate_id) REFERENCES Alternate(alternate_id) ON DELETE SET NULL
) ENGINE=InnoDB;
