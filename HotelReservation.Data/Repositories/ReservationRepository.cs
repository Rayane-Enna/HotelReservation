using HotelReservation.Data.Models;

namespace HotelReservation.Data.Repositories;

// Proprietaire : TACHE 3
// Table Reservations.
public class ReservationRepository
{
    // TODO Tache 3 : remplacer le corps provisoire par la vraie implementation (signature a ne pas changer).
    public List<Reservation> GetByClient(int clientId)
    {
        return new List<Reservation>();
    }

    public List<Reservation> GetArriveesDu(DateTime jour)
    {
        return new List<Reservation>();
    }

    public List<Reservation> GetDepartsDu(DateTime jour)
    {
        return new List<Reservation>();
    }

    public List<Reservation> GetEnAttenteDepuis(int jours)
    {
        return new List<Reservation>();
    }

    public int CompterChambresOccupees(DateTime jour)
    {
        return 0;
    }

    public decimal GetChiffreAffaires(DateTime debut, DateTime fin)
    {
        return 0m;
    }
}
