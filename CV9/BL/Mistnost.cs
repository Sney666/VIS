namespace RezervaceMistnosti
{
    public class Mistnost : BaseEntity
    {
        public string Nazev { get; set; } = string.Empty;
        public string Budova { get; set; } = "Budova A";
        public int Kapacita { get; set; }
        public string StavMistnosti { get; set; } = "VOLNA";
        public Rozmery Rozmery { get; set; } = new Rozmery();
    }
}