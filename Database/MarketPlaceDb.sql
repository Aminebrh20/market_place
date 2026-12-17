/* =====================================================================
   MarketPlace - script de création de la base SQL Server
   Exécuter dans SSMS (ou sqlcmd) : crée la base, les tables et les
   catégories de départ. Le script peut être relancé sans erreur.
   Avec sqlcmd : sqlcmd -S .\SQLEXPRESS -E -b -I -f 65001 -i Database\MarketPlaceDb.sql
   ===================================================================== */
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO
IF DB_ID(N'MarketPlaceDb') IS NULL
    CREATE DATABASE MarketPlaceDb;
GO
USE MarketPlaceDb;
GO
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

/* ---------- Utilisateurs ---------- */
IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
CREATE TABLE dbo.Users (
    Id           INT IDENTITY(1,1) CONSTRAINT PK_Users PRIMARY KEY,
    UserName     NVARCHAR(50)  NOT NULL CONSTRAINT UQ_Users_UserName UNIQUE,
    Email        NVARCHAR(150) NOT NULL CONSTRAINT UQ_Users_Email UNIQUE,
    PasswordHash NVARCHAR(200) NOT NULL,          -- PBKDF2 (sel + hash), jamais en clair
    FullName     NVARCHAR(100) NULL,
    Phone        NVARCHAR(30)  NULL,
    City         NVARCHAR(80)  NULL,
    CreatedAt    DATETIME2     NOT NULL CONSTRAINT DF_Users_CreatedAt DEFAULT SYSDATETIME()
);
GO

/* ---------- Catégories ---------- */
IF OBJECT_ID(N'dbo.Categories', N'U') IS NULL
CREATE TABLE dbo.Categories (
    Id   INT IDENTITY(1,1) CONSTRAINT PK_Categories PRIMARY KEY,
    Name NVARCHAR(80) NOT NULL CONSTRAINT UQ_Categories_Name UNIQUE
);
GO

/* ---------- Annonces ---------- */
IF OBJECT_ID(N'dbo.Listings', N'U') IS NULL
CREATE TABLE dbo.Listings (
    Id          INT IDENTITY(1,1) CONSTRAINT PK_Listings PRIMARY KEY,
    SellerId    INT            NOT NULL CONSTRAINT FK_Listings_Users REFERENCES dbo.Users(Id),
    CategoryId  INT            NOT NULL CONSTRAINT FK_Listings_Categories REFERENCES dbo.Categories(Id),
    Title       NVARCHAR(120)  NOT NULL,
    Description NVARCHAR(MAX)  NULL,
    Price       DECIMAL(12,2)  NOT NULL CONSTRAINT CK_Listings_Price CHECK (Price >= 0),
    Quantity    INT            NOT NULL CONSTRAINT DF_Listings_Quantity DEFAULT 1
                                        CONSTRAINT CK_Listings_Quantity CHECK (Quantity >= 0),
    Condition   NVARCHAR(20)   NOT NULL CONSTRAINT DF_Listings_Condition DEFAULT N'Occasion', -- Neuf / Comme neuf / Occasion
    City        NVARCHAR(80)   NULL,
    Image       VARBINARY(MAX) NULL,
    Status      NVARCHAR(20)   NOT NULL CONSTRAINT DF_Listings_Status DEFAULT N'Active',     -- Active / Vendue / Retirée
    CreatedAt   DATETIME2      NOT NULL CONSTRAINT DF_Listings_CreatedAt DEFAULT SYSDATETIME()
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Listings_Status_Category')
    CREATE INDEX IX_Listings_Status_Category ON dbo.Listings(Status, CategoryId, Price);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Listings_Seller')
    CREATE INDEX IX_Listings_Seller ON dbo.Listings(SellerId);
GO

/* ---------- Commandes ---------- */
IF OBJECT_ID(N'dbo.Orders', N'U') IS NULL
CREATE TABLE dbo.Orders (
    Id         INT IDENTITY(1,1) CONSTRAINT PK_Orders PRIMARY KEY,
    BuyerId    INT           NOT NULL CONSTRAINT FK_Orders_Users REFERENCES dbo.Users(Id),
    ListingId  INT           NOT NULL CONSTRAINT FK_Orders_Listings REFERENCES dbo.Listings(Id),
    Quantity   INT           NOT NULL CONSTRAINT CK_Orders_Quantity CHECK (Quantity > 0),
    UnitPrice  DECIMAL(12,2) NOT NULL,
    Total      AS (Quantity * UnitPrice) PERSISTED,
    Address    NVARCHAR(250) NULL,
    Status     NVARCHAR(20)  NOT NULL CONSTRAINT DF_Orders_Status DEFAULT N'En attente', -- En attente / Expédiée / Livrée / Annulée
    CreatedAt  DATETIME2     NOT NULL CONSTRAINT DF_Orders_CreatedAt DEFAULT SYSDATETIME()
);
GO

/* ---------- Messages entre acheteurs et vendeurs ---------- */
IF OBJECT_ID(N'dbo.Messages', N'U') IS NULL
CREATE TABLE dbo.Messages (
    Id         INT IDENTITY(1,1) CONSTRAINT PK_Messages PRIMARY KEY,
    ListingId  INT            NOT NULL CONSTRAINT FK_Messages_Listings REFERENCES dbo.Listings(Id),
    SenderId   INT            NOT NULL CONSTRAINT FK_Messages_Sender REFERENCES dbo.Users(Id),
    ReceiverId INT            NOT NULL CONSTRAINT FK_Messages_Receiver REFERENCES dbo.Users(Id),
    Body       NVARCHAR(1000) NOT NULL,
    IsRead     BIT            NOT NULL CONSTRAINT DF_Messages_IsRead DEFAULT 0,
    SentAt     DATETIME2      NOT NULL CONSTRAINT DF_Messages_SentAt DEFAULT SYSDATETIME()
);
GO

/* ---------- Catégories de départ ---------- */
MERGE dbo.Categories AS t
USING (VALUES (N'Électronique'), (N'Informatique'), (N'Téléphones'), (N'Vêtements'),
              (N'Maison & Jardin'), (N'Véhicules'), (N'Livres'), (N'Sport & Loisirs'),
              (N'Jeux & Jouets'), (N'Autres')) AS s(Name)
ON t.Name = s.Name
WHEN NOT MATCHED THEN INSERT (Name) VALUES (s.Name);
GO
