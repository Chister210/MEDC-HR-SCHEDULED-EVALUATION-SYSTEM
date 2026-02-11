-- =============================================
-- MEDC HR Scheduled Evaluation System
-- Database Creation Script for SQL Server
-- =============================================

-- Create Database
IF NOT EXISTS (SELECT * FROM sys.databases WHERE name = 'MEDC_HR_EvaluationDB')
BEGIN
    CREATE DATABASE MEDC_HR_EvaluationDB;
END
GO

USE MEDC_HR_EvaluationDB;
GO

-- =============================================
-- Drop existing tables (if recreating)
-- =============================================
/*
DROP TABLE IF EXISTS AuditLogs;
DROP TABLE IF EXISTS Notifications;
DROP TABLE IF EXISTS EvaluationDetails;
DROP TABLE IF EXISTS Evaluations;
DROP TABLE IF EXISTS EvaluationSchedules;
DROP TABLE IF EXISTS EvaluationCriteria;
DROP TABLE IF EXISTS Users;
DROP TABLE IF EXISTS Employees;
DROP TABLE IF EXISTS Positions;
DROP TABLE IF EXISTS Departments;
*/

-- =============================================
-- Create Tables
-- =============================================

-- Departments Table
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Departments')
BEGIN
    CREATE TABLE Departments (
        DepartmentId INT IDENTITY(1,1) PRIMARY KEY,
        DepartmentCode NVARCHAR(20) NOT NULL UNIQUE,
        DepartmentName NVARCHAR(100) NOT NULL,
        Description NVARCHAR(500) NULL,
        ManagerId INT NULL,
        IsActive BIT NOT NULL DEFAULT 1,
        CreatedAt DATETIME NOT NULL DEFAULT GETDATE(),
        UpdatedAt DATETIME NULL
    );
END
GO

-- Positions Table
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Positions')
BEGIN
    CREATE TABLE Positions (
        PositionId INT IDENTITY(1,1) PRIMARY KEY,
        PositionCode NVARCHAR(20) NOT NULL UNIQUE,
        PositionTitle NVARCHAR(100) NOT NULL,
        Description NVARCHAR(500) NULL,
        DepartmentId INT NULL,
        SalaryGradeMin DECIMAL(18,2) NULL,
        SalaryGradeMax DECIMAL(18,2) NULL,
        IsActive BIT NOT NULL DEFAULT 1,
        CreatedAt DATETIME NOT NULL DEFAULT GETDATE(),
        UpdatedAt DATETIME NULL,
        CONSTRAINT FK_Positions_Departments FOREIGN KEY (DepartmentId) REFERENCES Departments(DepartmentId)
    );
END
GO

-- Employees Table
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Employees')
BEGIN
    CREATE TABLE Employees (
        EmployeeId INT IDENTITY(1,1) PRIMARY KEY,
        EmployeeNumber NVARCHAR(20) NOT NULL UNIQUE,
        FirstName NVARCHAR(50) NOT NULL,
        MiddleName NVARCHAR(50) NULL,
        LastName NVARCHAR(50) NOT NULL,
        Email NVARCHAR(100) NULL,
        Phone NVARCHAR(20) NULL,
        DepartmentId INT NOT NULL,
        PositionId INT NOT NULL,
        SupervisorId INT NULL,
        HireDate DATE NOT NULL,
        RegularizationDate DATE NULL,
        EmploymentStatus NVARCHAR(20) NOT NULL DEFAULT 'Probationary', -- Probationary, Regular, Contractual
        Status NVARCHAR(20) NOT NULL DEFAULT 'Active', -- Active, Inactive, Terminated, Deleted
        CreatedAt DATETIME NOT NULL DEFAULT GETDATE(),
        UpdatedAt DATETIME NULL,
        CreatedBy INT NULL,
        UpdatedBy INT NULL,
        CONSTRAINT FK_Employees_Departments FOREIGN KEY (DepartmentId) REFERENCES Departments(DepartmentId),
        CONSTRAINT FK_Employees_Positions FOREIGN KEY (PositionId) REFERENCES Positions(PositionId),
        CONSTRAINT FK_Employees_Supervisor FOREIGN KEY (SupervisorId) REFERENCES Employees(EmployeeId)
    );
END
GO

-- Add ManagerId FK after Employees table is created
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE name = 'FK_Departments_Manager')
BEGIN
    ALTER TABLE Departments
    ADD CONSTRAINT FK_Departments_Manager FOREIGN KEY (ManagerId) REFERENCES Employees(EmployeeId);
