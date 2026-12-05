using System.Text;
using HotelReservation.Data.Common;
using HotelReservation.Data.Models;
using HotelReservation.Data.Repositories;

namespace HotelReservation.Data.Services;

// Proprietaire : TACHE 1
// Import / export CSV des clients et des employes.
// Format : UTF-8, separateur ";", premiere ligne = en-tetes, lignes vides ignorees.
public class ImportExportService
{
    private const string EnTeteClients = "Nom;Prenom;Email;Telephone;Adresse;Ville;Pays";
    private const string EnTeteEmployes = "Nom;Prenom;Email;MotDePasse;Role";

    private readonly ClientRepository _clients = new ClientRepository();
    private readonly UtilisateurRepository _utilisateurs = new UtilisateurRepository();

    // Clients : Nom;Prenom;Email;Telephone;Adresse;Ville;Pays
    public ImportResultat ImporterClients(string cheminCsv)
    {
        var res = new ImportResultat();
        string[] lignes = File.ReadAllLines(cheminCsv, Encoding.UTF8);
        var emailsDuFichier = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (int i = 1; i < lignes.Length; i++) // i = 0 : ligne d'en-tetes
        {
            if (string.IsNullOrWhiteSpace(lignes[i])) continue;
            int numero = i + 1;
            string[] c = Colonnes(lignes[i], 7);

            string erreur = null;
            if (c.Length != 7) erreur = "7 colonnes attendues (" + EnTeteClients + ")";
            else if (c[0] == "" || c[1] == "" || c[2] == "") erreur = "nom, prénom et e-mail sont obligatoires";
            else if (!Verifications.EmailValide(c[2])) erreur = "e-mail invalide (" + c[2] + ")";
            else if (emailsDuFichier.Contains(c[2]) || _clients.EmailExiste(c[2], null))
                erreur = "e-mail déjà utilisé (" + c[2] + ")";

            if (erreur != null)
            {
                res.Ignores++;
                res.Erreurs.Add("Ligne " + numero + " : " + erreur);
                continue;
            }

            try
            {
                _clients.Ajouter(new Client
                {
                    Nom = c[0], Prenom = c[1], Email = c[2],
                    Telephone = c[3], Adresse = c[4], Ville = c[5], Pays = c[6]
                });
                emailsDuFichier.Add(c[2]);
                res.Importes++;
            }
            catch (Exception ex)
            {
                res.Ignores++;
                res.Erreurs.Add("Ligne " + numero + " : " + ex.Message);
            }
        }

        Logger.Info("Import clients (" + Path.GetFileName(cheminCsv) + ") : " +
                    res.Importes + " importé(s), " + res.Ignores + " ignoré(s)");
        return res;
    }

    // Employes : Nom;Prenom;Email;MotDePasse;Role (mot de passe en clair dans le fichier, hache a l'import)
    public ImportResultat ImporterEmployes(string cheminCsv)
    {
        var res = new ImportResultat();
        string[] lignes = File.ReadAllLines(cheminCsv, Encoding.UTF8);
        var emailsDuFichier = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (int i = 1; i < lignes.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(lignes[i])) continue;
            int numero = i + 1;
            string[] c = Colonnes(lignes[i], 5);

            string erreur = null;
            if (c.Length != 5) erreur = "5 colonnes attendues (" + EnTeteEmployes + ")";
            else if (c[0] == "" || c[1] == "" || c[2] == "" || c[3] == "" || c[4] == "")
                erreur = "toutes les colonnes sont obligatoires";
            else if (!Verifications.EmailValide(c[2])) erreur = "e-mail invalide (" + c[2] + ")";
            else if (!Verifications.MotDePasseValide(c[3])) erreur = "mot de passe trop court (8 caractères minimum)";
            else if (c[4] != Constantes.Roles.Admin && c[4] != Constantes.Roles.Employe)
                erreur = "rôle inconnu (" + c[4] + "), attendu Admin ou Employe";
            else if (emailsDuFichier.Contains(c[2]) || _utilisateurs.EmailExiste(c[2], null))
                erreur = "e-mail déjà utilisé (" + c[2] + ")";

            if (erreur != null)
            {
                res.Ignores++;
                res.Erreurs.Add("Ligne " + numero + " : " + erreur);
                continue;
            }

            try
            {
                _utilisateurs.Ajouter(new Utilisateur
                {
                    Nom = c[0], Prenom = c[1], Email = c[2],
                    MotDePasseHash = Securite.Hacher(c[3]),
                    Role = c[4], Actif = true
                });
                emailsDuFichier.Add(c[2]);
                res.Importes++;
            }
            catch (Exception ex)
            {
                res.Ignores++;
                res.Erreurs.Add("Ligne " + numero + " : " + ex.Message);
            }
        }

        Logger.Info("Import employés (" + Path.GetFileName(cheminCsv) + ") : " +
                    res.Importes + " importé(s), " + res.Ignores + " ignoré(s)");
        return res;
    }

    // Export de tous les clients, dans le meme format que l'import (re-importable).
    public void ExporterClients(string cheminCsv)
    {
        var lignes = new List<string> { EnTeteClients };
        List<Client> clients = _clients.ListerTous();
        foreach (Client c in clients)
        {
            lignes.Add(string.Join(";", new[]
            {
                Nettoyer(c.Nom), Nettoyer(c.Prenom), Nettoyer(c.Email), Nettoyer(c.Telephone),
                Nettoyer(c.Adresse), Nettoyer(c.Ville), Nettoyer(c.Pays)
            }));
        }
        // UTF-8 avec BOM : Excel affiche correctement les accents.
        File.WriteAllLines(cheminCsv, lignes, new UTF8Encoding(true));
        Logger.Info("Export clients (" + Path.GetFileName(cheminCsv) + ") : " + clients.Count + " client(s)");
    }

    // Decoupe une ligne CSV et enleve les colonnes vides en trop a la fin (";" final ajoute par Excel).
    private static string[] Colonnes(string ligne, int attendu)
    {
        List<string> c = ligne.Split(';').Select(x => x.Trim()).ToList();
        while (c.Count > attendu && c[c.Count - 1] == "") c.RemoveAt(c.Count - 1);
        return c.ToArray();
    }

    private static string Nettoyer(string valeur)
    {
        return (valeur ?? "").Replace(";", ",").Replace("\r", " ").Replace("\n", " ");
    }
}
