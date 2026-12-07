# Order API Refactoring Exercise

[![Refactored API Tests](https://github.com/PRACHI-V-A/Thinkbridge-Thinkschool/actions/workflows/dotnet.yml/badge.svg)](https://github.com/PRACHI-V-A/Thinkbridge-Thinkschool/actions/workflows/dotnet.yml)

This bundle contains the untouched AI-generated starting point, an analysis of its code smells, and a refactored ASP.NET Core 10 implementation.

## Repository

[Thinkbridge-Thinkschool – OrderRefactoringBundle](https://github.com/PRACHI-V-A/Thinkbridge-Thinkschool/tree/main/day-1/OrderRefactoringBundle)

## Projects and Files

- `Original/OrderController.cs` — AI-generated legacy-style starting code. Preserved unchanged.
- `Original/INITIAL_PROMPT.md` — Prompt used to generate the original code.
- `INITIAL_PROMPT.md` — Copy of the original generation prompt.
- `REFACTOR_NOTES.md` — Code-smell analysis documenting the identified problems, consequences, and intended fixes.
- `OriginalBaseline/` — Original implementation configured as a separate runnable project for baseline testing.
- `OriginalBaseline.Tests/` — Tests executed against the original implementation.
- `OrdersApi/` — Refactored API, split into Controller, Service, Repository, DTO, Model, and Data layers.
- `OrdersApi.Tests/` — Three unit tests and one `WebApplicationFactory` integration test.

## Architecture

`OrdersController` → `IOrderService` / `OrderService` → `IOrderRepository` / `OrderRepository` → `OrdersDbContext` → SQLite.

The refactored implementation uses:

- Dependency injection to separate responsibilities.
- Asynchronous EF Core operations with `CancellationToken` support.
- Database-backed product prices rather than trusting client-provided prices.
- Input validation and specific exception handling.
- Structured logging.
- Typed `ActionResult<OrderResponse>` responses.
- A database transaction for related order and audit writes.

## Testing and CI

The refactored project contains three unit tests and one integration test.

The integration test uses `WebApplicationFactory`, an in-memory SQLite database, and verifies the HTTP response and persisted order and audit data.

The original baseline was also tested separately. Its tests exposed failures in the original implementation, including invalid-input handling and order-processing behavior.

**Refactored implementation:** GitHub Actions successfully restored, built, and ran the refactored API test project.

[View GitHub Actions test results](https://github.com/PRACHI-V-A/Thinkbridge-Thinkschool/actions)

To run the refactored tests locally:

```powershell
dotnet test .\OrdersApi.Tests\OrdersApi.Tests.csproj
```

To build the refactored API:

```powershell
dotnet build .\OrdersApi\OrdersApi.csproj
```

## Run the API

From this folder:

```powershell
dotnet restore .\OrdersApi\OrdersApi.csproj
dotnet run --project .\OrdersApi\OrdersApi.csproj
```

The API listens on the URL printed by `dotnet run`.

The local development database is `OrdersApi/orders.db` and is created automatically with `EnsureCreatedAsync`. Two sample products (IDs `25` and `26`) are inserted into an empty catalogue so you can try the POST endpoint immediately.

## Example POST Body

```json
{
  "customer": {
    "name": "Prachi",
    "email": "prachi@example.com",
    "phone": "9999999999",
    "postalCode": "411001",
    "country": "US"
  },
  "externalReference": "order-001",
  "currency": "USD",
  "priority": 1,
  "lines": [
    {
      "productId": 25,
      "quantity": 2,
      "unitPrice": 0.01
    }
  ]
}
```

The `unitPrice` field is retained for request-shape compatibility but is ignored. Product prices and names come from the database.

## Implementation Note

This exercise uses `Database.EnsureCreatedAsync` to make the application runnable without generating migration files. For a production application, replace this startup strategy with reviewed EF Core migrations.