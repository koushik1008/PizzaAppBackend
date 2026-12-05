
`Pizza.OrderAPI` is an ASP.NET Core .NET 9 service that manages pizzas, shopping carts, orders, customers, and employees for the Pizza application.

## Responsibilities

- Expose HTTP endpoints for pizzas, carts, orders, customers, and employees.
- Provide an administration status endpoint.
- Persist pizza catalog, cart, customer, and order data with Entity Framework Core and SQL Server.
- Keep database access behind repository interfaces.
- Provide shared asynchronous CRUD behavior through a generic repository implementation.
- Publish OpenAPI metadata during development.
- Enforce JWT bearer authentication and role-based authorization.
- Create customer accounts by coordinating with `Pizza.AuthAPI` and creating an optional address before the customer record.

## Authorization

`OrderAPI` validates bearer tokens issued by `Pizza.AuthAPI`. Send the token returned by the authentication service with protected requests:

```http
Authorization: Bearer <accessToken>
```

The authorization policy is:

| API | Customer | Employee | Admin |
| --- | --- | --- | --- |
| `/api/Pizza` | Read only | Full CRUD | Full CRUD |
| `/api/Cart` | Manage own cart | View and assist | Full access |
| `/api/Order` | View orders they own; checkout carts they own | Full CRUD | Full CRUD |
| `/api/Customer` | Register anonymously and manage the customer profile they own | Manage customers | Full CRUD |
| `/api/Employee` | No access | View the employee profile they own | Full CRUD |
| `/api/Admin/*` | No access | No access | Full access |

Ownership convention: a `Customer` may access only the resource they own, unless the request is made by an `Employee` or `Admin` endpoint role. For employee profiles, an `Employee` may access only the employee profile they own, unless the request is made by an `Admin`. Ownership checks use the authenticated user's `sub` claim and the `UserId` relationship on customer and employee records. Requests without a valid token return `401 Unauthorized`; authenticated users without the required role or ownership return `403 Forbidden`.

## Request flow

1. A request is routed to an attribute-based controller.
2. The controller validates the route and request model values needed for the operation.
3. A client starts registration with `POST /api/Customer`, which is the public registration workflow.
4. The customer controller calls `Pizza.AuthAPI`'s `POST /api/Auth/register` internally to create the `Customer`-role login account.
5. The customer controller creates the optional address and uses its returned `AddressId`.
6. The controller creates the customer profile using the returned `UserId` and `AddressId`.
7. Other operations call the matching repository interface.
8. The repository uses `PizzaDbContext` and EF Core to read or update the database.
9. The controller returns the appropriate HTTP response.

For example, `POST /api/Order` calls `IOrderRepository.AddAsync`, which persists the order and returns the created entity.

## Endpoints

| Method | Route | Description | Responses |
| --- | --- | --- | --- |
| `GET` | `/api/Pizza` | Returns all pizzas. | `200` |
| `GET` | `/api/Pizza/{id}` | Returns one pizza by ID. | `200`, `404` |
| `POST` | `/api/Pizza` | Creates a pizza. | `201` |
| `PUT` | `/api/Pizza/{id}` | Updates a pizza. | `204`, `404` |
| `DELETE` | `/api/Pizza/{id}` | Deletes a pizza. | `204`, `404` |
| `GET` | `/api/Order` | Returns all orders. | `200` |
| `GET` | `/api/Order/{id}` | Returns one order by ID. | `200`, `404` |
| `POST` | `/api/Order` | Creates an order. | `201` |
| `GET` | `/api/Order/my-orders` | Returns orders owned by the authenticated `Customer`. | `200`, `404` |
| `POST` | `/api/Order/checkout/{cartId}` | Checks out a cart owned by the customer, or any cart for an `Employee` or `Admin`. | `201`, `400`, `403`, `404`, `502` |
| `PUT` | `/api/Order/{id}` | Updates an order. | `204`, `404` |
| `DELETE` | `/api/Order/{id}` | Deletes an order. | `204`, `404` |
| `GET` | `/api/Cart` | Returns all carts. | `200` |
| `GET` | `/api/Cart/{id}` | Returns one cart by ID. | `200`, `404` |
| `POST` | `/api/Cart` | Creates a cart. | `201` |
| `PUT` | `/api/Cart/{id}` | Updates a cart. | `204`, `404` |
| `DELETE` | `/api/Cart/{id}` | Deletes a cart. | `204`, `404` |
| `GET` | `/api/Customer` | Returns all customers. | `200` |
| `GET` | `/api/Customer/{id}` | Returns one customer by ID. | `200`, `404` |
| `POST` | `/api/Customer` | Public registration workflow; creates the AuthAPI account, optional address, and customer profile. | `201`, `409`, `502` |
| `PUT` | `/api/Customer/{id}` | Updates a customer. | `204`, `404` |
| `DELETE` | `/api/Customer/{id}` | Deletes a customer. | `204`, `404` |
| `GET` | `/api/Employee` | Returns all employees. | `200` |
| `GET` | `/api/Employee/{id}` | Returns one employee by ID. | `200`, `404` |
| `POST` | `/api/Employee` | Creates an employee. | `201` |
| `PUT` | `/api/Employee/{id}` | Updates an employee. | `204`, `404` |
| `DELETE` | `/api/Employee/{id}` | Deletes an employee. | `204`, `404` |
| `GET` | `/api/Admin/status` | Checks whether the admin route is available. | `200` |

