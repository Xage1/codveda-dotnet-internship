
# Equipment Inventory Manager

![.NET](https://img.shields.io/badge/.NET-9.0-512BD4)
![CSharp](https://img.shields.io/badge/C%23-13.0-239120)
![Build](https://img.shields.io/badge/Build-Passing-brightgreen)
![Tests](https://img.shields.io/badge/Tests-36%2F36-brightgreen)
![Status](https://img.shields.io/badge/Development-Complete-blue)

## Project Overview

Equipment Inventory Manager is a modular C# console application
developed for the Codveda Technologies .NET Development Internship.

The application demonstrates fundamental and practical
object-oriented programming principles through an equipment
inventory management system.

## Internship Information

- Organization: Codveda Technologies
- Position: .NET Development Intern
- Level: Level 1 - Basic
- Task: Task 2 - C# Basics and Object-Oriented Programming
- Developer: Kenneth Kiarie Muketha
- Development Environment: Visual Studio Code
- Framework: .NET 9

## Features

- Register electrical, mechanical and safety equipment
- View and search inventory records
- Filter equipment by category
- Filter equipment by stock status
- Update equipment information
- Add and remove stock
- Delete equipment with confirmation
- Automatically detect low-stock and out-of-stock items
- Calculate inventory valuation in KES
- Generate inventory summaries
- Validate user input
- Handle domain-specific exceptions
- Launch with seeded demonstration data or empty inventory
- Execute automated service verification

## Technology Stack

| Technology | Purpose |
|------------|---------|
| C# | Application programming language |
| .NET 9 | Runtime and development framework |
| LINQ | Filtering, searching and aggregation |
| PowerShell | Console acceptance testing |
| Git | Version control |
| VS Code | Development environment |

## Architecture

The application follows a layered architecture with separation
of presentation, business logic and domain responsibilities.

```mermaid
flowchart TD
    A[Program.cs] --> B[InventoryConsole]
    B --> C[IInventoryService]
    C --> D[InventoryService]
    D --> E[Equipment]
    E --> F[ElectricalEquipment]
    E --> G[MechanicalEquipment]
    E --> H[SafetyEquipment]
    B --> I[InputValidator]
    A --> J[InventorySeeder]
    A --> K[ServiceVerification]
```

## Object-Oriented Programming

### Encapsulation

Equipment properties use private setters to protect internal
state. Stock changes are performed through validated methods.

### Inheritance

ElectricalEquipment, MechanicalEquipment and SafetyEquipment
inherit common properties and behaviours from Equipment.

### Polymorphism

Each equipment subclass implements its own GetSpecifications
method. Different equipment types can be processed through
the common Equipment abstraction.

### Abstraction

The abstract Equipment class and IInventoryService interface
define contracts independently of concrete implementations.

### Dependency Injection

InventoryConsole receives IInventoryService through its
constructor, reducing coupling between application layers.

## Project Structure

```text
EquipmentInventory/
├── Enums/
├── Exceptions/
├── Interfaces/
├── Models/
├── Presentation/
├── Services/
├── Utilities/
├── Verification/
├── EquipmentInventory.csproj
└── Program.cs
```

## Prerequisites

- .NET 9 SDK
- Git
- Visual Studio Code (recommended)

## Getting Started

Navigate to the EquipmentInventory directory.

Restore dependencies:

```powershell
dotnet restore
```

Build the application:

```powershell
dotnet build
```

Launch with demonstration data:

```powershell
dotnet run
```

Launch with an empty inventory:

```powershell
dotnet run -- --empty
```

Execute service verification:

```powershell
dotnet run -- --verify
```

## Application Menu

```text
========================================
     EQUIPMENT INVENTORY MANAGER
     Codveda .NET Internship
========================================
 1. Register equipment
 2. View all equipment
 3. Search equipment
 4. Filter by category
 5. Filter by stock status
 6. Update equipment
 7. Add stock
 8. Remove stock
 9. Delete equipment
10. Inventory summary
 0. Exit
========================================
```

## Demonstration Inventory

| Equipment | Quantity | Unit Price (KES) |
|-----------|---------:|-----------------:|
| Industrial Electric Drill | 12 | 8,500 |
| Hydraulic Bottle Jack | 8 | 6,500 |
| Industrial Safety Helmet | 4 | 1,200 |

Initial inventory statistics:

- Equipment types: 3
- Total units: 24
- Inventory valuation: KES 158,800
- In-stock items: 2
- Low-stock items: 1
- Out-of-stock items: 0

## Testing and Verification

| Test Suite | Executed | Passed | Failed |
|------------|---------:|-------:|-------:|
| Service verification | 18 | 18 | 0 |
| Console acceptance | 18 | 18 | 0 |
| Total | 36 | 36 | 0 |

Overall pass rate: 100%.

Testing covers registration, retrieval, updates, deletion,
searching, filtering, stock management, input validation,
exception handling and inventory calculations.

## Current Limitations

- Inventory is stored in memory.
- Data resets when the application restarts.
- Category-specific specifications are immutable.
- The application is designed for single-threaded console use.
- Authentication and database persistence are not included.

## Future Enhancements

- PostgreSQL persistence
- Entity Framework Core integration
- ASP.NET Core REST API
- Authentication and role-based authorization
- Structured logging
- Inventory transaction history
- Concurrent inventory operations
- Web-based dashboard

## Author

Kenneth Kiarie Muketha

Backend Developer | Energy Engineering

Developed as part of the Codveda Technologies
.NET Development Internship.
