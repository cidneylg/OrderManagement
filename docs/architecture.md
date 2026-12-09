# Architecture and Design Decisions

This document describes the architectural structure, persistence strategy, consistency boundaries, domain-model decisions, and API design choices used in OrderManagement.

## Layered Architecture

The solution separates responsibilities across four projects:

- **Domain** contains entities, state transitions, and business rules.
- **Application** contains use cases, commands, queries, handlers, responses, exceptions, and repository abstractions.
- **Infrastructure** contains Entity Framework Core persistence, repository implementations, migrations, and SQL Server configuration.
- **API** exposes HTTP endpoints and configures dependency injection, authentication, authorization, error handling, logging, and health checks.

The dependency direction keeps business rules independent from frameworks and infrastructure:

```text
API
├── Application
└── Infrastructure
    └── Application
        └── Domain
```

The Application layer depends on repository and unit-of-work abstractions rather than concrete database implementations. This allows application behavior to be unit tested without SQL Server.

Infrastructure implements the persistence abstractions defined by the Application layer.

## Feature-Oriented Application Organization

Application code is grouped first by business feature and then by operation:

```text
OrderManagement.Application
├── Customers
│   ├── CreateCustomer
│   ├── GetCustomer
│   └── CustomerResponse.cs
├── Orders
│   ├── CancelOrder
│   ├── GetOrder
│   ├── PlaceOrder
│   └── OrderResponse.cs
└── Products
    ├── CreateProduct
    ├── DeleteProduct
    ├── GetProduct
    ├── UpdateProduct
    └── ProductResponse.cs
```

Shared response models remain at the feature root. Operation-specific commands, queries, and handlers remain in their corresponding operation folders.

This organization keeps the files for one use case close together instead of grouping every command, query, handler, or response into separate solution-wide folders.

## Persistence Strategy

SQL Server is the primary application database.

Entity Framework Core provides:

- Object-relational mapping
- Change tracking
- Repository persistence
- Relationship configuration
- Schema migrations
- Transactional `SaveChangesAsync` operations

Direct T-SQL exercises are maintained separately from application persistence. They are used to inspect, understand, and verify database behavior rather than replace Entity Framework Core in the application.

Integration tests replace SQL Server with SQLite in-memory persistence. This provides relational behavior and supports complete HTTP workflows without modifying development data.

SQLite integration tests do not replace SQL Server-specific verification. Behaviors that depend on the SQL Server provider or database engine must still be verified against SQL Server.

## Repository and Unit-of-Work Boundaries

Application handlers depend on repository interfaces rather than `ApplicationDbContext`.

Repositories handle aggregate loading and persistence operations. `IUnitOfWork` represents the commit boundary for a complete application operation.

The scoped `ApplicationDbContext` backs the production repositories and unit of work. Repositories participating in the same request therefore use the same EF Core change tracker and database context.

Handlers coordinate business operations but do not decide how Entity Framework Core stores individual entities.

## Order Consistency Boundary

Placing an order is treated as one logical unit of work.

The Place Order handler:

1. Confirms that the customer exists.
2. Loads the requested products.
3. Verifies that every requested product exists.
4. Verifies that sufficient inventory is available.
5. Decreases stock on the tracked product entities.
6. Creates the order and its order-item snapshots.
7. Completes the order.
8. Adds the order aggregate to the EF Core context.
9. Calls `IUnitOfWork.SaveChangesAsync` once.

Product stock updates, the order, and its order items are tracked by the same scoped `ApplicationDbContext`.

Entity Framework Core persists the tracked changes through one `SaveChangesAsync` call. The changes therefore commit as one database transaction.

If persistence fails, the operation must not leave:

- A partially persisted order
- Missing order items
- Partially updated inventory

This database transaction protects consistency within the synchronous OrderManagement application boundary.

## Order Item Snapshots

Each order item stores:

- Product ID
- Product name at the time of purchase
- Unit price at the time of purchase
- Quantity

The product name and unit price are snapshots rather than live references to the current product values.

Historical order details therefore remain accurate when the current product is later renamed or repriced.

The server retrieves the current product name and price during order placement. Clients do not provide the authoritative order-item name, price, subtotal, or order total.

