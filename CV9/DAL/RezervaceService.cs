using System;
using System.Collections.Generic;

namespace RezervaceMistnosti
{
    public class RezervaceService
    {
        private readonly string _connString;

        public RezervaceService(string connString)
        {
            _connString = connString;
        }

        public int VytvorAPotvrdRezervaci(string jmeno, string email, string nazevMistnosti, int kapacita, int pocetOsob)
        {
            using var uow = new UnitOfWork(_connString);

            var uzivatel = new BeznyUzivatel { Jmeno = jmeno, Email = email, Oddeleni = "Marketing" };
            var mistnost = new Mistnost { Nazev = nazevMistnosti, Kapacita = kapacita, Rozmery = new Rozmery { Delka = 5, Sirka = 4 } };

            uow.RegisterNew(uzivatel);
            uow.RegisterNew(mistnost);
            uow.Commit();

            var rezervace = new Rezervace
            {
                UzivatelId = uzivatel.Id,
                MistnostId = mistnost.Id,
                PocetOsob = pocetOsob,
                Stav = "NOVA"
            };

            var emailObserver = new EmailNotifier();
            var panelObserver = new PanelLedController();
            rezervace.Attach(emailObserver);
            rezervace.Attach(panelObserver);

            rezervace.ZmenStav("POTVRZENA");

            uow.RegisterNew(rezervace);
            uow.Commit();

            return rezervace.Id;
        }

        public Mistnost NajdiNahradniMistnost(int rezervaceId, int pozadovanoOsob, bool jeVip)
        {
            using var uow = new UnitOfWork(_connString);

            var rezervace = uow.RezervaceGateway.FindById(rezervaceId);
            var puvodniMistnost = uow.MistnostGateway.FindById(rezervace.MistnostId);

            var katalogMistnosti = new List<Mistnost>
            {
                puvodniMistnost,
                new Mistnost { Id = 2, Nazev = "A-205 (Malá zasedačka)", Budova = puvodniMistnost.Budova, Kapacita = 6, StavMistnosti = "VOLNA" },
                new Mistnost { Id = 3, Nazev = "A-310 (Střední zasedačka)", Budova = puvodniMistnost.Budova, Kapacita = 15, StavMistnosti = "VOLNA" },
                new Mistnost { Id = 4, Nazev = "A-401 (VIP sál)", Budova = puvodniMistnost.Budova, Kapacita = 50, StavMistnosti = "VOLNA" }
            };

            IRelocationStrategy strategy = jeVip ? new VipRelocationStrategy() : new SameBuildingStrategy();
            var planner = new RelocationPlanner(strategy);

            return planner.FindReplacement(puvodniMistnost, pozadovanoOsob, katalogMistnosti);
        }
    }
}