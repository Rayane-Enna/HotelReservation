using System.Data.SqlClient;
using HotelReservation.Data.Common;
using HotelReservation.Data.Models;

namespace HotelReservation.Data.Repositories;

// Proprietaire : TACHE 1
// Table Utilisateurs (personnel du back-office : Admin et Employe).
public class UtilisateurRepository
{
    private const string Colonnes = "Id, Nom, Prenom, Email, MotDePasseHash, Role, Actif, DateCreation";

    // Colonnes autorisees pour le tri (liste blanche : jamais de texte utilisateur dans ORDER BY).
    private static readonly Dictionary<string, string> TrisAutorises =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "Nom", "Nom" }, { "Prenom", "Prenom" }, { "Email", "Email" },
            { "Role", "Role" }, { "DateCreation", "DateCreation" }
        };

    private static Utilisateur Lire(SqlDataReader r)
    {
        return new Utilisateur
        {
            Id = Convert.ToInt32(r["Id"]),
            Nom = SqlOutils.Texte(r["Nom"]),
            Prenom = SqlOutils.Texte(r["Prenom"]),
            Email = SqlOutils.Texte(r["Email"]),
            MotDePasseHash = SqlOutils.Texte(r["MotDePasseHash"]),
            Role = SqlOutils.Texte(r["Role"]),
            Actif = Convert.ToBoolean(r["Actif"]),
            DateCreation = Convert.ToDateTime(r["DateCreation"])
        };
    }

    public Utilisateur GetById(int id)
    {
        try
        {
            using var cn = Db.Ouvrir();
            using var cmd = new SqlCommand("SELECT " + Colonnes + " FROM Utilisateurs WHERE Id = @id", cn);
            cmd.Parameters.AddWithValue("@id", id);
            using var r = cmd.ExecuteReader();
            return r.Read() ? Lire(r) : null;
        }
        catch (Exception ex)
        {
            Logger.Erreur("UtilisateurRepository.GetById", ex);
            throw;
        }
    }

    public Utilisateur GetByEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email)) return null;
        try
        {
            using var cn = Db.Ouvrir();
            using var cmd = new SqlCommand("SELECT " + Colonnes + " FROM Utilisateurs WHERE Email = @email", cn);
            cmd.Parameters.AddWithValue("@email", email.Trim());
            using var r = cmd.ExecuteReader();
            return r.Read() ? Lire(r) : null;
        }
        catch (Exception ex)
        {
            Logger.Erreur("UtilisateurRepository.GetByEmail", ex);
            throw;
        }
    }

    // Retourne l'utilisateur si e-mail + mot de passe corrects ET compte actif, sinon null.
    public Utilisateur Authentifier(string email, string motDePasse)
    {
        Utilisateur u = GetByEmail(email);
        if (u == null || !u.Actif) return null;
        string hash = Securite.Hacher(motDePasse);
        return string.Equals(u.MotDePasseHash, hash, StringComparison.OrdinalIgnoreCase) ? u : null;
    }

    // Vrai si l'e-mail est deja pris (idAExclure = l'utilisateur en cours de modification).
    public bool EmailExiste(string email, int? idAExclure)
    {
        try
        {
            using var cn = Db.Ouvrir();
            using var cmd = new SqlCommand(
                "SELECT COUNT(*) FROM Utilisateurs WHERE Email = @email AND (@id IS NULL OR Id <> @id)", cn);
            cmd.Parameters.AddWithValue("@email", (email ?? "").Trim());
            cmd.Parameters.Add("@id", System.Data.SqlDbType.Int).Value = (object)idAExclure ?? DBNull.Value;
            return (int)cmd.ExecuteScalar() > 0;
        }
        catch (Exception ex)
        {
            Logger.Erreur("UtilisateurRepository.EmailExiste", ex);
            throw;
        }
    }

    // MotDePasseHash doit deja etre hache (Securite.Hacher). Retourne le nouvel Id.
    public int Ajouter(Utilisateur u)
    {
        try
        {
            using var cn = Db.Ouvrir();
            using var cmd = new SqlCommand(
                "INSERT INTO Utilisateurs (Nom, Prenom, Email, MotDePasseHash, Role, Actif) " +
                "OUTPUT INSERTED.Id VALUES (@nom, @prenom, @email, @hash, @role, @actif)", cn);
            cmd.Parameters.AddWithValue("@nom", u.Nom.Trim());
            cmd.Parameters.AddWithValue("@prenom", u.Prenom.Trim());
            cmd.Parameters.AddWithValue("@email", u.Email.Trim());
            cmd.Parameters.AddWithValue("@hash", u.MotDePasseHash);
            cmd.Parameters.AddWithValue("@role", u.Role);
            cmd.Parameters.AddWithValue("@actif", u.Actif);
            return Convert.ToInt32(cmd.ExecuteScalar());
        }
        catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
        {
            throw new InvalidOperationException("Cet e-mail est déjà utilisé.");
        }
        catch (Exception ex)
        {
            Logger.Erreur("UtilisateurRepository.Ajouter", ex);
            throw;
        }
    }

    // Modifie nom, prenom, e-mail, role et actif (pas le mot de passe : voir ChangerMotDePasse).
    public bool Modifier(Utilisateur u)
    {
        try
        {
            using var cn = Db.Ouvrir();
            using var cmd = new SqlCommand(
                "UPDATE Utilisateurs SET Nom = @nom, Prenom = @prenom, Email = @email, Role = @role, Actif = @actif " +
                "WHERE Id = @id", cn);
            cmd.Parameters.AddWithValue("@nom", u.Nom.Trim());
            cmd.Parameters.AddWithValue("@prenom", u.Prenom.Trim());
            cmd.Parameters.AddWithValue("@email", u.Email.Trim());
            cmd.Parameters.AddWithValue("@role", u.Role);
            cmd.Parameters.AddWithValue("@actif", u.Actif);
            cmd.Parameters.AddWithValue("@id", u.Id);
            return cmd.ExecuteNonQuery() > 0;
        }
        catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
        {
            throw new InvalidOperationException("Cet e-mail est déjà utilisé.");
        }
        catch (Exception ex)
        {
            Logger.Erreur("UtilisateurRepository.Modifier", ex);
            throw;
        }
    }

    public bool ChangerMotDePasse(int id, string nouveauHash)
    {
        try
        {
            using var cn = Db.Ouvrir();
            using var cmd = new SqlCommand("UPDATE Utilisateurs SET MotDePasseHash = @hash WHERE Id = @id", cn);
            cmd.Parameters.AddWithValue("@hash", nouveauHash);
            cmd.Parameters.AddWithValue("@id", id);
            return cmd.ExecuteNonQuery() > 0;
        }
        catch (Exception ex)
        {
            Logger.Erreur("UtilisateurRepository.ChangerMotDePasse", ex);
            throw;
        }
    }

    public bool ChangerActif(int id, bool actif)
    {
        try
        {
            using var cn = Db.Ouvrir();
            using var cmd = new SqlCommand("UPDATE Utilisateurs SET Actif = @actif WHERE Id = @id", cn);
            cmd.Parameters.AddWithValue("@actif", actif);
            cmd.Parameters.AddWithValue("@id", id);
            return cmd.ExecuteNonQuery() > 0;
        }
        catch (Exception ex)
        {
            Logger.Erreur("UtilisateurRepository.ChangerActif", ex);
            throw;
        }
    }

    // Echoue (InvalidOperationException) si l'employe est lie a des reservations.
    public bool Supprimer(int id)
    {
        try
        {
            using var cn = Db.Ouvrir();
            using var cmd = new SqlCommand("DELETE FROM Utilisateurs WHERE Id = @id", cn);
            cmd.Parameters.AddWithValue("@id", id);
            return cmd.ExecuteNonQuery() > 0;
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            Logger.Info("Suppression refusée (employé lié à des réservations) : Id " + id);
            throw new InvalidOperationException("Cet employé est lié à des réservations, suppression impossible.");
        }
        catch (Exception ex)
        {
            Logger.Erreur("UtilisateurRepository.Supprimer", ex);
            throw;
        }
    }

    // Liste paginee avec recherche (nom, prenom, e-mail), filtre par role et tri.
    public PageResult<Utilisateur> Lister(string recherche, string role, string colonneTri, bool croissant, int page, int taille)
    {
        if (page < 1) page = 1;
        if (taille < 1) taille = 10;
        string tri = TrisAutorises.TryGetValue(colonneTri ?? "", out string col) ? col : "Nom";

        var conditions = new List<string>();
        if (!string.IsNullOrWhiteSpace(recherche)) conditions.Add("(Nom LIKE @r OR Prenom LIKE @r OR Email LIKE @r)");
        if (!string.IsNullOrWhiteSpace(role)) conditions.Add("Role = @role");
        string where = conditions.Count > 0 ? " WHERE " + string.Join(" AND ", conditions) : "";

        var resultat = new PageResult<Utilisateur> { Page = page, Taille = taille };
        try
        {
            using var cn = Db.Ouvrir();
            using (var cmd = new SqlCommand("SELECT COUNT(*) FROM Utilisateurs" + where, cn))
            {
                AjouterFiltres(cmd, recherche, role);
                resultat.Total = (int)cmd.ExecuteScalar();
            }

            string sql = "SELECT " + Colonnes + " FROM Utilisateurs" + where +
                         " ORDER BY " + tri + (croissant ? " ASC" : " DESC") + ", Id" +
                         " OFFSET @skip ROWS FETCH NEXT @take ROWS ONLY";
            using (var cmd = new SqlCommand(sql, cn))
            {
                AjouterFiltres(cmd, recherche, role);
                cmd.Parameters.AddWithValue("@skip", (page - 1) * taille);
                cmd.Parameters.AddWithValue("@take", taille);
                using var r = cmd.ExecuteReader();
                while (r.Read()) resultat.Items.Add(Lire(r));
            }
        }
        catch (Exception ex)
        {
            Logger.Erreur("UtilisateurRepository.Lister", ex);
            throw;
        }
        return resultat;
    }

    private static void AjouterFiltres(SqlCommand cmd, string recherche, string role)
    {
        if (!string.IsNullOrWhiteSpace(recherche)) cmd.Parameters.AddWithValue("@r", SqlOutils.Like(recherche));
        if (!string.IsNullOrWhiteSpace(role)) cmd.Parameters.AddWithValue("@role", role);
    }
}
