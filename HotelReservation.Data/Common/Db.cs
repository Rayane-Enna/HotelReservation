using System.Data.SqlClient;

namespace HotelReservation.Data.Common;

public static class Db
{
    // Chaine de connexion par defaut. Le site web peut la remplacer via appsettings.json.
    public static string ConnectionString { get; set; } =
        @"Server=.\SQLEXPRESS;Database=HotelDB;Trusted_Connection=True;";

    // Ouvre et retourne une connexion. L'appelant la ferme avec "using".
    public static SqlConnection Ouvrir()
    {
        var connexion = new SqlConnection(ConnectionString);
        connexion.Open();
        return connexion;
    }
}
