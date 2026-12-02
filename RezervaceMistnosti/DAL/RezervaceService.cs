using System;
using System.Collections.Generic;

namespace RezervaceMistnosti
{
    public class RezervaceService
    {
        private readonly string _connString;

        public Uzivatel? AktualniUzivatel { get; private set; }

        public RezervaceService(string connString)
        {
            _connString = connString;
        }

        public Uzivatel RegistrujUzivatele(
            string jmeno,
            string email,
            string username,
            string heslo,
            RoleUzivatele role = RoleUzivatele.BeznyUzivatel,
            string oddeleni = "Obecné")
        {
            string salt = PasswordHasher.GenerateSalt();
            string hash = PasswordHasher.GetHash(heslo, salt);

            using var uow = new UnitOfWork(_connString);
            Uzivatel uzivatel = role == RoleUzivatele.PracovnikRecepce
                ? new PracovnikRecepce
                {
                    Jmeno = jmeno,
                    Email = email,
                    Username = username,
                    PasswordHash = hash,
                    PasswordSalt = salt,
                    Role = role,
                    Oddeleni = oddeleni,
                    PridelenaBudova = "Budova A",
                    UrovenPristupu = 2
                }
                : new BeznyUzivatel
                {
                    Jmeno = jmeno,
                    Email = email,
                    Username = username,
                    PasswordHash = hash,
                    PasswordSalt = salt,
                    Role = role,
                    Oddeleni = oddeleni
                };

            uow.RegisterNew(uzivatel);
            uow.Commit();

            return uzivatel;
        }

        public int VytvorRezervaciProPrihlaseneho(int mistnostId, int pocetOsob)
        {
            AuthorizationService.EnsureAuthenticated(AktualniUzivatel);

            using var uow = new UnitOfWork(_connString);
            var rezervace = new Rezervace
            {
                UzivatelId = AktualniUzivatel!.Id,
                MistnostId = mistnostId,
                PocetOsob = pocetOsob,
                Stav = "NOVA"
            };

            uow.RegisterNew(rezervace);
            uow.Commit();
            return rezervace.Id;
        }

        public Rezervace NactiRezervaci(int rezervaceId)
        {
            using var uow = new UnitOfWork(_connString);
            var rezervace = uow.RezervaceGateway.FindById(rezervaceId)
                ?? throw new InvalidOperationException($"Rezervace ID {rezervaceId} nebyla nalezena.");

            AuthorizationService.EnsureCanViewReservation(AktualniUzivatel, rezervace);
            return rezervace;
        }

        public void PotvrdRezervaci(int rezervaceId)
        {
            AuthorizationService.EnsureCanApproveReservation(AktualniUzivatel);

            using var uow = new UnitOfWork(_connString);
            var rezervace = uow.RezervaceGateway.FindById(rezervaceId)
                ?? throw new InvalidOperationException($"Rezervace ID {rezervaceId} nebyla nalezena.");

            rezervace.ZmenStav("POTVRZENA");
            uow.RegisterModified(rezervace);
            uow.Commit();
        }

        public void NastavSlevuRezervace(int rezervaceId, DiscountPolicy sleva)
        {
            AuthorizationService.EnsureCanChangeDiscount(AktualniUzivatel);

            using var uow = new UnitOfWork(_connString);
            var rezervace = uow.RezervaceGateway.FindById(rezervaceId)
                ?? throw new InvalidOperationException($"Rezervace ID {rezervaceId} nebyla nalezena.");

            rezervace.NastavSlevu(sleva);
            uow.RegisterModified(rezervace);
            uow.Commit();
        }

        public bool Prihlasit(string username, string heslo)
        {
            using var uow = new UnitOfWork(_connString);
            var uzivatel = uow.UzivatelGateway.FindByUsername(username);

            if (uzivatel == null || !PasswordHasher.IsPasswordValid(heslo, uzivatel.PasswordHash, uzivatel.PasswordSalt))
            {
                Console.WriteLine("Neplatné uživatelské jméno nebo heslo.");
                return false;
            }

            AktualniUzivatel = uzivatel;
            return true;
        }

        public void Odhlasit()
        {
            AktualniUzivatel = null;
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