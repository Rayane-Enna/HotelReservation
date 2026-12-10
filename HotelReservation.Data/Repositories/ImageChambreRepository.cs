using System.Data.SqlClient;
using HotelReservation.Data.Common;
using HotelReservation.Data.Models;

namespace HotelReservation.Data.Repositories;

// Proprietaire : TACHE 2
// Table ImagesChambre : gestion des photos d'un type de chambre.
public class ImageChambreRepository
{
    private static ImageChambre Lire(SqlDataReader r)
    {
        return new ImageChambre
        {
            Id = Convert.ToInt32(r["Id"]),
            TypeChambreId = Convert.ToInt32(r["TypeChambreId"]),
            Chemin = SqlOutils.Texte(r["Chemin"]),
            EstPrincipale = Convert.ToBoolean(r["EstPrincipale"])
        };
    }

    public ImageChambre GetById(int id)
    {
        try
        {
            using var cn = Db.Ouvrir();
            using var cmd = new SqlCommand(
                "SELECT Id, TypeChambreId, Chemin, EstPrincipale FROM ImagesChambre WHERE Id = @id", cn);
            cmd.Parameters.AddWithValue("@id", id);
            using var r = cmd.ExecuteReader();
            return r.Read() ? Lire(r) : null;
        }
        catch (Exception ex)
        {
            Logger.Erreur("ImageChambreRepository.GetById", ex);
            throw;
        }
    }

    // CONTRAT 4.5 : images d'un type, l'image principale en premier.
    public List<ImageChambre> GetByType(int typeChambreId)
    {
        var liste = new List<ImageChambre>();
        try
        {
            using var cn = Db.Ouvrir();
            using var cmd = new SqlCommand(
                "SELECT Id, TypeChambreId, Chemin, EstPrincipale FROM ImagesChambre " +
                "WHERE TypeChambreId = @typeId ORDER BY EstPrincipale DESC, Id ASC", cn);
            cmd.Parameters.AddWithValue("@typeId", typeChambreId);
            using var r = cmd.ExecuteReader();
            while (r.Read()) liste.Add(Lire(r));
        }
        catch (Exception ex)
        {
            Logger.Erreur("ImageChambreRepository.GetByType", ex);
            throw;
        }
        return liste;
    }

    // Ajoute une image. Si c'est la premiere du type, elle devient principale automatiquement.
    public int Ajouter(ImageChambre i)
    {
        if (i == null) throw new ArgumentNullException(nameof(i));
        if (i.TypeChambreId <= 0) throw new InvalidOperationException("Type de chambre obligatoire.");
        if (string.IsNullOrWhiteSpace(i.Chemin)) throw new InvalidOperationException("Le nom du fichier image est obligatoire.");

        SqlTransaction tx = null;
        try
        {
            using var cn = Db.Ouvrir();
            tx = cn.BeginTransaction();

            bool estPrincipale = i.EstPrincipale;
            if (!estPrincipale)
            {
                using var ctrl = new SqlCommand(
                    "SELECT COUNT(*) FROM ImagesChambre WHERE TypeChambreId = @typeId AND EstPrincipale = 1", cn, tx);
                ctrl.Parameters.AddWithValue("@typeId", i.TypeChambreId);
                if (Convert.ToInt32(ctrl.ExecuteScalar()) == 0)
                    estPrincipale = true;
            }
            else
            {
                using var reset = new SqlCommand(
                    "UPDATE ImagesChambre SET EstPrincipale = 0 WHERE TypeChambreId = @typeId", cn, tx);
                reset.Parameters.AddWithValue("@typeId", i.TypeChambreId);
                reset.ExecuteNonQuery();
            }

            using var cmd = new SqlCommand(
                "INSERT INTO ImagesChambre (TypeChambreId, Chemin, EstPrincipale) " +
                "VALUES (@typeId, @chemin, @principale); SELECT SCOPE_IDENTITY();", cn, tx);
            cmd.Parameters.AddWithValue("@typeId", i.TypeChambreId);
            cmd.Parameters.AddWithValue("@chemin", i.Chemin.Trim());
            cmd.Parameters.AddWithValue("@principale", estPrincipale);

            int id = Convert.ToInt32(cmd.ExecuteScalar());
            tx.Commit();
            i.Id = id;
            i.EstPrincipale = estPrincipale;
            Logger.Info("Image ajoutée : " + i.Chemin + " (type " + i.TypeChambreId + ")");
            return id;
        }
        catch (Exception ex)
        {
            try { tx?.Rollback(); } catch { }
            if (!(ex is InvalidOperationException)) Logger.Erreur("ImageChambreRepository.Ajouter", ex);
            throw;
        }
    }

