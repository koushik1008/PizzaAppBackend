# API Authorization Matrix

This document is the central authorization reference for the PizzaApp APIs.

## Authorization conventions

- **Anonymous**: No bearer token is required.
- **Authenticated**: A valid JWT bearer token is required.
- **Customer**: An authenticated user with a customer profile. Customers may access only their own resources unless stated otherwise.
- **Employee**: An authenticated user with the `Employee` role.
- **Admin**: An authenticated user with the `Admin` role.
- **Employee/Admin**: Either the `Employee` or `Admin` role.
- Requests that fail authentication return `401 Unauthorized`.
- Authenticated users who do not have the required role or ownership return `403 Forbidden`.

The Order API uses JWT authentication and authorization. The Auth API issues the JWT. The Payment API currently exposes its dummy payment endpoint without authentication because it is called internally by the Order API; it should be protected by service-to-service authentication before production use.

## Auth API

Base route: `/api/Auth`

| Method | Endpoint | Authorization | Purpose |
|---|---|---|---|
| `POST` | `/api/Auth/register` | Anonymous | Register a user. The default `Customer` role is assigned. |
| `POST` | `/api/Auth/login` | Anonymous | Validate credentials and return a JWT bearer token. |

## Order API: orders

Base route: `/api/Order`

| Method | Endpoint | Authorization | Purpose |
|---|---|---|---|
| `GET` | `/api/Order` | Employee/Admin | List all orders. |
| `GET` | `/api/Order/{id}` | Authenticated; customer must own the order unless Employee/Admin | Get one order. |
| `GET` | `/api/Order/my-orders` | Authenticated customer | List the current customer's orders. Employee/Admin requests are rejected by the endpoint. |
| `POST` | `/api/Order` | Employee/Admin | Create an order directly. Customers must use checkout. |
| `POST` | `/api/Order/checkout/{cartId}` | Authenticated; customer must own the cart unless Employee/Admin | Create and pay for an order from a cart. |
| `PUT` | `/api/Order/{id}` | Employee/Admin | Update an order. |
| `DELETE` | `/api/Order/{id}` | Employee/Admin | Delete an order. |

Checkout authorization and processing rules:

- The cart must exist and contain items.
- Customers may check out only their own carts.
- The order starts as `PendingPayment`.
- The payment API must return `success: true` and a non-empty reference number.
- The order is marked `Paid` and the cart is marked `CheckedOut` only after successful payment.

## Order API: carts

Base route: `/api/Cart`

| Method | Endpoint | Authorization | Purpose |
|---|---|---|---|
| `GET` | `/api/Cart` | Authenticated | Customers see their carts; Employee/Admin see all carts. |
| `GET` | `/api/Cart/{id}` | Authenticated; customer must own the cart unless Employee/Admin | Get one cart. |
| `POST` | `/api/Cart` | Authenticated | Customers create a cart for themselves; Employee/Admin may specify the customer. |
| `PUT` | `/api/Cart/{id}` | Authenticated; customer must own the cart unless Employee/Admin | Update a cart. Customers cannot change its customer ownership. |
| `DELETE` | `/api/Cart/{id}` | Authenticated; customer must own the cart unless Employee/Admin | Delete a cart. |

Cart update status behavior:

- Missing cart: `404 Not Found`.
- Route ID and body ID mismatch: `400 Bad Request`.
- Existing cart owned by another customer: `403 Forbidden`.

## Order API: customers

Base route: `/api/Customer`

| Method | Endpoint | Authorization | Purpose |
|---|---|---|---|
| `GET` | `/api/Customer` | Employee/Admin | List customers. |
| `GET` | `/api/Customer/{id}` | Authenticated; customer must own the profile unless Employee/Admin | Get one customer profile. |
| `POST` | `/api/Customer` | Anonymous | Register the Auth API account and create its customer profile. |
| `PUT` | `/api/Customer/{id}` | Authenticated; customer may update their own profile, Employee/Admin may update any | Update a customer profile. |
| `DELETE` | `/api/Customer/{id}` | Employee/Admin | Delete a customer. |

## Order API: employees

Base route: `/api/Employee`

| Method | Endpoint | Authorization | Purpose |
|---|---|---|---|
| `GET` | `/api/Employee` | Admin | List employees. |
| `GET` | `/api/Employee/{id}` | Admin or the employee who owns the profile | Get one employee profile. |
| `POST` | `/api/Employee` | Admin | Create an employee. |
| `PUT` | `/api/Employee/{id}` | Admin | Update an employee. |
| `DELETE` | `/api/Employee/{id}` | Admin | Delete an employee. |

## Order API: catalog

### Pizza

Base route: `/api/Pizza`

| Method | Endpoint | Authorization | Purpose |
|---|---|---|---|
| `GET` | `/api/Pizza` | Authenticated | List pizzas. |
| `GET` | `/api/Pizza/{id}` | Authenticated | Get one pizza. |
| `POST` | `/api/Pizza` | Employee/Admin | Create a pizza. |
| `PUT` | `/api/Pizza/{id}` | Employee/Admin | Update a pizza. |
| `DELETE` | `/api/Pizza/{id}` | Employee/Admin | Delete a pizza. |

### Admin status

| Method | Endpoint | Authorization | Purpose |
|---|---|---|---|
| `GET` | `/api/admin/status` | Admin | Verify that the admin route is available. |

## Payment API

Base route: `/api/Payment`

| Method | Endpoint | Authorization | Purpose |
|---|---|---|---|
| `POST` | `/api/Payment` | Currently anonymous/internal | Persist payment details and return the database-generated reference number. |

Payment request modes are the backend enum values:

- `Card`
- `Cash`
- `Upi`

Payment response shape:

```json
{
  "success": true,
  "refNo": "20260115C000001",
  "error": null
}
```

## Security follow-up

The Payment API currently has no authentication middleware or endpoint authorization. This is acceptable only for the local dummy API when network access is restricted. Before deployment, add service-to-service authentication or an internal API key and update this matrix and the Payment API endpoint accordingly.
