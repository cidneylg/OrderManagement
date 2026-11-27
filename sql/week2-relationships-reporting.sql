-- 1. Order and customer details
SELECT
    dbo.orders.Id,
    dbo.orders.Status,
    dbo.orders.CreatedAtUtc,
    dbo.customers.Name,
    dbo.customers.Email
FROM dbo.orders
INNER JOIN dbo.customers
    ON dbo.orders.CustomerId = dbo.customers.Id;


-- 2. Customer list
SELECT
    dbo.customers.Id,
    dbo.customers.Name,
    dbo.customers.Email
FROM dbo.customers;


-- 3. Order-item details with calculated line totals
SELECT
    dbo.customers.Name AS [Customer],
    dbo.orders.Id AS [Order Number],
    dbo.order_items.ProductName AS [Product],
    dbo.order_items.UnitPrice AS [Price],
    dbo.order_items.Quantity AS [Quantity],
    dbo.order_items.UnitPrice
        * dbo.order_items.Quantity AS [Line Total]
FROM dbo.customers
INNER JOIN dbo.orders
    ON dbo.customers.Id = dbo.orders.CustomerId
INNER JOIN dbo.order_items
    ON dbo.orders.Id = dbo.order_items.OrderId;


-- 4. Total amount for each order
SELECT
    dbo.customers.Name AS [Customer],
    dbo.orders.Id AS [Order],
    SUM(
        dbo.order_items.UnitPrice
        * dbo.order_items.Quantity
    ) AS [Total Amount]
FROM dbo.customers
INNER JOIN dbo.orders
    ON dbo.customers.Id = dbo.orders.CustomerId
INNER JOIN dbo.order_items
    ON dbo.orders.Id = dbo.order_items.OrderId
GROUP BY
    dbo.customers.Id,
    dbo.customers.Name,
    dbo.orders.Id
ORDER BY [Total Amount] DESC;


-- 5. Completed-order summary for each customer
SELECT
    dbo.customers.Name AS [Customer],
    COUNT(DISTINCT dbo.orders.Id) AS [Completed Orders],
    SUM(
        dbo.order_items.UnitPrice
        * dbo.order_items.Quantity
    ) AS [Total Amount]
FROM dbo.customers
INNER JOIN dbo.orders
    ON dbo.customers.Id = dbo.orders.CustomerId
INNER JOIN dbo.order_items
    ON dbo.orders.Id = dbo.order_items.OrderId
WHERE dbo.orders.Status = 1
GROUP BY
    dbo.customers.Id,
    dbo.customers.Name
ORDER BY [Total Amount] DESC;


-- 6. Orders whose total amount exceeds 3000
SELECT
    dbo.customers.Name AS [Customer],
    dbo.orders.Id AS [Order],
    SUM(
        dbo.order_items.UnitPrice
        * dbo.order_items.Quantity
    ) AS [Total Amount]
FROM dbo.customers
INNER JOIN dbo.orders
    ON dbo.customers.Id = dbo.orders.CustomerId
INNER JOIN dbo.order_items
    ON dbo.orders.Id = dbo.order_items.OrderId
GROUP BY
    dbo.customers.Id,
    dbo.customers.Name,
    dbo.orders.Id
HAVING
    SUM(
        dbo.order_items.UnitPrice
        * dbo.order_items.Quantity
    ) > 3000.00
ORDER BY [Total Amount] DESC;


-- 7. Customer order count, average line total, and total spending
SELECT
    dbo.customers.Name AS [Customer],
    COUNT(DISTINCT dbo.orders.Id) AS [Orders],
    AVG(
        dbo.order_items.UnitPrice
        * dbo.order_items.Quantity
    ) AS [Average Line Total],
    SUM(
        dbo.order_items.UnitPrice
        * dbo.order_items.Quantity
    ) AS [Total]
FROM dbo.customers
INNER JOIN dbo.orders
    ON dbo.customers.Id = dbo.orders.CustomerId
INNER JOIN dbo.order_items
    ON dbo.orders.Id = dbo.order_items.OrderId
GROUP BY
    dbo.customers.Id,
    dbo.customers.Name
ORDER BY [Total] DESC;


-- 8. All customers and their order counts, including customers without orders
SELECT
    dbo.customers.Name AS [Customer],
    COUNT(dbo.orders.Id) AS [Orders]
FROM dbo.customers
LEFT JOIN dbo.orders
    ON dbo.customers.Id = dbo.orders.CustomerId
GROUP BY
    dbo.customers.Id,
    dbo.customers.Name
ORDER BY [Customer];


-- 9. Products priced above the catalog average
SELECT
    dbo.products.Name AS [Product],
    dbo.products.Price AS [Price]
FROM dbo.products
WHERE dbo.products.Price >
(
    SELECT
        AVG(dbo.products.Price)
    FROM dbo.products
)
ORDER BY [Price] DESC;


-- 10. Average complete order total
WITH OrderTotals AS
(
    SELECT
        dbo.orders.Id AS [Order],
        SUM(
            dbo.order_items.UnitPrice
            * dbo.order_items.Quantity
        ) AS [Total]
    FROM dbo.orders
    INNER JOIN dbo.order_items
        ON dbo.orders.Id = dbo.order_items.OrderId
    GROUP BY
        dbo.orders.Id
)
SELECT
    AVG(OrderTotals.[Total]) AS [Average Order Total]
FROM OrderTotals;


-- 11. Orders whose totals exceed the average order total
WITH OrderTotals AS
(
    SELECT
        dbo.orders.Id AS [Order],
        SUM(
            dbo.order_items.UnitPrice
            * dbo.order_items.Quantity
        ) AS [Total]
    FROM dbo.orders
    INNER JOIN dbo.order_items
        ON dbo.orders.Id = dbo.order_items.OrderId
    GROUP BY
        dbo.orders.Id
)
SELECT
    OrderTotals.[Order],
    OrderTotals.[Total]
FROM OrderTotals
WHERE OrderTotals.[Total] >
(
    SELECT
        AVG(OrderTotals.[Total])
    FROM OrderTotals
)
ORDER BY
    OrderTotals.[Total] DESC;


-- 12. Product stock, ordered quantity, and total sales
SELECT
    dbo.products.Name AS [Product],
    dbo.products.StockQuantity AS [Current Stock],
    COALESCE(
        SUM(dbo.order_items.Quantity),
        0
    ) AS [Total Quantity Ordered],
    COALESCE(
        SUM(
            dbo.order_items.UnitPrice
            * dbo.order_items.Quantity
        ),
        0
    ) AS [Total Sales]
FROM dbo.products
LEFT JOIN dbo.order_items
    ON dbo.products.Id = dbo.order_items.ProductId
GROUP BY
    dbo.products.Id,
    dbo.products.Name,
    dbo.products.StockQuantity
ORDER BY
    [Total Sales] DESC;