    // Supprime l'image en base et le fichier physique sur le disque.
    // Si l'image supprimee etait principale, la premiere restante devient principale.
    public bool Supprimer(int id)
    {
        var image = GetById(id);
        if (image == null) return false;

        SqlTransaction tx = null;
        try
        {
            using var cn = Db.Ouvrir();
            tx = cn.BeginTransaction();

            using (var cmd = new SqlCommand("DELETE FROM ImagesChambre WHERE Id = @id", cn, tx))
            {
                cmd.Parameters.AddWithValue("@id", id);
                if (cmd.ExecuteNonQuery() == 0)
                {
                    tx.Rollback();
                    return false;
                }
            }

            if (image.EstPrincipale)
            {
                using var promo = new SqlCommand(
                    "UPDATE ImagesChambre SET EstPrincipale = 1 " +
                    "WHERE Id = (SELECT TOP 1 Id FROM ImagesChambre WHERE TypeChambreId = @typeId ORDER BY Id ASC)",
                    cn, tx);
                promo.Parameters.AddWithValue("@typeId", image.TypeChambreId);
                promo.ExecuteNonQuery();
            }

            tx.Commit();
        }
        catch (Exception ex)
        {
            try { tx?.Rollback(); } catch { }
            Logger.Erreur("ImageChambreRepository.Supprimer", ex);
            throw;
        }

        SupprimerFichier(image.Chemin);
        Logger.Info("Image supprimée : " + image.Chemin + " (type " + image.TypeChambreId + ")");
        return true;
    }

    // Une seule image principale par type de chambre.
    public bool DefinirPrincipale(int imageId)
    {
        var image = GetById(imageId);
        if (image == null) return false;

        SqlTransaction tx = null;
        try
        {
            using var cn = Db.Ouvrir();
            tx = cn.BeginTransaction();

            using (var reset = new SqlCommand(
                "UPDATE ImagesChambre SET EstPrincipale = 0 WHERE TypeChambreId = @typeId", cn, tx))
            {
                reset.Parameters.AddWithValue("@typeId", image.TypeChambreId);
                reset.ExecuteNonQuery();
            }

            using (var set = new SqlCommand(
                "UPDATE ImagesChambre SET EstPrincipale = 1 WHERE Id = @id", cn, tx))
            {
                set.Parameters.AddWithValue("@id", imageId);
                set.ExecuteNonQuery();
            }

            tx.Commit();
            Logger.Info("Image principale définie : id=" + imageId + " (type " + image.TypeChambreId + ")");
            return true;
        }
        catch (Exception ex)
        {
            try { tx?.Rollback(); } catch { }
            Logger.Erreur("ImageChambreRepository.DefinirPrincipale", ex);
            throw;
        }
    }

    // Supprime le fichier physique dans Chemins.DossierImages sans faire echouer la base si absent.
    internal static void SupprimerFichier(string nomFichier)
    {
        if (string.IsNullOrWhiteSpace(nomFichier)) return;
        try
        {
            string cheminComplet = Path.Combine(Chemins.DossierImages, Path.GetFileName(nomFichier));
            if (File.Exists(cheminComplet)) File.Delete(cheminComplet);
        }
        catch (Exception ex)
        {
            Logger.Erreur("Suppression du fichier image impossible : " + nomFichier, ex);
        }
    }
}
