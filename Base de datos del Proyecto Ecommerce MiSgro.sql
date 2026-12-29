-- Crea la base de datos si no existe
IF NOT EXISTS(SELECT name FROM sys.databases WHERE name = 'Proyecto_ecommerce')
BEGIN
    CREATE DATABASE Proyecto_ecommerce;
    PRINT 'Base de datos Proyecto_ecommerce creada.';
END
ELSE
BEGIN
    PRINT 'La base de datos Proyecto_ecommerce ya existe.';
END;
GO

USE Proyecto_ecommerce;
GO

-- Usuarios
IF OBJECT_ID('dbo.Users', 'U') IS NOT NULL
    DROP TABLE dbo.Users;
GO

CREATE TABLE dbo.Users
(
    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    FirstName NVARCHAR(50) NOT NULL,
    LastName NVARCHAR(50) NOT NULL,
    Email NVARCHAR(100) NOT NULL UNIQUE,
    PasswordHash NVARCHAR(255) NOT NULL,
    Role NVARCHAR(20) NOT NULL DEFAULT 'User',
    CreatedAt DATETIME NOT NULL DEFAULT GETUTCDATE(),
    UpdatedAt DATETIME NOT NULL DEFAULT GETUTCDATE(),

    LastPasswordChange DATETIME NULL,
    LastPasswordChangeMethod NVARCHAR(20) NULL
);
GO

-- Productos
IF OBJECT_ID('dbo.Products', 'U') IS NOT NULL
    DROP TABLE dbo.Products;
GO

CREATE TABLE dbo.Products
(
    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [Name] NVARCHAR(150) NOT NULL,
    [Description] NVARCHAR(MAX) NULL,
    Price DECIMAL(18,2) NOT NULL,
    ImageUrl NVARCHAR(300) NOT NULL,
    Stock INT NOT NULL DEFAULT 0,
    CreatedAt DATETIME NOT NULL DEFAULT GETUTCDATE(),

    -- Descuento del producto
    DiscountPercent DECIMAL(5,2) NOT NULL DEFAULT 0,
    IsDiscountActive BIT NOT NULL DEFAULT 0,

    -- Descripción corta, es opcional
    ShortDescription NVARCHAR(100) NULL
);
GO

-- Carrito
IF OBJECT_ID('dbo.CartItems', 'U') IS NOT NULL
    DROP TABLE dbo.CartItems;
GO

CREATE TABLE dbo.CartItems
(
    UserId INT NOT NULL,
    ProductId INT NOT NULL,
    Quantity INT NOT NULL,

    CONSTRAINT PK_CartItems PRIMARY KEY (UserId, ProductId)
);

ALTER TABLE dbo.CartItems
ADD CONSTRAINT FK_CartItems_Users
FOREIGN KEY (UserId) REFERENCES dbo.Users(Id)
ON DELETE CASCADE;

ALTER TABLE dbo.CartItems
ADD CONSTRAINT FK_CartItems_Products
FOREIGN KEY (ProductId) REFERENCES dbo.Products(Id)
ON DELETE CASCADE;
GO

-- Pedidos
IF OBJECT_ID('dbo.Orders', 'U') IS NOT NULL
    DROP TABLE dbo.Orders;
GO

CREATE TABLE dbo.Orders
(
    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    UserId INT NOT NULL,
    TotalAmount DECIMAL(18,2) NOT NULL,
    CreatedAt DATETIME NOT NULL DEFAULT GETUTCDATE(),
    Status NVARCHAR(50) NOT NULL DEFAULT 'Pendiente',

    ShippingEta NVARCHAR(100) NULL,
    CancelReason NVARCHAR(255) NULL
);

ALTER TABLE dbo.Orders
ADD CONSTRAINT FK_Orders_Users
FOREIGN KEY (UserId) REFERENCES dbo.Users(Id)
ON DELETE CASCADE;
GO

-- Productos de cada pedido
IF OBJECT_ID('dbo.OrderItems', 'U') IS NOT NULL
    DROP TABLE dbo.OrderItems;
GO

CREATE TABLE dbo.OrderItems
(
    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    OrderId INT NOT NULL,
    ProductId INT NOT NULL,
    Quantity INT NOT NULL,
    Price DECIMAL(18,2) NOT NULL
);

