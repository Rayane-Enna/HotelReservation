using HotelReservation.Data.Common;
using HotelReservation.Data.Models;
using HotelReservation.Data.Repositories;

namespace HotelReservation.Data.Services;

// Proprietaire : TACHE 2
// Calcul du prix d'un sejour selon les tarifs saisonniers et le prix de base.
public class TarifService
{
    private readonly TypeChambreRepository _types = new TypeChambreRepository();
    private readonly TarifRepository _tarifs = new TarifRepository();

    // CONTRAT 4.5 : somme des prix des nuits [arrivee, depart) (le jour de depart n'est pas compte).
    // Pour chaque nuit d : si un tarif verifie DateDebut <= d <= DateFin, on prend son PrixNuit
    // (si plusieurs, celui dont DateDebut est la plus recente) ; sinon TypesChambre.PrixBase.
    public decimal CalculerPrixSejour(int typeChambreId, DateTime arrivee, DateTime depart)
    {
        DateTime debut = arrivee.Date;
        DateTime fin = depart.Date;
        if (fin <= debut) return 0m;

        try
        {
            TypeChambre type = _types.GetById(typeChambreId);
            if (type == null)
                throw new InvalidOperationException("Type de chambre introuvable.");

            List<Tarif> tarifs = _tarifs.GetByType(typeChambreId);
            decimal total = 0m;

            for (DateTime nuit = debut; nuit < fin; nuit = nuit.AddDays(1))
            {
                Tarif applicable = null;
                foreach (var t in tarifs)
                {
                    if (t.DateDebut.Date <= nuit && nuit <= t.DateFin.Date)
                    {
                        if (applicable == null || t.DateDebut.Date > applicable.DateDebut.Date ||
                            (t.DateDebut.Date == applicable.DateDebut.Date && t.Id > applicable.Id))
                        {
                            applicable = t;
                        }
                    }
                }
                total += applicable != null ? applicable.PrixNuit : type.PrixBase;
            }

            return total;
        }
        catch (Exception ex)
        {
            if (!(ex is InvalidOperationException)) Logger.Erreur("TarifService.CalculerPrixSejour", ex);
            throw;
        }
    }
}
