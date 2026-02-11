-- =============================================
-- MEDC HR Scheduled Evaluation System
-- Database Update Script - Add Branches Support
-- Run this in Supabase SQL Editor
-- =============================================

-- =============================================
-- STEP 1: Create Areas table (separate from Departments)
-- =============================================
CREATE TABLE IF NOT EXISTS Areas (
    AreaId SERIAL PRIMARY KEY,
    AreaName VARCHAR(100) NOT NULL UNIQUE
);

-- Insert the branch areas
INSERT INTO Areas (AreaName) 
VALUES ('Bacolod'), ('Butuan'), ('Cagayan'), ('Cebu'), ('Dumaguete'), ('FDC'),
       ('Gensan'), ('IloIlo'), ('Luzon'), ('Pagadian'), ('Valencia'), ('Zamboanga')
ON CONFLICT (AreaName) DO NOTHING;

-- =============================================
-- STEP 2: Make DepartmentId nullable for ADMIN BRANCH employees
-- =============================================
-- Allow NULL for DepartmentId (for branch employees who don't have departments)
ALTER TABLE Employees ALTER COLUMN DepartmentId DROP NOT NULL;

-- =============================================
-- STEP 3: Add Branch and AreaId columns to Employees
-- =============================================
-- Add Branch column to Employees table
ALTER TABLE Employees 
ADD COLUMN IF NOT EXISTS Branch VARCHAR(50) NOT NULL DEFAULT 'ADMIN HQ';

-- Add AreaId column for ADMIN BRANCH employees (references Areas table)
ALTER TABLE Employees 
ADD COLUMN IF NOT EXISTS AreaId INT NULL;

-- Add Area column for backward compatibility (stores area name directly)
ALTER TABLE Employees 
ADD COLUMN IF NOT EXISTS Area VARCHAR(100) NULL;

-- Create index for Branch filtering
CREATE INDEX IF NOT EXISTS IX_Employees_Branch ON Employees(Branch);

-- Update existing employees to ADMIN HQ (default)
UPDATE Employees SET Branch = 'ADMIN HQ' WHERE Branch IS NULL OR Branch = '';

-- =============================================
-- STEP 4: Remove branch areas from Departments table (if they exist)
-- =============================================
DELETE FROM Departments WHERE DepartmentName IN ('Bacolod', 'Butuan', 'Cagayan', 'Cebu', 'Dumaguete', 'FDC');

-- =============================================
-- IMPORTANT: Departments and Areas are SEPARATE
-- =============================================
-- ADMIN HQ employees:
--   - Use Departments: Accounting Department, Payroll & Billing Department, HR Department, Grocery, GMS
--   - AreaId is NULL, Area is NULL
--
-- ADMIN BRANCH employees:
--   - Use Areas table: Bacolod, Butuan, Cagayan, Cebu, Dumaguete, FDC, Gensan, IloIlo, Luzon, Pagadian, Valencia, Zamboanga
--   - DepartmentId is NULL (not used for grouping)
--   - Employees are grouped by Area, not Department
-- =============================================

-- Success message
DO $$
BEGIN
    RAISE NOTICE 'Branches support added successfully!';
    RAISE NOTICE 'Created Areas table with: Bacolod, Butuan, Cagayan, Cebu, Dumaguete, FDC, Gensan, IloIlo, Luzon, Pagadian, Valencia, Zamboanga';
    RAISE NOTICE 'DepartmentId is now nullable for ADMIN BRANCH employees';
    RAISE NOTICE 'ADMIN HQ uses Departments for grouping';
    RAISE NOTICE 'ADMIN BRANCH uses Areas for grouping';
END $$;
