using System.Text;
using System.Windows;
using HotelReservation.Data.Common;

namespace HotelReservation.Desktop.Views.Tache1;

// Boites de dialogue communes aux ecrans de la Tache 1.
internal static class MessagesUi
{
    public static void Info(string message)
    {
        MessageBox.Show(message, "Information", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    public static void Attention(string message)
    {
        MessageBox.Show(message, "Attention", MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    // InvalidOperationException = regle metier (message deja clair). Sinon : erreur technique loggee.
    public static void Erreur(Exception ex)
    {
        if (ex is InvalidOperationException)
        {
            Attention(ex.Message);
            return;
        }
        Logger.Erreur("Erreur dans un écran de la Tâche 1", ex);
        MessageBox.Show("Une erreur est survenue : " + ex.Message, "Erreur",
            MessageBoxButton.OK, MessageBoxImage.Error);
    }

    public static bool Confirmer(string question)
    {
        return MessageBox.Show(question, "Confirmation", MessageBoxButton.YesNo,
            MessageBoxImage.Question) == MessageBoxResult.Yes;
    }

    // Affiche "X importé(s), Y ignoré(s)" + les 15 premieres erreurs.
    public static void ResultatImport(ImportResultat r)
    {
        var sb = new StringBuilder();
        sb.AppendLine(r.Importes + " importé(s), " + r.Ignores + " ignoré(s).");
        if (r.Erreurs.Count > 0)
        {
            sb.AppendLine();
            foreach (string e in r.Erreurs.Take(15)) sb.AppendLine(e);
            if (r.Erreurs.Count > 15) sb.AppendLine("... et " + (r.Erreurs.Count - 15) + " autre(s) erreur(s).");
        }
        MessageBox.Show(sb.ToString(), "Résultat de l'import", MessageBoxButton.OK,
            r.Erreurs.Count > 0 ? MessageBoxImage.Warning : MessageBoxImage.Information);
    }
}
