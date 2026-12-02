using RezervaceBL.Entities;

namespace RezervaceBL.Security;

/// <summary>
/// Kontrola oprávnění podle role (RBAC) v obchodní vrstvě (BL).
/// </summary>
public static class AuthorizationService
{
    public static void EnsureAuthenticated(Uzivatel? user)
    {
        if (user == null)
            throw new UnauthorizedAccessException("Přístup odepřen: Uživatel není přihlášen.");
    }

    public static void EnsureCanViewReservation(Uzivatel? user, Rezervace rezervace)
    {
        EnsureAuthenticated(user);

        if (user!.Role == RoleUzivatele.PracovnikRecepce || user.Role == RoleUzivatele.Admin)
            return;

        if (rezervace.UzivatelId != user.Id)
            throw new UnauthorizedAccessException(
                $"Přístup odepřen: Uživatel '{user.Username}' nemůže zobrazit cizí rezervaci ID {rezervace.Id}.");
    }

    public static void EnsureCanApproveServices(Uzivatel? user)
    {
        EnsureAuthenticated(user);

        if (user!.Role != RoleUzivatele.PracovnikRecepce && user.Role != RoleUzivatele.Admin)
            throw new UnauthorizedAccessException(
                $"Přístup odepřen: Role '{user.Role}' nemá oprávnění schvalovat nebo zamítat doplňkové služby.");
    }

    public static void EnsureCanManageServiceMode(Uzivatel? user)
    {
        EnsureAuthenticated(user);

        if (user!.Role != RoleUzivatele.PracovnikRecepce && user.Role != RoleUzivatele.Admin)
            throw new UnauthorizedAccessException(
                $"Přístup odepřen: Role '{user.Role}' nemá oprávnění spravovat servisní režim místností.");
    }

    public static void EnsureCanConfirmCleaning(Uzivatel? user)
    {
        EnsureAuthenticated(user);

        if (user!.Role != RoleUzivatele.PracovnikUdrzby
            && user.Role != RoleUzivatele.PracovnikRecepce
            && user.Role != RoleUzivatele.Admin)
            throw new UnauthorizedAccessException(
                $"Přístup odepřen: Role '{user.Role}' nemá oprávnění potvrzovat úklid a údržbu místnosti.");
    }
}
