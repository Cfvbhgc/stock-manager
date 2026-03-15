# StockManager — Warehouse Inventory Management

Blazor Server application for managing warehouse inventory, tracking stock movements, and generating reports.

## Features
- Product catalog management with categories
- Stock intake and dispatch tracking
- Inventory reconciliation checks
- Reports: current balances, stock movement history, low stock alerts
- Real-time search and filtering
- Dashboard with key metrics

## Tech Stack
- .NET 8 (Blazor Server)
- Entity Framework Core + SQLite
- Bootstrap 5 for UI

## Build & Run
```bash
cd StockManager
dotnet restore
dotnet build
dotnet run
```
Navigate to https://localhost:5001

## Project Structure
- `Models/` — Domain entities
- `Services/` — Business logic layer
- `Pages/` — Blazor components/pages
- `Data/` — Database context and configuration