ALTER TABLE dbo.OrderItems
ADD CONSTRAINT FK_OrderItems_Orders
FOREIGN KEY (OrderId) REFERENCES dbo.Orders(Id)
ON DELETE CASCADE;

ALTER TABLE dbo.OrderItems
ADD CONSTRAINT FK_OrderItems_Products
FOREIGN KEY (ProductId) REFERENCES dbo.Products(Id)
ON DELETE CASCADE;
GO

-- Favoritos
IF OBJECT_ID('dbo.WishlistItems', 'U') IS NOT NULL
    DROP TABLE dbo.WishlistItems;
GO

CREATE TABLE dbo.WishlistItems
(
    UserId INT NOT NULL,
    ProductId INT NOT NULL,

    CONSTRAINT PK_WishlistItems PRIMARY KEY (UserId, ProductId)
);

ALTER TABLE dbo.WishlistItems
ADD CONSTRAINT FK_WishlistItems_Users
FOREIGN KEY (UserId) REFERENCES dbo.Users(Id)
ON DELETE CASCADE;

ALTER TABLE dbo.WishlistItems
ADD CONSTRAINT FK_WishlistItems_Products
FOREIGN KEY (ProductId) REFERENCES dbo.Products(Id)
ON DELETE CASCADE;
GO

-- Categorías
IF OBJECT_ID('dbo.Categories', 'U') IS NOT NULL
    DROP TABLE dbo.Categories;
GO

CREATE TABLE dbo.Categories
(
    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [Name] NVARCHAR(100) NOT NULL
);
GO

-- Qué categorías tiene cada producto
IF OBJECT_ID('dbo.ProductCategories', 'U') IS NOT NULL
    DROP TABLE dbo.ProductCategories;
GO

CREATE TABLE dbo.ProductCategories
(
    ProductId INT NOT NULL,
    CategoryId INT NOT NULL,
    CONSTRAINT PK_ProductCategories PRIMARY KEY (ProductId, CategoryId)
);

ALTER TABLE dbo.ProductCategories
ADD CONSTRAINT FK_ProductCategories_Products
FOREIGN KEY (ProductId) REFERENCES dbo.Products(Id)
ON DELETE CASCADE;

ALTER TABLE dbo.ProductCategories
ADD CONSTRAINT FK_ProductCategories_Categories
FOREIGN KEY (CategoryId) REFERENCES dbo.Categories(Id)
ON DELETE CASCADE;
GO

-- IVA, envío y descuento de la tienda
IF OBJECT_ID('dbo.Settings', 'U') IS NOT NULL
    DROP TABLE dbo.Settings;
GO

CREATE TABLE dbo.Settings
(
    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    TaxRate DECIMAL(5,2) NOT NULL DEFAULT 12,
    ShippingCost DECIMAL(18,2) NOT NULL DEFAULT 0,

    -- Descuento para toda la tienda
    GlobalDiscountPercent DECIMAL(5,2) NOT NULL DEFAULT 0
);
GO

-- Direcciones guardadas
IF OBJECT_ID('dbo.ShippingAddresses', 'U') IS NOT NULL
    DROP TABLE dbo.ShippingAddresses;
GO

CREATE TABLE dbo.ShippingAddresses
(
    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    UserId INT NOT NULL,
    Country NVARCHAR(100) NOT NULL,
    Province NVARCHAR(100) NOT NULL,
    City NVARCHAR(100) NOT NULL,
    PostalCode NVARCHAR(50) NOT NULL,
    AddressLine NVARCHAR(255) NOT NULL
);

ALTER TABLE dbo.ShippingAddresses
ADD CONSTRAINT FK_ShippingAddresses_Users
FOREIGN KEY (UserId) REFERENCES dbo.Users(Id)
ON DELETE CASCADE;
GO

-- Métodos de pago guardados
IF OBJECT_ID('dbo.PaymentMethods', 'U') IS NOT NULL
    DROP TABLE dbo.PaymentMethods;
GO

CREATE TABLE dbo.PaymentMethods
(
    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    UserId INT NOT NULL,
    [Type] NVARCHAR(50) NOT NULL,
    MaskedData NVARCHAR(200) NOT NULL,
    CreatedAt DATETIME NOT NULL DEFAULT GETUTCDATE()
);

