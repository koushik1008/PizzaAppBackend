# PizzaApp Backend Progress Checklist

## Overall status

- [x] Solution contains three backend APIs:
  - [x] `Pizza.AuthAPI`
  - [x] `Pizza.OrderAPI`
  - [x] `Pizza.PaymentAPI`
- [x] Projects target `.NET 9`.
- [x] Solution builds successfully.
- [x] Existing tests pass: **13 passed, 0 failed**.
- [ ] Complete end-to-end integration test suite.

## 1. Authentication API

### Completed

- [x] User registration endpoint: `POST /api/Auth/register`
- [x] Login endpoint: `POST /api/Auth/login`
- [x] PBKDF2 password hashing
- [x] JWT token generation
- [x] Username/email login support
- [x] Role claims included in JWT
- [x] Duplicate username/email checks
- [x] Customer role assignment
- [x] JWT validation configured in `Pizza.AuthAPI` and `Pizza.OrderAPI`
- [x] Development data seeding exists

### Still needed

- [ ] Replace the hardcoded JWT key in `Pizza.AuthAPI/appsettings.json`.
- [ ] Move database connection strings to secure configuration.
- [x] Provision valid development credentials through `DevelopmentDataSeeder`; insecure empty-password model seed users were removed.
- [ ] Add password strength and email format validation.
- [ ] Add account lockout or login throttling.
- [ ] Add refresh tokens or a token renewal strategy if long-lived sessions are required.
- [ ] Add authentication tests for successful registration, duplicate registration, successful login, invalid password, expired/invalid JWT, and role claims.

## 2. Order API

### Completed

- [x] Pizza catalog CRUD
- [x] Cart and cart item functionality
- [x] Customer profile CRUD
- [x] Employee management
- [x] Order CRUD
- [x] Customer ownership checks
- [x] Employee/admin role authorization
- [x] Employee order assignment
- [x] Order status updates
- [x] Pending, active, delivered, and assigned order queries
- [x] Checkout workflow
- [x] Cart-to-order conversion
- [x] Order total calculation
- [x] Payment API integration
- [x] Transaction handling during checkout
- [x] Repository layer
- [x] OpenAPI development support

### Still needed

- [ ] Add complete validation for pizza, cart, customer, employee, and order input.
- [ ] Stop accepting database entity models directly as request bodies; introduce request/response DTOs.
- [ ] Show only available pizzas, sizes, crusts, and ingredients in customer catalog responses.
- [ ] Revalidate pizza, size, crust, and ingredient availability during checkout to handle stale carts or direct API requests.
- [ ] Prevent clients from submitting or changing protected fields such as `UserId`, `CustomerId`, `EmployeeId`, `TotalAmount`, `OrderStatus`, and `PaymentReferenceNo`.
- [ ] Add proper order status transition rules.
- [ ] Add cancellation and refund handling.
- [ ] Handle partial customer registration failures.
- [ ] Add pagination and filtering for pizzas, customers, employees, and orders.
- [ ] Add tests for carts, checkout, customer access, employee access, catalog CRUD, and payment failures.
- [ ] Remove the default `/weatherforecast` endpoint from `Pizza.OrderAPI`.
- [ ] Register and use `ExceptionMiddleware`.

## 3. Payment API

### Completed

- [x] Payment endpoint: `POST /api/Payment`
- [x] Payment persistence
- [x] Supported payment modes: Card, Cash, and UPI
- [x] Payment reference number generation
- [x] Order API checkout integration
- [x] Basic request validation
- [x] Error response model

### Still needed — high priority

- [ ] Add service-to-service authentication.
- [ ] Protect `POST /api/Payment`; it is currently anonymous.
- [ ] Ensure only `OrderAPI` can call the payment endpoint.
- [ ] Verify the order and amount instead of trusting caller-provided `OrderId` and `Amount`.
- [ ] Add idempotency protection to prevent duplicate payments during retries.
- [ ] Add payment status tracking.
- [ ] Add refund and payment-failure workflows.
- [ ] Add payment tests.
- [ ] Remove the default `/weatherforecast` endpoint from `Pizza.PaymentAPI`.
- [ ] Register and use `ExceptionMiddleware`.