END
GO

-- Users Table
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Users')
BEGIN
    CREATE TABLE Users (
        UserId INT IDENTITY(1,1) PRIMARY KEY,
        Username NVARCHAR(50) NOT NULL UNIQUE,
        PasswordHash NVARCHAR(256) NOT NULL,
        Salt NVARCHAR(64) NOT NULL,
        EmployeeId INT NULL,
        Role NVARCHAR(20) NOT NULL DEFAULT 'User', -- Admin, HR, Supervisor, User
        Email NVARCHAR(100) NOT NULL,
        IsActive BIT NOT NULL DEFAULT 1,
        IsLocked BIT NOT NULL DEFAULT 0,
        FailedLoginAttempts INT NOT NULL DEFAULT 0,
        LastLoginAt DATETIME NULL,
        LockedUntil DATETIME NULL,
        CreatedAt DATETIME NOT NULL DEFAULT GETDATE(),
        UpdatedAt DATETIME NULL,
        CreatedBy INT NULL,
        UpdatedBy INT NULL,
        CONSTRAINT FK_Users_Employees FOREIGN KEY (EmployeeId) REFERENCES Employees(EmployeeId)
    );
END
GO

-- Evaluation Criteria Table
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'EvaluationCriteria')
BEGIN
    CREATE TABLE EvaluationCriteria (
        CriteriaId INT IDENTITY(1,1) PRIMARY KEY,
        CriteriaCode NVARCHAR(20) NOT NULL UNIQUE,
        CriteriaName NVARCHAR(100) NOT NULL,
        Description NVARCHAR(500) NULL,
        Category NVARCHAR(50) NOT NULL, -- Performance, Competency, Behavioral, Goals
        Weight DECIMAL(5,2) NOT NULL DEFAULT 1.00,
        DisplayOrder INT NOT NULL DEFAULT 0,
        IsRequired BIT NOT NULL DEFAULT 1,
        IsActive BIT NOT NULL DEFAULT 1,
        ApplicableEvaluationTypes NVARCHAR(200) NULL, -- Comma-separated: Probationary,Regular,Annual
        CreatedAt DATETIME NOT NULL DEFAULT GETDATE(),
        UpdatedAt DATETIME NULL
    );
END
GO

-- Evaluation Schedules Table
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'EvaluationSchedules')
BEGIN
    CREATE TABLE EvaluationSchedules (
        ScheduleId INT IDENTITY(1,1) PRIMARY KEY,
        ScheduleName NVARCHAR(100) NOT NULL,
        Description NVARCHAR(500) NULL,
        EvaluationType NVARCHAR(20) NOT NULL, -- Probationary, Regular, Annual, Special
        ScheduleStartDate DATE NOT NULL,
        ScheduleEndDate DATE NOT NULL,
        EvaluationPeriodDays INT NOT NULL DEFAULT 90,
        DepartmentId INT NULL, -- NULL means all departments
        Status NVARCHAR(20) NOT NULL DEFAULT 'Pending', -- Pending, Active, Completed, Cancelled
        NotifyEmployees BIT NOT NULL DEFAULT 1,
        NotifySupervisors BIT NOT NULL DEFAULT 1,
        ReminderDaysBefore INT NOT NULL DEFAULT 7,
        CreatedAt DATETIME NOT NULL DEFAULT GETDATE(),
        UpdatedAt DATETIME NULL,
        CreatedBy INT NULL,
        UpdatedBy INT NULL,
        CONSTRAINT FK_EvaluationSchedules_Departments FOREIGN KEY (DepartmentId) REFERENCES Departments(DepartmentId)
    );
END
GO