## Order Totals

The domain calculates item subtotals and the complete order total.

Clients provide:

- Product identifiers
- Requested quantities

The server determines:

- Product names
- Unit prices
- Item subtotals
- Order total

This prevents clients from supplying authoritative financial values.

## Inventory Updates

Successful order placement reduces product stock before the unit of work commits the order.

The operation rejects an order when:

- A requested product does not exist
- A requested quantity exceeds the available stock
- A requested quantity violates domain rules

Stock changes and order persistence share the same database transaction.

## Order Cancellation

Only completed orders can transition to `CANCELLED`.

A successful cancellation:

1. Loads the order and its item details.
2. Loads the corresponding products.
3. Restores each ordered quantity to product stock.
4. Changes the order status to `CANCELLED`.
5. Persists the order and inventory changes through one unit of work.

Cancellation is idempotent. Cancelling an already cancelled order returns its existing cancelled state without restoring inventory again.

This prevents repeated cancellation requests from increasing stock more than once.

## Database Relationships

The database enforces these relationships:

- Every order references an existing customer.
- A customer can have many orders.
- Every order item belongs to one order.
- An order can have many order items.

The configured deletion behavior preserves important business data:

- A customer cannot be deleted while orders reference it.
- Deleting an order deletes its order items.

Product information inside an order item is stored as a snapshot. Historical order details therefore do not depend on the current product name or price.

## Pagination

Product, customer, and order list endpoints return a paginated response containing:

- `Items`
- `PageNumber`
- `PageSize`
- `TotalCount`
- `TotalPages`
- `HasPreviousPage`
- `HasNextPage`

Page numbers below `1` are normalized to `1`.

Page sizes are restricted to the range `1` through `100`.

Supported list behavior includes:

- Product search by name
- Customer search by name or email
- Customer-specific order listing
- General order listing

Pagination limits the number of records retrieved and returned for one request.

## API Boundary

Controllers form the HTTP boundary of the application.

Their responsibilities include:

- Receiving and binding request DTOs
- Applying authorization requirements
- Creating application commands or queries
- Calling application handlers
- Returning appropriate HTTP responses

Controllers do not contain the core business workflow. Business rules and use-case coordination remain in the Domain and Application layers.

Request DTOs are kept separate from domain entities. Clients therefore cannot directly control internal entity state or authoritative calculated values.

## Authentication and Authorization Boundary

The API uses JWT bearer authentication with role-based authorization.

Current access rules are:

- Product reads are public.
- Product writes require the `Admin` role.
- Customer endpoints require the `Admin` role.
- Order endpoints require the `Admin` role.

The authentication implementation is intentionally learning-oriented. It demonstrates token validation, claims, roles, `401 Unauthorized`, and `403 Forbidden`, but it is not a complete production identity platform.

## Error Handling

The API uses centralized exception handlers and Problem Details rather than duplicating exception handling inside controllers.

Expected HTTP behaviors include:

- `400 Bad Request` for invalid request data
- `401 Unauthorized` when authentication is missing or invalid
- `403 Forbidden` when an authenticated caller lacks the required role
- `404 Not Found` when a customer, product, or order does not exist
- `409 Conflict` when a request conflicts with the current business state

Conflict examples include:

- Insufficient product stock
- An invalid order status transition

Expected business failures are represented explicitly and translated into consistent HTTP responses at the API boundary.

## Health Checks

The API exposes separate liveness and readiness checks:

- `/health/live` confirms that the API process is running.
- `/health/ready` verifies readiness, including SQL Server availability.

This distinction allows an environment to determine whether the process exists separately from whether the application can currently serve database-backed requests.

## Current Architectural Boundaries

The current architecture intentionally focuses on a synchronous application and database transaction boundary.

The following capabilities are not yet part of the implemented architecture:

- Concurrency control for simultaneous inventory updates
- Distributed caching
- Event-driven messaging
- Transactional outbox processing
- Idempotent message consumers
- Real-time client updates
- Kubernetes deployment
- GitOps delivery
- Cloud deployment

These capabilities will be introduced incrementally while preserving the tested synchronous baseline.