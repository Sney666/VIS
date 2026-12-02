using Microsoft.Data.SqlClient;
using RezervaceBL.Patterns;
using RezervaceBL.Security;

namespace RezervaceDAL.Sql;

/// <summary>
/// Zajistí vytvoření databáze DB_RezervaceMistnosti na MS SQL LocalDB, tabulek a výchozích testovacích dat.
/// </summary>
public static class DatabaseInitializer
{
    public static void EnsureCreatedAndSeeded(string connectionString)
    {
        var builder = new SqlConnectionStringBuilder(connectionString);
        string dbName = builder.InitialCatalog;
        if (string.IsNullOrWhiteSpace(dbName))
            dbName = "DB_RezervaceMistnosti";

        // 1) Vytvoření databáze přes master, pokud ještě neexistuje
        var masterBuilder = new SqlConnectionStringBuilder(connectionString)
        {
            InitialCatalog = "master"
        };

        using (var masterConn = new SqlConnection(masterBuilder.ConnectionString))
        {
            masterConn.Open();
            using var cmd = masterConn.CreateCommand();
            cmd.CommandText = $@"
                IF DB_ID(N'{dbName}') IS NULL
                BEGIN
                    CREATE DATABASE [{dbName}];
                END";
            cmd.ExecuteNonQuery();
        }

        // 2) Vytvoření tabulek v DB_RezervaceMistnosti
        using var conn = new SqlConnection(connectionString);
        conn.Open();

        const string createTablesSql = @"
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

            IF OBJECT_ID('dbo.AuditLog', 'U') IS NULL
            CREATE TABLE dbo.AuditLog (
                Id INT IDENTITY(1,1) PRIMARY KEY,
                RezervaceId INT NULL,
                UzivatelId INT NULL,
                CasZaznamu DATETIME2 NOT NULL,
                Akce NVARCHAR(60) NOT NULL,
                Popis NVARCHAR(300) NOT NULL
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

            -- Doplnění sloupců do již existujících tabulek při aktualizaci schématu
            IF COL_LENGTH('dbo.Mistnost', 'StavPripravy') IS NULL
                ALTER TABLE dbo.Mistnost ADD StavPripravy NVARCHAR(30) NOT NULL DEFAULT 'PRIPRAVENA';
            IF COL_LENGTH('dbo.Mistnost', 'PosledniUklidCas') IS NULL
                ALTER TABLE dbo.Mistnost ADD PosledniUklidCas DATETIME2 NULL;
            IF COL_LENGTH('dbo.Mistnost', 'OdstavkaOd') IS NULL
                ALTER TABLE dbo.Mistnost ADD OdstavkaOd DATETIME2 NULL;
            IF COL_LENGTH('dbo.Mistnost', 'OdstavkaDo') IS NULL
                ALTER TABLE dbo.Mistnost ADD OdstavkaDo DATETIME2 NULL;
            IF COL_LENGTH('dbo.Mistnost', 'DuvodOdstavky') IS NULL
                ALTER TABLE dbo.Mistnost ADD DuvodOdstavky NVARCHAR(200) NULL;
            IF COL_LENGTH('dbo.Rezervace', 'JeVip') IS NULL
                ALTER TABLE dbo.Rezervace ADD JeVip BIT NOT NULL DEFAULT 0;";

        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = createTablesSql;
            cmd.ExecuteNonQuery();
        }

        // 3) Seed dat, pokud je tabulka Budova prázdná
        using var checkCmd = conn.CreateCommand();
        checkCmd.CommandText = "SELECT COUNT(*) FROM dbo.Budova";
        int budovaCount = Convert.ToInt32(checkCmd.ExecuteScalar());
        if (budovaCount > 0)
        {
            // Sjednocení jmen/názvů i v již existující databázi + doplnění účtu úklidu
            using var syncCmd = conn.CreateCommand();
            syncCmd.CommandText = @"
                UPDATE dbo.Uzivatel SET Jmeno = N'Ing. Jana Nováková', Email = N'jana.novakova@firma.cz' WHERE Username = N'jana';
                UPDATE dbo.Rezervace SET UcelSchuzky = N'Porada týmu architektury' WHERE CisloRezervace = N'REZ-2026-0999';
                UPDATE dbo.PolozkaSluzby SET NazevSluzby = N'Občerstvení (káva, voda, chlebíčky)' WHERE KatalogSluzebId = 1;
                UPDATE dbo.PolozkaSluzby SET NazevSluzby = N'Webkamera s mikrofonem' WHERE KatalogSluzebId = 2;
                UPDATE dbo.PolozkaSluzby SET NazevSluzby = N'Tabule na stojanu + fixy' WHERE KatalogSluzebId = 3;";
            syncCmd.ExecuteNonQuery();

            EnsureUklidUserAndVipSeed(conn);
            SyncAuditLoggerCounter(conn);
            return;
        }

        SeedInitialData(conn);
        SyncAuditLoggerCounter(conn);
    }

