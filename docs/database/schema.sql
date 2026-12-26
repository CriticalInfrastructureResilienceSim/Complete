-- Critical Infrastructure Resilience Simulator
-- Run this whole script in MySQL Workbench (File > Open SQL Script, then the lightning bolt).
-- It matches the User model and AppDbContext in Cirs.Web exactly.

CREATE DATABASE IF NOT EXISTS cirs_db
  CHARACTER SET utf8mb4
  COLLATE utf8mb4_unicode_ci;

USE cirs_db;

CREATE TABLE IF NOT EXISTS users (
  id                  INT           NOT NULL AUTO_INCREMENT,
  full_name           VARCHAR(100)  NOT NULL,
  email               VARCHAR(150)  NOT NULL,
  password_hash       VARCHAR(255)  NOT NULL,
  role                VARCHAR(20)   NOT NULL DEFAULT 'User',
  is_active           TINYINT(1)    NOT NULL DEFAULT 1,
  failed_login_count  INT           NOT NULL DEFAULT 0,
  lockout_end         DATETIME      NULL,
  last_login_at       DATETIME      NULL,
  created_at          DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (id),
  CONSTRAINT uq_users_email UNIQUE (email)
) ENGINE = InnoDB;

-- Handy checks while testing (the password column holds a BCrypt hash, never the real password):
-- SELECT id, full_name, email, role, is_active, failed_login_count, lockout_end, last_login_at, created_at FROM users;
-- UPDATE users SET failed_login_count = 0, lockout_end = NULL WHERE email = 'test@example.com';  -- unlock an account

-- Simulator tables

CREATE TABLE IF NOT EXISTS workspaces (
  id INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
  owner_id INT NOT NULL,
  name VARCHAR(100) NOT NULL,
  is_public TINYINT(1) NOT NULL DEFAULT 0,
  copied_from_id INT NULL,
  created_at DATETIME NOT NULL,
  FOREIGN KEY (owner_id) REFERENCES users(id) ON DELETE CASCADE,
  FOREIGN KEY (copied_from_id) REFERENCES workspaces(id) ON DELETE SET NULL
) ENGINE = InnoDB;

CREATE TABLE IF NOT EXISTS workspace_members (
  workspace_id INT NOT NULL,
  user_id INT NOT NULL,
  role VARCHAR(10) NOT NULL,
  PRIMARY KEY (workspace_id, user_id),
  FOREIGN KEY (workspace_id) REFERENCES workspaces(id) ON DELETE CASCADE,
  FOREIGN KEY (user_id) REFERENCES users(id) ON DELETE CASCADE
) ENGINE = InnoDB;

CREATE TABLE IF NOT EXISTS towns (
  id INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
  workspace_id INT NOT NULL,
  name VARCHAR(60) NOT NULL,
  UNIQUE (workspace_id, name),
  FOREIGN KEY (workspace_id) REFERENCES workspaces(id) ON DELETE CASCADE
) ENGINE = InnoDB;

-- A NULL workspace_id marks a default that every workspace can use.

CREATE TABLE IF NOT EXISTS services (
  id INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
  workspace_id INT NULL,
  name VARCHAR(60) NOT NULL,
  unit VARCHAR(20) NOT NULL,
  FOREIGN KEY (workspace_id) REFERENCES workspaces(id) ON DELETE CASCADE
) ENGINE = InnoDB;

CREATE TABLE IF NOT EXISTS facility_types (
  id INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
  workspace_id INT NULL,
  name VARCHAR(60) NOT NULL,
  FOREIGN KEY (workspace_id) REFERENCES workspaces(id) ON DELETE CASCADE
) ENGINE = InnoDB;

CREATE TABLE IF NOT EXISTS facility_type_services (
  facility_type_id INT NOT NULL,
  service_id INT NOT NULL,
  supply INT NOT NULL DEFAULT 0,
  demand INT NOT NULL DEFAULT 0,
  backup INT NOT NULL DEFAULT 0,
  PRIMARY KEY (facility_type_id, service_id),
  FOREIGN KEY (facility_type_id) REFERENCES facility_types(id) ON DELETE CASCADE,
  FOREIGN KEY (service_id) REFERENCES services(id) ON DELETE CASCADE
) ENGINE = InnoDB;

CREATE TABLE IF NOT EXISTS facilities (
  id INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
  workspace_id INT NOT NULL,
  town_id INT NOT NULL,
  facility_type_id INT NOT NULL,
  name VARCHAR(100) NOT NULL,
  capacity INT NOT NULL,
  criticality INT NOT NULL,
  is_online TINYINT(1) NOT NULL DEFAULT 1,
  version INT NOT NULL DEFAULT 1,
  UNIQUE (workspace_id, name),
  FOREIGN KEY (workspace_id) REFERENCES workspaces(id) ON DELETE CASCADE,
  FOREIGN KEY (town_id) REFERENCES towns(id) ON DELETE RESTRICT,
  FOREIGN KEY (facility_type_id) REFERENCES facility_types(id) ON DELETE RESTRICT
) ENGINE = InnoDB;

