CREATE DATABASE ShopLocalDb;
GO

USE ShopLocalDb;
GO

CREATE TABLE Users (
    UserNum INT IDENTITY(1,1) NOT NULL,
    Id AS ('TK' + RIGHT('000' + CAST(UserNum AS VARCHAR(10)), 3)) PERSISTED PRIMARY KEY,
    Username NVARCHAR(50) NOT NULL UNIQUE,
    PasswordHash NVARCHAR(255) NOT NULL,
    Role NVARCHAR(50) NOT NULL
);
GO

CREATE TABLE Products (
    ProductNum INT IDENTITY(1,1) NOT NULL,
    Id AS ('HH' + RIGHT('000' + CAST(ProductNum AS VARCHAR(10)), 3)) PERSISTED PRIMARY KEY,
    ProductName NVARCHAR(50) NOT NULL,
    Category NVARCHAR(50) NOT NULL,
    ImportPrice INT NOT NULL,
    Price INT NOT NULL,
    Stock INT NOT NULL,
);
GO

CREATE TABLE Orders (
    OrderNum INT IDENTITY(1,1) NOT NULL,
    Id AS ('DH' + RIGHT('000' + CAST(OrderNum AS VARCHAR(10)), 3)) PERSISTED PRIMARY KEY,
    CustomerName NVARCHAR(150) NOT NULL,
    PurchaseDate DATETIME2(0) NOT NULL DEFAULT SYSDATETIME(),
    TotalPrice INT NOT NULL,
    Status INT NOT NULL,

    CONSTRAINT CK_Orders_TotalPrice_NonNegative CHECK (TotalPrice >= 0),
    CONSTRAINT CK_Orders_Status_Valid CHECK (Status IN (1, 2, 3))
);
GO

CREATE INDEX IX_Orders_PurchaseDate_Status
ON Orders (PurchaseDate DESC, Status);
GO

CREATE TABLE OrderDetails (
    OrderId VARCHAR(5) NOT NULL,
    ProductId VARCHAR(5) NOT NULL,
    Quantity INT NOT NULL CHECK (Quantity > 0),

    CONSTRAINT PK_OrderDetails PRIMARY KEY (OrderId, ProductId),
    CONSTRAINT FK_OrderDetails_Orders FOREIGN KEY (OrderId)
        REFERENCES Orders(Id) ON DELETE CASCADE,
    CONSTRAINT FK_OrderDetails_Products FOREIGN KEY (ProductId)
        REFERENCES Products(Id)
);
GO

INSERT INTO Products (ProductName, Category, ImportPrice, Price, Stock)
VALUES
    (N'Áo thun basic', N'Thời trang', 110000, 189000, 42),
    (N'Quần jeans slim', N'Thời trang', 210000, 349000, 8),
    (N'Bình nước thể thao', N'Phụ kiện', 75000, 129000, 0),
    (N'Túi tote canvas', N'Phụ kiện', 90000, 159000, 16),
    (N'Sổ tay da', N'Văn phòng phẩm', 55000, 99000, 7),
    (N'Bút gel đen', N'Văn phòng phẩm', 12000, 25000, 85),
    (N'Mũ lưỡi trai', N'Thời trang', 85000, 149000, 24),
    (N'Ví da mini', N'Phụ kiện', 125000, 219000, 5);
GO

INSERT INTO Orders (CustomerName, PurchaseDate, TotalPrice, Status)
VALUES
    (N'Nguyễn Minh Anh', '2026-12-07 17:30:00', 350000, 2),
    (N'Trần Hoàng Nam', '2026-12-07 19:20:00', 1280000, 1),
    (N'Lê Thu Thảo', '2026-12-07 20:10:00', 490000, 3),
    (N'Phạm Quốc Bảo', '2026-12-06 18:15:00', 820000, 1),
    (N'Võ Khánh Linh', '2026-12-06 14:40:00', 275000, 2),
    (N'Đặng Gia Huy', '2026-12-05 10:00:00', 1540000, 1),
    (N'Bùi Ngọc Mai', '2026-12-04 16:25:00', 610000, 3),
    (N'Ngô Đức Thắng', '2026-12-02 09:45:00', 940000, 1),
    (N'Đỗ Phương Vy', '2026-11-30 15:10:00', 430000, 2),
    (N'Hoàng Tuấn Kiệt', '2026-11-23 11:20:00', 2150000, 1),
    (N'Phan Mỹ Duyên', '2026-11-17 17:05:00', 760000, 3),
    (N'Trịnh Văn Long', '2026-12-01 08:00:00', 1120000, 1),
    (N'Lý Hải Đăng', '2026-01-15 10:30:00', 1890000, 1),
    (N'Huỳnh Thanh Trúc', '2025-12-07 13:50:00', 530000, 1);
GO
