
# Technical Architecture

## 1. System Overview

Equipment Inventory Manager is a modular, single-process
console application using a layered architecture.

## 2. Application Layers

| Layer | Responsibility |
|-------|----------------|
| Entry Point | Dependency initialization and execution modes |
| Presentation | User interaction and console output |
| Service Contract | Inventory operation definitions |
| Business Logic | CRUD, filtering and stock management |
| Domain Models | Equipment state and business rules |
| Utilities | Input validation and demonstration data |
| Verification | Automated service checks |

## 3. Class Diagram

```mermaid
classDiagram
    class Equipment {
        <<abstract>>
        +Guid Id
        +string Name
        +decimal UnitPrice
        +int Quantity
        +decimal TotalValue
        +EquipmentStatus Status
        +AddStock(quantity)
        +RemoveStock(quantity)
        +UpdateDetails()
        +GetSpecifications() string
        +GetDetails() string
    }

    class ElectricalEquipment {
        +double Voltage
        +double PowerRatingWatts
        +GetSpecifications() string
    }

    class MechanicalEquipment {
        +string Material
        +double LoadCapacityKg
        +GetSpecifications() string
    }

    class SafetyEquipment {
        +string SafetyStandard
        +string ProtectionType
        +GetSpecifications() string
    }

    class IInventoryService {
        <<interface>>
        +AddEquipment()
        +GetAllEquipment()
        +GetEquipmentById()
        +SearchEquipment()
        +UpdateEquipment()
        +DeleteEquipment()
        +AddStock()
        +RemoveStock()
        +GetInventorySummary()
    }

    class InventoryService {
        -Dictionary inventory
    }

    class InventoryConsole {
        -IInventoryService inventory
        +Run()
    }

    Equipment <|-- ElectricalEquipment
    Equipment <|-- MechanicalEquipment
    Equipment <|-- SafetyEquipment
    IInventoryService <|.. InventoryService
    InventoryConsole --> IInventoryService
    InventoryService --> Equipment
```

## 4. Stock Operation Sequence

```mermaid
sequenceDiagram
    actor User
    participant Console as InventoryConsole
    participant Service as InventoryService
    participant Model as Equipment

    User->>Console: Request stock removal
    Console->>Service: RemoveStock(id, quantity)
    Service->>Service: Retrieve equipment

    alt Insufficient stock
        Service-->>Console: InsufficientStockException
        Console-->>User: Display error
    else Valid quantity
        Service->>Model: RemoveStock(quantity)
        Model->>Model: Update quantity and timestamp
        Model-->>Service: Operation complete
        Service-->>Console: Success
        Console-->>User: Display updated quantity
    end
```

## 5. Business Rules

- Equipment names cannot be empty.
- Prices cannot be negative.
- Initial quantities cannot be negative.
- Stock additions and removals must be positive.
- Stock removal cannot exceed available quantity.
- Equipment IDs must be unique within the inventory.
- Zero quantity indicates out-of-stock status.
- Positive quantity at or below the threshold indicates low stock.
- Inventory value equals unit price multiplied by quantity.

## 6. Design Decisions

### Dictionary-Based Storage

A dictionary provides efficient lookup using unique
equipment identifiers.

### Monetary Precision

The decimal data type is used for prices and inventory
valuation to reduce floating-point rounding errors.

### Constructor Dependency Injection

The presentation layer depends on the inventory service
interface rather than directly constructing its implementation.

### Custom Exceptions

Domain-specific exceptions distinguish missing equipment
from insufficient stock operations.

## 7. Verification Strategy

The application uses a custom C# service verification harness
and PowerShell console acceptance tests.

All 36 executed checks passed successfully.

These checks provide functional verification but do not
constitute exhaustive test coverage.