    private static void SyncAuditLoggerCounter(SqlConnection conn)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT CisloRezervace FROM dbo.Rezervace";
        int maxNumber = 1000;

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            string code = reader.GetString(0);
            int lastDash = code.LastIndexOf('-');
            if (lastDash >= 0 && int.TryParse(code[(lastDash + 1)..], out int num) && num > maxNumber)
            {
                maxNumber = num;
            }
        }

        AuditLogger.GetInstance().InitializeLastNumber(maxNumber);
    }

    private static void SeedInitialData(SqlConnection conn)
    {
        using var tx = conn.BeginTransaction();

        // Budovy
        Exec(conn, tx, @"
            INSERT INTO dbo.Budova (Nazev, Adresa, Mesto) VALUES
            (N'Budova A – Ostrava', N'17. listopadu 2172/15', N'Ostrava'),
            (N'Budova B – Praha', N'Pankrácká 12', N'Praha');");

        // Místnosti (včetně A-204 a A-310 ze skic UI v Artefaktu 4)
        Exec(conn, tx, @"
            INSERT INTO dbo.Mistnost (BudovaId, KodMistnosti, Nazev, Patro, Kapacita, StavMistnosti, Vybaveni, Delka, Sirka) VALUES
            (1, N'A-204', N'Zasedací místnost Alfa', N'2. patro', 10, N'VOLNA', N'Projektor, TV, Tabule', 7, 4),
            (1, N'A-310', N'Velká zasedačka Beta', N'3. patro', 16, N'VOLNA', N'Videokonference, TV, Ozvučení', 7, 6),
            (1, N'A-102', N'Školicí místnost Gama', N'1. patro', 24, N'VOLNA', N'Dataprojektor, Flipchart, Klimatizace', 8, 6),
            (2, N'B-201', N'Jednací sál Delta', N'2. patro', 12, N'VOLNA', N'TV 75"", Videokonference', 6, 5),
            (2, N'B-305', N'Konferenční sál Omega', N'3. patro', 30, N'VOLNA', N'4K projektor, Mikrofony', 10, 7);");

        // Uživatelé s hashovanými hesly (SHA-1 + unikátní kryptografická sůl)
        InsertUser(conn, tx, "B", "Ing. Jana Nováková", "jana.novakova@firma.cz", "jana", "heslo123", "BeznyUzivatel", "Architektura", null, null);
        InsertUser(conn, tx, "B", "Bc. Karel Dvořák", "karel.dvorak@firma.cz", "karel", "heslo123", "BeznyUzivatel", "IT Vývoj", null, null);
        InsertUser(conn, tx, "R", "Renata Dvořáková", "recepce@firma.cz", "recepce", "recepce123", "PracovnikRecepce", "Recepce", "Budova A – Ostrava", 2);
        InsertUser(conn, tx, "U", "Petra Černá", "uklid@firma.cz", "uklid", "uklid123", "PracovnikUdrzby", "Ranní směna", null, null);

        // Ukázková rezervace s čekajícími doplňkovými službami
        var zitra = DateTime.Today.AddDays(1);
        using (var cmd = conn.CreateCommand())
        {
            cmd.Transaction = tx;
            cmd.CommandText = @"
                INSERT INTO dbo.Rezervace (CisloRezervace, UzivatelId, MistnostId, CasOd, CasDo, PocetOsob, UcelSchuzky, Stav)
                VALUES (N'REZ-2026-0999', 1, 1, @od, @do, 8, N'Porada týmu architektury', N'POTVRZENA');
                SELECT CAST(SCOPE_IDENTITY() AS INT);";
            cmd.Parameters.AddWithValue("@od", zitra.AddHours(9));
            cmd.Parameters.AddWithValue("@do", zitra.AddHours(11));
            int rezId = Convert.ToInt32(cmd.ExecuteScalar());

            using var cmdPol = conn.CreateCommand();
            cmdPol.Transaction = tx;
            cmdPol.CommandText = @"
                INSERT INTO dbo.PolozkaSluzby (RezervaceId, KatalogSluzebId, NazevSluzby, PocetKusu, JednotkovaCena, CelkovaCena, StavSchvaleni, PoznamkaOrganizatora)
                VALUES
                (@rezId, 1, N'Občerstvení (káva, voda, chlebíčky)', 8, 150, 1200, N'CEKA_NA_SCHVALENI', N'Prosím o přípravu 15 min předem a 1x bezlepkovou variantu.'),
                (@rezId, 2, N'Webkamera s mikrofonem', 1, 500, 500, N'CEKA_NA_SCHVALENI', N'Prosím o přípravu 15 min předem a 1x bezlepkovou variantu.');";
            cmdPol.Parameters.AddWithValue("@rezId", rezId);
            cmdPol.ExecuteNonQuery();
        }

        tx.Commit();
        EnsureUklidUserAndVipSeed(conn);
    }

    private static void EnsureUklidUserAndVipSeed(SqlConnection conn)
    {
        using var tx = conn.BeginTransaction();

        using (var checkUklid = conn.CreateCommand())
        {
            checkUklid.Transaction = tx;
            checkUklid.CommandText = "SELECT COUNT(*) FROM dbo.Uzivatel WHERE Username = N'uklid'";
            if (Convert.ToInt32(checkUklid.ExecuteScalar()) == 0)
            {
                InsertUser(conn, tx, "U", "Petra Černá", "uklid@firma.cz", "uklid", "uklid123", "PracovnikUdrzby", "Ranní směna", null, null);
            }
        }

        // Ukázková VIP rezervace v místnosti A-204 (zítra 11:00–13:00) pro snadné otestování alternativního průběhu UC 12
        using (var checkVip = conn.CreateCommand())
        {
            checkVip.Transaction = tx;
            checkVip.CommandText = "SELECT COUNT(*) FROM dbo.Rezervace WHERE CisloRezervace = N'REZ-2026-0998'";
            if (Convert.ToInt32(checkVip.ExecuteScalar()) == 0)
            {
                var zitra = DateTime.Today.AddDays(1);
                using var insVip = conn.CreateCommand();
                insVip.Transaction = tx;
                insVip.CommandText = @"
                    INSERT INTO dbo.Rezervace (CisloRezervace, UzivatelId, MistnostId, CasOd, CasDo, PocetOsob, UcelSchuzky, Stav, JeVip)
                    VALUES (N'REZ-2026-0998', 2, 1, @od, @do, 6, N'VIP jednání s vedením společnosti', N'POTVRZENA', 1)";
                insVip.Parameters.AddWithValue("@od", zitra.AddHours(11));
                insVip.Parameters.AddWithValue("@do", zitra.AddHours(13));
                insVip.ExecuteNonQuery();
            }
        }

        tx.Commit();
    }

    private static void InsertUser(
        SqlConnection conn, SqlTransaction tx,
        string typ, string jmeno, string email, string username, string password, string role,
        string? oddeleni, string? budova, int? uroven)
    {
        string salt = PasswordHasher.GenerateSalt();
        string hash = PasswordHasher.GetHash(password, salt);

        using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = @"
            INSERT INTO dbo.Uzivatel (Typ, Jmeno, Email, Username, PasswordHash, PasswordSalt, Role, Oddeleni, PridelenaBudova, UrovenPristupu)
            VALUES (@typ, @jmeno, @email, @username, @hash, @salt, @role, @oddeleni, @budova, @uroven)";
        cmd.Parameters.AddWithValue("@typ", typ);
        cmd.Parameters.AddWithValue("@jmeno", jmeno);
        cmd.Parameters.AddWithValue("@email", email);
        cmd.Parameters.AddWithValue("@username", username);
        cmd.Parameters.AddWithValue("@hash", hash);
        cmd.Parameters.AddWithValue("@salt", salt);
        cmd.Parameters.AddWithValue("@role", role);
        cmd.Parameters.AddWithValue("@oddeleni", (object?)oddeleni ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@budova", (object?)budova ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@uroven", (object?)uroven ?? DBNull.Value);
        cmd.ExecuteNonQuery();
    }

    private static void Exec(SqlConnection conn, SqlTransaction tx, string sql)
    {
        using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = sql;
        cmd.ExecuteNonQuery();
    }
}
