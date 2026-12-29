-- The tables Nibble keeps in its data file. This script is built into the app,
-- which runs it when it starts using the file. It only adds what is missing.

CREATE TABLE IF NOT EXISTS Users
(
    UserId       INTEGER PRIMARY KEY AUTOINCREMENT,
    Username     TEXT NOT NULL UNIQUE COLLATE NOCASE,
    PasswordHash BLOB NULL, -- Never the password itself.
    PasswordSalt BLOB NULL,
    FailedLogins INTEGER NOT NULL DEFAULT 0,
    LockedUntil  TEXT NULL, -- In UTC. Set after too many wrong passwords.
    MainCurrency TEXT NOT NULL DEFAULT 'USD' -- What this person sees totals in.
);

CREATE TABLE IF NOT EXISTS Categories
(
    CategoryId INTEGER PRIMARY KEY AUTOINCREMENT,
    Name       TEXT NOT NULL UNIQUE COLLATE NOCASE
);

CREATE TABLE IF NOT EXISTS Subscriptions
(
    SubscriptionId  INTEGER PRIMARY KEY AUTOINCREMENT,
    UserId          INTEGER NOT NULL REFERENCES Users (UserId),
    CategoryId      INTEGER NOT NULL REFERENCES Categories (CategoryId),
    Name            TEXT NOT NULL,
    PriceCents      INTEGER NOT NULL, -- Hundredths: 1299 is $12.99.
    Currency        TEXT NOT NULL DEFAULT 'USD',
    CycleMonths     INTEGER NOT NULL, -- 1 is monthly, 12 is yearly.
    FirstChargeDate TEXT NOT NULL,    -- Like 2027-01-31.
    WarnDays        INTEGER NOT NULL,
    PaidWith        TEXT NULL,        -- Empty until someone picks one.
    CancelledOn     TEXT NULL,        -- Empty while the subscription is active.
    RequestKey      TEXT NOT NULL UNIQUE -- Stops the same form from being saved twice.
);

-- The last exchange rates Nibble downloaded.
CREATE TABLE IF NOT EXISTS ExchangeRates
(
    Currency  TEXT PRIMARY KEY,
    PerEuro   TEXT NOT NULL, -- How much one euro buys. Text keeps every digit exact.
    FetchedAt TEXT NOT NULL  -- In UTC.
);

-- Nibble has no screen for adding categories, so it needs some to start with.
INSERT INTO Categories (Name)
SELECT 'Entertainment' WHERE NOT EXISTS (SELECT 1 FROM Categories)
UNION ALL
SELECT 'Tools' WHERE NOT EXISTS (SELECT 1 FROM Categories);