-- Evaluations Table
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Evaluations')
BEGIN
    CREATE TABLE Evaluations (
        EvaluationId INT IDENTITY(1,1) PRIMARY KEY,
        EmployeeId INT NOT NULL,
        ScheduleId INT NOT NULL,
        EvaluatorId INT NOT NULL,
        EvaluationType NVARCHAR(20) NOT NULL,
        EvaluationPeriodStart DATE NOT NULL,
        EvaluationPeriodEnd DATE NOT NULL,
        EvaluationDate DATE NULL,
        DueDate DATE NOT NULL,
        OverallScore DECIMAL(5,2) NULL,
        OverallRating NVARCHAR(30) NULL, -- Outstanding, Very Satisfactory, Satisfactory, Needs Improvement, Unsatisfactory
        Strengths NVARCHAR(MAX) NULL,
        AreasForImprovement NVARCHAR(MAX) NULL,
        Recommendations NVARCHAR(MAX) NULL,
        EmployeeComments NVARCHAR(MAX) NULL,
        EvaluatorComments NVARCHAR(MAX) NULL,
        Status NVARCHAR(20) NOT NULL DEFAULT 'Pending', -- Pending, InProgress, Submitted, Reviewed, Approved, Rejected
        EmployeeAcknowledgedAt DATETIME NULL,
        ApprovedAt DATETIME NULL,
        ApprovedBy INT NULL,
        CreatedAt DATETIME NOT NULL DEFAULT GETDATE(),
        UpdatedAt DATETIME NULL,
        CreatedBy INT NULL,
        UpdatedBy INT NULL,
        CONSTRAINT FK_Evaluations_Employees FOREIGN KEY (EmployeeId) REFERENCES Employees(EmployeeId),
        CONSTRAINT FK_Evaluations_Schedules FOREIGN KEY (ScheduleId) REFERENCES EvaluationSchedules(ScheduleId),
        CONSTRAINT FK_Evaluations_Evaluator FOREIGN KEY (EvaluatorId) REFERENCES Employees(EmployeeId)
    );
END
GO

-- Evaluation Details Table
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'EvaluationDetails')
BEGIN
    CREATE TABLE EvaluationDetails (
        DetailId INT IDENTITY(1,1) PRIMARY KEY,
        EvaluationId INT NOT NULL,
        CriteriaId INT NOT NULL,
        Score DECIMAL(5,2) NOT NULL,
        WeightedScore DECIMAL(5,2) NOT NULL,
        Rating NVARCHAR(30) NULL,
        Comments NVARCHAR(1000) NULL,
        CreatedAt DATETIME NOT NULL DEFAULT GETDATE(),
        UpdatedAt DATETIME NULL,
        CONSTRAINT FK_EvaluationDetails_Evaluations FOREIGN KEY (EvaluationId) REFERENCES Evaluations(EvaluationId) ON DELETE CASCADE,
        CONSTRAINT FK_EvaluationDetails_Criteria FOREIGN KEY (CriteriaId) REFERENCES EvaluationCriteria(CriteriaId)
    );
END
GO

-- Notifications Table
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Notifications')
BEGIN
    CREATE TABLE Notifications (
        NotificationId INT IDENTITY(1,1) PRIMARY KEY,
        UserId INT NOT NULL,
        Title NVARCHAR(200) NOT NULL,
        Message NVARCHAR(1000) NOT NULL,
        NotificationType NVARCHAR(50) NOT NULL, -- EvaluationDue, EvaluationReminder, EvaluationComplete, System
        ReferenceId INT NULL,
        ReferenceType NVARCHAR(50) NULL,
        IsRead BIT NOT NULL DEFAULT 0,
        ReadAt DATETIME NULL,
        IsSent BIT NOT NULL DEFAULT 0,
        SentAt DATETIME NULL,
        CreatedAt DATETIME NOT NULL DEFAULT GETDATE(),
        CONSTRAINT FK_Notifications_Users FOREIGN KEY (UserId) REFERENCES Users(UserId)
    );
END
GO

-- Audit Logs Table
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'AuditLogs')
BEGIN
    CREATE TABLE AuditLogs (
        AuditLogId BIGINT IDENTITY(1,1) PRIMARY KEY,
        UserId INT NULL,
        TableName NVARCHAR(100) NOT NULL,
        RecordId INT NOT NULL,
        Action NVARCHAR(20) NOT NULL, -- Insert, Update, Delete
        OldValues NVARCHAR(MAX) NULL,
        NewValues NVARCHAR(MAX) NULL,
        IpAddress NVARCHAR(50) NULL,
        CreatedAt DATETIME NOT NULL DEFAULT GETDATE(),
        CONSTRAINT FK_AuditLogs_Users FOREIGN KEY (UserId) REFERENCES Users(UserId)
    );
END
GO

-- =============================================
-- Create Indexes
-- =============================================

-- Employees Indexes
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Employees_DepartmentId')
    CREATE INDEX IX_Employees_DepartmentId ON Employees(DepartmentId);

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Employees_SupervisorId')
    CREATE INDEX IX_Employees_SupervisorId ON Employees(SupervisorId);

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Employees_Status')
    CREATE INDEX IX_Employees_Status ON Employees(Status);

