using System;
using System.Collections.Generic;
using Microsoft.Data.Sqlite;

namespace RezervaceMistnosti
{
    public class Program
    {
        private static string ConnString = "Data Source=rezervace.db";

        public static void Main()
        {
            InicializujDatabazi();
            var service = new RezervaceService(ConnString);

            Console.WriteLine("\n==================================================");
            Console.WriteLine("TEST 1: HASHOVÁNÍ HESEL (SHA-1 + SALT) A PŘIHLÁŠENÍ");
            Console.WriteLine("==================================================");

            string spolecneHeslo = "TajneHeslo123";
            var u1 = service.RegistrujUzivatele("Jana Nová", "jana@firma.cz", "jana", spolecneHeslo, RoleUzivatele.BeznyUzivatel, "HR");
            var u2 = service.RegistrujUzivatele("Karel Dvořák", "karel@firma.cz", "karel", spolecneHeslo, RoleUzivatele.BeznyUzivatel, "IT");
            var recepcni = service.RegistrujUzivatele("Eva Recepcní", "eva@firma.cz", "recepce", "Recepce123", RoleUzivatele.PracovnikRecepce, "Recepce");

            Console.WriteLine($"Uživatel '{u1.Username}': Salt={u1.PasswordSalt}, Hash={u1.PasswordHash}");
            Console.WriteLine($"Uživatel '{u2.Username}': Salt={u2.PasswordSalt}, Hash={u2.PasswordHash}");
            Console.WriteLine($"Různé hashe pro stejné heslo: {u1.PasswordHash != u2.PasswordHash}");

            Console.WriteLine("\n1) Přihlášení se správným heslem (jana):");
            bool ok = service.Prihlasit("jana", spolecneHeslo);
            Console.WriteLine($"Výsledek: {(ok ? $"Úspěšně přihlášen jako {service.AktualniUzivatel?.Jmeno}" : "Selhalo")}");

            Console.WriteLine("\n2) Přihlášení s nesprávným heslem (jana):");
            bool spatneHeslo = service.Prihlasit("jana", "SpatneHeslo");
            Console.WriteLine($"Výsledek: {(spatneHeslo ? "Přihlášen" : "Odmítnuto")}");

            Console.WriteLine("\n==================================================");
            Console.WriteLine("TEST 2: AUTORIZACE");
            Console.WriteLine("==================================================");

            int mistnostId;
            using (var uow = new UnitOfWork(ConnString))
            {
                var mistnost = new Mistnost { Nazev = "A-204", Kapacita = 10, Rozmery = new Rozmery { Delka = 5, Sirka = 4 } };
                uow.RegisterNew(mistnost);
                uow.Commit();
                mistnostId = mistnost.Id;
            }

            service.Prihlasit("jana", spolecneHeslo);
            Console.WriteLine($"Přihlášen: {service.AktualniUzivatel?.Username} (Role: {service.AktualniUzivatel?.Role})");
            int janaRezervaceId = service.VytvorRezervaciProPrihlaseneho(mistnostId: mistnostId, pocetOsob: 4);

            try
            {
                service.PotvrdRezervaci(janaRezervaceId);
                Console.WriteLine("[CHYBA] Jana neměla mít možnost potvrdit rezervaci!");
            }
            catch (UnauthorizedAccessException ex)
            {
                Console.WriteLine($"[ODMÍTNUTO] {ex.Message}");
            }

            service.Prihlasit("karel", spolecneHeslo);
            Console.WriteLine($"\nPřihlášen: {service.AktualniUzivatel?.Username} (Role: {service.AktualniUzivatel?.Role})");
            try
            {
                service.NactiRezervaci(janaRezervaceId);
                Console.WriteLine("[CHYBA] Karel neměl mít možnost zobrazit cizí rezervaci!");
            }
            catch (UnauthorizedAccessException ex)
            {
                Console.WriteLine($"[ODMÍTNUTO] {ex.Message}");
            }

            service.Prihlasit("recepce", "Recepce123");
            Console.WriteLine($"\nPřihlášen: {service.AktualniUzivatel?.Username} (Role: {service.AktualniUzivatel?.Role})");
            var proRecepci = service.NactiRezervaci(janaRezervaceId);
            service.PotvrdRezervaci(proRecepci.Id);
            var poPotvrzeni = service.NactiRezervaci(janaRezervaceId);
            Console.WriteLine($"[POVOLENO] Recepce potvrdila rezervaci ID {poPotvrzeni.Id} (Nový stav: {poPotvrzeni.Stav}).");
        }

        private static void InicializujDatabazi()
        {
            using var conn = new SqliteConnection(ConnString);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                DROP TABLE IF EXISTS Rezervace;
                DROP TABLE IF EXISTS Uzivatel;
                DROP TABLE IF EXISTS Mistnost;

                CREATE TABLE Uzivatel (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Typ TEXT NOT NULL,
                    Jmeno TEXT NOT NULL,
                    Email TEXT NOT NULL,
                    Username TEXT UNIQUE,
                    PasswordHash TEXT,
                    PasswordSalt TEXT,
                    Role TEXT,
                    TypUctu TEXT,
                    Oddeleni TEXT,             
                    PridelenaBudova TEXT,
                    UrovenPristupu INTEGER
                );

                CREATE TABLE Mistnost (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Nazev TEXT NOT NULL,
                    Kapacita INTEGER NOT NULL,
                    Delka INTEGER NOT NULL,
                    Sirka INTEGER NOT NULL
                );

                CREATE TABLE Rezervace (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    UzivatelId INTEGER NOT NULL,
                    MistnostId INTEGER NOT NULL,
                    PocetOsob INTEGER NOT NULL,
                    Stav TEXT NOT NULL,
                    FOREIGN KEY (UzivatelId) REFERENCES Uzivatel(Id),
                    FOREIGN KEY (MistnostId) REFERENCES Mistnost(Id)
                );
            ";
            cmd.ExecuteNonQuery();
        }
    }
}