using System;
using System.Collections.Generic;

namespace RezervaceMistnosti
{
    public class Rezervace : BaseEntity
    {
        public string CisloRezervace { get; private set; }
        public int UzivatelId { get; set; }
        public int MistnostId { get; set; }

        public int PocetOsob { get; set; }
        public string Stav { get; set; } = "NOVA";
        public string? PrioritniToken { get; set; }

        public Money CenaZaOsobu { get; set; } = new Money(0, "CZK");
        public DiscountPolicy Sleva { get; private set; } = new NoDiscount();

        private Uzivatel? _uzivatel = null;
        private readonly List<IReservationObserver> _observers = new List<IReservationObserver>();

        public Rezervace()
        {
            CisloRezervace = AuditLogger.GetInstance().GetNextReservationNumber();
        }

        public void Attach(IReservationObserver observer)
        {
            if (observer != null && !_observers.Contains(observer))
                _observers.Add(observer);
        }

        public void Detach(IReservationObserver observer)
        {
            _observers.Remove(observer);
        }

        private void NotifyObservers()
        {
            foreach (var observer in _observers)
                observer.Update(this);
        }

        public void ZmenStav(string novyStav, string? prioritniToken = null)
        {
            if (string.IsNullOrWhiteSpace(novyStav) || Stav == novyStav)
                return;

            Stav = novyStav;
            if (prioritniToken != null)
                PrioritniToken = prioritniToken;

            MarkUpdated();
            AuditLogger.GetInstance().Log($"Rezervace {CisloRezervace} změnila stav na: {Stav}");
            NotifyObservers();
        }

        public void NastavUzivatele(Uzivatel u)
        {
            _uzivatel = u;
            MarkUpdated();
        }

        public Uzivatel? GetUzivatel(UnitOfWork uow)
        {
            if (_uzivatel == null && UzivatelId != 0)
                _uzivatel = uow.UzivatelGateway.FindById(UzivatelId);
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

        public Money VypocitejZakladniCenu() => CenaZaOsobu.Multiply(PocetOsob);
        public Money VypocitejCelkovouCenu() => Sleva.ApplyDiscount(VypocitejZakladniCenu());
    }
}