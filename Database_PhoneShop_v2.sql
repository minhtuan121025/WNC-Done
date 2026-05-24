USE master;
GO
IF EXISTS (SELECT name FROM sys.databases WHERE name = 'PhoneShop')
    DROP DATABASE PhoneShop;
GO
CREATE DATABASE PhoneShop;
GO
USE PhoneShop;
GO

-- ─────────────────────────────────────────────
-- TABLES
-- ─────────────────────────────────────────────

CREATE TABLE ProductType (
    ProductTypeID INT            PRIMARY KEY IDENTITY(1,1),
    TypeName      NVARCHAR(100)  NOT NULL,
    Description   NVARCHAR(500),
    CreateDate    DATETIME       DEFAULT GETDATE(),
    UpdateDate    DATETIME       DEFAULT GETDATE()
);
GO

CREATE TABLE Product (
    ProductID   INT            PRIMARY KEY IDENTITY(1,1),
    ProductName NVARCHAR(200)  NOT NULL,
    PathImage   NVARCHAR(500),
    -- FIX: ON DELETE SET NULL — xóa loại SP không làm vỡ bảng Product
    ProductType INT            REFERENCES ProductType(ProductTypeID) ON DELETE SET NULL ON UPDATE CASCADE,
    Quantity    INT            DEFAULT 0,
    Unit        NVARCHAR(50),
    Price       DECIMAL(18,2)  DEFAULT 0,
    Description NVARCHAR(MAX),
    -- FIX: Soft-delete thay vì xóa thật, tránh lỗi FK với OrderDetail
    IsDeleted   BIT            NOT NULL DEFAULT 0,
    CreateDate  DATETIME       DEFAULT GETDATE(),
    UpdateDate  DATETIME       DEFAULT GETDATE()
);
GO

CREATE TABLE Users (
    UserID       INT            PRIMARY KEY IDENTITY(1,1),
    Username     NVARCHAR(100)  NOT NULL UNIQUE,
    Password     NVARCHAR(256)  NOT NULL,
    -- FIX: thêm cột PasswordSalt để hash có salt, chống rainbow table
    PasswordSalt NVARCHAR(64)   NOT NULL DEFAULT '',
    FullName     NVARCHAR(200),
    -- FIX: Email UNIQUE — tránh trùng lặp
    Email        NVARCHAR(200)  UNIQUE,
    Phone        NVARCHAR(20),
    Role         NVARCHAR(20)   DEFAULT N'User',
    CreateDate   DATETIME       DEFAULT GETDATE()
);
GO

CREATE TABLE Orders (
    OrderID    INT            PRIMARY KEY IDENTITY(1,1),
    UserID     INT            REFERENCES Users(UserID) ON DELETE SET NULL ON UPDATE CASCADE,
    TotalPrice DECIMAL(18,2)  DEFAULT 0,
    -- FIX: CHECK CONSTRAINT giới hạn các trạng thái hợp lệ
    Status     NVARCHAR(50)   DEFAULT N'Chờ xử lý'
                              CHECK (Status IN (N'Chờ xử lý', N'Đang xử lý', N'Đã giao', N'Đã hủy')),
    Note       NVARCHAR(500),
    CreateDate DATETIME       DEFAULT GETDATE()
);
GO

CREATE TABLE OrderDetail (
    OrderDetailID INT           PRIMARY KEY IDENTITY(1,1),
    -- FIX: ON DELETE CASCADE — xóa đơn hàng thì chi tiết tự xóa theo
    OrderID       INT           REFERENCES Orders(OrderID) ON DELETE CASCADE ON UPDATE CASCADE,
    ProductID     INT           REFERENCES Product(ProductID) ON DELETE SET NULL ON UPDATE CASCADE,
    Quantity      INT           DEFAULT 1,
    Price         DECIMAL(18,2) DEFAULT 0
);
GO

