-- SQL schema for storing posted ads (PostgreSQL)
-- Run in psql as a DB superuser or a role with CREATE EXTENSION privilege.

-- Enable UUID generator (Postgres)
CREATE EXTENSION IF NOT EXISTS "uuid-ossp";

CREATE TABLE IF NOT EXISTS post_ads (
  id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
  name VARCHAR(200) NOT NULL,
  phone VARCHAR(50) NOT NULL,
  email VARCHAR(200),
  property_type VARCHAR(100) NOT NULL,
  ad_type VARCHAR(50) NOT NULL DEFAULT 'Sell',
  location VARCHAR(255) NOT NULL,
  size VARCHAR(100),
  price VARCHAR(100) NOT NULL,
  description TEXT NOT NULL,
  dtcp BOOLEAN DEFAULT FALSE,
  status VARCHAR(50) NOT NULL DEFAULT 'pending',
  submitted_at TIMESTAMP WITH TIME ZONE DEFAULT now()
);

-- Optional MySQL-compatible version (commented out):
-- CREATE TABLE post_ads (
--   id CHAR(36) PRIMARY KEY,
--   name VARCHAR(200) NOT NULL,
--   phone VARCHAR(50) NOT NULL,
--   email VARCHAR(200),
--   property_type VARCHAR(100) NOT NULL,
--   ad_type VARCHAR(50) NOT NULL DEFAULT 'Sell',
--   location VARCHAR(255) NOT NULL,
--   size VARCHAR(100),
--   price VARCHAR(100) NOT NULL,
--   description TEXT NOT NULL,
--   dtcp BOOLEAN DEFAULT FALSE,
--   status VARCHAR(50) NOT NULL DEFAULT 'pending',
--   submitted_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP
-- );

-- Notes:
-- - `price` is VARCHAR to accommodate ranges and currency symbols used by the app.
-- - Adjust column sizes and types to match your production DB and validation rules.