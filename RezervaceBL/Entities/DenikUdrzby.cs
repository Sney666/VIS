namespace RezervaceBL.Entities;

public class DenikUdrzby : BaseEntity
{
    public int MistnostId { get; set; }
    public int PracovnikId { get; set; }
    public string JmenoPracovnika { get; set; } = string.Empty;
    public string TypUkonu { get; set; } = "UKLID_A_PRIPRAVA";
    public DateTime CasDokonceni { get; set; } = DateTime.Now;
    public string StavUkonu { get; set; } = "DOKONCENO";
    public string? Poznamka { get; set; }
}
