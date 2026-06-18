-- Currency Exchange Office System
-- Course: Network Application Development
-- This SQL script documents the database structure used by the application.
-- The running application stores the same tables in a local file-backed database.

CREATE TABLE Users
(
    UserId INT NOT NULL PRIMARY KEY,
    UserName NVARCHAR(50) NOT NULL UNIQUE,
    CreatedAt DATETIME2 NOT NULL
);

CREATE TABLE Balances
(
    UserId INT NOT NULL,
    CurrencyCode NVARCHAR(3) NOT NULL,
    Amount DECIMAL(18, 4) NOT NULL,
    CONSTRAINT PK_Balances PRIMARY KEY (UserId, CurrencyCode)
);

CREATE TABLE Transactions
(
    TransactionId INT NOT NULL PRIMARY KEY,
    UserId INT NOT NULL,
    Type NVARCHAR(20) NOT NULL,
    CurrencyCode NVARCHAR(3) NOT NULL,
    Amount DECIMAL(18, 4) NOT NULL,
    Rate DECIMAL(18, 6) NOT NULL,
    TotalPln DECIMAL(18, 4) NOT NULL,
    CreatedAt DATETIME2 NOT NULL
);

