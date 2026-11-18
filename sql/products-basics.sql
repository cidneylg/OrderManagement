SELECT DB_NAME() as 'Current Database';
-- Week 1 SQL Practice
-- OrderManagement Products
-- Safe read-only queries

-- 1. Return all products
SELECT *
FROM products;

-- 2. Select specific columns and use aliases
SELECT
    Name AS 'Product Name',
    Price AS 'Unit Price',
    StockQuantity AS 'Units in stock'
FROM products;

-- 3. Filter products
SELECT
     Name,
     Price,
     StockQuantity
FROM products
WHERE Price > 20;

-- 4. Sort products by price
SELECT
    Name,
    Price
FROM products
ORDER BY Price DESC;

--5. Search for NULL values
SELECT
    Id,
    Name,
    Price,
    StockQuantity
FROM products
WHERE Name IS NULL;

-- ============================================
-- Data modification practice
-- These statements are commented out on purpose.
-- Review them before running individually.
-- ============================================


-- INSERT example

-- INSERT INTO products (Id, Name, Price, StockQuantity)
-- VALUES (
--     NEWID(),
--     'SQL Practice Product',
--     19.99,
--     10
-- );


-- UPDATE example
-- IMPORTANT: Always verify the WHERE clause before executing.

-- UPDATE products
-- SET Price = 24.99
-- WHERE Name = 'SQL Practice Product';


-- DELETE example
-- IMPORTANT: Without WHERE, every row can be affected.

-- DELETE FROM products
-- WHERE Name = 'SQL Practice Product';


-- Transaction practice

-- BEGIN TRANSACTION;

-- UPDATE products
-- SET Price = Price + 5
-- WHERE Name = 'SQL Practice Product';

-- SELECT *
-- FROM products
-- WHERE Name = 'SQL Practice Product';

-- ROLLBACK TRANSACTION;

-- ============================================
-- SQL vs. T-SQL
-- ============================================

-- SQL (Structured Query Language) is the standard language
-- used to work with relational databases.

-- T-SQL (Transact-SQL) is Microsoft's extension of SQL,
-- used primarily by SQL Server.

-- Standard SQL includes operations such as:
-- SELECT, INSERT, UPDATE, DELETE, WHERE, ORDER BY, and JOIN.

-- T-SQL adds SQL Server-specific features such as:
-- variables, TRY/CATCH, stored procedures, TOP, and other
-- programming and database-management capabilities.

-- The OrderManagement application uses SQL Server, so the
-- SQL executed against the development database is T-SQL.