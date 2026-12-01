namespace HotelReservation.Data.Common;

// Resultat d'un import CSV (utilise par la Tache 1 et la Tache 2).
public class ImportResultat
{
    public int Importes { get; set; }
    public int Ignores { get; set; }
    public List<string> Erreurs { get; set; } = new List<string>();
}
