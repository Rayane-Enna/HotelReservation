using System.Data.SqlClient;
using HotelReservation.Data.Common;
using HotelReservation.Data.Models;

namespace HotelReservation.Data.Repositories;

// Proprietaire : TACHE 2
// Table Indisponibilites : periodes de blocage d'une chambre (travaux, maintenance...).
public class IndisponibiliteRepository
{
    private static Indisponibilite Lire(SqlDataReader r)
    {
        return new Indisponibilite
        {
            Id = Convert.ToInt32(r["Id"]),
            ChambreId = Convert.ToInt32(r["ChambreId"]),
            DateDebut = Convert.ToDateTime(r["DateDebut"]).Date,
            DateFin = Convert.ToDateTime(r["DateFin"]).Date,
            Motif = SqlOutils.Texte(r["Motif"])
        };
    }

    public Indisponibilite GetById(int id)
    {
        try
        {
            using var cn = Db.Ouvrir();
            using var cmd = new SqlCommand(
                "SELECT Id, ChambreId, DateDebut, DateFin, Motif FROM Indisponibilites WHERE Id = @id", cn);
            cmd.Parameters.AddWithValue("@id", id);
            using var r = cmd.ExecuteReader();
            return r.Read() ? Lire(r) : null;
        }
        catch (Exception ex)
        {
            Logger.Erreur("IndisponibiliteRepository.GetById", ex);
            throw;
        }
    }

    public List<Indisponibilite> GetByChambre(int chambreId)
    {
        var liste = new List<Indisponibilite>();
        try
        {
            using var cn = Db.Ouvrir();
            using var cmd = new SqlCommand(
                "SELECT Id, ChambreId, DateDebut, DateFin, Motif FROM Indisponibilites " +
                "WHERE ChambreId = @chambreId ORDER BY DateDebut DESC, Id DESC", cn);
            cmd.Parameters.AddWithValue("@chambreId", chambreId);
            using var r = cmd.ExecuteReader();
            while (r.Read()) liste.Add(Lire(r));
        }
        catch (Exception ex)
        {
            Logger.Erreur("IndisponibiliteRepository.GetByChambre", ex);
            throw;
        }
        return liste;
    }

    public int Ajouter(Indisponibilite ind)
    {
        if (ind == null) throw new ArgumentNullException(nameof(ind));
        if (ind.ChambreId <= 0)
            throw new InvalidOperationException("La chambre est obligatoire.");
        if (ind.DateFin.Date < ind.DateDebut.Date)
            throw new InvalidOperationException("La date de fin doit être supérieure ou égale à la date de début.");

        try
        {
            using var cn = Db.Ouvrir();
            using var cmd = new SqlCommand(
                "INSERT INTO Indisponibilites (ChambreId, DateDebut, DateFin, Motif) " +
                "VALUES (@chambreId, @debut, @fin, @motif); SELECT SCOPE_IDENTITY();", cn);
            cmd.Parameters.AddWithValue("@chambreId", ind.ChambreId);
            cmd.Parameters.AddWithValue("@debut", ind.DateDebut.Date);
            cmd.Parameters.AddWithValue("@fin", ind.DateFin.Date);
            cmd.Parameters.AddWithValue("@motif", SqlOutils.Valeur(ind.Motif));

            int id = Convert.ToInt32(cmd.ExecuteScalar());
            ind.Id = id;
            Logger.Info("Indisponibilité ajoutée : chambre " + ind.ChambreId +
                        " (" + ind.DateDebut.ToString("yyyy-MM-dd") + " au " + ind.DateFin.ToString("yyyy-MM-dd") + ")");
            return id;
        }
        catch (Exception ex)
        {
            if (!(ex is InvalidOperationException)) Logger.Erreur("IndisponibiliteRepository.Ajouter", ex);
            throw;
        }
    }

    public bool Supprimer(int id)
    {
        try
        {
            using var cn = Db.Ouvrir();
            using var cmd = new SqlCommand("DELETE FROM Indisponibilites WHERE Id = @id", cn);
            cmd.Parameters.AddWithValue("@id", id);
            int n = cmd.ExecuteNonQuery();
            if (n > 0) Logger.Info("Indisponibilité supprimée : id=" + id);
            return n > 0;
        }
        catch (Exception ex)
        {
            Logger.Erreur("IndisponibiliteRepository.Supprimer", ex);
            throw;
        }
    }
}
