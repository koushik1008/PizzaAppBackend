# Pizza Auth API

`Pizza.AuthAPI` is an ASP.NET Core .NET 9 service that registers users, authenticates credentials, and issues JWT bearer access tokens for the Pizza application.

## Responsibilities

- Register a user with a unique username and email address.
- Hash passwords using PBKDF2 with a per-password random salt.
- Assign the `Customer` role during registration; registration fails if that role is not configured.
- Authenticate with either a username or an email address.
- Generate signed JWT access tokens containing the user identity and roles.
- Persist users, roles, and the many-to-many user-role relationship with Entity Framework Core and SQL Server.

## Request flow

### Registration

1. `POST /api/Auth/register` validates that the username, email, and password are present.
2. `AuthService` checks whether the username or email is already registered.
3. The password is converted to a PBKDF2 hash. The plaintext password is never persisted.
4. The `Customer` role is required and added to the new user.
5. The user is saved through `UserRepository`.
6. The API returns the created user without the password hash.

A successful registration returns `201 Created`:

```http
POST http://localhost:5100/api/Auth/register
Content-Type: application/json

{
  "userName": "customer.one",
  "emailId": "customer.one@example.com",
  "password": "Customer@123"
}
```

Example response:

```json
{
  "userId": 4,
  "userName": "customer.one",
  "emailId": "customer.one@example.com",
  "roles": ["Customer"]
}
```

### Login

1. `POST /api/Auth/login` accepts a username or email and a password.
2. The service looks up the account by username first and then by email.
3. `PasswordHasher` verifies the supplied password against the stored PBKDF2 hash.
4. The API generates a signed JWT containing the user ID, username, email, and role claims.
5. The token expiration is read from `Jwt:ExpiresInMinutes`.

```http
POST http://localhost:5100/api/Auth/login
Content-Type: application/json

{
  "userNameOrEmail": "customer.one",
  "password": "Customer@123"
}
```

Example response:

```json
{
  "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "user": {
    "userId": 4,
    "userName": "customer.one",
    "emailId": "customer.one@example.com",
    "roles": ["Customer"]
  }
}
```

Use the returned token with protected APIs:

```http
Authorization: Bearer <accessToken>
```

`Pizza.OrderAPI` uses the registration endpoint when handling `POST /api/Customer`. The Order API then uses the returned `userId` when creating the customer profile.

Clients should call `POST /api/Customer` for the complete customer registration workflow and should not call both registration endpoints. `POST /api/Auth/register` is responsible only for creating the AuthAPI login account and assigning the `Customer` role; it is called internally by OrderAPI as part of `POST /api/Customer`.

## Endpoints

| Method | Route | Description | Responses |
| --- | --- | --- | --- |
| `POST` | `/api/Auth/register` | Creates an account and assigns the default customer role. | `201`, `400`, `409` |
| `POST` | `/api/Auth/login` | Validates credentials and returns a JWT. | `200`, `400`, `401` |

The API returns `400 Bad Request` when required input is missing, `409 Conflict` when a username or email is already registered, and `401 Unauthorized` when credentials are invalid.

## JWT validation

JWT bearer authentication is configured in `Program.cs` and applies these validation rules:

- Issuer validation is enabled.
- Audience validation is enabled and uses the configured issuer value.
- Signature validation uses the configured symmetric key.
- Lifetime validation is enabled with a one-minute clock skew.
- Role claims are emitted as `ClaimTypes.Role`, allowing downstream APIs to use role-based authorization.

The token issuer and audience are `PizzaApp.AuthAPI` by default. The default token lifetime is 60 minutes.

## Configuration

The relevant settings are:

```json
{
  "Jwt": {
    "Key": "replace-with-a-long-random-secret",
    "Issuer": "PizzaApp.AuthAPI",
    "ExpiresInMinutes": 60
  }
}
```

The connection string is read from `ConnectionStrings:UserDBConnection`. The local development value is:

```text
Server=(localdb)\MSSQLLocalDB;Database=UserDB;Trusted_Connection=True;TrustServerCertificate=True;
```

For production, provide the database connection through configuration and secret management rather than keeping credentials or signing keys in source control. The application fails during startup when `ConnectionStrings:UserDBConnection` is missing.

## Data model

- `Users` stores the username, email, PBKDF2 password hash, and creation date.
- `Roles` stores unique role names.
- `UserRoles` joins users and roles.
- Username and email are unique database fields.
- Role navigation properties are loaded during user lookups so role claims can be included in the JWT.

The model seeds example users and role relationships. Their seeded password hashes are empty, so those example accounts cannot authenticate until valid credentials are provisioned.

## Run locally

From the solution directory:

```powershell
dotnet run --project .\Pizza.AuthAPI\PizzaApp.AuthAPI.csproj --launch-profile https
```

The configured development URLs are:

- HTTP: `http://localhost:5100`
- HTTPS: `https://localhost:7027`

OpenAPI is mapped only when the environment is `Development`.

## Project structure

- `Controllers/AuthController.cs` — HTTP endpoints and response mapping.
- `Services/Implementations/AuthService.cs` — registration and credential verification logic.
- `Helpers/PasswordHasher.cs` — PBKDF2 password hashing and verification.
- `Helpers/JwtHelper.cs` — JWT creation and claims.
- `Repositories/Implementations` — database access for users and roles.
- `Data/UserDbContext.cs` — SQL Server configuration and EF Core model.
- `Program.cs` — dependency injection, JWT validation, middleware pipeline, and routing.

## Security notes

- Replace the development JWT key with a long, randomly generated secret stored outside source control.
- Use HTTPS outside local development.
- Do not log passwords, password hashes, or access tokens.
- Configure a production database connection through a secure configuration provider.
- Keep JWT validation settings identical in services that consume these tokens, especially the issuer, audience, signing key, and lifetime rules.
