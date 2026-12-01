using HotelReservation.Data.Models;

namespace HotelReservation.Data.Repositories;

// Proprietaire : TACHE 2
// Table Chambres.
public class ChambreRepository
{
    // TODO Tache 2 : remplacer le corps provisoire par la vraie implementation (signature a ne pas changer).
    public Chambre GetById(int id)
    {
        return null;
    }

    // Chambres libres sur la periode [arrivee, depart) : regles de la partie 3 de la specification.
    public List<Chambre> GetChambresLibres(DateTime arrivee, DateTime depart, int? typeChambreId, int nbPersonnes)
    {
        return new List<Chambre>();
    }

    public bool EstLibre(int chambreId, DateTime arrivee, DateTime depart)
    {
        return true; // provisoire
    }
}
