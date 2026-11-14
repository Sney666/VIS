namespace RezervaceMistnosti
{
    public class Rozmery
    {
        public int Delka { get; set; }
        public int Sirka { get; set; }

        public int SpocitejPlochu() => Delka * Sirka;
    }
}