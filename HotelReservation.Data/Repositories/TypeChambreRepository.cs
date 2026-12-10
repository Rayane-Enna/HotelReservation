using System.Data.SqlClient;
using HotelReservation.Data.Common;
using HotelReservation.Data.Models;

namespace HotelReservation.Data.Repositories;

// Proprietaire : TACHE 2
// Table TypesChambre : CRUD, recherche, tri, pagination.
public class TypeChambreRepository
{
    private static readonly Dictionary<string, string> TrisAutorises =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "Nom", "Nom" },
            { "Capacite", "Capacite" },
            { "PrixBase", "PrixBase" }
        };

    private static TypeChambre Lire(SqlDataReader r)
    {
        return new TypeChambre
        {
            Id = Convert.ToInt32(r["Id"]),
            Nom = SqlOutils.Texte(r["Nom"]),
            Description = SqlOutils.Texte(r["Description"]),
            Capacite = Convert.ToInt32(r["Capacite"]),
            PrixBase = Convert.ToDecimal(r["PrixBase"])
        };
    }

    private static string Tri(string colonneTri, bool croissant)
    {
        string colonne = TrisAutorises.TryGetValue(colonneTri ?? "", out var autorise) ? autorise : "Nom";
        return " ORDER BY " + colonne + (croissant ? " ASC" : " DESC") + ", Id ASC";
    }

    // Retourne le type avec ses images (image principale en premier), ou null.
    public TypeChambre GetById(int id)
    {
        try
        {
            using var cn = Db.Ouvrir();
            using var cmd = new SqlCommand(
                "SELECT Id, Nom, Description, Capacite, PrixBase FROM TypesChambre WHERE Id = @id", cn);
            cmd.Parameters.AddWithValue("@id", id);
            using var r = cmd.ExecuteReader();
            if (!r.Read()) return null;
            var type = Lire(r);
            type.Images = new ImageChambreRepository().GetByType(type.Id);
            return type;
        }
        catch (Exception ex)
        {
            Logger.Erreur("TypeChambreRepository.GetById", ex);
            throw;
        }
    }

    public TypeChambre GetByNom(string nom)
    {
        if (string.IsNullOrWhiteSpace(nom)) return null;
        try
        {
            using var cn = Db.Ouvrir();
            using var cmd = new SqlCommand(
                "SELECT Id, Nom, Description, Capacite, PrixBase FROM TypesChambre WHERE LOWER(Nom) = LOWER(@nom)", cn);
            cmd.Parameters.AddWithValue("@nom", nom.Trim());
            using var r = cmd.ExecuteReader();
            return r.Read() ? Lire(r) : null;
        }
        catch (Exception ex)
        {
            Logger.Erreur("TypeChambreRepository.GetByNom", ex);
            throw;
        }
    }

    public bool NomExiste(string nom, int? idAExclure = null)
    {
        if (string.IsNullOrWhiteSpace(nom)) return false;
        try
        {
            using var cn = Db.Ouvrir();
            string sql = "SELECT COUNT(*) FROM TypesChambre WHERE LOWER(Nom) = LOWER(@nom)";
            if (idAExclure.HasValue) sql += " AND Id <> @exclu";
            using var cmd = new SqlCommand(sql, cn);
            cmd.Parameters.AddWithValue("@nom", nom.Trim());
            if (idAExclure.HasValue) cmd.Parameters.AddWithValue("@exclu", idAExclure.Value);
            return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
        }
        catch (Exception ex)
        {
            Logger.Erreur("TypeChambreRepository.NomExiste", ex);
            throw;
        }
    }

    public int Ajouter(TypeChambre t)
    {
        Valider(t, null);
        try
        {
            using var cn = Db.Ouvrir();
            using var cmd = new SqlCommand(
                "INSERT INTO TypesChambre (Nom, Description, Capacite, PrixBase) " +
                "VALUES (@nom, @desc, @cap, @prix); SELECT SCOPE_IDENTITY();", cn);
            cmd.Parameters.AddWithValue("@nom", t.Nom.Trim());
            cmd.Parameters.AddWithValue("@desc", SqlOutils.Valeur(t.Description));
            cmd.Parameters.AddWithValue("@cap", t.Capacite);
            cmd.Parameters.AddWithValue("@prix", t.PrixBase);

            int id = Convert.ToInt32(cmd.ExecuteScalar());
            t.Id = id;
            Logger.Info("Type de chambre créé : " + t.Nom.Trim() + " (id=" + id + ")");
            return id;
        }
        catch (Exception ex)
        {
            if (!(ex is InvalidOperationException)) Logger.Erreur("TypeChambreRepository.Ajouter", ex);
            throw;
        }
    }

    public bool Modifier(TypeChambre t)
    {
        if (t == null || t.Id <= 0) throw new InvalidOperationException("Type de chambre invalide.");
        Valider(t, t.Id);
        try
        {
            using var cn = Db.Ouvrir();
            using var cmd = new SqlCommand(
                "UPDATE TypesChambre SET Nom = @nom, Description = @desc, Capacite = @cap, PrixBase = @prix " +
                "WHERE Id = @id", cn);
            cmd.Parameters.AddWithValue("@nom", t.Nom.Trim());
            cmd.Parameters.AddWithValue("@desc", SqlOutils.Valeur(t.Description));
            cmd.Parameters.AddWithValue("@cap", t.Capacite);
            cmd.Parameters.AddWithValue("@prix", t.PrixBase);
            cmd.Parameters.AddWithValue("@id", t.Id);

            int n = cmd.ExecuteNonQuery();
            if (n > 0) Logger.Info("Type de chambre modifié : " + t.Nom.Trim() + " (id=" + t.Id + ")");
            return n > 0;
        }
        catch (Exception ex)
        {
            if (!(ex is InvalidOperationException)) Logger.Erreur("TypeChambreRepository.Modifier", ex);
            throw;
        }
    }

    // Echoue avec un message clair s'il reste des chambres de ce type.
    public bool Supprimer(int id)
    {
        try
        {
            using var cn = Db.Ouvrir();
            using (var ctrl = new SqlCommand("SELECT COUNT(*) FROM Chambres WHERE TypeChambreId = @id", cn))
            {
                ctrl.Parameters.AddWithValue("@id", id);
                int nbChambres = Convert.ToInt32(ctrl.ExecuteScalar());
                if (nbChambres > 0)
                    throw new InvalidOperationException(
                        "Impossible de supprimer ce type : " + nbChambres + " chambre(s) y sont encore rattachée(s).");
            }

            // Recuperer les fichiers images avant la suppression en cascade.
            var images = new ImageChambreRepository().GetByType(id);

            using var cmd = new SqlCommand("DELETE FROM TypesChambre WHERE Id = @id", cn);
            cmd.Parameters.AddWithValue("@id", id);
            int n = cmd.ExecuteNonQuery();
            if (n > 0)
            {
                foreach (var img in images) ImageChambreRepository.SupprimerFichier(img.Chemin);
                Logger.Info("Type de chambre supprimé : id=" + id);
            }
            return n > 0;
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            throw new InvalidOperationException("Impossible de supprimer ce type car des chambres y sont rattachées.");
        }
        catch (Exception ex)
        {
            if (!(ex is InvalidOperationException)) Logger.Erreur("TypeChambreRepository.Supprimer", ex);
            throw;
        }
    }

    public List<TypeChambre> ListerTous()
    {
        var liste = new List<TypeChambre>();
        try
        {
            using var cn = Db.Ouvrir();
            using var cmd = new SqlCommand(
                "SELECT Id, Nom, Description, Capacite, PrixBase FROM TypesChambre ORDER BY Nom ASC", cn);
            using var r = cmd.ExecuteReader();
            while (r.Read()) liste.Add(Lire(r));
        }
        catch (Exception ex)
        {
            Logger.Erreur("TypeChambreRepository.ListerTous", ex);
            throw;
        }
        return liste;
    }

    public PageResult<TypeChambre> Lister(string recherche, string colonneTri, bool croissant, int page, int taille)
    {
        var resultat = new PageResult<TypeChambre>
        {
            Page = Math.Max(1, page),
            Taille = taille <= 0 ? 10 : taille
        };

        string where = "";
        if (!string.IsNullOrWhiteSpace(recherche))
            where = " WHERE Nom LIKE @r OR Description LIKE @r";

        string sql = "SELECT Id, Nom, Description, Capacite, PrixBase, COUNT(*) OVER() AS Total " +
                     "FROM TypesChambre" + where + Tri(colonneTri, croissant) +
                     " OFFSET @offset ROWS FETCH NEXT @taille ROWS ONLY";

        try
        {
            using var cn = Db.Ouvrir();
            using var cmd = new SqlCommand(sql, cn);
            if (!string.IsNullOrWhiteSpace(recherche))
                cmd.Parameters.AddWithValue("@r", SqlOutils.Like(recherche));
            cmd.Parameters.AddWithValue("@offset", (resultat.Page - 1) * resultat.Taille);
            cmd.Parameters.AddWithValue("@taille", resultat.Taille);

            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                resultat.Items.Add(Lire(r));
                if (resultat.Total == 0) resultat.Total = Convert.ToInt32(r["Total"]);
            }
        }
        catch (Exception ex)
        {
            Logger.Erreur("TypeChambreRepository.Lister", ex);
            throw;
        }
        return resultat;
    }

    private void Valider(TypeChambre t, int? idAExclure)
    {
        if (t == null) throw new ArgumentNullException(nameof(t));
        if (string.IsNullOrWhiteSpace(t.Nom))
            throw new InvalidOperationException("Le nom du type de chambre est obligatoire.");
        if (t.Nom.Trim().Length > 100)
            throw new InvalidOperationException("Le nom ne doit pas dépasser 100 caractères.");
        if (t.Capacite <= 0)
            throw new InvalidOperationException("La capacité doit être un entier strictement positif.");
        if (t.PrixBase < 0)
            throw new InvalidOperationException("Le prix de base doit être supérieur ou égal à 0.");
        if (NomExiste(t.Nom, idAExclure))
            throw new InvalidOperationException("Un type de chambre portant ce nom existe déjà.");
    }
}
