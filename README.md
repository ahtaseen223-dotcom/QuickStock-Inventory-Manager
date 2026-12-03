# QuickStock — Inventory Management System

[![.NET 8](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![C#](https://img.shields.io/badge/Language-C%23-239120?logo=csharp&logoColor=white)](https://learn.microsoft.com/en-us/dotnet/csharp/)
[![Windows Forms](https://img.shields.io/badge/UI-Windows%20Forms-0078D6?logo=windows&logoColor=white)](https://learn.microsoft.com/en-us/dotnet/desktop/winforms/)
[![SQL Server](https://img.shields.io/badge/Database-Microsoft%20SQL%20Server-CC2927?logo=microsoftsqlserver&logoColor=white)](https://www.microsoft.com/en-us/sql-server)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)

A **Windows desktop inventory management application** built with **C#**, **.NET 8 Windows Forms**, and **Microsoft SQL Server (ADO.NET)** to manage product records, track real-time stock quantities, record stock movement history, and trigger **automated low-stock alerts** whenever inventory drops to or below a configured threshold.

---

## Core Contribution & Engineering Highlights

> **Role:** Database Connectivity, SQL Server Integration & Core Business Logic (`QuickStock.Core` + T-SQL Schema)

- **Layered Clean Architecture:** Decoupled `QuickStock.Core` (Models, Data Access, Business Services) from the `QuickStock.App` Windows Forms UI and verified core workflows with automated **xUnit** tests (`QuickStock.Tests`).
- **Parameterized ADO.NET SQL Server Integration:** Implemented `SqlProductRepository` and `DatabaseHelper` using `Microsoft.Data.SqlClient` with strictly parameterized queries (SQL-injection safe) and explicit SQL transactions (`SqlTransaction`) for atomic stock adjustments + audit logging.
- **Automated Low-Stock Alert Engine:** Event-driven `InventoryService.LowStockDetected` pipeline classifies items into `LOW STOCK`, `CRITICAL`, and `OUT OF STOCK`, highlights rows in real time, updates the dashboard alert banner, and opens actionable restock prompts.
- **Offline Demo Fallback:** Implements `IProductRepository` with both `SqlProductRepository` (primary production SQL Server store) and `LocalJsonProductRepository` (automatic zero-setup fallback when SQL Server is not running locally).

---

## Architecture Overview

```mermaid
flowchart LR
    UI["QuickStock.App<br/>(Windows Forms UI)"] --> SVC["InventoryService<br/>(Validation, Stock Logic, Low-Stock Events)"]
    SVC --> REPO["IProductRepository"]
    REPO --> SQL["SqlProductRepository<br/>(Parameterized ADO.NET)"]
    REPO --> JSON["LocalJsonProductRepository<br/>(Offline Demo Fallback)"]
    SQL --> DB[("Microsoft SQL Server<br/>QuickStockDB")]
    SVC -- "LowStockDetected Event" --> UI
```

### Database Schema (`database/schema.sql`)

```mermaid
erDiagram
    PRODUCTS ||--o{ STOCK_TRANSACTIONS : logs
    PRODUCTS {
        int ProductId PK
        nvarchar SKU UK
        nvarchar Name
        nvarchar Category
        nvarchar Supplier
        decimal UnitPrice
        int Quantity
        int ReorderThreshold
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }
    STOCK_TRANSACTIONS {
        int TransactionId PK
        int ProductId FK
        int ChangeAmount
        int QuantityAfter
        nvarchar TransactionType
        nvarchar Notes
        datetime2 OccurredAt
    }
```

---

## Features

| Feature | Details |
| :--- | :--- |
| **Full Product CRUD** | Add, search/view, update, and delete products with duplicate-SKU validation and non-negative numeric checks. |
| **Real-Time Stock Adjustments** | Restock (`+`) and deduct (`-`) stock with insufficient-stock guards, projected quantity preview, and full transaction logging. |
| **Automated Low-Stock Alerts** | Immediate alert popup on threshold breach, color-coded rows (Yellow / Orange / Red), live alert banner, and dedicated **Low-Stock Monitor** with 1-click suggested restock. |
| **Live Dashboard KPIs & Search** | Real-time KPI summary cards (Total Products, Total Units, Inventory Value, Low-Stock Alerts) plus instant SKU/Name/Supplier search, category filter, and Low-Stock-Only toggle. |
| **Audit Trail & CSV Export** | Full stock movement history (`INITIAL`, `RESTOCK`, `DEDUCT`, `ADJUSTMENT`) and one-click RFC 4180 CSV inventory export. |
| **In-App DB Settings** | Configure and test your SQL Server connection string directly from the **DB Settings** dialog. |

---

## Project Structure

```text
QuickStock-Inventory-Manager/
├── QuickStock.sln
├── database/
│   ├── schema.sql                       # Creates QuickStockDB, tables, vw_LowStockProducts, sp_AdjustProductStock
│   └── seed.sql                         # Sample inventory records (including low/out-of-stock test cases)
├── src/
│   ├── QuickStock.Core/                 # Core business logic & SQL Server layer (net8.0)
│   │   ├── Data/
│   │   │   ├── DatabaseConfig.cs
│   │   │   ├── DatabaseHelper.cs
│   │   │   ├── IProductRepository.cs
│   │   │   ├── SqlProductRepository.cs
│   │   │   └── LocalJsonProductRepository.cs
│   │   ├── Models/
│   │   │   ├── Product.cs
│   │   │   ├── StockAlert.cs
│   │   │   ├── StockTransaction.cs
│   │   │   └── InventorySummary.cs
│   │   └── Services/
│   │       └── InventoryService.cs
│   └── QuickStock.App/                  # Windows Forms desktop application (net8.0-windows)
│       ├── appsettings.json
│       ├── Program.cs
│       └── Forms/
│           ├── MainForm.cs
│           ├── ProductEditorForm.cs
│           ├── StockAdjustmentForm.cs
│           ├── LowStockAlertsForm.cs
│           ├── TransactionHistoryForm.cs
│           └── ConnectionSettingsForm.cs
└── tests/
    └── QuickStock.Tests/                # xUnit automated unit tests
        └── InventoryServiceTests.cs
```

---

## Getting Started

### Prerequisites
- **Windows 10 / 11**
- **[.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)** (or Visual Studio 2022 with *.NET Desktop Development* workload)
- *(Optional)* **Microsoft SQL Server / SQL Server Express / LocalDB** — if unavailable, QuickStock automatically runs using `LocalJsonProductRepository` so you can test the full UI immediately.

### 1. Database Setup (Microsoft SQL Server)
Run the SQL scripts in SQL Server Management Studio (SSMS) or `sqlcmd`:
```sql
-- 1. Execute database/schema.sql (creates QuickStockDB, tables, view & stored procedure)
-- 2. Execute database/seed.sql   (loads 10 sample products)
```
Update `src/QuickStock.App/appsettings.json` (or click **DB Settings** inside the app) if your SQL Server instance differs from `(localdb)\MSSQLLocalDB`.

### 2. Build, Test, and Run
```powershell
# Restore & build the entire solution
dotnet build QuickStock.sln

# Run unit tests (CRUD, duplicate SKU check, low-stock alert events, stock guards)
dotnet test QuickStock.sln

# Launch the Windows Forms desktop app
dotnet run --project src/QuickStock.App/QuickStock.App.csproj
```

---

## Author

**Taseen Ahmed** — B.Sc. in Computer Science & Engineering, American International University-Bangladesh (AIUB)
- GitHub: [@ahtaseen223-dotcom](https://github.com/ahtaseen223-dotcom)
- LinkedIn: [linkedin.com/in/taseen-ahmed-fd](https://www.linkedin.com/in/taseen-ahmed-fd/)
