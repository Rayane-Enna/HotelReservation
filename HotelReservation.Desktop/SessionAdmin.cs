using HotelReservation.Data.Common;
using HotelReservation.Data.Models;

namespace HotelReservation.Desktop;

// Personnel connecte dans le back-office (rempli par LoginWindow).
public static class SessionAdmin
{
    public static Utilisateur Utilisateur { get; set; }

    public static bool EstAdmin => Utilisateur != null && Utilisateur.Role == Constantes.Roles.Admin;
}
