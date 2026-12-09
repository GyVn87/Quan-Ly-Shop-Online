USE ShopLocalDb;
GO
IF COL_LENGTH('dbo.Products', 'ProductImage') IS NULL
    ALTER TABLE dbo.Products ADD ProductImage NVARCHAR(2000) NULL;
GO
