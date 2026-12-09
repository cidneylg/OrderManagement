# Security

This document describes the authentication, authorization, secret-management, and security boundaries currently implemented in OrderManagement.

## Scope

The current security implementation is learning-oriented.

It demonstrates:

- JWT bearer authentication
- Token validation
- Claims and role claims
- Policy-based authorization
- Public and protected endpoints
- `401 Unauthorized`
- `403 Forbidden`
- Secret storage outside committed source code

It is not a complete production identity platform.

The application does not currently implement:

- User registration
- Password storage or verification
- Account recovery
- Refresh tokens
- Token revocation
- Identity-provider integration
- Multi-factor authentication
- Account lockout
- User administration

## Authentication

The API uses JWT bearer authentication.

Authenticated requests send a token through the HTTP `Authorization` header:

```http
Authorization: Bearer <token>
```

The API validates the token before allowing the request to reach a protected endpoint.

JWT configuration includes:

- Issuer
- Audience
- Signing key
- Expiration period

The development signing key must contain at least 32 characters.

## Development Token Generation

The project contains a small development-only token implementation for exercising authentication, claims, roles, and protected endpoints.

The token feature is intended for local learning and verification. It is not intended to issue production credentials.

The development token endpoint is available only when the API runs in the Development environment.

Production identity should use a complete identity platform or trusted identity provider rather than the development token mechanism.

## Authorization

Authorization determines whether an authenticated caller may perform a requested operation.

Current access rules are:

- Product reads are public.
- Product writes require the `Admin` role.
- Customer endpoints require the `Admin` role.
- Order endpoints require the `Admin` role.

The API applies authorization at the HTTP boundary before executing the protected application workflow.

## Authentication versus Authorization

Authentication answers:

> Who is making this request?

Authorization answers:

> Is the authenticated caller allowed to perform this operation?

These failures produce different responses:

- `401 Unauthorized` means authentication is missing or invalid.
- `403 Forbidden` means authentication succeeded, but the caller lacks the required permission or role.

Despite its name, `401 Unauthorized` represents an authentication failure.

## Roles

The learning implementation uses these roles:

- `Admin`
- `Customer`

The current protected product, customer, and order operations require `Admin`.

The presence of the `Customer` role demonstrates role claims but does not yet represent a complete customer identity or ownership model.

The API does not currently restrict a customer identity to only that customer's orders.

## Public Endpoints

Product read operations are public:

```http
GET /api/products
GET /api/products/{id}
```

Public reads allow product browsing without an access token.

Health checks are also available without JWT authentication:

```http
GET /health/live
GET /health/ready
```

## Protected Endpoints

Protected operations include:

- Product creation
- Product updates
- Product deletion
- Customer creation
- Customer retrieval
- Customer listing
- Customer-order listing
- Order placement
- Order retrieval
- Order listing
- Order cancellation

These operations currently require the `Admin` role.

For the complete endpoint list, see the [API reference](api-reference.md).

## Local Non-Container Secret Storage

When the API runs directly from the Windows host, sensitive development configuration is stored with .NET User Secrets.

