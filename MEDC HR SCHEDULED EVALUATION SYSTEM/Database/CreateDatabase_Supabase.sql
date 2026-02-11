-- =============================================
-- MEDC HR Scheduled Evaluation System
-- Database Creation Script for Supabase (PostgreSQL)
-- =============================================

-- =============================================
-- DROP ALL EXISTING TABLES AND VIEWS
-- Run this first to clean up the old database
-- =============================================
DROP VIEW IF EXISTS vw_EvaluationStatistics CASCADE;
DROP VIEW IF EXISTS vw_PendingEvaluations CASCADE;
DROP VIEW IF EXISTS vw_ActiveEmployees CASCADE;
DROP TABLE IF EXISTS AuditLogs CASCADE;
DROP TABLE IF EXISTS Notifications CASCADE;
DROP TABLE IF EXISTS EvaluationDetails CASCADE;
DROP TABLE IF EXISTS Evaluations CASCADE;
DROP TABLE IF EXISTS EvaluationSchedules CASCADE;
DROP TABLE IF EXISTS EvaluationCriteria CASCADE;
DROP TABLE IF EXISTS Users CASCADE;
DROP TABLE IF EXISTS Employees CASCADE;
DROP TABLE IF EXISTS Positions CASCADE;
DROP TABLE IF EXISTS Departments CASCADE;

-- =============================================
-- Create Tables
-- =============================================

-- Departments Table
CREATE TABLE Departments (
    DepartmentId SERIAL PRIMARY KEY,
    DepartmentName VARCHAR(100) NOT NULL UNIQUE,
    CreatedAt TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- Employees Table
CREATE TABLE Employees (
    EmployeeId SERIAL PRIMARY KEY,
    EmployeeName VARCHAR(150) NOT NULL,
    DateHired DATE NOT NULL,
    FirstEvaluationDate DATE NULL,
    SecondEvaluationDate DATE NULL,
    DepartmentId INT NOT NULL,
    CreatedAt TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt TIMESTAMP NULL,
    CONSTRAINT FK_Employees_Departments FOREIGN KEY (DepartmentId) REFERENCES Departments(DepartmentId)
);

-- =============================================
-- Create Indexes
-- =============================================
CREATE INDEX IX_Employees_DepartmentId ON Employees(DepartmentId);
CREATE INDEX IX_Employees_DateHired ON Employees(DateHired);

-- =============================================
-- Insert Default Departments
-- =============================================
INSERT INTO Departments (DepartmentName) VALUES
    ('Accounting Department'),
    ('Payroll & Billing Department'),
    ('HR Department'),
    ('Grocery'),
    ('GMS'),
    ('Operation Department');

-- Success message
DO $$
BEGIN
    RAISE NOTICE 'MEDC HR Evaluation System Database created successfully!';
END $$;
