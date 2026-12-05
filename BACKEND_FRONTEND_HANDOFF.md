# PizzaApp Backend — Frontend Handoff Memo

## Backend services

| Service | Development URL | Purpose |
|---|---|---|
| AuthAPI | `http://localhost:5100` | Registration and login |
| OrderAPI | `http://localhost:5035` | Catalog, customers, carts, and orders |
| PaymentAPI | `http://localhost:5016` | Internal payment processing during checkout |

Use the configured HTTPS launch URLs when required by the local environment.

## Authentication

1. Register a customer through OrderAPI:

```http
POST /api/Customer
Content-Type: application/json
```

```json
{
  "userName": "customer.one",
  "password": "Customer@123",
  "fname": "Customer",
  "lname": "One",
  "email": "customer.one@example.com",
  "number": "5551234567",
  "address": {
    "addressLine": "1 Main Street",
    "city": "Seattle"
  }
}
```

2. Log in through AuthAPI:

```http
POST /api/Auth/login
Content-Type: application/json
```

```json
{
  "userNameOrEmail": "customer.one",
  "password": "Customer@123"
}
```

3. Store the returned `accessToken` and send it to protected OrderAPI endpoints:

```http
Authorization: Bearer <accessToken>
```

The login response contains the authenticated user and role list.

### Development accounts

- Admin: `admin1` / `Admin@123`
- Employee: `employee1` / `Employee@123`
- Customer: `customer1` / `Customer@123`

## Customer-facing endpoints

All routes below use the OrderAPI base URL and require a bearer token unless stated otherwise.

### Catalog

| Method | Route | Access |
|---|---|---|
| `GET` | `/api/Pizza` | Authenticated users |
| `GET` | `/api/Pizza/{id}` | Authenticated users |

Catalog write operations are restricted to Employee/Admin:

- `POST /api/Pizza`
- `PUT /api/Pizza/{id}`
- `DELETE /api/Pizza/{id}`

### Customer profile

| Method | Route | Access |
|---|---|---|
| `POST` | `/api/Customer` | Anonymous registration |
| `GET` | `/api/Customer/{id}` | Owner, Employee, or Admin |
| `PUT` | `/api/Customer/{id}` | Owner, Employee, or Admin |

### Carts

| Method | Route | Access |
|---|---|---|
| `GET` | `/api/Cart` | Authenticated user; customers see their carts |
| `GET` | `/api/Cart/{id}` | Cart owner, Employee, or Admin |
| `POST` | `/api/Cart` | Authenticated user |
| `PUT` | `/api/Cart/{id}` | Cart owner, Employee, or Admin |
| `DELETE` | `/api/Cart/{id}` | Cart owner, Employee, or Admin |

### Orders

| Method | Route | Access |
|---|---|---|
| `GET` | `/api/Order/{id}` | Order owner, Employee, or Admin |
| `GET` | `/api/Order/my-orders` | Customer |
| `POST` | `/api/Order/checkout/{cartId}` | Customer owning the cart, Employee, or Admin |

Checkout request:

```json
{
  "paymentMode": "Card",
  "deliveryAddress": "1 Main Street, Seattle"
}
```

Supported payment modes are `Card`, `Cash`, and `Upi`.

Checkout creates the order, calculates the total from the cart, calls PaymentAPI internally, marks the cart as checked out, and returns the created order.

## Employee/Admin endpoints

Employees and Admins can access operational order views:

- `GET /api/Order`
- `GET /api/Order/assigned` — Employee only
- `GET /api/Order/pending`
- `GET /api/Order/active`
- `GET /api/Order/delivered`
- `PUT /api/Order/{id}/status`

Admin-only functionality includes:

- `GET /api/Admin/status`
- Employee management through `/api/Employee`
- Catalog write operations

Order status values supported by the status endpoint are:

- `Accepted`
- `Preparing`
- `Ready`
- `Dispatched`
- `Delivered`

## Frontend implementation notes

- Use the JWT role list to control navigation and display role-specific screens.
- Still rely on API authorization; frontend role checks are only for user experience.
- Handle common responses: `401` for missing/invalid login, `403` for insufficient permissions, `404` for missing resources, `409` for duplicate registration, and `502` for dependent service failures during checkout.
- Do not call PaymentAPI directly from the browser. PaymentAPI is an internal OrderAPI dependency.
- The backend currently exposes a pizza catalog endpoint but does not expose dedicated public catalog endpoints for sizes, crusts, or ingredients. Those endpoints should be added before the frontend depends on dynamically loading those options.
- Availability filtering for pizzas, sizes, crusts, and ingredients is part of the backend work. The frontend should still handle unavailable items returned by the API gracefully.
- OpenAPI metadata is available only in Development at `/openapi/v1.json` where configured.

## Current backend limitations

- PaymentAPI service-to-service authentication is not yet implemented.
- DTO and validation coverage is still being expanded.
- Checkout availability revalidation is still pending.
- The API contract may evolve as production validation and frontend integration are completed.
