using System;

namespace RezervaceMistnosti
{
    public class Rezervace : BaseEntity
    {
        public int UzivatelId { get; set; }
        public int MistnostId { get; set; }
        public int PocetOsob { get; set; }
        public string Stav { get; set; }

        public Money CenaZaOsobu { get; set; } = new Money(0, "CZK");
        public DiscountPolicy Sleva { get; private set; } = new NoDiscount();

        private Uzivatel _uzivatel = null;

        public void NastavUzivatele(Uzivatel u)
        {
            _uzivatel = u;
            MarkUpdated();
        }

        public Uzivatel GetUzivatel(UnitOfWork uow)
        {
            if (_uzivatel == null)
            {
                _uzivatel = uow.UzivatelGateway.FindById(UzivatelId);
            }
            return _uzivatel;
        }

        public void NastavSlevu(DiscountPolicy sleva)
        {
            Sleva = sleva ?? new NoDiscount();
            MarkUpdated();
        }

        public void ZmenPocetOsob(int novyPocetOsob)
        {
            if (novyPocetOsob <= 0)
                throw new ArgumentException("Počet osob musí být větší než 0.");

            PocetOsob = novyPocetOsob;
            MarkUpdated();
        }

        public void ZmenStav(string novyStav)
        {
            Stav = novyStav;
            MarkUpdated();
        }

        public Money VypocitejZakladniCenu()
        {
            return CenaZaOsobu.Multiply(PocetOsob);
        }

        public Money VypocitejCelkovouCenu()
        {
            Money zakladniCena = VypocitejZakladniCenu();
            return Sleva.ApplyDiscount(zakladniCena);
        }
    }
}