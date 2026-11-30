CREATE EXTENSION IF NOT EXISTS vector;

CREATE SCHEMA IF NOT EXISTS claims_schema;
CREATE SCHEMA IF NOT EXISTS ai_schema;

CREATE TABLE claims_schema.policies (
    id SERIAL PRIMARY KEY,
    plan_code VARCHAR(20) UNIQUE NOT NULL,
    plan_name VARCHAR(100) NOT NULL,
    category VARCHAR(50) NOT NULL,
    sum_insured NUMERIC(12, 2) NOT NULL,
    base_annual_premium NUMERIC(10, 2) NOT NULL,
    waiting_period_months INT NOT NULL,
    copay_percent INT NOT NULL,
    benefits TEXT NOT NULL,
    exclusions TEXT NOT NULL
);

CREATE TABLE claims_schema.settlement_ratios (
    id SERIAL PRIMARY KEY,
    fiscal_year VARCHAR(10) NOT NULL,
    claim_category VARCHAR(50) NOT NULL,
    total_claims INT NOT NULL,
    settled_claims INT NOT NULL,
    rejected_claims INT NOT NULL,
    settlement_ratio NUMERIC(5, 2) NOT NULL,
    avg_tat_days NUMERIC(4, 1) NOT NULL
);

INSERT INTO claims_schema.policies (plan_code, plan_name, category, sum_insured, base_annual_premium, waiting_period_months, copay_percent, benefits, exclusions) VALUES
('SC-GOLD', 'SmartClaims Gold Family Floater', 'Family', 1000000, 14500, 24, 10,
 'Covers inpatient hospitalization, robotic cardiac/knee surgeries up to 80% sum insured, 60 days pre and 90 days post-hospitalization, 540 daycare procedures.',
 'Cosmetic procedures, non-accidental dental, 24-month waiting period for pre-existing diseases.'),
('SC-PLAT', 'SmartClaims Platinum Shield', 'Comprehensive', 2500000, 26800, 12, 0,
 'Zero co-pay, 100% robotic surgery cover, maternity cover up to 1.5L after 9 months, no room rent capping, worldwide emergency cover.',
 'Experimental therapies, self-inflicted injuries, 12-month waiting period for pre-existing diseases.'),
('SC-SENIOR', 'SmartClaims SeniorCare Prime', 'Senior Citizen', 500000, 19200, 12, 20,
 'Cataract cover up to 40,000 per eye, domiciliary hospitalization, dialysis, physiotherapy, and AYUSH treatments.',
 'Mandatory 20% co-pay, 24-month waiting period on joint replacement.');

INSERT INTO claims_schema.settlement_ratios (fiscal_year, claim_category, total_claims, settled_claims, rejected_claims, settlement_ratio, avg_tat_days) VALUES
('2021-22', 'Overall', 42000, 39144, 2856, 93.20, 6.5),
('2022-23', 'Overall', 48500, 46026, 2474, 94.90, 5.2),
('2023-24', 'Overall', 55200, 53102, 2098, 96.20, 4.1),
('2024-25', 'Overall', 61800, 60131, 1669, 97.30, 3.2),
('2025-26', 'Overall', 68400, 66963, 1437, 97.90, 2.4),
('2025-26', 'Cardiac', 12400, 12176, 224, 98.20, 2.1),
('2025-26', 'Orthopedic', 9800, 9457, 343, 96.50, 2.8);

CREATE INDEX IF NOT EXISTS idx_policies_category ON claims_schema.policies(category);

CREATE TABLE IF NOT EXISTS ai_schema.policy_audit_logs (
    id SERIAL PRIMARY KEY,
    policy_number VARCHAR(30) UNIQUE NOT NULL,
    plan_code VARCHAR(20) NOT NULL,
    member_name VARCHAR(100) NOT NULL,
    received_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE IF NOT EXISTS claims_schema.users (
    id SERIAL PRIMARY KEY,
    username VARCHAR(50) UNIQUE NOT NULL,
    password_hash VARCHAR(128) NOT NULL,
    role VARCHAR(20) NOT NULL CHECK (role IN ('Admin', 'Customer')),
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

-- Seed users using PostgreSQL's built-in sha256 digest (passwords: Admin@123 and User@123)
INSERT INTO claims_schema.users (username, password_hash, role) VALUES
('admin', encode(sha256('Admin@123'::bytea), 'hex'), 'Admin'),
('ananya', encode(sha256('User@123'::bytea), 'hex'), 'Customer'),
('rohan', encode(sha256('User@123'::bytea), 'hex'), 'Customer')
ON CONFLICT (username) DO NOTHING;

