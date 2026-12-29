-- Builds the Nibble database. Open this file in SQL Server Management Studio and press Execute.
-- It is safe to run again: it adds what is missing and keeps the data that is already there.
-- Nibble connects to .\SQLEXPRESS. If your server has another name, set the NIBBLE_SERVER environment variable to it.

IF DB_ID('Nibble') IS NULL
    CREATE DATABASE Nibble;
GO

USE Nibble;
GO

IF OBJECT_ID('Users') IS NULL
    CREATE TABLE Users
    (
        UserId       INT IDENTITY PRIMARY KEY,
        Username     NVARCHAR(50) NOT NULL UNIQUE,
        PasswordHash VARBINARY(32) NULL, -- Never the password itself.
        PasswordSalt VARBINARY(16) NULL
    );

IF OBJECT_ID('Categories') IS NULL
    CREATE TABLE Categories
    (
        CategoryId INT IDENTITY PRIMARY KEY,
        Name       NVARCHAR(50) NOT NULL UNIQUE
    );

IF OBJECT_ID('Subscriptions') IS NULL
    CREATE TABLE Subscriptions
    (
        SubscriptionId  INT IDENTITY PRIMARY KEY,
        UserId          INT NOT NULL REFERENCES Users (UserId),
        CategoryId      INT NOT NULL REFERENCES Categories (CategoryId),
        Name            NVARCHAR(100) NOT NULL,
        PriceCents      INT NOT NULL,  -- Hundredths: 1299 is $12.99.
        CycleMonths     INT NOT NULL,  -- 1 is monthly, 12 is yearly.
        FirstChargeDate DATE NOT NULL,
        WarnDays        INT NOT NULL,
        CancelledOn     DATE NULL      -- Empty while the subscription is active.
    );

-- Counts wrong passwords, and locks the account for a while after too many.
IF COL_LENGTH('Users', 'FailedLogins') IS NULL
    ALTER TABLE Users
    ADD FailedLogins INT NOT NULL DEFAULT 0,
        LockedUntil DATETIME2 NULL;

-- Stops the same form from being saved twice.
IF COL_LENGTH('Subscriptions', 'RequestKey') IS NULL
    ALTER TABLE Subscriptions
    ADD RequestKey UNIQUEIDENTIFIER NOT NULL
        CONSTRAINT DF_Subscriptions_RequestKey DEFAULT NEWID()
        CONSTRAINT UQ_Subscriptions_RequestKey UNIQUE;
GO

-- What each price is in, and how it is paid. PaidWith is empty until someone picks one.
IF COL_LENGTH('Subscriptions', 'Currency') IS NULL
    ALTER TABLE Subscriptions
    ADD Currency CHAR(3) NOT NULL DEFAULT 'USD',
        PaidWith NVARCHAR(20) NULL;

-- The currency each person sees totals in.
IF COL_LENGTH('Users', 'MainCurrency') IS NULL
    ALTER TABLE Users
    ADD MainCurrency CHAR(3) NOT NULL DEFAULT 'USD';

-- The last exchange rates Nibble downloaded.
IF OBJECT_ID('ExchangeRates') IS NULL
    CREATE TABLE ExchangeRates
    (
        Currency  CHAR(3) PRIMARY KEY,
        PerEuro   DECIMAL(18, 8) NOT NULL, -- How much one euro buys.
        FetchedAt DATETIME2 NOT NULL       -- In UTC.
    );
GO

-- Nibble has no screen for adding categories, so it needs some to start with.
IF NOT EXISTS (SELECT 1 FROM Categories)
    INSERT INTO Categories (Name)
    VALUES (N'Entertainment'), (N'Tools');
GO
