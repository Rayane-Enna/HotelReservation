using System.IO;
using System.Windows;
using HotelReservation.Data.Common;
using HotelReservation.Data.Services;

namespace HotelReservation.Desktop;

public partial class App : Application
{
    public App()
    {
        // Tache 3 : parametres SMTP (fichier email.json a la racine, non versionne).
        EmailConfig.Charger(Path.Combine(Chemins.Racine, "email.json"));
    }
}
