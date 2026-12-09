# API Reference

This document describes the HTTP endpoints, authorization requirements, query parameters, request examples, and expected error responses exposed by OrderManagement.

## Base URL

When the API runs directly from the .NET development environment, use the address reported by the application at startup.

When the API runs through Docker Compose, use:

```text
http://localhost:5050
```

## Authentication

The API uses JWT bearer authentication.

Send the token in the `Authorization` header:

```http
Authorization: Bearer <token>
```

The project contains a small, learning-oriented token implementation for demonstrating authentication, claims, roles, `401 Unauthorized`, and `403 Forbidden`.

This implementation is not a complete production identity provider.

### Authorization rules

- Product reads are public.
- Product writes require the `Admin` role.
- Customer endpoints require the `Admin` role.
- Order endpoints require the `Admin` role.

## Products

### List products

```http
GET /api/products
```

Returns a paginated product list.

**Access:** Public

#### Query parameters

| Parameter | Default | Description |
|---|---:|---|
| `pageNumber` | `1` | Requested page number; values below `1` are normalized to `1` |
| `pageSize` | `10` | Number of items per page; restricted to the range `1` through `100` |
| `search` | None | Optional product-name filter |

Example:

```http
GET /api/products?pageNumber=1&pageSize=10&search=keyboard
```

Example response:

```json
{
  "items": [
    {
      "id": "49c3a426-bb2e-4a4b-af51-657bb971625f",
      "name": "Mechanical Keyboard",
      "price": 1499.99,
      "stockQuantity": 10
    }
  ],
  "pageNumber": 1,
  "pageSize": 10,
  "totalCount": 1,
  "totalPages": 1,
  "hasPreviousPage": false,
  "hasNextPage": false
}
```

### Get a product by ID

```http
GET /api/products/{id}
```

Returns one product when the identifier exists.

**Access:** Public

Possible responses:

- `200 OK`
- `404 Not Found`

### Create a product

```http
POST /api/products
```

Creates a product.

**Access:** `Admin`

Example request:

```http
POST /api/products
Authorization: Bearer <admin-token>
Content-Type: application/json
```

```json
{
  "name": "Mechanical Keyboard",
  "price": 1499.99,
  "stockQuantity": 10
}
```

A successful request returns:

```text
201 Created
```

The response includes the created product and a `Location` header pointing to its retrieval endpoint.

Possible responses:

- `201 Created`
- `400 Bad Request`
- `401 Unauthorized`
- `403 Forbidden`

### Update a product

```http
PUT /api/products/{id}
```

Updates an existing product.

**Access:** `Admin`

Possible responses:

- `200 OK`
- `400 Bad Request`
- `401 Unauthorized`
- `403 Forbidden`
- `404 Not Found`

### Delete a product

```http
DELETE /api/products/{id}
```

Deletes an existing product.

**Access:** `Admin`

Possible responses:

- `204 No Content`
- `401 Unauthorized`
- `403 Forbidden`
- `404 Not Found`

## Customers

All customer endpoints require the `Admin` role.

### List customers

```http
GET /api/customers
```

Returns a paginated customer list.

**Access:** `Admin`

#### Query parameters

| Parameter | Default | Description |
|---|---:|---|
| `pageNumber` | `1` | Requested page number; values below `1` are normalized to `1` |
| `pageSize` | `10` | Number of items per page; restricted to the range `1` through `100` |
| `search` | None | Optional customer-name or email filter |

Example:

```http
GET /api/customers?pageNumber=1&pageSize=10&search=jane
Authorization: Bearer <admin-token>
```

Possible responses:

- `200 OK`
- `401 Unauthorized`
- `403 Forbidden`

### Get a customer by ID

```http
GET /api/customers/{id}
```

Returns one customer when the identifier exists.

**Access:** `Admin`

Possible responses:

- `200 OK`
- `401 Unauthorized`
- `403 Forbidden`
- `404 Not Found`

### Create a customer

```http
POST /api/customers
```

Creates a customer.

**Access:** `Admin`

Example request:

```http
POST /api/customers
Authorization: Bearer <admin-token>
Content-Type: application/json
```

```json
{
  "name": "Jane Customer",
  "email": "jane@example.com"
}
```

A successful request returns:

```text
201 Created
```

The response includes the created customer and a `Location` header pointing to its retrieval endpoint.

Possible responses:

- `201 Created`
- `400 Bad Request`
- `401 Unauthorized`
- `403 Forbidden`

### List a customer's orders

```http
GET /api/customers/{customerId}/orders
```

Returns the orders belonging to one customer.

**Access:** `Admin`

#### Query parameters

| Parameter | Default | Description |
|---|---:|---|
| `pageNumber` | `1` | Requested page number; values below `1` are normalized to `1` |
| `pageSize` | `10` | Number of items per page; restricted to the range `1` through `100` |

Possible responses:

- `200 OK`
- `401 Unauthorized`
- `403 Forbidden`
- `404 Not Found`

