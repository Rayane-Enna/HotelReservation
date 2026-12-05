using System.Text.RegularExpressions;

namespace HotelReservation.Data.Common;

// Controles de saisie communs (back-office, site web, import CSV).
// Nom "Verifications" et pas "Validation" pour ne pas entrer en conflit avec WPF.
public static class Verifications
{
    private static readonly Regex _email = new Regex(@"^[^@\s;]+@[^@\s;]+\.[^@\s;]+$");

    public static bool EmailValide(string email)
    {
        if (string.IsNullOrWhiteSpace(email)) return false;
        email = email.Trim();
        return email.Length <= 150 && _email.IsMatch(email);
    }

    public static bool MotDePasseValide(string motDePasse)
    {
        return motDePasse != null && motDePasse.Length >= 8;
    }
}
