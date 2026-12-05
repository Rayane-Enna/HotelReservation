using System.Security.Claims;
using HotelReservation.Data.Common;
using HotelReservation.Data.Models;
using HotelReservation.Data.Repositories;
using HotelReservation.Web.Helpers;
using HotelReservation.Web.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HotelReservation.Web.Controllers;

// TACHE 1 : inscription, connexion, deconnexion, profil et mot de passe des clients.
public class AccountController : Controller
{
    private readonly ClientRepository _clients = new ClientRepository();

    // ===================== Connexion =====================

    [HttpGet]
    public IActionResult Login(string returnUrl = null)
    {
        if (User.Identity != null && User.Identity.IsAuthenticated) return RedirectToAction("Index", "Home");
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        try
        {
            string email = model.Email.Trim();
            Client client = _clients.Authentifier(email, model.MotDePasse);
            if (client == null)
            {
                Logger.Info("Web - échec de connexion : " + email);
                ModelState.AddModelError(string.Empty, "E-mail ou mot de passe incorrect.");
                return View(model);
            }

            await Connecter(client);
            Logger.Info("Web - connexion : " + client.Email);

            // Retour a la page demandee (ex. reservation), seulement si c'est une adresse du site.
            if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
                return Redirect(model.ReturnUrl);
            return RedirectToAction("Index", "Home");
        }
        catch (Exception ex)
        {
            Logger.Erreur("Web - connexion", ex);
            ModelState.AddModelError(string.Empty, "Erreur technique, veuillez réessayer plus tard.");
            return View(model);
        }
    }

    // ===================== Inscription =====================

    [HttpGet]
    public IActionResult Register()
    {
        if (User.Identity != null && User.Identity.IsAuthenticated) return RedirectToAction("Index", "Home");
        return View(new RegisterViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        try
        {
            string email = model.Email.Trim();
            Client existant = _clients.GetByEmail(email);
            Client client;

            if (existant != null && !string.IsNullOrEmpty(existant.MotDePasseHash))
            {
                ModelState.AddModelError(nameof(model.Email), "Cet e-mail est déjà utilisé. Connectez-vous.");
                return View(model);
            }

            if (existant != null)
            {
                // Client deja cree par un employe (sans compte web) : on complete son compte.
                existant.Nom = model.Nom.Trim();
                existant.Prenom = model.Prenom.Trim();
                if (!string.IsNullOrWhiteSpace(model.Telephone)) existant.Telephone = model.Telephone.Trim();
                _clients.Modifier(existant);
                _clients.DefinirMotDePasse(existant.Id, Securite.Hacher(model.MotDePasse));
                client = existant;
            }
            else
            {
                client = new Client
                {
                    Nom = model.Nom.Trim(),
                    Prenom = model.Prenom.Trim(),
                    Email = email,
                    Telephone = model.Telephone,
                    MotDePasseHash = Securite.Hacher(model.MotDePasse)
                };
                client.Id = _clients.Ajouter(client);
            }

            Logger.Info("Web - inscription : " + email);
            await Connecter(client);
            TempData["Message"] = "Bienvenue " + client.Prenom + ", votre compte a été créé.";
            return RedirectToAction("Index", "Home");
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
        catch (Exception ex)
        {
            Logger.Erreur("Web - inscription", ex);
            ModelState.AddModelError(string.Empty, "Erreur technique, veuillez réessayer plus tard.");
            return View(model);
        }
    }

    // ===================== Deconnexion =====================

    public async Task<IActionResult> Logout()
    {
        string email = User.FindFirst(ClaimTypes.Email)?.Value;
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        if (email != null) Logger.Info("Web - déconnexion : " + email);
        return RedirectToAction("Index", "Home");
    }

    // ===================== Profil =====================

    [Authorize]
    [HttpGet]
    public IActionResult Profil()
    {
        Client c = ClientConnecte();
        if (c == null) return RedirectToAction(nameof(Logout));

        return View(new ProfilViewModel
        {
            Email = c.Email, Nom = c.Nom, Prenom = c.Prenom, Telephone = c.Telephone,
            Adresse = c.Adresse, Ville = c.Ville, Pays = c.Pays
        });
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Profil(ProfilViewModel model)
    {
        Client c = ClientConnecte();
        if (c == null) return RedirectToAction(nameof(Logout));
        model.Email = c.Email; // jamais lu depuis le formulaire

        if (!ModelState.IsValid) return View(model);

        try
        {
            c.Nom = model.Nom.Trim();
            c.Prenom = model.Prenom.Trim();
            c.Telephone = model.Telephone;
            c.Adresse = model.Adresse;
            c.Ville = model.Ville;
            c.Pays = model.Pays;
            _clients.Modifier(c);

            await Connecter(c); // met a jour le nom affiche dans le menu
            Logger.Info("Web - profil modifié : " + c.Email);
            TempData["Message"] = "Vos informations ont été enregistrées.";
            return RedirectToAction(nameof(Profil));
        }
        catch (Exception ex)
        {
            Logger.Erreur("Web - modification du profil", ex);
            ModelState.AddModelError(string.Empty, "Erreur technique, veuillez réessayer plus tard.");
            return View(model);
        }
    }

    // ===================== Mot de passe =====================

    [Authorize]
    [HttpGet]
    public IActionResult MotDePasse()
    {
        return View(new MotDePasseViewModel());
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult MotDePasse(MotDePasseViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        try
        {
            Client c = ClientConnecte();
            if (c == null) return RedirectToAction(nameof(Logout));

            if (!string.Equals(c.MotDePasseHash, Securite.Hacher(model.AncienMotDePasse), StringComparison.OrdinalIgnoreCase))
            {
                ModelState.AddModelError(nameof(model.AncienMotDePasse), "Le mot de passe actuel est incorrect.");
                return View(model);
            }

            _clients.DefinirMotDePasse(c.Id, Securite.Hacher(model.NouveauMotDePasse));
            Logger.Info("Web - mot de passe changé : " + c.Email);
            TempData["Message"] = "Votre mot de passe a été changé.";
            return RedirectToAction(nameof(Profil));
        }
        catch (Exception ex)
        {
            Logger.Erreur("Web - changement de mot de passe", ex);
            ModelState.AddModelError(string.Empty, "Erreur technique, veuillez réessayer plus tard.");
            return View(model);
        }
    }

    // ===================== Outils =====================

    // Client connecte (Id lu dans le cookie), ou null.
    private Client ClientConnecte()
    {
        int id = User.GetClientId();
        return id > 0 ? _clients.GetById(id) : null;
    }

    // Cree le cookie de connexion avec les claims attendus par la specification (4.5).
    private async Task Connecter(Client c)
    {
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, c.Id.ToString()),
            new Claim(ClaimTypes.Name, c.NomComplet),
            new Claim(ClaimTypes.GivenName, c.Prenom),
            new Claim(ClaimTypes.Email, c.Email)
        };
        var identite = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identite));
    }
}
