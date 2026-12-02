namespace RezervaceBL.Entities;

public class KatalogSluzeb : BaseEntity
{
    public int BudovaId { get; set; }
    public string Nazev { get; set; } = string.Empty;
    public string Kategorie { get; set; } = string.Empty;
    public decimal JednotkovaCena { get; set; }
    public int DostupnyPocetKusu { get; set; }

    public bool OveritDostupnost(int pozadovanyPocet)
    {
        return pozadovanyPocet > 0 && pozadovanyPocet <= DostupnyPocetKusu;
    }

    public void RezervovatKusy(int pocet)
    {
        if (pocet <= 0)
            throw new ArgumentException("Počet kusů musí být větší než 0.");
        if (pocet > DostupnyPocetKusu)
            throw new InvalidOperationException(
                $"Položka '{Nazev}' má na skladě pouze {DostupnyPocetKusu} ks (požadováno {pocet} ks).");

        DostupnyPocetKusu -= pocet;
        MarkUpdated();
    }
}
