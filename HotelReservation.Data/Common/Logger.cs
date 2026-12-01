namespace HotelReservation.Data.Common;

// Ecrit dans logs/log_AAAA-MM-JJ.txt : "2026-12-01 14:32:10 [INFO] message"
public static class Logger
{
    private static readonly object _verrou = new object();

    public static void Info(string message)
    {
        Ecrire("INFO", message);
    }

    public static void Erreur(string message, Exception ex = null)
    {
        string texte = message;
        if (ex != null)
            texte += " | " + ex.GetType().Name + " : " + ex.Message + Environment.NewLine + ex.StackTrace;
        Ecrire("ERREUR", texte);
    }

    private static void Ecrire(string niveau, string message)
    {
        try
        {
            lock (_verrou)
            {
                string fichier = Path.Combine(Chemins.DossierLogs,
                    "log_" + DateTime.Now.ToString("yyyy-MM-dd") + ".txt");
                string ligne = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " [" + niveau + "] " + message;
                File.AppendAllText(fichier, ligne + Environment.NewLine);
            }
        }
        catch
        {
            // Un probleme de log ne doit jamais faire planter l'application.
        }
    }
}
