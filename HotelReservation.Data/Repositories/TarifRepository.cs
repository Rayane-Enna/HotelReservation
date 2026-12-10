using System.Data.SqlClient;
using HotelReservation.Data.Common;
using HotelReservation.Data.Models;

namespace HotelReservation.Data.Repositories;

// Proprietaire : TACHE 2
// Table Tarifs : tarifs saisonniers par type de chambre.
public class TarifRepository
{
    private static Tarif Lire(SqlDataReader r)
    {
        return new Tarif
        {
            Id = Convert.ToInt32(r["Id"]),
            TypeChambreId = Convert.ToInt32(r["TypeChambreId"]),
            DateDebut = Convert.ToDateTime(r["DateDebut"]).Date,
            DateFin = Convert.ToDateTime(r["DateFin"]).Date,
            PrixNuit = Convert.ToDecimal(r["PrixNuit"]),
            Libelle = SqlOutils.Texte(r["Libelle"])
        };
    }

    public Tarif GetById(int id)
    {
        try
        {
            using var cn = Db.Ouvrir();
            using var cmd = new SqlCommand(
                "SELECT Id, TypeChambreId, DateDebut, DateFin, PrixNuit, Libelle FROM Tarifs WHERE Id = @id", cn);
            cmd.Parameters.AddWithValue("@id", id);
            using var r = cmd.ExecuteReader();
            return r.Read() ? Lire(r) : null;
        }
        catch (Exception ex)
        {
            Logger.Erreur("TarifRepository.GetById", ex);
            throw;
        }
    }

    public List<Tarif> GetByType(int typeChambreId)
    {
        var liste = new List<Tarif>();
        try
        {
            using var cn = Db.Ouvrir();
            using var cmd = new SqlCommand(
                "SELECT Id, TypeChambreId, DateDebut, DateFin, PrixNuit, Libelle FROM Tarifs " +
                "WHERE TypeChambreId = @typeId ORDER BY DateDebut ASC, Id ASC", cn);
            cmd.Parameters.AddWithValue("@typeId", typeChambreId);
            using var r = cmd.ExecuteReader();
            while (r.Read()) liste.Add(Lire(r));
        }
        catch (Exception ex)
        {
            Logger.Erreur("TarifRepository.GetByType", ex);
            throw;
        }
        return liste;
    }

    // Tarifs a venir ou en cours pour la page detail d'une chambre (web).
    public List<Tarif> GetAVenirByType(int typeChambreId, DateTime aPartirDe)
    {
        var liste = new List<Tarif>();
        try
        {
            using var cn = Db.Ouvrir();
            using var cmd = new SqlCommand(
                "SELECT Id, TypeChambreId, DateDebut, DateFin, PrixNuit, Libelle FROM Tarifs " +
                "WHERE TypeChambreId = @typeId AND DateFin >= @jour ORDER BY DateDebut ASC, Id ASC", cn);
            cmd.Parameters.AddWithValue("@typeId", typeChambreId);
            cmd.Parameters.AddWithValue("@jour", aPartirDe.Date);
            using var r = cmd.ExecuteReader();
            while (r.Read()) liste.Add(Lire(r));
        }
        catch (Exception ex)
        {
            Logger.Erreur("TarifRepository.GetAVenirByType", ex);
            throw;
        }
        return liste;
    }

    // Deux tarifs inclusifs [D1, F1] et [D2, F2] se chevauchent ssi D1 <= F2 AND F1 >= D2.
    public bool ChevauchementExiste(int typeChambreId, DateTime debut, DateTime fin, int? idAExclure)
    {
        try
        {
            using var cn = Db.Ouvrir();
            string sql = "SELECT COUNT(*) FROM Tarifs " +
                         "WHERE TypeChambreId = @typeId AND DateDebut <= @fin AND DateFin >= @debut";
            if (idAExclure.HasValue) sql += " AND Id <> @exclu";

            using var cmd = new SqlCommand(sql, cn);
            cmd.Parameters.AddWithValue("@typeId", typeChambreId);
            cmd.Parameters.AddWithValue("@debut", debut.Date);
            cmd.Parameters.AddWithValue("@fin", fin.Date);
            if (idAExclure.HasValue) cmd.Parameters.AddWithValue("@exclu", idAExclure.Value);

            return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
        }
        catch (Exception ex)
        {
            Logger.Erreur("TarifRepository.ChevauchementExiste", ex);
            throw;
        }
    }

