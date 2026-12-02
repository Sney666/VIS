using System;
using System.Collections.Generic;

namespace RezervaceMistnosti
{
    public abstract class Uzivatel : BaseEntity
    {
        public string Jmeno { get; set; }
        public string Email { get; set; }
        public string TypUctu { get; set; }
        public string Username { get; set; }
        public string PasswordHash { get; set; }
        public string PasswordSalt { get; set; }
        public RoleUzivatele Role { get; set; } = RoleUzivatele.BeznyUzivatel;

        private List<Rezervace> _rezervace = null;

        public List<Rezervace> GetRezervace(UnitOfWork uow)
        {
            if (_rezervace == null)
            {
                Console.WriteLine($"[Lazy Load] Načítám kolekci rezervací pro uživatele ID {Id} z DB...");
                _rezervace = uow.RezervaceGateway.FindByUzivatelId(Id);
            }
            return _rezervace;
        }
    }

    public class BeznyUzivatel : Uzivatel
    {
        public string Oddeleni { get; set; }
    }

    public class PracovnikRecepce : BeznyUzivatel
    {
        public string PridelenaBudova { get; set; }
        public int UrovenPristupu { get; set; }

        public PracovnikRecepce()
        {
            Role = RoleUzivatele.PracovnikRecepce;
        }
    }
}