-- Evaluations Indexes
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Evaluations_EmployeeId')
    CREATE INDEX IX_Evaluations_EmployeeId ON Evaluations(EmployeeId);

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Evaluations_EvaluatorId')
    CREATE INDEX IX_Evaluations_EvaluatorId ON Evaluations(EvaluatorId);

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Evaluations_ScheduleId')
    CREATE INDEX IX_Evaluations_ScheduleId ON Evaluations(ScheduleId);

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Evaluations_Status')
    CREATE INDEX IX_Evaluations_Status ON Evaluations(Status);

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Evaluations_DueDate')
    CREATE INDEX IX_Evaluations_DueDate ON Evaluations(DueDate);

-- Notifications Indexes
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Notifications_UserId')
    CREATE INDEX IX_Notifications_UserId ON Notifications(UserId);

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Notifications_IsRead')
    CREATE INDEX IX_Notifications_IsRead ON Notifications(UserId, IsRead);

-- =============================================
-- Insert Default Data
-- =============================================

-- Insert Default Departments
IF NOT EXISTS (SELECT * FROM Departments WHERE DepartmentCode = 'ADMIN')
BEGIN
    INSERT INTO Departments (DepartmentCode, DepartmentName, Description)
    VALUES 
        ('ADMIN', 'Administration', 'Administrative Department'),
        ('HR', 'Human Resources', 'Human Resources Department'),
        ('FIN', 'Finance', 'Finance and Accounting Department'),
        ('IT', 'Information Technology', 'IT Department'),
        ('OPS', 'Operations', 'Operations Department'),
        ('MKT', 'Marketing', 'Marketing Department'),
        ('ENG', 'Engineering', 'Engineering Department');
END
GO

-- Insert Default Positions
IF NOT EXISTS (SELECT * FROM Positions WHERE PositionCode = 'MGR')
BEGIN
    INSERT INTO Positions (PositionCode, PositionTitle, Description)
    VALUES 
        ('MGR', 'Manager', 'Department Manager'),
        ('SUPV', 'Supervisor', 'Team Supervisor'),
        ('SR', 'Senior Staff', 'Senior Level Staff'),
        ('JR', 'Junior Staff', 'Junior Level Staff'),
        ('ASST', 'Assistant', 'Department Assistant'),
        ('DIR', 'Director', 'Department Director'),
        ('EXEC', 'Executive', 'Executive Level');
END
GO

-- Insert Default Evaluation Criteria
IF NOT EXISTS (SELECT * FROM EvaluationCriteria WHERE CriteriaCode = 'PERF01')
BEGIN
    INSERT INTO EvaluationCriteria (CriteriaCode, CriteriaName, Description, Category, Weight, DisplayOrder, IsRequired)
    VALUES 
        -- Performance Criteria
        ('PERF01', 'Quality of Work', 'Accuracy, thoroughness, and reliability of work output', 'Performance', 1.5, 1, 1),
        ('PERF02', 'Productivity', 'Volume of acceptable work produced', 'Performance', 1.5, 2, 1),
        ('PERF03', 'Job Knowledge', 'Understanding of job requirements and procedures', 'Performance', 1.0, 3, 1),
        ('PERF04', 'Meeting Deadlines', 'Ability to complete tasks within specified timeframes', 'Performance', 1.0, 4, 1),
        
        -- Competency Criteria
        ('COMP01', 'Problem Solving', 'Ability to identify and resolve work-related issues', 'Competency', 1.0, 5, 1),
        ('COMP02', 'Communication', 'Effectiveness in verbal and written communication', 'Competency', 1.0, 6, 1),
        ('COMP03', 'Technical Skills', 'Proficiency in required technical abilities', 'Competency', 1.0, 7, 1),
        ('COMP04', 'Adaptability', 'Flexibility and ability to adjust to changes', 'Competency', 1.0, 8, 1),
        
        -- Behavioral Criteria
        ('BEH01', 'Attendance & Punctuality', 'Reliability in attendance and timeliness', 'Behavioral', 1.0, 9, 1),
        ('BEH02', 'Teamwork', 'Collaboration and cooperation with colleagues', 'Behavioral', 1.0, 10, 1),
        ('BEH03', 'Initiative', 'Self-motivation and proactive approach to work', 'Behavioral', 1.0, 11, 1),
        ('BEH04', 'Professional Conduct', 'Adherence to workplace policies and ethics', 'Behavioral', 1.0, 12, 1);
END
GO

