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

            Console.WriteLine("==================================================");
            Console.WriteLine("TEST 1: SINGLETON (Jediná sdílená instance)");
            Console.WriteLine("==================================================");

            var logger1 = AuditLogger.GetInstance();
            var logger2 = AuditLogger.GetInstance();

            if (ReferenceEquals(logger1, logger2))
            {
                Console.WriteLine("[ÚSPĚCH] Singleton funguje, vrací jedinou sdílenou instanci pro celou aplikaci.");
            }

            Console.WriteLine("\n==================================================");
            Console.WriteLine("TEST 2: OBSERVER A ULOŽENÍ DO DB");
            Console.WriteLine("==================================================");

            Console.WriteLine("Vytvářím a potvrzuji rezervaci přes aplikační službu...");

            int idZapsaneRezervace = service.VytvorAPotvrdRezervaci(
                jmeno: "Petr Novák",
                email: "petr@firma.cz",
                nazevMistnosti: "A-204",
                kapacita: 10,
                pocetOsob: 5
            );

            Console.WriteLine($"\n[DB ÚSPĚCH] Rezervace uložena s ID: {idZapsaneRezervace}");

            Console.WriteLine("\n==================================================");
            Console.WriteLine("TEST 3: STRATEGY (Dynamické přepínání algoritmů)");
            Console.WriteLine("==================================================");

            Console.WriteLine($"Řešíme kolizi pro rezervaci ID {idZapsaneRezervace}.");

            var nahradaBezna = service.NajdiNahradniMistnost(idZapsaneRezervace, pozadovanoOsob: 12, jeVip: false);
            Console.WriteLine($"[Strategy - Běžný přesun] Náhrada: {nahradaBezna.Nazev} (Kapacita: {nahradaBezna.Kapacita})");

            var nahradaVip = service.NajdiNahradniMistnost(idZapsaneRezervace, pozadovanoOsob: 12, jeVip: true);
            Console.WriteLine($"[Strategy - VIP přesun] Náhrada: {nahradaVip.Nazev} (Kapacita: {nahradaVip.Kapacita})");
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