A customer without orders returns a successful paginated response with an empty `items` collection.

## Orders

All order endpoints require the `Admin` role.

### List orders

```http
GET /api/orders
```

Returns a paginated order list.

**Access:** `Admin`

#### Query parameters

| Parameter | Default | Description |
|---|---:|---|
| `pageNumber` | `1` | Requested page number; values below `1` are normalized to `1` |
| `pageSize` | `10` | Number of items per page; restricted to the range `1` through `100` |

Possible responses:

- `200 OK`
- `401 Unauthorized`
- `403 Forbidden`

### Get an order by ID

```http
GET /api/orders/{id}
```

Returns an order and its item details.

**Access:** `Admin`

The order response includes order-item snapshots containing:

- Product ID
- Product name at the time of purchase
- Unit price at the time of purchase
- Quantity
- Calculated item subtotal

Possible responses:

- `200 OK`
- `401 Unauthorized`
- `403 Forbidden`
- `404 Not Found`

### Place an order

```http
POST /api/orders
```

Places an order for an existing customer.

**Access:** `Admin`

Example request:

```http
POST /api/orders
Authorization: Bearer <admin-token>
Content-Type: application/json
```

```json
{
  "customerId": "<customer-id>",
  "items": [
    {
      "productId": "<product-id>",
      "quantity": 2
    }
  ]
}
```

The server:

1. Confirms that the customer exists.
2. Retrieves the requested products.
3. Verifies that every requested product exists.
4. Verifies that sufficient stock is available.
5. Retrieves the authoritative product names and prices.
6. Calculates item subtotals and the order total.
7. Reduces product stock.
8. Creates the order and order-item snapshots.
9. Persists all changes through one unit of work.

A successful request returns:

```text
201 Created
```

The response includes the created order and a `Location` header pointing to its retrieval endpoint.

Possible responses:

- `201 Created`
- `400 Bad Request`
- `401 Unauthorized`
- `403 Forbidden`
- `404 Not Found`
- `409 Conflict`

Conflict responses include insufficient inventory and invalid business state.

### Cancel an order

```http
POST /api/orders/{id}/cancel
```

Cancels a completed order.

**Access:** `Admin`

A successful cancellation:

- Changes the order status to `CANCELLED`
- Restores the ordered quantities to the corresponding products
- Persists the order and stock changes through one unit of work

Cancellation is idempotent. Sending the same cancellation request again does not restore stock a second time.

Possible responses:

- `200 OK`
- `401 Unauthorized`
- `403 Forbidden`
- `404 Not Found`
- `409 Conflict`

## Health Checks

### Liveness

```http
GET /health/live
```

Confirms that the API process is running.

A successful request returns:

```text
Healthy
```

### Readiness

```http
GET /health/ready
```

Verifies that the API is ready to serve requests, including SQL Server availability.

A successful request returns:

```text
Healthy
```

A running process can pass liveness while failing readiness if a required dependency is unavailable.

## Pagination Response

Paginated product, customer, and order endpoints return this general response shape:

```json
{
  "items": [],
  "pageNumber": 1,
  "pageSize": 10,
  "totalCount": 0,
  "totalPages": 0,
  "hasPreviousPage": false,
  "hasNextPage": false
}
```

The fields mean:

- `items`: Records returned for the requested page
- `pageNumber`: Current page number
- `pageSize`: Maximum number of records requested for the page
- `totalCount`: Total number of matching records
- `totalPages`: Total number of available pages
- `hasPreviousPage`: Whether an earlier page exists
- `hasNextPage`: Whether a later page exists

## Error Responses

The API uses Problem Details for consistent error responses.

Expected statuses include:

| Status | Meaning |
|---:|---|
| `400 Bad Request` | The request body, parameters, or values are invalid |
| `401 Unauthorized` | Authentication is missing or invalid |
| `403 Forbidden` | The authenticated caller lacks the required role |
| `404 Not Found` | A requested customer, product, or order does not exist |
| `409 Conflict` | The request conflicts with the current business state |

Conflict examples include:

- Insufficient product stock
- An invalid order status transition

Example validation response:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "instance": "/api/products",
  "errors": {
    "name": [
      "The name field is required."
    ]
  },
  "traceId": "<trace-id>"
}
```

The exact validation-error keys depend on the rejected request.

## Complete Manual Verification Flow

A complete manual workflow can be performed in this order:

1. Create an Admin token.
2. Create a product.
3. List products and confirm that the product exists.
4. Create a customer.
5. Place an order using the customer and product identifiers.
6. Retrieve the order and verify its order-item snapshot.
7. Retrieve the product and verify that stock was reduced.
8. Cancel the order.
9. Retrieve the product again and verify that the original stock was restored.
10. Repeat the cancellation and confirm that stock is not restored twice.

This workflow verifies the HTTP boundary, authentication, persistence, transaction behavior, order-item snapshots, inventory updates, cancellation, and idempotency.