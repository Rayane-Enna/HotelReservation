namespace HotelReservation.Data.Common;

public static class Chemins
{
    private static string _racine;

    // Dossier qui contient HotelReservation.sln (on remonte depuis le dossier de l'exe).
    public static string Racine
    {
        get
        {
            if (_racine == null) _racine = TrouverRacine();
            return _racine;
        }
    }

    private static string TrouverRacine()
    {
        var dossier = new DirectoryInfo(AppContext.BaseDirectory);
        while (dossier != null)
        {
            if (File.Exists(Path.Combine(dossier.FullName, "HotelReservation.sln")))
                return dossier.FullName;
            dossier = dossier.Parent;
        }
        return AppContext.BaseDirectory;
    }

    private static string Creer(string chemin)
    {
        Directory.CreateDirectory(chemin);
        return chemin;
    }

    public static string DossierLogs => Creer(Path.Combine(Racine, "logs"));
    public static string DossierPdf => Creer(Path.Combine(Racine, "Fichiers", "pdf"));
    public static string DossierImages =>
        Creer(Path.Combine(Racine, "HotelReservation.Web", "wwwroot", "images", "chambres"));
}
