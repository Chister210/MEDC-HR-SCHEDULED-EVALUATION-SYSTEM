# MEDC HR Scheduled Evaluation System

## Overview
A comprehensive WPF desktop application for managing employee performance evaluations at MEDC HR. Built with C# .NET 8.0, WPF, and SQL Server.

## Features
- **Employee Management**: Add, edit, and manage employee records
- **Evaluation Scheduling**: Create and manage evaluation schedules
- **Performance Evaluations**: Conduct and track employee evaluations
- **Reports & Analytics**: Generate comprehensive evaluation reports
- **User Authentication**: Secure login with role-based access control
- **Notifications**: Automated reminders for upcoming evaluations

## Technology Stack
- **Frontend**: WPF with Material Design
- **Backend**: C# .NET 8.0
- **Database**: SQL Server
- **Architecture**: MVVM Pattern
- **ORM**: Dapper (Micro-ORM)
- **DI**: Microsoft.Extensions.DependencyInjection

## Project Structure
```
MEDC HR SCHEDULED EVALUATION SYSTEM/
├── Assets/                  # Icons and images
│   ├── Icons/
│   └── Images/
├── Data/                    # Data access layer
│   ├── DatabaseContext.cs
│   └── Repositories/
├── Database/                # SQL scripts
│   └── CreateDatabase.sql
├── Helpers/                 # Utility classes
│   ├── Commands.cs
│   └── Converters.cs
├── Models/                  # Domain models
│   ├── Employee.cs
│   ├── Evaluation.cs
│   ├── EvaluationSchedule.cs
│   └── ...
├── Resources/               # XAML resources
│   └── Styles/
├── Services/                # Business logic
│   ├── AuthenticationService.cs
│   ├── EvaluationService.cs
│   └── ...
├── ViewModels/              # MVVM ViewModels
│   ├── MainViewModel.cs
│   ├── DashboardViewModel.cs
│   └── ...
├── Views/                   # UI Views
│   ├── Windows/
│   └── UserControls/
├── App.xaml
├── App.xaml.cs
└── appsettings.json
```

## Setup Instructions

### Prerequisites
1. .NET 8.0 SDK
2. SQL Server (LocalDB or full installation)
3. Visual Studio 2022 or VS Code

### Database Setup
1. Open SQL Server Management Studio
2. Run `Database/CreateDatabase.sql` to create the database and tables
3. Update connection string in `appsettings.json`

### Running the Application
1. Restore NuGet packages: `dotnet restore`
2. Build the solution: `dotnet build`
3. Run the application: `dotnet run`

### Default Admin Credentials
- **Username**: admin
- **Password**: Admin@123

⚠️ **Important**: Change the default password after first login!

## User Roles
- **Admin**: Full system access
- **HR**: Manage employees, schedules, and approve evaluations
- **Supervisor**: Conduct evaluations for subordinates
- **User**: View own evaluation history

## Evaluation Types
- **Probationary**: For new employees during probation period
- **Regular**: Periodic evaluations for regular employees
- **Annual**: Yearly performance reviews
- **Special**: Ad-hoc evaluations

## Rating Scale
- **Outstanding** (90-100%)
- **Very Satisfactory** (80-89%)
- **Satisfactory** (70-79%)
- **Needs Improvement** (60-69%)
- **Unsatisfactory** (Below 60%)

## License
© 2026 MEDC. All rights reserved.
