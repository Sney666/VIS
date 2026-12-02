namespace RezervaceBL.Entities;

public class Budova : BaseEntity
{
    public string Nazev { get; set; } = string.Empty;
    public string Adresa { get; set; } = string.Empty;
    public string Mesto { get; set; } = string.Empty;
    public List<Mistnost> Mistnosti { get; set; } = new();

    public List<Mistnost> NajdiVolneMistnosti(int minimalniKapacita)
    {
        return Mistnosti
            .Where(m => m.StavMistnosti == "VOLNA" && m.Kapacita >= minimalniKapacita)
            .OrderBy(m => m.Kapacita)
            .ToList();
    }
}
