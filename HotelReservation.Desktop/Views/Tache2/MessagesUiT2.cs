using System.Globalization;
using System.Text;
using System.Windows;
using HotelReservation.Data.Common;

namespace HotelReservation.Desktop.Views.Tache2;

// Boites de dialogue et aides de saisie communes aux ecrans de la Tache 2.
internal static class MessagesUiT2
{
    public static void Info(string message)
    {
        MessageBox.Show(message, "Information", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    public static void Attention(string message)
    {
        MessageBox.Show(message, "Attention", MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    public static void Erreur(Exception ex)
    {
        if (ex is InvalidOperationException)
        {
            Attention(ex.Message);
            return;
        }
        Logger.Erreur("Erreur dans un écran de la Tâche 2", ex);
        MessageBox.Show("Une erreur est survenue : " + ex.Message, "Erreur",
            MessageBoxButton.OK, MessageBoxImage.Error);
    }

    public static bool Confirmer(string question)
    {
        return MessageBox.Show(question, "Confirmation", MessageBoxButton.YesNo,
            MessageBoxImage.Question) == MessageBoxResult.Yes;
    }

    // Accepte "," ou "." pour les prix saisis en WPF.
    public static bool TryParseDecimal(string texte, out decimal valeur)
    {
        valeur = 0m;
        if (string.IsNullOrWhiteSpace(texte)) return false;
        string nettoye = texte.Trim().Replace(" ", "");
        if (decimal.TryParse(nettoye, NumberStyles.Number, CultureInfo.CurrentCulture, out valeur))
            return true;
        return decimal.TryParse(nettoye.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out valeur);
    }

    public static void ResultatImport(ImportResultat r)
    {
        var sb = new StringBuilder();
        sb.AppendLine(r.Importes + " importée(s), " + r.Ignores + " ignorée(s).");
        if (r.Erreurs.Count > 0)
        {
            sb.AppendLine();
            foreach (string e in r.Erreurs.Take(15)) sb.AppendLine(e);
            if (r.Erreurs.Count > 15) sb.AppendLine("... et " + (r.Erreurs.Count - 15) + " autre(s) erreur(s).");
        }
        MessageBox.Show(sb.ToString(), "Résultat de l'import CSV", MessageBoxButton.OK,
            r.Erreurs.Count > 0 ? MessageBoxImage.Warning : MessageBoxImage.Information);
    }
}