ALTER TABLE dbo.PaymentMethods
ADD CONSTRAINT FK_PaymentMethods_Users
FOREIGN KEY (UserId) REFERENCES dbo.Users(Id)
ON DELETE CASCADE;
GO

-- Datos de facturación guardados
IF OBJECT_ID('dbo.BillingDetails', 'U') IS NOT NULL
    DROP TABLE dbo.BillingDetails;
GO

CREATE TABLE dbo.BillingDetails
(
    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    UserId INT NOT NULL,
    Country NVARCHAR(100) NOT NULL,
    Region NVARCHAR(100) NOT NULL,
    City NVARCHAR(100) NOT NULL,
    AddressLine1 NVARCHAR(255) NOT NULL,
    AddressLine2 NVARCHAR(255) NULL
);

ALTER TABLE dbo.BillingDetails
ADD CONSTRAINT FK_BillingDetails_Users
FOREIGN KEY (UserId) REFERENCES dbo.Users(Id)
ON DELETE CASCADE;
GO

-- Datos de cliente guardados
IF OBJECT_ID('dbo.ClientDatas', 'U') IS NOT NULL
    DROP TABLE dbo.ClientDatas;
GO

CREATE TABLE dbo.ClientDatas
(
    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    UserId INT NOT NULL,
    FirstName NVARCHAR(100) NOT NULL,
    LastName NVARCHAR(100) NOT NULL,
    CompanyName NVARCHAR(200) NULL,
    Phone NVARCHAR(50) NOT NULL,
    Email NVARCHAR(100) NOT NULL,
    Identification NVARCHAR(100) NOT NULL,
    OrderNotes NVARCHAR(MAX) NULL
);

ALTER TABLE dbo.ClientDatas
ADD CONSTRAINT FK_ClientDatas_Users
FOREIGN KEY (UserId) REFERENCES dbo.Users(Id)
ON DELETE CASCADE;
GO

-- Envío, facturación y cliente de cada pedido
IF OBJECT_ID('dbo.OrderShippings', 'U') IS NOT NULL
    DROP TABLE dbo.OrderShippings;
GO

CREATE TABLE dbo.OrderShippings
(
    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    OrderId INT NOT NULL,
    FirstName NVARCHAR(100) NOT NULL,
    LastName NVARCHAR(100) NOT NULL,
    Country NVARCHAR(100) NOT NULL,
    Province NVARCHAR(100) NOT NULL,
    City NVARCHAR(100) NOT NULL,
    PostalCode NVARCHAR(50) NOT NULL,
    AddressLine NVARCHAR(255) NOT NULL
);

ALTER TABLE dbo.OrderShippings
ADD CONSTRAINT FK_OrderShippings_Orders
FOREIGN KEY (OrderId) REFERENCES dbo.Orders(Id)
ON DELETE CASCADE;
GO

IF OBJECT_ID('dbo.OrderBillings', 'U') IS NOT NULL
    DROP TABLE dbo.OrderBillings;
GO

CREATE TABLE dbo.OrderBillings
(
    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    OrderId INT NOT NULL,
    Country NVARCHAR(100) NOT NULL,
    Region NVARCHAR(100) NOT NULL,
    City NVARCHAR(100) NOT NULL,
    AddressLine1 NVARCHAR(255) NOT NULL,
    AddressLine2 NVARCHAR(255) NULL
);

ALTER TABLE dbo.OrderBillings
ADD CONSTRAINT FK_OrderBillings_Orders
FOREIGN KEY (OrderId) REFERENCES dbo.Orders(Id)
ON DELETE CASCADE;
GO

IF OBJECT_ID('dbo.OrderClients', 'U') IS NOT NULL
    DROP TABLE dbo.OrderClients;
GO

CREATE TABLE dbo.OrderClients
(
    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    OrderId INT NOT NULL,
    FirstName NVARCHAR(100) NOT NULL,
    LastName NVARCHAR(100) NOT NULL,
    CompanyName NVARCHAR(200) NULL,
    Phone NVARCHAR(50) NOT NULL,
    Email NVARCHAR(100) NOT NULL,
    Identification NVARCHAR(100) NOT NULL,
    OrderNotes NVARCHAR(MAX) NULL
);

