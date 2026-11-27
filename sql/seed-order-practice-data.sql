/*
WARNING:
This script inserts permanent practice data into the OrderManagement database.
Do not execute it repeatedly unless duplicate customers, products, orders,
and order items are intentionally required.
*/

SET XACT_ABORT ON;

BEGIN TRANSACTION;

DECLARE @BobId UNIQUEIDENTIFIER = NEWID();
DECLARE @CarolId UNIQUEIDENTIFIER = NEWID();
DECLARE @MonitorId UNIQUEIDENTIFIER = NEWID();
DECLARE @HeadphonesId UNIQUEIDENTIFIER = NEWID();
DECLARE @WebcamId UNIQUEIDENTIFIER = NEWID();
DECLARE @UsbHubId UNIQUEIDENTIFIER = NEWID();
DECLARE @KeyboardId UNIQUEIDENTIFIER = NEWID();
DECLARE @MouseId UNIQUEIDENTIFIER = NEWID();
DECLARE @BobOrder1Id UNIQUEIDENTIFIER = NEWID();
DECLARE @BobOrder2Id UNIQUEIDENTIFIER = NEWID();
DECLARE @CarolOrder1Id UNIQUEIDENTIFIER = NEWID();


INSERT INTO dbo.customers(
    Id,
    Name,
    Email)
VALUES
    (@BobId,
    'Bob Smith',
    'bob@example.com'),
    (@CarolId,
    'Carol Davis',
    'carol@example.com');

INSERT INTO dbo.products(
    Id,
    Name,
    Price,
    StockQuantity)
VALUES
    (@MonitorId,
    '4K Monitor',
    6500.00,
    8),
    (@HeadphonesId,
    'Noise-Cancelling Headphones',
    2800.00,
    15),
    (@WebcamId,
    'HD Webcam',
    1800.00,
    20),
    (@UsbHubId,
    'USB-C Hub',
    900.00,
    25),
    (@KeyboardId,
    'Mechanical Keyboard',
    1200.00,
    10),
    (@MouseId,
    'Wireless Mouse',
    450.00,
    20);

INSERT INTO dbo.orders(
    Id,
    CustomerId,
    Status,
    CreatedAtUtc)
VALUES
    (@BobOrder1Id,
    @BobId,
    0,
    SYSUTCDATETIME()),
    (@BobOrder2Id,
    @BobId,
    1,
    SYSUTCDATETIME()),
    (@CarolOrder1Id,
    @CarolId,
    0,
    SYSUTCDATETIME());

INSERT INTO dbo.order_items(
    Id,
    ProductId,
    ProductName,
    UnitPrice,
    Quantity,
    OrderId)
VALUES
    (NEWID(),
    @MonitorId,
    '4K Monitor',
    6500.00,
    1,
    @BobOrder1Id),
    (NEWID(),
    @UsbHubId,
    'USB-C Hub',
    900.00,
    2,
    @BobOrder1Id),
    (NEWID(),
    @HeadphonesId,
    'Noise-Cancelling Headphones',
    2800.00,
    1,
    @BobOrder2Id),
    (NEWID(),
    @WebcamId,
    'HD Webcam',
    1800.00,
    1,
    @BobOrder2Id),
    (NEWID(),
    @KeyboardId,
    'Mechanical Keyboard',
    1200.00,
    1,
    @CarolOrder1Id),
    (NEWID(),
    @MouseId,
    'Wireless Mouse',
    450.00,
    3,
    @CarolOrder1Id),
    (NEWID(),
    @UsbHubId,
    'USB-C Hub',
    900.00,
    1,
    @CarolOrder1Id);

COMMIT TRANSACTION;