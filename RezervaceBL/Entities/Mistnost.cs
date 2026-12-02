namespace RezervaceBL.Entities;

public class Mistnost : BaseEntity
{
    public int BudovaId { get; set; }
    public string KodMistnosti { get; set; } = string.Empty;
    public string Nazev { get; set; } = string.Empty;
    public string Budova { get; set; } = string.Empty;
    public string Patro { get; set; } = string.Empty;
    public int Kapacita { get; set; }
    public string StavMistnosti { get; set; } = "VOLNA";
    public string StavPripravy { get; set; } = "PRIPRAVENA";
    public DateTime? PosledniUklidCas { get; set; }
    public DateTime? OdstavkaOd { get; set; }
    public DateTime? OdstavkaDo { get; set; }
    public string? DuvodOdstavky { get; set; }
    public string Vybaveni { get; set; } = string.Empty;
    public Rozmery Rozmery { get; set; } = new();

    public bool JeDostupna(DateTime casOd, DateTime casDo, IEnumerable<Rezervace> existujiciRezervace)
    {
        if (StavMistnosti != "VOLNA")
            return false;

        return !existujiciRezervace.Any(r => r.MistnostId == Id && r.KolidujeS(casOd, casDo));
    }

    public void AktivovatServisniRezim(DateTime od, DateTime doCas, string duvod)
    {
        if (doCas <= od)
            throw new ArgumentException("Konec odstávky musí být pozdější než začátek.");
        if (string.IsNullOrWhiteSpace(duvod))
            throw new ArgumentException("Důvod servisního režimu je povinný.");

        StavMistnosti = "SERVISNI_REZIM";
        OdstavkaOd = od;
        OdstavkaDo = doCas;
        DuvodOdstavky = duvod.Trim();
        MarkUpdated();
    }

    public void UkoncitServisniRezim()
    {
        StavMistnosti = "VOLNA";
        OdstavkaOd = null;
        OdstavkaDo = null;
        DuvodOdstavky = null;
        MarkUpdated();
    }

    public void OznacitJakoPripravenou()
    {
        StavPripravy = "PRIPRAVENA";
        PosledniUklidCas = DateTime.Now;
        MarkUpdated();
    }

    public void OznacitKeKontrole()
    {
        StavPripravy = "VYZADUJE_KONTROLU";
        PosledniUklidCas = DateTime.Now;
        MarkUpdated();
    }
}