From `src/OrderManagement.Api`, configure:

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<your SQL Server connection string>"
dotnet user-secrets set "Jwt:Issuer" "OrderManagement.Api"
dotnet user-secrets set "Jwt:Audience" "OrderManagement.Client"
dotnet user-secrets set "Jwt:SigningKey" "<your development signing key>"
dotnet user-secrets set "Jwt:ExpirationMinutes" "60"
```

User Secrets keep development values outside committed project configuration.

User Secrets are a development convenience, not a production secret store.

For the complete host setup, see the [local-development guide](local-development.md).

## Docker Compose Secret Configuration

The Docker Compose workflow reads these host environment variables:

- `ORDERMANAGEMENT_DB_PASSWORD`
- `ORDERMANAGEMENT_JWT_SIGNING_KEY`

Set them in the current PowerShell session:

```powershell
$env:ORDERMANAGEMENT_DB_PASSWORD = "<your strong local database password>"
$env:ORDERMANAGEMENT_JWT_SIGNING_KEY = "<your development signing key>"
```

`compose.yaml` maps their values into the database and API container configuration.

These PowerShell assignments are process-scoped. A new PowerShell session must load the values again.

The current Docker Compose workflow must not:

- Store real secret values directly in `compose.yaml`
- Commit secret values to Git
- Copy secret files into the API image
- Display resolved Compose configuration containing secret values

Validate Compose without printing resolved secrets:

```powershell
docker compose config --quiet
```

For the complete procedure, see the [Docker Compose local-development guide](docker-compose.md).

## Source-Control Rules

Do not commit:

- Database passwords
- JWT signing keys
- Real connection strings
- Access tokens
- User Secrets storage files
- Environment files containing real secrets
- Exported environments containing secret or token values
- Cloud credentials
- Private certificates

Before committing a checkpoint, inspect:

```powershell
git status
git diff
git diff --staged
```

If a secret appears in tracked or staged content, stop and remove it before committing.

If a secret has already been committed, removing it from the latest file is not enough. The secret must be rotated, and the repository history may also require cleanup.

## Connection Strings

Connection strings may contain credentials and must be treated as sensitive when they embed `ConnectionStrings:DefaultConnection` from User Secrets.

The Docker Compose workflow constructs the API connection string from host environment configuration.

Do not log complete connection strings when they contain credentials.

## JWT Signing Keys

The JWT signing key protects token signatures.

Development signing keys must:

- Remain outside committed source code
- Be supplied through User Secrets or host environment variables
- Contain at least 32 characters
- Not be written to logs or documentation
- Be replaced if exposed

A development signing key is not a substitute for production key-management practices.

## Password Handling

The local database administrator password is used for the development SQL container and the API's current connection string.

Do not:

- Hard-code the password in source code
- Commit the password in `compose.yaml`
- Place the password in README examples
- Paste the password into chat or issue trackers
- Print resolved configuration containing the password

The current use of the database administrator login is limited to local development.

A production-oriented design should use separate identities and least-privilege permissions.

## Migration and Runtime Permissions

The current local workflow applies EF Core migrations using the same development database credentials used by the API.

This is acceptable for the current learning environment but is not the final deployment design.

Future deployment hardening should separate:

- A deployment identity allowed to change the database schema
- A runtime application identity allowed only the permissions required for normal application operations

Normal API startup should remain separate from schema deployment.

## Error Responses

The API uses centralized exception handling and Problem Details.

Clients receive controlled error responses rather than raw stack traces.

Expected statuses include:

- `400 Bad Request`
- `401 Unauthorized`
- `403 Forbidden`
- `404 Not Found`
- `409 Conflict`

Error responses may include a trace identifier for correlation, but they must not disclose secrets or internal credentials.

## Logging

Structured logs should include useful operational context without logging sensitive values.

Do not log:

- Database passwords
- JWT signing keys
- Complete access tokens
- Credential-bearing connection strings
- Private certificates
- Secret environment variables

Identifiers such as product, customer, order, and trace IDs may be logged when useful for troubleshooting.

## Data Protection Keys

The current Docker Compose setup does not persist ASP.NET Core Data Protection keys outside the API container.

The API may log development warnings indicating that:

- Key files are stored in the container filesystem
- Keys may be lost when the container is destroyed
- No XML encryptor is configured

These warnings do not prevent the current local API from starting.

Persistent and protected Data Protection key storage is deferred until a feature requires durable protected payloads or the application approaches production-style deployment.

## HTTPS and Certificates

The database-development container uses a self-signed certificate.

Local tools use certificate-trust options such as:

```text
TrustServerCertificate=True
```

or:

```text
-C
```

for the verified learning workflow.

These options are appropriate only for the local development setup described in this repository.

Production environments should use correctly configured and trusted certificates.

## Current Security Boundaries

The current implementation intentionally does not claim:

- Production-ready identity management
- Secure end-user credential handling
- Refresh-token support
- Token revocation
- Customer ownership authorization
- Least-privilege runtime database access
- Production secret-store integration
- Persistent protected Data Protection keys
- Production TLS configuration
- Security auditing or threat detection

These areas are deferred so that the project can demonstrate core authentication and authorization concepts without presenting a learning implementation as a complete production security system.

## Planned Security Improvements

Future work includes:

- Development-only Swagger UI with JWT authorization support
- Repeatable Git-ignored local secret loading
- Separate deployment and runtime database permissions
- A production-oriented secret provider such as Azure Key Vault
- Managed identity where practical in Azure
- Persistent and protected Data Protection keys where required
- A complete external identity provider for production scenarios