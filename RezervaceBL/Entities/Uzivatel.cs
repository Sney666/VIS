using RezervaceBL.Interfaces;

namespace RezervaceBL.Entities;

public enum RoleUzivatele
{
    BeznyUzivatel,
    PracovnikRecepce,
    PracovnikUdrzby,
    Admin
}

public abstract class Uzivatel : BaseEntity
{
    public string Jmeno { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string PasswordSalt { get; set; } = string.Empty;
    public RoleUzivatele Role { get; set; } = RoleUzivatele.BeznyUzivatel;

    private List<Rezervace>? _rezervace;

    /// <summary>
    /// Lazy Load kolekce rezervací uživatele až při prvním vyžádání.
    /// </summary>
    public List<Rezervace> GetRezervace(IRezervaceMapper mapper)
    {
        _rezervace ??= mapper.NajitDleUzivatele(Id);
        return _rezervace;
    }
}

public class BeznyUzivatel : Uzivatel
{
    public string Oddeleni { get; set; } = string.Empty;
}

public class PracovnikRecepce : BeznyUzivatel
{
    public string PridelenaBudova { get; set; } = string.Empty;
    public int UrovenPristupu { get; set; } = 2;

    public PracovnikRecepce()
    {
        Role = RoleUzivatele.PracovnikRecepce;
    }
}

public class PracovnikUdrzby : Uzivatel
{
    public string Smena { get; set; } = "Ranní";

    public PracovnikUdrzby()
    {
        Role = RoleUzivatele.PracovnikUdrzby;
    }
}