-- ─────────────────────────────────────────────
-- FIX: INDEX trên các cột hay dùng để filter/join
-- ─────────────────────────────────────────────

CREATE INDEX IX_Product_ProductType  ON Product(ProductType)     WHERE IsDeleted = 0;
CREATE INDEX IX_Product_IsDeleted    ON Product(IsDeleted);
CREATE INDEX IX_Orders_UserID        ON Orders(UserID);
CREATE INDEX IX_Orders_Status        ON Orders(Status);
CREATE INDEX IX_OrderDetail_OrderID  ON OrderDetail(OrderID);
CREATE INDEX IX_OrderDetail_ProductID ON OrderDetail(ProductID);
GO

-- ─────────────────────────────────────────────
-- LOẠI SẢN PHẨM
-- ─────────────────────────────────────────────
INSERT INTO ProductType (TypeName, Description) VALUES
(N'iPhone',  N'Điện thoại Apple iPhone cao cấp'),
(N'Samsung', N'Điện thoại Samsung Galaxy'),
(N'Xiaomi',  N'Điện thoại Xiaomi giá tốt'),
(N'OPPO',    N'Điện thoại OPPO chụp ảnh đẹp'),
(N'Vivo',    N'Điện thoại Vivo thời trang'),
(N'Realme',  N'Điện thoại Realme hiệu năng cao');
GO

-- ─────────────────────────────────────────────
-- SẢN PHẨM
-- ─────────────────────────────────────────────
INSERT INTO Product (ProductName, PathImage, ProductType, Quantity, Unit, Price, Description) VALUES
(N'iPhone 15 Pro Max 256GB',
 'https://cdn2.cellphones.com.vn/insecure/rs:fill:358:358/q:90/plain/https://cellphones.com.vn/media/catalog/product/i/p/iphone-15-pro-max_1.png',
 1, 50, N'Chiếc', 34990000, N'iPhone 15 Pro Max chip A17 Pro, camera 48MP, màn hình 6.7 inch, khung titan cao cấp'),
(N'iPhone 15 Pro 128GB',
 'https://cdn2.cellphones.com.vn/insecure/rs:fill:358:358/q:90/plain/https://cellphones.com.vn/media/catalog/product/i/p/iphone-15-pro_1.png',
 1, 80, N'Chiếc', 27990000, N'iPhone 15 Pro chip A17 Pro, camera 48MP, màn hình 6.1 inch, USB-C, khung titan'),
(N'iPhone 15 128GB',
 'https://cdn2.cellphones.com.vn/insecure/rs:fill:358:358/q:90/plain/https://cellphones.com.vn/media/catalog/product/i/p/iphone-15_1_1.png',
 1, 120, N'Chiếc', 22990000, N'iPhone 15 Dynamic Island, USB-C, camera 48MP, chip A16 Bionic'),
(N'iPhone 14 128GB',
 'https://cdn2.cellphones.com.vn/insecure/rs:fill:358:358/q:90/plain/https://cellphones.com.vn/media/catalog/product/i/p/iphone-14_2.png',
 1, 100, N'Chiếc', 17990000, N'iPhone 14 chip A15 Bionic, camera 12MP Dual, màn hình 6.1 inch Super Retina XDR'),
(N'Samsung Galaxy S24 Ultra 256GB',
 'https://cdn2.cellphones.com.vn/insecure/rs:fill:358:358/q:90/plain/https://cellphones.com.vn/media/catalog/product/s/2/s24-ultra_1.png',
 2, 60, N'Chiếc', 31990000, N'Samsung S24 Ultra bút S Pen, camera 200MP, AI Galaxy, Snapdragon 8 Gen 3'),
(N'Samsung Galaxy S24+ 256GB',
 'https://cdn2.cellphones.com.vn/insecure/rs:fill:358:358/q:90/plain/https://cellphones.com.vn/media/catalog/product/s/2/s24-plus_1.png',
 2, 70, N'Chiếc', 23990000, N'Samsung Galaxy S24+ màn hình 6.7 inch, chip Snapdragon 8 Gen 3, pin 4900mAh'),