### Registration and checkout rules

- Clients should call `POST /api/Customer` for normal customer registration. It orchestrates account creation in AuthAPI and customer-profile creation in OrderAPI; clients should not call both endpoints.
- `POST /api/Auth/register` is the AuthAPI account-registration endpoint. It creates only the login account and assigns the `Customer` role. OrderAPI calls it as part of the `/api/Customer` workflow.
- A `Customer` may check out only a cart they own. An `Employee` or `Admin` may check out any cart, as specified by the authorization convention above.

## Repository design

`Repositories/IRepository.cs` contains the shared repository contracts:

- `IRepository<TEntity>` defines common CRUD operations.
- Entity-specific interfaces such as `IOrderRepository` and `IPizzaRepository` provide clear dependency-injection contracts.

`Repositories/Repositories.cs` contains:

- `Repository<TEntity>`, the shared EF Core CRUD implementation.
- Concrete repositories such as `OrderRepository`, `CartRepository`, and `PizzaRepository`.

To add entity-specific behavior, add the method to the relevant interface and implement it in the matching concrete repository.

## Data model

The database context contains the following entities:

- `Address`
- `Cart` and `CartItem`
- `CartItemIngredient`
- `Crust`
- `Customer`
- `Employee`
- `Ingredient`
- `Order`, `OrderItem`, and `OrderItemIngredient`
- `Pizza`
- `PizzaSize`

Relationships and column mappings are defined in `Data/PizzaDbContext.cs`.

## Configuration

`OrderAPI` calls the authentication service during customer registration. Configure its base URL with `AuthAPI:BaseUrl`:

```json
{
  "AuthAPI": {
    "BaseUrl": "http://localhost:5100/"
  }
}
```

The HTTPS development URL is `https://localhost:7027/`.

The current EF Core context uses this LocalDB connection by default:

```text
Server=(localdb)\\MSSQLLocalDB;Database=PizzaDB;Trusted_Connection=True;TrustServerCertificate=True;
```

The connection is currently configured in `Data/PizzaDbContext.cs`. For production, move it to configuration and secret management instead of keeping it in source code.

The `appsettings.json` files currently contain logging and host settings. A connection string can be added to configuration when `PizzaDbContext` is changed to read it through `DbContextOptions`.

JWT validation settings are configured under `Jwt` and must match `Pizza.AuthAPI`:

```json
{
  "Jwt": {
    "Key": "replace-with-the-auth-api-signing-key",
    "Issuer": "PizzaApp.AuthAPI",
    "ExpiresInMinutes": 60
  }
}
```

The development key is included only for local testing. Use the same secure secret as `Pizza.AuthAPI` and provide it through secret management in production.

## Run locally

From the solution directory:

```powershell
dotnet restore .\Pizza.OrderAPI\PizzaApp.OrderAPI.csproj
dotnet run --project .\Pizza.OrderAPI\PizzaApp.OrderAPI.csproj --launch-profile https
```

The configured development URLs are:

- HTTP: `http://localhost:5035`
- HTTPS: `https://localhost:7021`

OpenAPI is mapped only when the environment is `Development`:

```text
/openapi/v1.json
```

## Project structure

- `Controllers/AccountControllers.cs` — customer and employee endpoints.
- `Controllers/CatalogControllers.cs` — pizza and administration endpoints.
- `Controllers/OrderControllers.cs` — cart and order endpoints.
- `Repositories/IRepository.cs` — repository interfaces.
- `Repositories/Repositories.cs` — shared and concrete repository implementations.
- `Models/` — database entity models.
- `Data/PizzaDbContext.cs` — SQL Server configuration and EF Core mappings.
- `Program.cs` — dependency injection, OpenAPI, routing, and middleware pipeline.

## Notes

- Write operations save changes immediately through `PizzaDbContext`.
- Read operations use no-tracking queries for collection reads.
- Controllers currently accept entity models directly. DTOs and validation can be introduced when the API contract becomes more formal.
- Authentication and JWT issuance are handled by `Pizza.AuthAPI`, not this service.
