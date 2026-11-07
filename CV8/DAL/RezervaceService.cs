using System;

namespace RezervaceMistnosti
{
    public class RezervaceService
    {
        private readonly string _connString;

        public RezervaceService(string connString)
        {
            _connString = connString;
        }

        public int VytvorRezervaciNovemuUzivateli(string jmeno, string email, int mistnostId, int pocetOsob)
        {
            if (pocetOsob <= 0)
                throw new ArgumentException("Počet osob musí být větší než 0.");

            using var uow = new UnitOfWork(_connString);

            var mistnost = uow.MistnostGateway.FindById(mistnostId);
            if (mistnost == null)
                throw new ArgumentException("Zvolená místnost neexistuje.");

            if (pocetOsob > mistnost.Kapacita)
                throw new ArgumentException("Počet osob překračuje kapacitu místnosti.");

            var uzivatel = new BeznyUzivatel { Jmeno = jmeno, Email = email, Oddeleni = "Obecné" };
            uow.RegisterNew(uzivatel);

            var rezervace = new Rezervace
            {
                MistnostId = mistnost.Id,
                PocetOsob = pocetOsob,
                Stav = "WAITING_FOR_CONFIRMATION",
                CenaZaOsobu = new Money(500, "CZK")
            };
            rezervace.NastavUzivatele(uzivatel);
            uow.RegisterNew(rezervace);

            uow.Commit();

            return rezervace.Id;
        }
    }
}