using System.Data.SqlClient;
using HotelReservation.Data.Common;
using HotelReservation.Data.Models;

namespace HotelReservation.Data.Repositories;

// Proprietaire : TACHE 1
// Table Clients. GetById, Rechercher et GetByEmail sont utilisees par les taches 2 et 3.
public class ClientRepository
{
    private const string Colonnes =
        "Id, Nom, Prenom, Email, Telephone, MotDePasseHash, Adresse, Ville, Pays, DateCreation";

    private static readonly Dictionary<string, string> TrisAutorises =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "Nom", "Nom" }, { "Prenom", "Prenom" }, { "Email", "Email" },
            { "Ville", "Ville" }, { "DateCreation", "DateCreation" }
        };

    private static Client Lire(SqlDataReader r)
    {
        return new Client
        {
            Id = Convert.ToInt32(r["Id"]),
            Nom = SqlOutils.Texte(r["Nom"]),
            Prenom = SqlOutils.Texte(r["Prenom"]),
            Email = SqlOutils.Texte(r["Email"]),
            Telephone = SqlOutils.Texte(r["Telephone"]),
            MotDePasseHash = SqlOutils.Texte(r["MotDePasseHash"]),
            Adresse = SqlOutils.Texte(r["Adresse"]),
            Ville = SqlOutils.Texte(r["Ville"]),
            Pays = SqlOutils.Texte(r["Pays"]),
            DateCreation = Convert.ToDateTime(r["DateCreation"])
        };
    }

    // CONTRAT (taches 2 et 3) : le client ou null.
    public Client GetById(int id)
    {
        try
        {
            using var cn = Db.Ouvrir();
            using var cmd = new SqlCommand("SELECT " + Colonnes + " FROM Clients WHERE Id = @id", cn);
            cmd.Parameters.AddWithValue("@id", id);
            using var r = cmd.ExecuteReader();
            return r.Read() ? Lire(r) : null;
        }
        catch (Exception ex)
        {
            Logger.Erreur("ClientRepository.GetById", ex);
            throw;
        }
    }

    // CONTRAT : le client ou null.
    public Client GetByEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email)) return null;
        try
        {
            using var cn = Db.Ouvrir();
            using var cmd = new SqlCommand("SELECT " + Colonnes + " FROM Clients WHERE Email = @email", cn);
            cmd.Parameters.AddWithValue("@email", email.Trim());
            using var r = cmd.ExecuteReader();
            return r.Read() ? Lire(r) : null;
        }
        catch (Exception ex)
        {
            Logger.Erreur("ClientRepository.GetByEmail", ex);
            throw;
        }
    }

    // CONTRAT : clients dont le nom, prenom ou e-mail contient le texte (50 maximum).
    public List<Client> Rechercher(string texte)
    {
        var liste = new List<Client>();
        bool filtre = !string.IsNullOrWhiteSpace(texte);
        string sql = "SELECT TOP 50 " + Colonnes + " FROM Clients" +
                     (filtre ? " WHERE Nom LIKE @r OR Prenom LIKE @r OR Email LIKE @r" : "") +
                     " ORDER BY Nom, Prenom";
        try
        {
            using var cn = Db.Ouvrir();
            using var cmd = new SqlCommand(sql, cn);
            if (filtre) cmd.Parameters.AddWithValue("@r", SqlOutils.Like(texte));
            using var r = cmd.ExecuteReader();
            while (r.Read()) liste.Add(Lire(r));
        }
        catch (Exception ex)
        {
            Logger.Erreur("ClientRepository.Rechercher", ex);
            throw;
        }
        return liste;
    }

    // Tous les clients (pour l'export CSV).
    public List<Client> ListerTous()
    {
        var liste = new List<Client>();
        try
        {
            using var cn = Db.Ouvrir();
            using var cmd = new SqlCommand("SELECT " + Colonnes + " FROM Clients ORDER BY Nom, Prenom", cn);
            using var r = cmd.ExecuteReader();
            while (r.Read()) liste.Add(Lire(r));
        }
        catch (Exception ex)
        {
            Logger.Erreur("ClientRepository.ListerTous", ex);
            throw;
        }
        return liste;
    }

    public bool EmailExiste(string email, int? idAExclure)
    {
        try
        {
            using var cn = Db.Ouvrir();
            using var cmd = new SqlCommand(
                "SELECT COUNT(*) FROM Clients WHERE Email = @email AND (@id IS NULL OR Id <> @id)", cn);
            cmd.Parameters.AddWithValue("@email", (email ?? "").Trim());
            cmd.Parameters.Add("@id", System.Data.SqlDbType.Int).Value = (object)idAExclure ?? DBNull.Value;
            return (int)cmd.ExecuteScalar() > 0;
        }
        catch (Exception ex)
        {
            Logger.Erreur("ClientRepository.EmailExiste", ex);
            throw;
        }
    }

    // Retourne le nouvel Id. MotDePasseHash peut etre null (client cree par un employe).
    public int Ajouter(Client c)
    {
        try
        {
            using var cn = Db.Ouvrir();
            using var cmd = new SqlCommand(
                "INSERT INTO Clients (Nom, Prenom, Email, Telephone, MotDePasseHash, Adresse, Ville, Pays) " +
                "OUTPUT INSERTED.Id VALUES (@nom, @prenom, @email, @tel, @hash, @adresse, @ville, @pays)", cn);
            cmd.Parameters.AddWithValue("@nom", c.Nom.Trim());
            cmd.Parameters.AddWithValue("@prenom", c.Prenom.Trim());
            cmd.Parameters.AddWithValue("@email", c.Email.Trim());
            cmd.Parameters.AddWithValue("@tel", SqlOutils.Valeur(c.Telephone));
            cmd.Parameters.AddWithValue("@hash", SqlOutils.Valeur(c.MotDePasseHash));
            cmd.Parameters.AddWithValue("@adresse", SqlOutils.Valeur(c.Adresse));
            cmd.Parameters.AddWithValue("@ville", SqlOutils.Valeur(c.Ville));
            cmd.Parameters.AddWithValue("@pays", SqlOutils.Valeur(c.Pays));
            return Convert.ToInt32(cmd.ExecuteScalar());
        }
        catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
        {
            throw new InvalidOperationException("Cet e-mail est déjà utilisé.");
        }
        catch (Exception ex)
        {
            Logger.Erreur("ClientRepository.Ajouter", ex);
            throw;
        }
    }

    // Modifie les informations (pas le mot de passe : voir DefinirMotDePasse).
    public bool Modifier(Client c)
    {
        try
        {
            using var cn = Db.Ouvrir();
            using var cmd = new SqlCommand(
                "UPDATE Clients SET Nom = @nom, Prenom = @prenom, Email = @email, Telephone = @tel, " +
                "Adresse = @adresse, Ville = @ville, Pays = @pays WHERE Id = @id", cn);
            cmd.Parameters.AddWithValue("@nom", c.Nom.Trim());
            cmd.Parameters.AddWithValue("@prenom", c.Prenom.Trim());
            cmd.Parameters.AddWithValue("@email", c.Email.Trim());
            cmd.Parameters.AddWithValue("@tel", SqlOutils.Valeur(c.Telephone));
            cmd.Parameters.AddWithValue("@adresse", SqlOutils.Valeur(c.Adresse));
            cmd.Parameters.AddWithValue("@ville", SqlOutils.Valeur(c.Ville));
            cmd.Parameters.AddWithValue("@pays", SqlOutils.Valeur(c.Pays));
            cmd.Parameters.AddWithValue("@id", c.Id);
            return cmd.ExecuteNonQuery() > 0;
        }
        catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
        {
            throw new InvalidOperationException("Cet e-mail est déjà utilisé.");
        }
        catch (Exception ex)
        {
            Logger.Erreur("ClientRepository.Modifier", ex);
            throw;
        }
    }

    public bool DefinirMotDePasse(int id, string nouveauHash)
    {
        try
        {
            using var cn = Db.Ouvrir();
            using var cmd = new SqlCommand("UPDATE Clients SET MotDePasseHash = @hash WHERE Id = @id", cn);
            cmd.Parameters.AddWithValue("@hash", nouveauHash);
            cmd.Parameters.AddWithValue("@id", id);
            return cmd.ExecuteNonQuery() > 0;
        }
        catch (Exception ex)
        {
            Logger.Erreur("ClientRepository.DefinirMotDePasse", ex);
            throw;
        }
    }

    // Echoue (InvalidOperationException) si le client a des reservations.
    public bool Supprimer(int id)
    {
        try
        {
            using var cn = Db.Ouvrir();
            using var cmd = new SqlCommand("DELETE FROM Clients WHERE Id = @id", cn);
            cmd.Parameters.AddWithValue("@id", id);
            return cmd.ExecuteNonQuery() > 0;
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            Logger.Info("Suppression refusée (client avec réservations) : Id " + id);
            throw new InvalidOperationException("Ce client a des réservations, suppression impossible.");
        }
        catch (Exception ex)
        {
            Logger.Erreur("ClientRepository.Supprimer", ex);
            throw;
        }
    }

    // Connexion web : le client si e-mail + mot de passe corrects (clients ayant un compte), sinon null.
    public Client Authentifier(string email, string motDePasse)
    {
        Client c = GetByEmail(email);
        if (c == null || string.IsNullOrEmpty(c.MotDePasseHash)) return null;
        string hash = Securite.Hacher(motDePasse);
        return string.Equals(c.MotDePasseHash, hash, StringComparison.OrdinalIgnoreCase) ? c : null;
    }

    // Liste paginee avec recherche (nom, prenom, e-mail, telephone) et tri.
    public PageResult<Client> Lister(string recherche, string colonneTri, bool croissant, int page, int taille)
    {
        if (page < 1) page = 1;
        if (taille < 1) taille = 10;
        string tri = TrisAutorises.TryGetValue(colonneTri ?? "", out string col) ? col : "Nom";
        bool filtre = !string.IsNullOrWhiteSpace(recherche);
        string where = filtre
            ? " WHERE Nom LIKE @r OR Prenom LIKE @r OR Email LIKE @r OR Telephone LIKE @r"
            : "";

        var resultat = new PageResult<Client> { Page = page, Taille = taille };
        try
        {
            using var cn = Db.Ouvrir();
            using (var cmd = new SqlCommand("SELECT COUNT(*) FROM Clients" + where, cn))
            {
                if (filtre) cmd.Parameters.AddWithValue("@r", SqlOutils.Like(recherche));
                resultat.Total = (int)cmd.ExecuteScalar();
            }

            string sql = "SELECT " + Colonnes + " FROM Clients" + where +
                         " ORDER BY " + tri + (croissant ? " ASC" : " DESC") + ", Id" +
                         " OFFSET @skip ROWS FETCH NEXT @take ROWS ONLY";
            using (var cmd = new SqlCommand(sql, cn))
            {
                if (filtre) cmd.Parameters.AddWithValue("@r", SqlOutils.Like(recherche));
                cmd.Parameters.AddWithValue("@skip", (page - 1) * taille);
                cmd.Parameters.AddWithValue("@take", taille);
                using var r = cmd.ExecuteReader();
                while (r.Read()) resultat.Items.Add(Lire(r));
            }
        }
        catch (Exception ex)
        {
            Logger.Erreur("ClientRepository.Lister", ex);
            throw;
        }
        return resultat;
    }
}
