namespace RezervaceMistnosti
{
    public class Mistnost : BaseEntity
    {
        public string Nazev { get; set; }
        public int Kapacita { get; set; }
        public Rozmery Rozmery { get; set; }
    }
}