-- Inicializační SQL skript pro MS SQL Server (DB_RezervaceMistnosti)
-- Poznámka: Aplikace při prvním spuštění provádí vytvoření databáze a seed automaticky přes DatabaseInitializer.

IF DB_ID(N'DB_RezervaceMistnosti') IS NULL
BEGIN
    CREATE DATABASE [DB_RezervaceMistnosti];
END
GO

USE [DB_RezervaceMistnosti];
GO

IF OBJECT_ID('dbo.Budova', 'U') IS NULL
CREATE TABLE dbo.Budova (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Nazev NVARCHAR(100) NOT NULL,
    Adresa NVARCHAR(150) NOT NULL,
    Mesto NVARCHAR(80) NOT NULL
);

IF OBJECT_ID('dbo.Mistnost', 'U') IS NULL
CREATE TABLE dbo.Mistnost (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    BudovaId INT NOT NULL FOREIGN KEY REFERENCES dbo.Budova(Id),
    KodMistnosti NVARCHAR(30) NOT NULL,
    Nazev NVARCHAR(100) NOT NULL,
    Patro NVARCHAR(30) NULL,
    Kapacita INT NOT NULL,
    StavMistnosti NVARCHAR(30) NOT NULL DEFAULT 'VOLNA',
    StavPripravy NVARCHAR(30) NOT NULL DEFAULT 'PRIPRAVENA',
    PosledniUklidCas DATETIME2 NULL,
    OdstavkaOd DATETIME2 NULL,
    OdstavkaDo DATETIME2 NULL,
    DuvodOdstavky NVARCHAR(200) NULL,
    Vybaveni NVARCHAR(200) NULL,
    Delka INT NOT NULL,
    Sirka INT NOT NULL
);

IF OBJECT_ID('dbo.Uzivatel', 'U') IS NULL
CREATE TABLE dbo.Uzivatel (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    Typ NVARCHAR(5) NOT NULL,
    Jmeno NVARCHAR(100) NOT NULL,
    Email NVARCHAR(100) NOT NULL,
    Username NVARCHAR(60) NOT NULL UNIQUE,
    PasswordHash NVARCHAR(100) NOT NULL,
    PasswordSalt NVARCHAR(100) NOT NULL,
    Role NVARCHAR(40) NOT NULL,
    Oddeleni NVARCHAR(80) NULL,
    PridelenaBudova NVARCHAR(80) NULL,
    UrovenPristupu INT NULL
);

IF OBJECT_ID('dbo.Rezervace', 'U') IS NULL
CREATE TABLE dbo.Rezervace (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    CisloRezervace NVARCHAR(40) NOT NULL,
    UzivatelId INT NOT NULL FOREIGN KEY REFERENCES dbo.Uzivatel(Id),
    MistnostId INT NOT NULL FOREIGN KEY REFERENCES dbo.Mistnost(Id),
    CasOd DATETIME2 NOT NULL,
    CasDo DATETIME2 NOT NULL,
    PocetOsob INT NOT NULL,
    UcelSchuzky NVARCHAR(120) NOT NULL,
    Stav NVARCHAR(30) NOT NULL,
    JeVip BIT NOT NULL DEFAULT 0,
    PrioritniToken NVARCHAR(80) NULL
);

IF OBJECT_ID('dbo.PolozkaSluzby', 'U') IS NULL
CREATE TABLE dbo.PolozkaSluzby (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    RezervaceId INT NOT NULL FOREIGN KEY REFERENCES dbo.Rezervace(Id),
    KatalogSluzebId INT NOT NULL,
    NazevSluzby NVARCHAR(120) NOT NULL,
    PocetKusu INT NOT NULL,
    JednotkovaCena DECIMAL(10,2) NOT NULL,
    CelkovaCena DECIMAL(10,2) NOT NULL,
    StavSchvaleni NVARCHAR(30) NOT NULL,
    PoznamkaOrganizatora NVARCHAR(200) NULL,
    KomentarRecepce NVARCHAR(200) NULL
);

IF OBJECT_ID('dbo.DenikUdrzby', 'U') IS NULL
CREATE TABLE dbo.DenikUdrzby (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    MistnostId INT NOT NULL FOREIGN KEY REFERENCES dbo.Mistnost(Id),
    PracovnikId INT NOT NULL FOREIGN KEY REFERENCES dbo.Uzivatel(Id),
    TypUkonu NVARCHAR(40) NOT NULL,
    CasDokonceni DATETIME2 NOT NULL,
    StavUkonu NVARCHAR(40) NOT NULL,
    Poznamka NVARCHAR(250) NULL
);

IF OBJECT_ID('dbo.TechnickaZavada', 'U') IS NULL
CREATE TABLE dbo.TechnickaZavada (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    MistnostId INT NOT NULL FOREIGN KEY REFERENCES dbo.Mistnost(Id),
    Kategorie NVARCHAR(60) NOT NULL,
    Popis NVARCHAR(250) NOT NULL,
    OmezujeProvoz BIT NOT NULL DEFAULT 0,
    StavZavady NVARCHAR(30) NOT NULL,
    CasNahlaseni DATETIME2 NOT NULL
);

IF OBJECT_ID('dbo.AuditLog', 'U') IS NULL
CREATE TABLE dbo.AuditLog (
    Id INT IDENTITY(1,1) PRIMARY KEY,
    RezervaceId INT NULL,
    UzivatelId INT NULL,
    CasZaznamu DATETIME2 NOT NULL,
    Akce NVARCHAR(60) NOT NULL,
    Popis NVARCHAR(300) NOT NULL
);
GO