-- Insert Default Admin User (Password: Admin@123)
-- Note: In production, change this password immediately
IF NOT EXISTS (SELECT * FROM Users WHERE Username = 'admin')
BEGIN
    INSERT INTO Users (Username, PasswordHash, Salt, Role, Email, IsActive)
    VALUES (
        'admin',
        'n/c8YhKFJ7g5Jz4MXgvUfQKV9h5N6gKw5E3Q0K8+jCE=', -- This is a placeholder hash
        'dGhpcyBpcyBhIHNhbXBsZSBzYWx0IGZvciBkZW1vIHB1cnBvc2Vz',
        'Admin',
        'admin@medc.com',
        1
    );
END
GO

-- =============================================
-- Create Views
-- =============================================

-- View: Active Employees with Department and Position
IF EXISTS (SELECT * FROM sys.views WHERE name = 'vw_ActiveEmployees')
    DROP VIEW vw_ActiveEmployees;
GO

CREATE VIEW vw_ActiveEmployees AS
SELECT 
    e.EmployeeId,
    e.EmployeeNumber,
    e.FirstName,
    e.MiddleName,
    e.LastName,
    CONCAT(e.FirstName, ' ', ISNULL(e.MiddleName + ' ', ''), e.LastName) AS FullName,
    e.Email,
    e.Phone,
    e.HireDate,
    e.RegularizationDate,
    e.EmploymentStatus,
    d.DepartmentId,
    d.DepartmentName,
    p.PositionId,
    p.PositionTitle,
    e.SupervisorId,
    CONCAT(s.FirstName, ' ', s.LastName) AS SupervisorName
FROM Employees e
INNER JOIN Departments d ON e.DepartmentId = d.DepartmentId
INNER JOIN Positions p ON e.PositionId = p.PositionId
LEFT JOIN Employees s ON e.SupervisorId = s.EmployeeId
WHERE e.Status = 'Active';
GO

-- View: Pending Evaluations Summary
IF EXISTS (SELECT * FROM sys.views WHERE name = 'vw_PendingEvaluations')
    DROP VIEW vw_PendingEvaluations;
GO

CREATE VIEW vw_PendingEvaluations AS
SELECT 
    ev.EvaluationId,
    ev.EmployeeId,
    CONCAT(emp.FirstName, ' ', emp.LastName) AS EmployeeName,
    emp.EmployeeNumber,
    d.DepartmentName,
    ev.EvaluatorId,
    CONCAT(evl.FirstName, ' ', evl.LastName) AS EvaluatorName,
    ev.EvaluationType,
    ev.DueDate,
    DATEDIFF(DAY, GETDATE(), ev.DueDate) AS DaysUntilDue,
    ev.Status,
    es.ScheduleName
FROM Evaluations ev
INNER JOIN Employees emp ON ev.EmployeeId = emp.EmployeeId
INNER JOIN Employees evl ON ev.EvaluatorId = evl.EmployeeId
INNER JOIN Departments d ON emp.DepartmentId = d.DepartmentId
INNER JOIN EvaluationSchedules es ON ev.ScheduleId = es.ScheduleId
WHERE ev.Status IN ('Pending', 'InProgress');
GO

-- View: Evaluation Statistics
IF EXISTS (SELECT * FROM sys.views WHERE name = 'vw_EvaluationStatistics')
    DROP VIEW vw_EvaluationStatistics;
GO

CREATE VIEW vw_EvaluationStatistics AS
SELECT 
    d.DepartmentId,
    d.DepartmentName,
    COUNT(DISTINCT e.EmployeeId) AS TotalEmployees,
    COUNT(ev.EvaluationId) AS TotalEvaluations,
    SUM(CASE WHEN ev.Status = 'Approved' THEN 1 ELSE 0 END) AS CompletedEvaluations,
    SUM(CASE WHEN ev.Status IN ('Pending', 'InProgress') THEN 1 ELSE 0 END) AS PendingEvaluations,
    SUM(CASE WHEN ev.Status IN ('Pending', 'InProgress') AND ev.DueDate < GETDATE() THEN 1 ELSE 0 END) AS OverdueEvaluations,
    AVG(CASE WHEN ev.Status = 'Approved' THEN ev.OverallScore ELSE NULL END) AS AverageScore
FROM Departments d
LEFT JOIN Employees e ON d.DepartmentId = e.DepartmentId AND e.Status = 'Active'
LEFT JOIN Evaluations ev ON e.EmployeeId = ev.EmployeeId
GROUP BY d.DepartmentId, d.DepartmentName;
GO

PRINT 'MEDC HR Evaluation System Database created successfully!';
GO
