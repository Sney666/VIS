namespace RezervaceBL.Entities;

public class TechnickaZavada : BaseEntity
{
    public int MistnostId { get; set; }
    public string KodMistnosti { get; set; } = string.Empty;
    public string Kategorie { get; set; } = string.Empty;
    public string Popis { get; set; } = string.Empty;
    public bool OmezujeProvoz { get; set; }
    public string StavZavady { get; set; } = "NAHLASENA";
    public DateTime CasNahlaseni { get; set; } = DateTime.Now;

    public void OznacitJakoVyresenou()
    {
        StavZavady = "VYRESENA";
        MarkUpdated();
    }
}