ALTER TABLE dbo.OrderClients
ADD CONSTRAINT FK_OrderClients_Orders
FOREIGN KEY (OrderId) REFERENCES dbo.Orders(Id)
ON DELETE CASCADE;
GO

-- Impuestos extra
IF OBJECT_ID('dbo.ExtraTaxes', 'U') IS NOT NULL
    DROP TABLE dbo.ExtraTaxes;
GO

CREATE TABLE dbo.ExtraTaxes
(
    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [Name] NVARCHAR(100) NOT NULL,
    IsPercentage BIT NOT NULL DEFAULT 1,
    Value DECIMAL(18,2) NOT NULL,
    IsActive BIT NOT NULL DEFAULT 0
);
GO

-- Más imágenes de los productos
IF OBJECT_ID('dbo.ProductImages', 'U') IS NOT NULL
    DROP TABLE dbo.ProductImages;
GO

CREATE TABLE dbo.ProductImages
(
    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    ProductId INT NOT NULL,
    ImageUrl NVARCHAR(300) NOT NULL,
    CreatedAt DATETIME NOT NULL DEFAULT GETUTCDATE()
);

ALTER TABLE dbo.ProductImages
ADD CONSTRAINT FK_ProductImages_Products
FOREIGN KEY (ProductId) REFERENCES dbo.Products(Id)
ON DELETE CASCADE;
GO

PRINT 'Estructura de tablas creada/actualizada exitosamente. Incluye ShortDescription y ProductImages.';

-- Columnas para el desglose del pedido y la confirmación del correo
ALTER TABLE dbo.Orders ADD
    Subtotal DECIMAL(18,2) NULL,
    DiscountAmount DECIMAL(18,2) NULL,
    TaxRate DECIMAL(18,2) NULL,
    TaxAmount DECIMAL(18,2) NULL,
    ExtraTaxTotal DECIMAL(18,2) NULL,
    ExtraTaxesDetail NVARCHAR(MAX) NULL,
    ShippingCost DECIMAL(18,2) NULL,
    CouponCode NVARCHAR(30) NULL,
    PaymentMethod NVARCHAR(50) NULL,
    PaymentReference NVARCHAR(100) NULL;
GO

ALTER TABLE dbo.Users ADD
    EmailConfirmed BIT NOT NULL CONSTRAINT DF_Users_EmailConfirmed DEFAULT 1,
    ConfirmationCodeHash NVARCHAR(100) NULL,
    ConfirmationExpiresAt DATETIME2 NULL,
    ConfirmationAttempts INT NOT NULL CONSTRAINT DF_Users_ConfirmationAttempts DEFAULT 0,
    DeletedAt DATETIME2 NULL;
GO

-- Cupones
IF OBJECT_ID('dbo.Coupons', 'U') IS NOT NULL
    DROP TABLE dbo.Coupons;
GO

CREATE TABLE dbo.Coupons
(
    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    Code NVARCHAR(30) NOT NULL CONSTRAINT UQ_Coupons_Code UNIQUE,
    DiscountPercent DECIMAL(18,2) NOT NULL,
    MinSubtotal DECIMAL(18,2) NOT NULL,
    MaxUses INT NULL,
    UsedCount INT NOT NULL,
    ExpiresAt DATETIME2 NULL,
    IsActive BIT NOT NULL,
    CreatedAt DATETIME2 NOT NULL
);
GO

-- Opiniones de los productos
IF OBJECT_ID('dbo.Reviews', 'U') IS NOT NULL
    DROP TABLE dbo.Reviews;
GO

CREATE TABLE dbo.Reviews
(
    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    ProductId INT NOT NULL CONSTRAINT FK_Reviews_Products REFERENCES dbo.Products(Id) ON DELETE CASCADE,
    UserId INT NOT NULL CONSTRAINT FK_Reviews_Users REFERENCES dbo.Users(Id) ON DELETE CASCADE,
    Rating INT NOT NULL,
    Comment NVARCHAR(1000) NOT NULL,
    ImageUrl NVARCHAR(300) NULL,
    CreatedAt DATETIME2 NOT NULL,
    CONSTRAINT UQ_Reviews_ProductId_UserId UNIQUE (ProductId, UserId)
);
GO
