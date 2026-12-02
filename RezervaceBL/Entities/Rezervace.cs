using RezervaceBL.Patterns;

namespace RezervaceBL.Entities;

public class Rezervace : BaseEntity
{
    public string CisloRezervace { get; set; } = string.Empty;
    public int UzivatelId { get; set; }
    public int MistnostId { get; set; }
    public DateTime CasOd { get; set; }
    public DateTime CasDo { get; set; }
    public int PocetOsob { get; set; }
    public string UcelSchuzky { get; set; } = string.Empty;
    public string Stav { get; set; } = "NOVA";
    public bool JeVip { get; set; }
    public string? PrioritniToken { get; set; }

    public List<PolozkaSluzby> Polozky { get; set; } = new();

    private readonly List<IReservationObserver> _observers = new();

    public void PriradCisloRezervace()
    {
        if (string.IsNullOrWhiteSpace(CisloRezervace))
            CisloRezervace = AuditLogger.GetInstance().GetNextReservationNumber();
    }

    public void Attach(IReservationObserver observer)
    {
        if (observer != null && !_observers.Contains(observer))
            _observers.Add(observer);
    }

    public void Detach(IReservationObserver observer)
    {
        _observers.Remove(observer);
    }

    private void NotifyObservers()
    {
        foreach (var observer in _observers)
            observer.Update(this);
    }

    public void ZmenStav(string novyStav, string? prioritniToken = null)
    {
        if (string.IsNullOrWhiteSpace(novyStav) || Stav == novyStav)
            return;

        Stav = novyStav;
        if (prioritniToken != null)
            PrioritniToken = prioritniToken;

        MarkUpdated();
        AuditLogger.GetInstance().Log($"Rezervace {CisloRezervace} změnila stav na: {Stav}");
        NotifyObservers();
    }

    public PolozkaSluzby PridatPolozku(KatalogSluzeb sluzba, int pocetKusu, string? poznamka = null)
    {
        if (pocetKusu <= 0)
            throw new ArgumentException("Počet kusů služby musí být větší než 0.");
        if (!sluzba.OveritDostupnost(pocetKusu))
            throw new InvalidOperationException(
                $"Položka '{sluzba.Nazev}' je dostupná pouze v počtu {sluzba.DostupnyPocetKusu} ks.");

        var polozka = new PolozkaSluzby
        {
            RezervaceId = Id,
            KatalogSluzebId = sluzba.Id,
            NazevSluzby = sluzba.Nazev,
            PocetKusu = pocetKusu,
            JednotkovaCena = sluzba.JednotkovaCena,
            CelkovaCena = sluzba.JednotkovaCena * pocetKusu,
            StavSchvaleni = "CEKA_NA_SCHVALENI",
            PoznamkaOrganizatora = poznamka?.Trim()
        };

        Polozky.Add(polozka);
        MarkUpdated();
        return polozka;
    }

    public bool KolidujeS(DateTime jineOd, DateTime jineDo)
    {
        if (Stav == "ZRUSENO_SERVISEM" || Stav == "ZRUSENA")
            return false;

        return CasOd < jineDo && jineOd < CasDo;
    }

    public bool JePraveProbihajiciNeboVip(DateTime nyni)
    {
        if (Stav == "ZRUSENO_SERVISEM" || Stav == "ZRUSENA")
            return false;

        return JeVip || (CasOd <= nyni && nyni <= CasDo);
    }

    public string ZrusitServisem()
    {
        string token = $"PRIO-{Guid.NewGuid():N}".Substring(0, 13).ToUpperInvariant();
        ZmenStav("ZRUSENO_SERVISEM", token);
        return token;
    }

    public void PresunoutDo(Mistnost novaMistnost)
    {
        if (novaMistnost == null)
            throw new ArgumentNullException(nameof(novaMistnost));

        MistnostId = novaMistnost.Id;
        MarkUpdated();
        AuditLogger.GetInstance().Log(
            $"Rezervace {CisloRezervace} byla okamžitě relokována do náhradní místnosti {novaMistnost.KodMistnosti}.");
    }
}
