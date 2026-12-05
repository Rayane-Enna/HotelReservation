using System.ComponentModel.DataAnnotations;

namespace HotelReservation.Web.Models;

// TACHE 1 : modeles des formulaires du compte client (validation cote serveur).

public class LoginViewModel
{
    [Required(ErrorMessage = "L'e-mail est obligatoire.")]
    [EmailAddress(ErrorMessage = "L'adresse e-mail n'est pas valide.")]
    [Display(Name = "E-mail")]
    public string Email { get; set; }

    [Required(ErrorMessage = "Le mot de passe est obligatoire.")]
    [DataType(DataType.Password)]
    [Display(Name = "Mot de passe")]
    public string MotDePasse { get; set; }

    public string ReturnUrl { get; set; }
}

public class RegisterViewModel
{
    [Required(ErrorMessage = "Le nom est obligatoire.")]
    [StringLength(100)]
    [Display(Name = "Nom")]
    public string Nom { get; set; }

    [Required(ErrorMessage = "Le prénom est obligatoire.")]
    [StringLength(100)]
    [Display(Name = "Prénom")]
    public string Prenom { get; set; }

    [Required(ErrorMessage = "L'e-mail est obligatoire.")]
    [EmailAddress(ErrorMessage = "L'adresse e-mail n'est pas valide.")]
    [StringLength(150)]
    [Display(Name = "E-mail")]
    public string Email { get; set; }

    [StringLength(30)]
    [Display(Name = "Téléphone")]
    public string Telephone { get; set; }

    [Required(ErrorMessage = "Le mot de passe est obligatoire.")]
    [MinLength(8, ErrorMessage = "Le mot de passe doit contenir au moins 8 caractères.")]
    [DataType(DataType.Password)]
    [Display(Name = "Mot de passe")]
    public string MotDePasse { get; set; }

    [Required(ErrorMessage = "Confirmez le mot de passe.")]
    [Compare("MotDePasse", ErrorMessage = "Les deux mots de passe ne sont pas identiques.")]
    [DataType(DataType.Password)]
    [Display(Name = "Confirmation du mot de passe")]
    public string ConfirmationMotDePasse { get; set; }
}

public class ProfilViewModel
{
    // Affiche seulement (l'e-mail ne se modifie pas).
    public string Email { get; set; }

    [Required(ErrorMessage = "Le nom est obligatoire.")]
    [StringLength(100)]
    [Display(Name = "Nom")]
    public string Nom { get; set; }

    [Required(ErrorMessage = "Le prénom est obligatoire.")]
    [StringLength(100)]
    [Display(Name = "Prénom")]
    public string Prenom { get; set; }

    [StringLength(30)]
    [Display(Name = "Téléphone")]
    public string Telephone { get; set; }

    [StringLength(200)]
    [Display(Name = "Adresse")]
    public string Adresse { get; set; }

    [StringLength(100)]
    [Display(Name = "Ville")]
    public string Ville { get; set; }

    [StringLength(100)]
    [Display(Name = "Pays")]
    public string Pays { get; set; }
}

public class MotDePasseViewModel
{
    [Required(ErrorMessage = "Saisissez votre mot de passe actuel.")]
    [DataType(DataType.Password)]
    [Display(Name = "Mot de passe actuel")]
    public string AncienMotDePasse { get; set; }

    [Required(ErrorMessage = "Saisissez le nouveau mot de passe.")]
    [MinLength(8, ErrorMessage = "Le mot de passe doit contenir au moins 8 caractères.")]
    [DataType(DataType.Password)]
    [Display(Name = "Nouveau mot de passe")]
    public string NouveauMotDePasse { get; set; }

    [Required(ErrorMessage = "Confirmez le nouveau mot de passe.")]
    [Compare("NouveauMotDePasse", ErrorMessage = "Les deux mots de passe ne sont pas identiques.")]
    [DataType(DataType.Password)]
    [Display(Name = "Confirmation")]
    public string Confirmation { get; set; }
}