## 4. Database and persistence

### Completed

- [x] Entity Framework Core contexts exist.
- [x] SQL Server mappings exist.
- [x] Relationships and constraints are configured.
- [x] Generic repository support exists.
- [x] Unique constraints exist for usernames and emails.
- [x] Checkout uses a serializable transaction.

### Still needed

- [ ] Add and commit EF Core migrations for the User, Pizza/Order, and Payment databases.
- [ ] Move `PizzaDbContext` and `PaymentDbContext` connection strings out of `OnConfiguring`.
- [ ] Use configuration-based connection strings consistently.
- [ ] Add database initialization/migration instructions.
- [ ] Add production database backup and recovery planning.
- [ ] Review delete behavior for orders, customers, carts, and payment records.
- [ ] Add indexes for orders by customer, status, and employee; cart items by cart; and payments by order.

## 5. Middleware and API infrastructure

### Completed

- [x] HTTPS redirection exists.
- [x] Authentication and authorization are configured for AuthAPI and OrderAPI.
- [x] Development OpenAPI documents are exposed.
- [x] Logging is present in most controllers.

### Still needed

- [ ] Register exception middleware in all applicable APIs.
- [ ] Add consistent global error response formatting, preferably `ProblemDetails`.
- [ ] Add health checks for databases and service dependencies.
- [ ] Add request correlation IDs.
- [ ] Add rate limiting, especially for login and registration.
- [ ] Configure CORS for the frontend domain.
- [ ] Add production logging and centralized log collection.
- [ ] Add API versioning if the public contract is expected to evolve.
- [ ] Add Swagger/OpenAPI UI if needed by frontend or QA teams.

## 6. Configuration and deployment

- [ ] Add separate Development, Test, and Production configuration.
- [ ] Replace local HTTP service URLs with environment-based configuration.
- [ ] Use HTTPS for service-to-service communication.
- [ ] Store JWT keys, connection strings, and credentials in user secrets, Azure Key Vault, or another secret store.
- [ ] Add Dockerfiles or deployment configurations.
- [ ] Add CI pipeline for restore, build, test, security scanning, and deployment.
- [ ] Add environment-specific database migration steps.
- [ ] Add container or cloud deployment documentation.

## 7. Testing status

### Current

- [x] `Pizza.OrderAPI.Tests` exists.
- [x] 13 tests currently pass.
- [x] Some authorization and order behavior is covered.

### Still needed

- [ ] Add AuthAPI unit tests.
- [ ] Add PaymentAPI unit tests.
- [ ] Add repository tests.
- [ ] Add checkout integration tests.
- [ ] Add authentication integration tests.
- [ ] Add authorization matrix tests for Customer, Employee, and Admin.
- [ ] Add negative validation tests.
- [ ] Add database integration tests using a test database or container.
- [ ] Add automated API smoke tests.

## Recommended priority order

### Priority 1 — Security and correctness

1. Protect PaymentAPI with service-to-service authentication.
2. Remove hardcoded JWT keys and database connection strings.
3. Add DTOs and prevent clients from changing protected entity fields.
4. Add payment idempotency and amount/order verification.
5. Register global exception handling.

### Priority 2 — Reliability

1. Add EF Core migrations.
2. Add health checks.
3. Handle failed customer registration compensation.
4. Add checkout and payment integration tests.
5. Add order status transition validation.

### Priority 3 — Production readiness

1. Add secure configuration and secret management.
2. Add CI/CD.
3. Add deployment/container configuration.
4. Add monitoring, centralized logging, and correlation IDs.
5. Add pagination and API versioning.

## Current assessment

The backend has the main business flow implemented—authentication, catalog, carts, orders, checkout, and payments—but it is not production-ready yet. The largest remaining risks are payment endpoint security, secret management, input protection, database migration management, and broader test coverage.