    public int Ajouter(Tarif t)
    {
        Valider(t, null);
        try
        {
            using var cn = Db.Ouvrir();
            using var cmd = new SqlCommand(
                "INSERT INTO Tarifs (TypeChambreId, DateDebut, DateFin, PrixNuit, Libelle) " +
                "VALUES (@typeId, @debut, @fin, @prix, @libelle); SELECT SCOPE_IDENTITY();", cn);
            cmd.Parameters.AddWithValue("@typeId", t.TypeChambreId);
            cmd.Parameters.AddWithValue("@debut", t.DateDebut.Date);
            cmd.Parameters.AddWithValue("@fin", t.DateFin.Date);
            cmd.Parameters.AddWithValue("@prix", t.PrixNuit);
            cmd.Parameters.AddWithValue("@libelle", SqlOutils.Valeur(t.Libelle));

            int id = Convert.ToInt32(cmd.ExecuteScalar());
            t.Id = id;
            Logger.Info("Tarif créé : " + (t.Libelle ?? "Sans libellé") + " (type " + t.TypeChambreId +
                        ", " + t.DateDebut.ToString("yyyy-MM-dd") + " au " + t.DateFin.ToString("yyyy-MM-dd") + ")");
            return id;
        }
        catch (Exception ex)
        {
            if (!(ex is InvalidOperationException)) Logger.Erreur("TarifRepository.Ajouter", ex);
            throw;
        }
    }

    public bool Modifier(Tarif t)
    {
        if (t == null || t.Id <= 0) throw new InvalidOperationException("Tarif invalide.");
        Valider(t, t.Id);
        try
        {
            using var cn = Db.Ouvrir();
            using var cmd = new SqlCommand(
                "UPDATE Tarifs SET TypeChambreId = @typeId, DateDebut = @debut, DateFin = @fin, " +
                "PrixNuit = @prix, Libelle = @libelle WHERE Id = @id", cn);
            cmd.Parameters.AddWithValue("@typeId", t.TypeChambreId);
            cmd.Parameters.AddWithValue("@debut", t.DateDebut.Date);
            cmd.Parameters.AddWithValue("@fin", t.DateFin.Date);
            cmd.Parameters.AddWithValue("@prix", t.PrixNuit);
            cmd.Parameters.AddWithValue("@libelle", SqlOutils.Valeur(t.Libelle));
            cmd.Parameters.AddWithValue("@id", t.Id);

            int n = cmd.ExecuteNonQuery();
            if (n > 0) Logger.Info("Tarif modifié : id=" + t.Id);
            return n > 0;
        }
        catch (Exception ex)
        {
            if (!(ex is InvalidOperationException)) Logger.Erreur("TarifRepository.Modifier", ex);
            throw;
        }
    }

    public bool Supprimer(int id)
    {
        try
        {
            using var cn = Db.Ouvrir();
            using var cmd = new SqlCommand("DELETE FROM Tarifs WHERE Id = @id", cn);
            cmd.Parameters.AddWithValue("@id", id);
            int n = cmd.ExecuteNonQuery();
            if (n > 0) Logger.Info("Tarif supprimé : id=" + id);
            return n > 0;
        }
        catch (Exception ex)
        {
            Logger.Erreur("TarifRepository.Supprimer", ex);
            throw;
        }
    }

    private void Valider(Tarif t, int? idAExclure)
    {
        if (t == null) throw new ArgumentNullException(nameof(t));
        if (t.TypeChambreId <= 0)
            throw new InvalidOperationException("Le type de chambre est obligatoire.");
        if (t.DateFin.Date < t.DateDebut.Date)
            throw new InvalidOperationException("La date de fin doit être supérieure ou égale à la date de début.");
        if (t.PrixNuit < 0)
            throw new InvalidOperationException("Le prix par nuit doit être supérieur ou égal à 0.");
        if (ChevauchementExiste(t.TypeChambreId, t.DateDebut, t.DateFin, idAExclure))
            throw new InvalidOperationException("Ce tarif chevauche un autre tarif existant pour ce type de chambre.");
    }
}
