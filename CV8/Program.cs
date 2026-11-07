using System;
using System.Threading;
using Microsoft.Data.Sqlite;

namespace RezervaceMistnosti
{
    public class Program
    {
        private static string ConnString = "Data Source=rezervace.db";

        public static void Main()
        {
            InicializujDatabazi();

            Console.WriteLine("TEST 1: LAYER SUPERTYPE (BaseEntity)");

            using (var uow = new UnitOfWork(ConnString))
            {
                var uzivatel = new BeznyUzivatel { Jmeno = "Jan Novák", Email = "jan@firma.cz", Oddeleni = "IT" };
                var rezervace = new Rezervace
                {
                    MistnostId = 1,
                    PocetOsob = 4,
                    Stav = "WAITING"
                };
                rezervace.NastavUzivatele(uzivatel);

                uow.RegisterNew(uzivatel);
                uow.RegisterNew(rezervace);
                uow.Commit();

                DateTime puvodniUpdatedAt = rezervace.UpdatedAt;
                Console.WriteLine($"Rezervace ID {rezervace.Id} vytvořena v: {rezervace.CreatedAt:HH:mm:ss.fff}");
                Console.WriteLine($"Původní UpdatedAt:                  {puvodniUpdatedAt:HH:mm:ss.fff}");

                Thread.Sleep(50);

                rezervace.ZmenPocetOsob(6);
                rezervace.ZmenStav("POTVRZENA");
                uow.RegisterModified(rezervace);
                uow.Commit();

                Console.WriteLine($"Nový UpdatedAt po změně rezervace:  {rezervace.UpdatedAt:HH:mm:ss.fff}");
            }

            Console.WriteLine("\nTEST 2: VALUE OBJECT (Money)");

            var cena1 = new Money(500, "CZK");
            var cena2 = new Money(500, "CZK");

            Console.WriteLine($"Porovnání {cena1} a {cena2}:");
            if (cena1 == cena2 && cena1.Equals(cena2) && !ReferenceEquals(cena1, cena2))
            {
                Console.WriteLine("[ÚSPĚCH] Dvě různé instance Money(500, CZK) se shodují podle hodnoty.");
            }
            else
            {
                Console.WriteLine("[CHYBA] Porovnání podle hodnoty nefunguje správně.");
            }

            var soucet = cena1.Add(new Money(200, "CZK"));
            Console.WriteLine($"Původní instance po přičtení 200 CZK: {cena1} (nová instance: {soucet})");

            try
            {
                var zapornaCena = new Money(-100, "CZK");
                Console.WriteLine("[CHYBA] Záporná cena nebyla odmítnuta!");
            }
            catch (ArgumentException ex)
            {
                Console.WriteLine($"[ÚSPĚCH] Záporná cena správně odmítnuta: {ex.Message}\n");
            }

            Console.WriteLine("\nTEST 3: SPECIAL CASE (DiscountPolicy)");

            var testRezervace = new Rezervace
            {
                MistnostId = 1,
                PocetOsob = 4,
                Stav = "POTVRZENA",
                CenaZaOsobu = new Money(500, "CZK")
            };

            Money cenaBezSlevy = testRezervace.VypocitejCelkovouCenu();
            Console.WriteLine($"Základní cena rezervace (4 osoby x 500 CZK): {testRezervace.VypocitejZakladniCenu()}");
            Console.WriteLine($"Varianta NoDiscount:                         {cenaBezSlevy}");

            if (cenaBezSlevy == new Money(2000, "CZK"))
            {
                Console.WriteLine("[ÚSPĚCH] Objednávka bez slevy (NoDiscount) ponechala cenu 2000.00 CZK.");
            }

            testRezervace.NastavSlevu(new PercentageDiscount(10));
            Money cenaSeSlevou = testRezervace.VypocitejCelkovouCenu();
            Console.WriteLine($"Varianta PercentageDiscount (10 %):          {cenaSeSlevou}");

            if (cenaSeSlevou == new Money(1800, "CZK"))
            {
                Console.WriteLine("[ÚSPĚCH] Objednávka se slevou 10 % snížila cenu na 1800.00 CZK.");
            }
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

                INSERT INTO Mistnost (Nazev, Kapacita, Delka, Sirka) VALUES ('Zasedačka A', 10, 5, 4);
            ";
            cmd.ExecuteNonQuery();
        }
    }
}