CREATE TABLE IF NOT EXISTS facility_services (
  facility_id INT NOT NULL,
  service_id INT NOT NULL,
  supply INT NOT NULL DEFAULT 0,
  demand INT NOT NULL DEFAULT 0,
  backup INT NOT NULL DEFAULT 0,
  PRIMARY KEY (facility_id, service_id),
  FOREIGN KEY (facility_id) REFERENCES facilities(id) ON DELETE CASCADE,
  FOREIGN KEY (service_id) REFERENCES services(id) ON DELETE CASCADE
) ENGINE = InnoDB;

CREATE TABLE IF NOT EXISTS dependencies (
  id INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
  supplier_id INT NOT NULL,
  consumer_id INT NOT NULL,
  service_id INT NOT NULL,
  amount INT NOT NULL,
  is_active TINYINT(1) NOT NULL DEFAULT 1,
  UNIQUE (supplier_id, consumer_id, service_id),
  FOREIGN KEY (supplier_id) REFERENCES facilities(id) ON DELETE CASCADE,
  FOREIGN KEY (consumer_id) REFERENCES facilities(id) ON DELETE CASCADE,
  FOREIGN KEY (service_id) REFERENCES services(id) ON DELETE CASCADE
) ENGINE = InnoDB;

CREATE TABLE IF NOT EXISTS physical_links (
  id INT NOT NULL AUTO_INCREMENT PRIMARY KEY,
  site_a_id INT NOT NULL,
  site_b_id INT NOT NULL,
  distance INT NOT NULL,
  repair_cost INT NOT NULL,
  is_open TINYINT(1) NOT NULL DEFAULT 1,
  UNIQUE (site_a_id, site_b_id),
  FOREIGN KEY (site_a_id) REFERENCES facilities(id) ON DELETE CASCADE,
  FOREIGN KEY (site_b_id) REFERENCES facilities(id) ON DELETE CASCADE
) ENGINE = InnoDB;

-- Default services and facility types (made-up values)
INSERT IGNORE INTO services (id, workspace_id, name, unit) VALUES
  (1, NULL, 'Power', 'MW'),
  (2, NULL, 'Water', 'kL/h'),
  (3, NULL, 'Telecom', 'Gbps');
INSERT IGNORE INTO facility_types (id, workspace_id, name) VALUES
  (1, NULL, 'Power plant'),
  (2, NULL, 'Hydro dam'),
  (3, NULL, 'Substation'),
  (4, NULL, 'Water treatment plant'),
  (5, NULL, 'Pumping station'),
  (6, NULL, 'Hospital'),
  (7, NULL, 'Telecom tower'),
  (8, NULL, 'Fire station'),
  (9, NULL, 'School'),
  (10, NULL, 'Housing block');
INSERT IGNORE INTO facility_type_services (facility_type_id, service_id, supply, demand, backup) VALUES
  (1, 1, 200, 0, 0),
  (1, 2, 0, 20, 0),
  (2, 1, 150, 0, 0),
  (3, 1, 150, 100, 0),
  (4, 2, 150, 100, 0),
  (4, 1, 0, 30, 0),
  (5, 2, 100, 80, 0),
  (5, 1, 0, 20, 0),
  (6, 1, 0, 40, 20),
  (6, 2, 0, 30, 0),
  (6, 3, 0, 5, 0),
  (7, 3, 50, 0, 0),
  (7, 1, 0, 5, 2),
  (8, 1, 0, 5, 0),
  (8, 2, 0, 10, 0),
  (8, 3, 0, 2, 0),
  (9, 1, 0, 10, 0),
  (9, 2, 0, 8, 0),
  (9, 3, 0, 2, 0),
  (10, 1, 0, 20, 0),
  (10, 2, 0, 25, 0),
  (10, 3, 0, 4, 0);

CREATE TABLE IF NOT EXISTS facility_positions (
  facility_id INT NOT NULL PRIMARY KEY,
  x INT NOT NULL,
  y INT NOT NULL,
  FOREIGN KEY (facility_id) REFERENCES facilities(id) ON DELETE CASCADE
) ENGINE = InnoDB;

-- Treatment plants and pumping stations no longer need water to make water, which could never start.
UPDATE facility_type_services SET demand = 0 WHERE facility_type_id IN (4, 5) AND service_id = 2;
