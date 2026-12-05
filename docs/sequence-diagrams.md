# PizzaApp Sequence Diagrams

These diagrams describe the request flows implemented by the AuthAPI, OrderAPI, and PaymentAPI projects.

## 1. User registration

A customer is registered through the OrderAPI customer endpoint. OrderAPI delegates account creation to AuthAPI, then stores the customer profile and optional address locally.

```mermaid
sequenceDiagram
    autonumber
    actor Customer
    participant OrderAPI
    participant AuthAPI
    participant AuthDb as Auth Database
    participant OrderDb as Order Database

    Customer->>OrderAPI: POST /api/Customer
    OrderAPI->>OrderAPI: Validate customer request
    OrderAPI->>AuthAPI: POST /api/Auth/register
    AuthAPI->>AuthAPI: Validate required fields
    AuthAPI->>AuthDb: Check username/email

    alt Username or email already exists
        AuthDb-->>AuthAPI: Existing user found
        AuthAPI-->>OrderAPI: 409 Conflict
        OrderAPI-->>Customer: 409 Conflict
    else Account is available
        AuthAPI->>AuthAPI: Hash password
        AuthAPI->>AuthDb: Load Customer role
        AuthAPI->>AuthDb: Insert user and role
        AuthDb-->>AuthAPI: User created
        AuthAPI-->>OrderAPI: 201 Created with user response

        opt Address supplied
            OrderAPI->>OrderDb: Insert address
            OrderDb-->>OrderAPI: Address created
        end

        OrderAPI->>OrderDb: Insert customer profile
        OrderDb-->>OrderAPI: Customer created
        OrderAPI-->>Customer: 201 Created with customer profile
    end
```

## 2. User login and JWT authorization

AuthAPI verifies the supplied credentials and returns a signed JWT. Subsequent OrderAPI requests validate the token locally using the shared issuer, audience, and signing key.

```mermaid
sequenceDiagram
    autonumber
    actor User
    participant AuthAPI
    participant AuthDb as Auth Database
    participant OrderAPI

    User->>AuthAPI: POST /api/Auth/login
    AuthAPI->>AuthAPI: Validate username/email and password fields
    AuthAPI->>AuthDb: Find by username

    alt User not found by username
        AuthAPI->>AuthDb: Find by email
    end

    AuthDb-->>AuthAPI: User with roles or no match

    alt Credentials invalid
        AuthAPI-->>User: 401 Unauthorized
    else Credentials valid
        AuthAPI->>AuthAPI: Verify password hash
        AuthAPI->>AuthAPI: Create signed JWT with user ID and roles
        AuthAPI-->>User: 200 OK with access token and user

        User->>OrderAPI: API request with Bearer token
        OrderAPI->>OrderAPI: Validate issuer, audience, signature, and lifetime
        OrderAPI->>OrderAPI: Apply [Authorize] and role policies
        OrderAPI-->>User: Requested resource or authorization error
    end
```

## 3. Cart checkout and payment

Checkout is performed by OrderAPI inside a serializable database transaction. The order is initially persisted as `PendingPayment`, PaymentAPI processes the payment, and OrderAPI commits the order and marks the cart as checked out only after a valid payment response.

```mermaid
sequenceDiagram
    autonumber
    actor Customer
    participant OrderAPI
    participant OrderDb as Order Database
    participant PaymentAPI
    participant PaymentDb as Payment Database

    Customer->>OrderAPI: POST /api/Order/checkout/{cartId}
    OrderAPI->>OrderAPI: Validate request and JWT authorization
    OrderAPI->>OrderDb: Begin serializable transaction
    OrderAPI->>OrderDb: Load cart, customer, items, pizza, size, crust, ingredients

    alt Cart not found
        OrderAPI->>OrderDb: Roll back transaction
        OrderAPI-->>Customer: 404 Not Found
    else Cart empty or already checked out
        OrderAPI->>OrderDb: Roll back transaction
        OrderAPI-->>Customer: 400 Bad Request
    else Cart belongs to another customer
        OrderAPI->>OrderDb: Roll back transaction
        OrderAPI-->>Customer: 403 Forbidden
    else Cart is valid
        OrderAPI->>OrderAPI: Build order and calculate item prices
        OrderAPI->>OrderDb: Insert order as PendingPayment
        OrderDb-->>OrderAPI: Order ID assigned
        OrderAPI->>PaymentAPI: POST /api/Payment with order ID, amount, and mode

        alt Payment request fails or service is unavailable
            PaymentAPI-->>OrderAPI: Error response or connection failure
            OrderAPI->>OrderDb: Roll back transaction
            OrderAPI-->>Customer: 502 Bad Gateway
        else Payment succeeds
            PaymentAPI->>PaymentAPI: Validate payment request
            PaymentAPI->>PaymentAPI: Generate payment reference number
            PaymentAPI->>PaymentDb: Insert payment
            PaymentDb-->>PaymentAPI: Payment saved
            PaymentAPI-->>OrderAPI: Success with payment reference
            OrderAPI->>OrderDb: Set order status to Paid
            OrderAPI->>OrderDb: Set cart status to CheckedOut
            OrderAPI->>OrderDb: Commit transaction
            OrderAPI-->>Customer: 201 Created with paid order
        end
    end
```

## 4. Order status update

Employees can update only orders assigned to them. Administrators can update any order. The JWT role claim controls access to the endpoint.

```mermaid
sequenceDiagram
    autonumber
    actor Staff as Employee or Admin
    participant OrderAPI
    participant OrderDb as Order Database

    Staff->>OrderAPI: PUT /api/Order/{id}/status
    OrderAPI->>OrderAPI: Validate JWT and role policy
    OrderAPI->>OrderDb: Load order with customer

    alt Order not found
        OrderDb-->>OrderAPI: No order
        OrderAPI-->>Staff: 404 Not Found
    else Status is invalid
        OrderAPI-->>Staff: 400 Bad Request
    else Employee is not assigned to order
        OrderAPI->>OrderDb: Load employee profile
        OrderAPI-->>Staff: 403 Forbidden
    else Request is authorized
        OrderAPI->>OrderDb: Update order status
        OrderDb-->>OrderAPI: Update saved
        OrderAPI-->>Staff: 204 No Content
    end
```

## 5. High-level service interaction

```mermaid
sequenceDiagram
    participant Client
    participant AuthAPI
    participant OrderAPI
    participant PaymentAPI
    participant AuthDb as Auth Database
    participant OrderDb as Order Database
    participant PaymentDb as Payment Database

    Client->>AuthAPI: Register or login
    AuthAPI->>AuthDb: Read/write users and roles
    AuthDb-->>AuthAPI: Authentication data
    AuthAPI-->>Client: User data and JWT

    Client->>OrderAPI: Authorized catalog/cart/order request
    OrderAPI->>OrderDb: Read/write pizza domain data

    opt Checkout
        OrderAPI->>PaymentAPI: Process payment
        PaymentAPI->>PaymentDb: Save payment and reference
        PaymentDb-->>PaymentAPI: Payment result
        PaymentAPI-->>OrderAPI: Payment response
        OrderAPI->>OrderDb: Commit paid order and checked-out cart
    end

    OrderAPI-->>Client: API response
```
