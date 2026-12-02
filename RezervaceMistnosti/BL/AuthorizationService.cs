using System;

namespace RezervaceMistnosti
{
    public enum RoleUzivatele
    {
        BeznyUzivatel,
        PracovnikRecepce,
        Admin
    }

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
                    $"Přístup odepřen: Uživatel '{user.Username}' ({user.Role}) nemůže zobrazit cizí rezervaci ID {rezervace.Id}.");
        }

        public static void EnsureCanApproveReservation(Uzivatel? user)
        {
            EnsureAuthenticated(user);

            if (user!.Role != RoleUzivatele.PracovnikRecepce && user.Role != RoleUzivatele.Admin)
                throw new UnauthorizedAccessException(
                    $"Přístup odepřen: Role '{user.Role}' nemá oprávnění potvrzovat rezervace.");
        }

        public static void EnsureCanChangeDiscount(Uzivatel? user)
        {
            EnsureAuthenticated(user);

            if (user!.Role != RoleUzivatele.PracovnikRecepce && user.Role != RoleUzivatele.Admin)
                throw new UnauthorizedAccessException(
                    $"Přístup odepřen: Role '{user.Role}' nemá oprávnění měnit slevy.");
        }

        public static void EnsureCanRelocateRoom(Uzivatel? user)
        {
            EnsureAuthenticated(user);

            if (user!.Role != RoleUzivatele.PracovnikRecepce && user.Role != RoleUzivatele.Admin)
                throw new UnauthorizedAccessException(
                    $"Přístup odepřen: Role '{user.Role}' nemá oprávnění přesouvat rezervace do náhradních místností.");
        }
    }
}
