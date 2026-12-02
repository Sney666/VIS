using RezervaceBL.DTO;
using RezervaceBL.Entities;
using RezervaceBL.Interfaces;
using RezervaceBL.Patterns;
using RezervaceBL.Security;

namespace RezervaceBL.Facade;

/// <summary>
/// GoF Facade: jednotné vstupní rozhraní obchodní logiky (BL) pro Web (Razor Pages) i Desktop (WPF).
/// </summary>
public class BookingFacade
{
    private readonly IDataStorageFactory _storageFactory;
    private readonly IRelocationStrategy _relocationStrategy;

    public BookingFacade(IDataStorageFactory storageFactory, IRelocationStrategy? relocationStrategy = null)
    {
        _storageFactory = storageFactory ?? throw new ArgumentNullException(nameof(storageFactory));
        _relocationStrategy = relocationStrategy ?? new SameBuildingStrategy();
    }

    // ==================== AUTENTIZACE ====================

    public Uzivatel? Prihlasit(string username, string heslo)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(heslo))
            return null;

        using var uow = _storageFactory.CreateUnitOfWork();
        var uzivatel = uow.Uzivatele.NajitDleUsername(username.Trim());
        if (uzivatel == null)
            return null;

        if (!PasswordHasher.IsPasswordValid(heslo, uzivatel.PasswordHash, uzivatel.PasswordSalt))
            return null;

        AuditLogger.GetInstance().Log($"Uživatel '{uzivatel.Username}' ({uzivatel.Role}) se úspěšně přihlásil.");
        return uzivatel;
    }

    public Uzivatel? NajdiUzivateleDleId(int id)
    {
        using var uow = _storageFactory.CreateUnitOfWork();
        return uow.Uzivatele.NajitDleId(id);
    }

    // ==================== UC 03: VYTVOŘENÍ REZERVACE + SOUBĚH ====================

    public List<Budova> NacistBudovy()
    {
        using var uow = _storageFactory.CreateUnitOfWork();
        return uow.Budovy.NacistVse();
    }

    public List<Mistnost> NajitVolneMistnosti(int budovaId, int minimalniKapacita, DateTime casOd, DateTime casDo)
    {
        if (minimalniKapacita <= 0)
            throw new ArgumentException("Minimální kapacita musí být větší než 0.");
        if (casDo <= casOd)
            throw new ArgumentException("Čas konce musí být pozdější než čas začátku.");
        if (casOd < DateTime.Now.AddMinutes(-5))
            throw new ArgumentException("Datum a čas rezervace nesmí být v minulosti.");

        using var uow = _storageFactory.CreateUnitOfWork();
        return uow.Mistnosti.NajitVolne(budovaId, minimalniKapacita, casOd, casDo);
    }

    public List<KatalogSluzeb> NacistKatalogSluzeb(int? budovaId = null)
    {
        var xmlMapper = _storageFactory.CreateKatalogSluzebMapper();
        return xmlMapper.NacistKatalog(budovaId);
    }

    /// <summary>
    /// UC 03 + UC 04: V jedné databázové transakci ověří dostupnost místnosti, zkontroluje sklad služeb v XML
    /// a uloží rezervaci (POTVRZENA) včetně případných služeb (CEKA_NA_SCHVALENI).
    /// Při kolizi souběhu (nebo při simulaci souběhu) provede rollback a doporučí náhradní místnost a čas.
    /// </summary>
    public VysledekRezervaceDto VytvoritRezervaci(
        Uzivatel? aktualniUzivatel,
        int mistnostId,
        DateTime casOd,
        DateTime casDo,
        int pocetOsob,
        string ucelSchuzky,
        List<PozadavekSluzbyDto>? pozadovaneSluzby = null,
        string? poznamkaProRecepci = null,
        bool simulovatSoubeh = false)
    {
        AuthorizationService.EnsureAuthenticated(aktualniUzivatel);

        if (pocetOsob <= 0)
            throw new ArgumentException("Počet osob musí být větší než 0.");
        if (casDo <= casOd)
            throw new ArgumentException("Čas konce musí být pozdější než čas začátku.");
        if (string.IsNullOrWhiteSpace(ucelSchuzky))
            throw new ArgumentException("Účel schůzky je povinný.");
        if (ucelSchuzky.Length > 120)
            throw new ArgumentException("Účel schůzky smí mít maximálně 120 znaků.");

        using var uow = _storageFactory.CreateUnitOfWork();
        var mistnost = uow.Mistnosti.NajitDleId(mistnostId)
            ?? throw new InvalidOperationException($"Místnost ID {mistnostId} nebyla nalezena.");

        if (pocetOsob > mistnost.Kapacita)
            throw new ArgumentException($"Požadovaný počet osob ({pocetOsob}) překračuje kapacitu místnosti ({mistnost.Kapacita}).");

        // UC 04 – kontrola dostupnosti služeb proti XML katalogu (kroky 4 / 4.1–4.5)
        var vybraneSluzby = (pozadovaneSluzby ?? new List<PozadavekSluzbyDto>())
            .Where(s => s.PocetKusu > 0)
            .ToList();

        var xmlMapper = _storageFactory.CreateKatalogSluzebMapper();
        var chybySluzeb = new List<ChybaKapacitySluzbyDto>();
        var nacteneSluzby = new Dictionary<int, KatalogSluzeb>();

        foreach (var poz in vybraneSluzby)
        {
            var polozkaKatalogu = xmlMapper.NajitDleId(poz.KatalogSluzebId)
                ?? throw new InvalidOperationException($"Služba ID {poz.KatalogSluzebId} nebyla v XML katalogu nalezena.");
            nacteneSluzby[poz.KatalogSluzebId] = polozkaKatalogu;

            if (!polozkaKatalogu.OveritDostupnost(poz.PocetKusu))
            {
                chybySluzeb.Add(new ChybaKapacitySluzbyDto
                {
                    KatalogSluzebId = polozkaKatalogu.Id,
                    NazevSluzby = polozkaKatalogu.Nazev,
                    PozadovanoKusu = poz.PocetKusu,
                    DostupneMaximum = polozkaKatalogu.DostupnyPocetKusu,
                    JednotkovaCena = polozkaKatalogu.JednotkovaCena
                });
            }
        }

        if (chybySluzeb.Count > 0)
        {
            return new VysledekRezervaceDto
            {
                Uspech = false,
                ChybaKapacitySluzeb = true,
                ChybySluzeb = chybySluzeb,
                Zprava = "Některé požadované služby překračují dostupnou skladovou kapacitu. Upravte množství."
            };
        }

        // UC 03 – krok 5: Transakční kontrola souběhu
        uow.BeginTransaction();
        try
        {
            var kolidujici = uow.Rezervace.NajitKolidujici(mistnostId, casOd, casDo);
            bool nastalaKolize = kolidujici.Count > 0 || simulovatSoubeh;

            if (nastalaKolize)
            {
                uow.Rollback();

                // Alternativní průběh 5.1–5.4: doporučení náhradní místnosti (Strategy) a nejbližšího volného času
                var volneVeStejnemCase = uow.Mistnosti.NajitVolne(mistnost.BudovaId, pocetOsob, casOd, casDo);
                var planner = new RelocationPlanner(_relocationStrategy);
                var nahrada = planner.FindReplacement(mistnost, pocetOsob, volneVeStejnemCase);

                var delka = casDo - casOd;
                DateTime kandidatOd = casDo;
                DateTime kandidatDo = kandidatOd + delka;
                for (int i = 0; i < 8; i++)
                {
                    if (uow.Rezervace.NajitKolidujici(mistnostId, kandidatOd, kandidatDo).Count == 0)
                        break;
                    kandidatOd = kandidatOd.AddHours(1);
                    kandidatDo = kandidatOd + delka;
                }

                uow.BeginTransaction();
                uow.Rezervace.ZapsatAudit(null, aktualniUzivatel!.Id, "SOUBEH_KOLIZE",
                    $"Zachycen souběh pro místnost {mistnost.KodMistnosti} ({casOd:dd.MM.yyyy HH:mm}–{casDo:HH:mm}).");
                uow.Commit();

                return new VysledekRezervaceDto
                {
                    Uspech = false,
                    KolizeSoubehu = true,
                    PuvodniMistnost = mistnost,
                    NahradniMistnost = nahrada,
                    NahradniCasOd = kandidatOd,
                    NahradniCasDo = kandidatDo,
                    Zprava = $"Místnost {mistnost.KodMistnosti} byla v mezičase ({casOd:HH:mm}–{casDo:HH:mm}) obsazena jiným uživatelem."
                };
            }

            var rezervace = new Rezervace
            {
                UzivatelId = aktualniUzivatel!.Id,
                MistnostId = mistnostId,
                CasOd = casOd,
                CasDo = casDo,
                PocetOsob = pocetOsob,
                UcelSchuzky = ucelSchuzky.Trim(),
                Stav = "NOVA"
            };
            rezervace.PriradCisloRezervace();

            foreach (var poz in vybraneSluzby)
            {
                rezervace.PridatPolozku(nacteneSluzby[poz.KatalogSluzebId], poz.PocetKusu, poznamkaProRecepci);
            }

            // Observer (notifikace + panel LED)
            rezervace.Attach(new EmailNotifier());
            rezervace.Attach(new PanelLedController());
            rezervace.ZmenStav("POTVRZENA");

            uow.Rezervace.Ulozit(rezervace);
            uow.Rezervace.ZapsatAudit(rezervace.Id, aktualniUzivatel.Id, "VYTVORENI_REZERVACE",
                $"Uložena rezervace {rezervace.CisloRezervace} v místnosti {mistnost.KodMistnosti}, služeb: {rezervace.Polozky.Count}.");

            uow.Commit();

            return new VysledekRezervaceDto
            {
                Uspech = true,
                UlozenaRezervace = rezervace,
                Zprava = $"Rezervace {rezervace.CisloRezervace} byla úspěšně uložena (Stav: POTVRZENA)."
            };
        }
        catch
        {
            uow.Rollback();
            throw;
        }
    }

    // ==================== PŘEHLED VLASTNÍCH REZERVACÍ (RBAC) ====================

    public List<RezervaceDetailDto> NacistRezervaceUzivatele(Uzivatel? aktualniUzivatel)
    {
        AuthorizationService.EnsureAuthenticated(aktualniUzivatel);
        using var uow = _storageFactory.CreateUnitOfWork();
        return uow.Rezervace.NacistRezervaceUzivateleDto(aktualniUzivatel!.Id);
    }

    // ==================== UC 10: SCHVALOVÁNÍ SLUŽEB (DESKTOP WPF) ====================

    public List<RezervaceDetailDto> NacistCekajiciSluzby(Uzivatel? aktualniUzivatel)
    {
        AuthorizationService.EnsureCanApproveServices(aktualniUzivatel);

        using var uow = _storageFactory.CreateUnitOfWork();
        var fronta = uow.Rezervace.NacistCekajiciSluzbyDto();

        // Doplnit aktuální skladovou dostupnost z XML katalogu
        var xmlMapper = _storageFactory.CreateKatalogSluzebMapper();
        var katalog = xmlMapper.NacistKatalog().ToDictionary(k => k.Id);

        foreach (var dto in fronta)
        {
            foreach (var pol in dto.Polozky)
            {
                if (katalog.TryGetValue(pol.KatalogSluzebId, out var katPol))
                    pol.AktualneNaSklade = katPol.DostupnyPocetKusu;
            }
        }

        return fronta;
    }

    public void SchvalitSluzby(Uzivatel? aktualniUzivatel, int rezervaceId)
    {
        AuthorizationService.EnsureCanApproveServices(aktualniUzivatel);

        using var uow = _storageFactory.CreateUnitOfWork();
        var xmlMapper = _storageFactory.CreateKatalogSluzebMapper();

        uow.BeginTransaction();
        try
        {
            var rezervace = uow.Rezervace.NajitDleId(rezervaceId)
                ?? throw new InvalidOperationException($"Rezervace ID {rezervaceId} nebyla nalezena.");

            var cekajici = rezervace.Polozky.Where(p => p.StavSchvaleni == "CEKA_NA_SCHVALENI").ToList();
            if (cekajici.Count == 0)
                throw new InvalidOperationException("Rezervace nemá žádné čekající doplňkové služby.");

            // Ověřit dostupnost všech položek v XML před odečtem
            var upravenePolozkyKatalogu = new List<KatalogSluzeb>();
            foreach (var pol in cekajici)
            {
                var katPol = xmlMapper.NajitDleId(pol.KatalogSluzebId)
                    ?? throw new InvalidOperationException($"Služba '{pol.NazevSluzby}' nebyla nalezena v XML katalogu.");

                katPol.RezervovatKusy(pol.PocetKusu);
                pol.Schvalit();
                upravenePolozkyKatalogu.Add(katPol);
            }

            // 1) Uložit změnu stavu položek v MS SQL
            uow.Rezervace.AktualizovatStavSluzeb(rezervace);
            uow.Rezervace.ZapsatAudit(rezervace.Id, aktualniUzivatel!.Id, "SCHVALENI_SLUZEB",
                $"Pracovník {aktualniUzivatel.Username} schválil {cekajici.Count} položek služeb k rezervaci {rezervace.CisloRezervace}.");
            uow.Commit();

            // 2) Odečíst alokované kusy z XML úložiště
            foreach (var katPol in upravenePolozkyKatalogu)
            {
                xmlMapper.AktualizovatSklad(katPol);
            }

            AuditLogger.GetInstance().Log(
                $"Doplňkové služby k rezervaci {rezervace.CisloRezervace} byly SCHVÁLENY (sklad v XML aktualizován).");
        }
        catch
        {
            uow.Rollback();
            throw;
        }
    }

    public void ZamitnoutSluzby(Uzivatel? aktualniUzivatel, int rezervaceId, string duvod)
    {
        AuthorizationService.EnsureCanApproveServices(aktualniUzivatel);

        if (string.IsNullOrWhiteSpace(duvod))
            throw new ArgumentException("Důvod zamítnutí služeb musí být vyplněn.");

        using var uow = _storageFactory.CreateUnitOfWork();
        uow.BeginTransaction();
        try
        {
            var rezervace = uow.Rezervace.NajitDleId(rezervaceId)
                ?? throw new InvalidOperationException($"Rezervace ID {rezervaceId} nebyla nalezena.");

            var cekajici = rezervace.Polozky.Where(p => p.StavSchvaleni == "CEKA_NA_SCHVALENI").ToList();
            if (cekajici.Count == 0)
                throw new InvalidOperationException("Rezervace nemá žádné čekající doplňkové služby.");

            foreach (var pol in cekajici)
            {
                pol.Zamitnout(duvod);
            }

            // Samotná rezervace místnosti zůstává ve stavu POTVRZENA (UC 10 krok 4.4)
            uow.Rezervace.AktualizovatStavSluzeb(rezervace);
            uow.Rezervace.ZapsatAudit(rezervace.Id, aktualniUzivatel!.Id, "ZAMITNUTI_SLUZEB",
                $"Pracovník {aktualniUzivatel.Username} zamítl služby k rezervaci {rezervace.CisloRezervace}. Důvod: {duvod.Trim()}");
            uow.Commit();

            AuditLogger.GetInstance().Log(
                $"Doplňkové služby k rezervaci {rezervace.CisloRezervace} byly ZAMÍTNUTY (rezervace místnosti zůstává POTVRZENA).");
        }
        catch
        {
            uow.Rollback();
            throw;
        }
    }

    // ==================== UC 12: SERVISNÍ REŽIM A HROMADNÁ RELOKACE ====================

    public List<MistnostPanelDto> NacistStavMistnosti()
    {
        using var uow = _storageFactory.CreateUnitOfWork();
        var mistnosti = uow.Mistnosti.NacistVse();
        var zavady = uow.Udrzba.NacistOtevreneZavady();
        var uklidy = uow.Udrzba.NacistPosledniDenik();

        return mistnosti.Select(m => new MistnostPanelDto
        {
            Mistnost = m,
            OtevreneZavady = zavady.Where(z => z.MistnostId == m.Id).ToList(),
            PosledniUklidy = uklidy.Where(d => d.MistnostId == m.Id).Take(5).ToList()
        }).ToList();
    }

    public List<TechnickaZavada> NacistOtevreneZavady()
    {
        using var uow = _storageFactory.CreateUnitOfWork();
        return uow.Udrzba.NacistOtevreneZavady();
    }

    /// <summary>
    /// UC 12: Přepne místnost do servisního režimu, hromadně zruší dotčené budoucí rezervace
    /// s vygenerováním PrioritniToken, a při probíhající/VIP schůzce (alternativní průběh 5.1–5.5)
    /// nabídne a po potvrzení provede přímou relokaci přes VipRelocationStrategy.
    /// </summary>
    public VysledekServisuDto AktivovatServisniRezim(
        Uzivatel? aktualniUzivatel,
        int mistnostId,
        DateTime odstavkaOd,
        DateTime odstavkaDo,
        string duvod,
        bool potvrditRelokaciProbihajici = false,
        int? nahradniMistnostId = null)
    {
        AuthorizationService.EnsureCanManageServiceMode(aktualniUzivatel);

        using var uow = _storageFactory.CreateUnitOfWork();
        var mistnost = uow.Mistnosti.NajitDleId(mistnostId)
            ?? throw new InvalidOperationException($"Místnost ID {mistnostId} nebyla nalezena.");

        var kolidujici = uow.Rezervace.NajitKolidujici(mistnostId, odstavkaOd, odstavkaDo);
        var nyni = DateTime.Now;
        var probihajiciNeboVip = kolidujici.FirstOrDefault(r => r.JePraveProbihajiciNeboVip(nyni));

        // Alternativní průběh 5.1–5.4: probíhající schůzka nebo VIP rezervace -> pozastavit rušení a nabídnout náhradu
        if (probihajiciNeboVip != null && !potvrditRelokaciProbihajici)
        {
            var volne = uow.Mistnosti.NajitVolne(mistnost.BudovaId, probihajiciNeboVip.PocetOsob,
                probihajiciNeboVip.CasOd, probihajiciNeboVip.CasDo);

            var planner = new RelocationPlanner(new VipRelocationStrategy());
            var nahrada = planner.FindReplacement(mistnost, probihajiciNeboVip.PocetOsob, volne);

            return new VysledekServisuDto
            {
                Uspech = false,
                VyzadujePotvrzeniRelokace = true,
                ProbihajiciRezervace = probihajiciNeboVip,
                NavrzenaNahradniMistnost = nahrada,
                Zprava = $"V místnosti {mistnost.KodMistnosti} byla nalezena aktivní/VIP schůzka " +
                         $"{probihajiciNeboVip.CisloRezervace} ({probihajiciNeboVip.UcelSchuzky}). " +
                         (nahrada != null
                             ? $"Doporučená náhradní místnost pro okamžitý přesun: {nahrada.KodMistnosti} ({nahrada.Nazev}, kap. {nahrada.Kapacita})."
                             : "V budově nebyla nalezena okamžitě volná náhradní místnost.")
            };
        }

        // Hlavní průběh + krok 5.5 v jedné databázové transakci
        uow.BeginTransaction();
        try
        {
            mistnost.AktivovatServisniRezim(odstavkaOd, odstavkaDo, duvod);
            uow.Mistnosti.Aktualizovat(mistnost);

            int presunuto = 0;
            int zruseno = 0;
            var tokeny = new List<string>();

            foreach (var rez in kolidujici)
            {
                rez.Attach(new EmailNotifier());
                rez.Attach(new PanelLedController());

                if (probihajiciNeboVip != null && rez.Id == probihajiciNeboVip.Id && nahradniMistnostId.HasValue)
                {
                    var novaMistnost = uow.Mistnosti.NajitDleId(nahradniMistnostId.Value)
                        ?? throw new InvalidOperationException("Zvolená náhradní místnost nebyla nalezena.");
                    rez.PresunoutDo(novaMistnost);
                    uow.Rezervace.AktualizovatRezervaci(rez);
                    uow.Rezervace.ZapsatAudit(rez.Id, aktualniUzivatel!.Id, "RELOKACE_VIP_SCHUZKY",
                        $"Rezervace {rez.CisloRezervace} přepsána z {mistnost.KodMistnosti} do {novaMistnost.KodMistnosti}.");
                    presunuto++;
                }
                else
                {
                    string token = rez.ZrusitServisem();
                    uow.Rezervace.AktualizovatRezervaci(rez);
                    uow.Rezervace.ZapsatAudit(rez.Id, aktualniUzivatel!.Id, "ZRUSENO_SERVISEM",
                        $"Rezervace {rez.CisloRezervace} zrušena servisem ({duvod}), vydán prioritní token {token}.");
                    tokeny.Add($"{rez.CisloRezervace}: {token}");
                    zruseno++;
                }
            }

            uow.Rezervace.ZapsatAudit(null, aktualniUzivatel!.Id, "SERVISNI_REZIM",
                $"Místnost {mistnost.KodMistnosti} přepnuta do SERVISNI_REZIM ({odstavkaOd:dd.MM. HH:mm}–{odstavkaDo:dd.MM. HH:mm}). " +
                $"Přesunuto: {presunuto}, zrušeno: {zruseno}.");

            uow.Commit();

            return new VysledekServisuDto
            {
                Uspech = true,
                PocetPresunutych = presunuto,
                PocetZrusenych = zruseno,
                VydaneTokeny = tokeny,
                Zprava = $"Místnost {mistnost.KodMistnosti} byla přepnuta do servisního režimu. " +
                         $"Přesunuto aktivních/VIP schůzek: {presunuto}, zrušeno budoucích rezervací: {zruseno}."
            };
        }
        catch
        {
            uow.Rollback();
            throw;
        }
    }

    public void UkoncitServisniRezim(Uzivatel? aktualniUzivatel, int mistnostId)
    {
        AuthorizationService.EnsureCanManageServiceMode(aktualniUzivatel);

        using var uow = _storageFactory.CreateUnitOfWork();
        uow.BeginTransaction();
        try
        {
            var mistnost = uow.Mistnosti.NajitDleId(mistnostId)
                ?? throw new InvalidOperationException($"Místnost ID {mistnostId} nebyla nalezena.");
            mistnost.UkoncitServisniRezim();
            uow.Mistnosti.Aktualizovat(mistnost);
            uow.Rezervace.ZapsatAudit(null, aktualniUzivatel!.Id, "UKONCENI_SERVISU",
                $"Místnost {mistnost.KodMistnosti} byla uvolněna zpět do provozu (VOLNA).");
            uow.Commit();
        }
        catch
        {
            uow.Rollback();
            throw;
        }
    }

    // ==================== UC 17: POTVRZENÍ ÚKLIDU A NAHLÁŠENÍ ZÁVADY ====================

    public VysledekUkliduDto PotvrditUklid(Uzivatel? aktualniUzivatel, int mistnostId, string? poznamka = null)
    {
        AuthorizationService.EnsureCanConfirmCleaning(aktualniUzivatel);

        using var uow = _storageFactory.CreateUnitOfWork();
        var mistnost = uow.Mistnosti.NajitDleId(mistnostId)
            ?? throw new InvalidOperationException($"Místnost ID {mistnostId} nebyla nalezena.");

        var blokujici = uow.Udrzba.NacistOtevreneZavady(mistnostId)
            .FirstOrDefault(z => z.OmezujeProvoz && z.StavZavady == "NAHLASENA");

        if (blokujici != null)
        {
            return new VysledekUkliduDto
            {
                Uspech = false,
                BarvaIndikatoru = "ORANZOVA",
                StavPripravy = mistnost.StavPripravy,
                Zprava = $"Na místnosti {mistnost.KodMistnosti} je evidována blokující závada ({blokujici.Kategorie}: {blokujici.Popis}). " +
                         $"Nejprve ji musí vyřešit správce budovy."
            };
        }

        uow.BeginTransaction();
        try
        {
            mistnost.OznacitJakoPripravenou();
            uow.Mistnosti.Aktualizovat(mistnost);

            uow.Udrzba.UlozitDenik(new DenikUdrzby
            {
                MistnostId = mistnostId,
                PracovnikId = aktualniUzivatel!.Id,
                TypUkonu = "UKLID_A_PRIPRAVA",
                CasDokonceni = DateTime.Now,
                StavUkonu = "DOKONCENO",
                Poznamka = string.IsNullOrWhiteSpace(poznamka) ? "Úklid a příprava bez závad." : poznamka.Trim()
            });

            uow.Rezervace.ZapsatAudit(null, aktualniUzivatel.Id, "POTVRZENI_UKLIDU",
                $"Pracovník {aktualniUzivatel.Username} potvrdil úklid místnosti {mistnost.KodMistnosti} (PRIPRAVENA).");
            uow.Commit();

            return new VysledekUkliduDto
            {
                Uspech = true,
                BarvaIndikatoru = "ZELENA",
                StavPripravy = "PRIPRAVENA",
                Zprava = $"Úklid místnosti {mistnost.KodMistnosti} byl potvrzen. Místnost je připravena pro další rezervace."
            };
        }
        catch
        {
            uow.Rollback();
            throw;
        }
    }

    public VysledekUkliduDto DokoncitUklidSZavadou(
        Uzivatel? aktualniUzivatel,
        int mistnostId,
        string kategorie,
        string popis,
        bool omezujeProvoz)
    {
        AuthorizationService.EnsureCanConfirmCleaning(aktualniUzivatel);

        if (string.IsNullOrWhiteSpace(kategorie))
            throw new ArgumentException("Kategorie závady je povinná.");
        if (string.IsNullOrWhiteSpace(popis))
            throw new ArgumentException("Popis závady je povinný.");

        using var uow = _storageFactory.CreateUnitOfWork();
        var mistnost = uow.Mistnosti.NajitDleId(mistnostId)
            ?? throw new InvalidOperationException($"Místnost ID {mistnostId} nebyla nalezena.");

        uow.BeginTransaction();
        try
        {
            if (omezujeProvoz)
                mistnost.OznacitKeKontrole();
            else
                mistnost.OznacitJakoPripravenou();

            uow.Mistnosti.Aktualizovat(mistnost);

            uow.Udrzba.UlozitDenik(new DenikUdrzby
            {
                MistnostId = mistnostId,
                PracovnikId = aktualniUzivatel!.Id,
                TypUkonu = "UKLID_SE_ZAVADOU",
                CasDokonceni = DateTime.Now,
                StavUkonu = omezujeProvoz ? "VYZADUJE_KONTROLU" : "DOKONCENO_SE_ZAVADOU",
                Poznamka = $"{kategorie}: {popis.Trim()}"
            });

            uow.Udrzba.UlozitZavadu(new TechnickaZavada
            {
                MistnostId = mistnostId,
                Kategorie = kategorie.Trim(),
                Popis = popis.Trim(),
                OmezujeProvoz = omezujeProvoz,
                StavZavady = "NAHLASENA",
                CasNahlaseni = DateTime.Now
            });

            uow.Rezervace.ZapsatAudit(null, aktualniUzivatel.Id, "NAHLASENI_ZAVADY",
                $"Nahlášena závada v {mistnost.KodMistnosti} ({kategorie}, omezuje provoz: {omezujeProvoz}): {popis.Trim()}");

            uow.Commit();

            return new VysledekUkliduDto
            {
                Uspech = true,
                BarvaIndikatoru = omezujeProvoz ? "ORANZOVA" : "ZELENA",
                StavPripravy = mistnost.StavPripravy,
                Zprava = omezujeProvoz
                    ? $"Úklid byl zaznamenán a byla nahlášena blokující závada ({kategorie}). Místnost {mistnost.KodMistnosti} přepnuta na VYZADUJE_KONTROLU a bylo odesláno upozornění správci."
                    : $"Úklid byl dokončen a byla zaevidována drobná závada ({kategorie}), která neomezuje provoz."
            };
        }
        catch
        {
            uow.Rollback();
            throw;
        }
    }

    public void VyresitTechnickouZavadu(Uzivatel? aktualniUzivatel, int zavadaId, int mistnostId)
    {
        AuthorizationService.EnsureCanManageServiceMode(aktualniUzivatel);

        using var uow = _storageFactory.CreateUnitOfWork();
        uow.BeginTransaction();
        try
        {
            uow.Udrzba.VyresitZavadu(zavadaId);

            var zbyleBlokujici = uow.Udrzba.NacistOtevreneZavady(mistnostId)
                .Any(z => z.Id != zavadaId && z.OmezujeProvoz && z.StavZavady == "NAHLASENA");

            if (!zbyleBlokujici)
            {
                var mistnost = uow.Mistnosti.NajitDleId(mistnostId);
                if (mistnost != null && mistnost.StavPripravy == "VYZADUJE_KONTROLU")
                {
                    mistnost.OznacitJakoPripravenou();
                    uow.Mistnosti.Aktualizovat(mistnost);
                }
            }

            uow.Rezervace.ZapsatAudit(null, aktualniUzivatel!.Id, "VYRESENI_ZAVADY",
                $"Závada ID {zavadaId} byla označena jako vyřešená.");
            uow.Commit();
        }
        catch
        {
            uow.Rollback();
            throw;
        }
    }
}