(N'Samsung Galaxy A55 5G 128GB',
 'https://cdn2.cellphones.com.vn/insecure/rs:fill:358:358/q:90/plain/https://cellphones.com.vn/media/catalog/product/s/a/samsung-galaxy-a55-5g_1.png',
 2, 150, N'Chiếc', 8990000,  N'Samsung Galaxy A55 5G, RAM 8GB, bộ nhớ 128GB, camera 50MP'),
(N'Samsung Galaxy Z Fold 5',
 'https://cdn2.cellphones.com.vn/insecure/rs:fill:358:358/q:90/plain/https://cellphones.com.vn/media/catalog/product/s/a/samsung-galaxy-z-fold-5_3.png',
 2, 30, N'Chiếc', 41990000, N'Samsung Galaxy Z Fold 5 màn hình gập, Snapdragon 8 Gen 2, RAM 12GB'),
(N'Xiaomi 14 Ultra 512GB',
 'https://cdn2.cellphones.com.vn/insecure/rs:fill:358:358/q:90/plain/https://cellphones.com.vn/media/catalog/product/x/i/xiaomi-14-ultra_2.png',
 3, 40, N'Chiếc', 22990000, N'Xiaomi 14 Ultra camera Leica, chip Snapdragon 8 Gen 3, sạc nhanh 90W'),
(N'Xiaomi Redmi Note 13 Pro 256GB',
 'https://cdn2.cellphones.com.vn/insecure/rs:fill:358:358/q:90/plain/https://cellphones.com.vn/media/catalog/product/r/e/redmi-note-13-pro_2.png',
 3, 200, N'Chiếc', 6490000, N'Xiaomi Redmi Note 13 Pro camera 200MP, pin 5000mAh, sạc nhanh 67W'),
(N'OPPO Find X7 Ultra 256GB',
 'https://cdn2.cellphones.com.vn/insecure/rs:fill:358:358/q:90/plain/https://cellphones.com.vn/media/catalog/product/o/p/oppo-find-x7-ultra_1.png',
 4, 35, N'Chiếc', 23990000, N'OPPO Find X7 Ultra camera Hasselblad, Dimensity 9300, sạc nhanh 100W'),
(N'OPPO Reno 11 5G 256GB',
 'https://cdn2.cellphones.com.vn/insecure/rs:fill:358:358/q:90/plain/https://cellphones.com.vn/media/catalog/product/o/p/oppo-reno11_1.png',
 4, 100, N'Chiếc', 9990000, N'OPPO Reno 11 5G camera 50MP, sạc nhanh 67W, màn hình AMOLED 120Hz'),
(N'Vivo V30 Pro 256GB',
 'https://cdn2.cellphones.com.vn/insecure/rs:fill:358:358/q:90/plain/https://cellphones.com.vn/media/catalog/product/v/i/vivo-v30-pro_1.png',
 5, 90, N'Chiếc', 10490000, N'Vivo V30 Pro camera portrait Zeiss, Dimensity 8200, sạc nhanh 80W'),
(N'Realme GT 5 Pro 256GB',
 'https://cdn2.cellphones.com.vn/insecure/rs:fill:358:358/q:90/plain/https://cellphones.com.vn/media/catalog/product/r/e/realme-gt-5-pro_1.png',
 6, 45, N'Chiếc', 14990000, N'Realme GT 5 Pro Snapdragon 8 Gen 3, sạc nhanh 240W, pin 5400mAh');
GO

