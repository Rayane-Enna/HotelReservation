using System.Security.Claims;

namespace HotelReservation.Web.Helpers;

public static class ClaimsExtensions
{
    // Id du client connecte (claim NameIdentifier), 0 si personne n'est connecte.
    public static int GetClientId(this ClaimsPrincipal user)
    {
        string valeur = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return int.TryParse(valeur, out int id) ? id : 0;
    }
}
