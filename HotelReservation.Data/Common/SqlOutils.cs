namespace HotelReservation.Data.Common;

// Petites fonctions utilisees par les repositories (Tache 1, utilisables par tous).
public static class SqlOutils
{
    // Texte vide -> NULL en base, sinon texte sans espaces autour.
    public static object Valeur(string texte)
    {
        if (string.IsNullOrWhiteSpace(texte)) return DBNull.Value;
        return texte.Trim();
    }

    // Valeur lue en base -> string (null si la colonne est NULL).
    public static string Texte(object valeur)
    {
        if (valeur == null || valeur == DBNull.Value) return null;
        return valeur.ToString();
    }

    // Motif pour LIKE : "ben" -> "%ben%"
    public static string Like(string texte)
    {
        return "%" + texte.Trim() + "%";
    }
}