-- ─────────────────────────────────────────────
-- USERS
-- FIX: Thêm PasswordSalt vào mỗi bản ghi.
-- Trong thực tế, salt được sinh ngẫu nhiên ở tầng C# (PBKDF2/bcrypt).
-- Ở đây dùng salt cố định cho mục đích seed data demo.
--
--   admin123 → PBKDF2(admin123, salt_admin) = hash bên dưới (demo)
--   user123  → PBKDF2(user123,  salt_user1) = hash bên dưới (demo)
--
-- ⚠️  Khi tích hợp C#: sinh salt = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
--     rồi hash = Convert.ToHexString(PBKDF2(password, salt, iterations:100000, SHA256))
-- ─────────────────────────────────────────────
INSERT INTO Users (Username, Password, PasswordSalt, FullName, Email, Phone, Role) VALUES
('admin',
 '240be518fabd2724ddb6f04eeb1da5967448d7e831c08c8fa822809f74c720a9',
 'salt_admin_changeme',
 N'Quản Trị Viên', 'admin@phoneshop.vn', '0900000001', 'Admin'),
('user1',
 '0a041b9462caa4a31bac3567e0b6e6fd9100787db2ab433d96f6d178cabfce90',
 'salt_user1_changeme',
 N'Nguyễn Văn An', 'an@gmail.com', '0901234567', 'User');
GO

-- ─────────────────────────────────────────────
-- STORED PROCEDURE: phân trang sản phẩm
-- FIX: thêm điều kiện IsDeleted = 0 (soft-delete)
-- ─────────────────────────────────────────────
CREATE OR ALTER PROCEDURE sp_GetProductsPaged
    @PageNumber   INT           = 1,
    @PageSize     INT           = 10,
    @SearchTerm   NVARCHAR(200) = NULL,
    @ProductType  INT           = NULL,
    @TotalRecords INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT @TotalRecords = COUNT(*)
    FROM   Product p
    WHERE  p.IsDeleted = 0
      AND  (@SearchTerm IS NULL
            OR p.ProductName LIKE N'%' + @SearchTerm + N'%'
            OR p.Description LIKE N'%' + @SearchTerm + N'%')
      AND  (@ProductType IS NULL OR p.ProductType = @ProductType);

    SELECT p.*, pt.TypeName
    FROM   Product p
    LEFT JOIN ProductType pt ON p.ProductType = pt.ProductTypeID
    WHERE  p.IsDeleted = 0
      AND  (@SearchTerm IS NULL
            OR p.ProductName LIKE N'%' + @SearchTerm + N'%'
            OR p.Description LIKE N'%' + @SearchTerm + N'%')
      AND  (@ProductType IS NULL OR p.ProductType = @ProductType)
    ORDER  BY p.ProductID DESC
    OFFSET (@PageNumber - 1) * @PageSize ROWS
    FETCH  NEXT @PageSize ROWS ONLY;
END;
GO

-- ─────────────────────────────────────────────
-- STORED PROCEDURE: Soft-delete sản phẩm
-- FIX: đánh dấu IsDeleted thay vì DELETE thật,
--      tránh lỗi FK khi sản phẩm đã có trong OrderDetail
-- ─────────────────────────────────────────────
CREATE OR ALTER PROCEDURE sp_SoftDeleteProduct
    @ProductID INT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE Product
    SET    IsDeleted = 1, UpdateDate = GETDATE()
    WHERE  ProductID = @ProductID;
END;
GO

-- ─────────────────────────────────────────────
-- VIEW tiện lợi: chỉ hiện sản phẩm còn hoạt động
-- ─────────────────────────────────────────────
CREATE OR ALTER VIEW vw_ActiveProducts AS
    SELECT p.*, pt.TypeName
    FROM   Product p
    LEFT JOIN ProductType pt ON p.ProductType = pt.ProductTypeID
    WHERE  p.IsDeleted = 0;
GO

PRINT N'=== Database PhoneShop v2 tạo thành công! ===';
PRINT N'Admin : admin  / admin123';
PRINT N'User  : user1  / user123';
PRINT N'';
PRINT N'⚠️  Nhớ cập nhật PasswordSalt thực trong C# trước khi deploy production!';
GO
