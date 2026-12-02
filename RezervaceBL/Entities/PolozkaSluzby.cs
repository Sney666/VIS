namespace RezervaceBL.Entities;

public class PolozkaSluzby : BaseEntity
{
    public int RezervaceId { get; set; }
    public int KatalogSluzebId { get; set; }
    public string NazevSluzby { get; set; } = string.Empty;
    public int PocetKusu { get; set; }
    public decimal JednotkovaCena { get; set; }
    public decimal CelkovaCena { get; set; }
    public string StavSchvaleni { get; set; } = "CEKA_NA_SCHVALENI";
    public string? PoznamkaOrganizatora { get; set; }
    public string? KomentarRecepce { get; set; }

    public void Schvalit()
    {
        if (StavSchvaleni != "CEKA_NA_SCHVALENI")
            throw new InvalidOperationException($"Položku ve stavu '{StavSchvaleni}' nelze schválit.");

        StavSchvaleni = "SCHVALENO";
        MarkUpdated();
    }

    public void Zamitnout(string duvod)
    {
        if (StavSchvaleni != "CEKA_NA_SCHVALENI")
            throw new InvalidOperationException($"Položku ve stavu '{StavSchvaleni}' nelze zamítnout.");
        if (string.IsNullOrWhiteSpace(duvod))
            throw new ArgumentException("Důvod zamítnutí musí být vyplněn.");

        StavSchvaleni = "ZAMITNUTO";
        KomentarRecepce = duvod.Trim();
        MarkUpdated();
    }
}
