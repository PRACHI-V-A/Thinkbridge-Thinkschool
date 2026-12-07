# Order API Refactoring Exercise

This bundle contains the untouched generated starting point and a refactored ASP.NET Core 10 implementation.

## Projects

- `Original/OrderController.cs` — generated legacy-style starting code; do not edit it.
- `INITIAL_PROMPT.md` — prompt used to generate the starting code.
- `REFACTOR_NOTES.md` — code-smell analysis created before refactoring.
- `OrdersApi/` — refactored API, split into Controller, Service, Repository, DTO, Model and Data layers.
- `OrdersApi.Tests/` — three unit tests and one `WebApplicationFactory` integration test.

## Architecture

`OrdersController` -> `IOrderService` / `OrderService` -> `IOrderRepository` / `OrderRepository` -> `OrdersDbContext` -> SQLite.

All EF Core query and save operations are asynchronous and accept a `CancellationToken`. The service uses database product prices, processes every order line, validates input, and creates the order and audit record in a transaction. The controller returns typed `ActionResult<OrderResponse>` responses and logs specific expected exceptions.

## Run the API

From this folder:

```powershell
dotnet restore .\OrdersApi\OrdersApi.csproj
dotnet run --project .\OrdersApi\OrdersApi.csproj
```

The API listens on the URL printed by `dotnet run`. The local development database is `OrdersApi/orders.db` and is created automatically with `EnsureCreatedAsync`. Two sample products (IDs `25` and `26`) are inserted into an empty catalogue so you can try the POST endpoint immediately.

## Run the tests

```powershell
dotnet test .\OrdersApi.Tests\OrdersApi.Tests.csproj
```

The integration test replaces the file-backed SQLite connection with an open in-memory SQLite database, seeds a product, POSTs an order through the real HTTP pipeline, and verifies the response and persisted order/audit data.

## Example POST body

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
    { "productId": 25, "quantity": 2, "unitPrice": 0.01 }
  ]
}
```

The `unitPrice` field is retained for request-shape compatibility but is ignored. Product prices and names come from the database. Seed products before calling the API; the integration test seeds its own product.

## Important implementation note

This bundle uses `Database.EnsureCreatedAsync` to make the exercise runnable without generating migration files. For a production application, replace this startup strategy with reviewed EF Core migrations. The app code and test code are supplied, but the current execution environment used to assemble this bundle did not have the .NET SDK installed, so `dotnet build` and `dotnet test` could not be run here. Run the commands above locally and resolve any environment-specific issues before submission.
