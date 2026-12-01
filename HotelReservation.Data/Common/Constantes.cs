namespace HotelReservation.Data.Common;

// Valeurs fixes partagees par les 3 taches. NE PAS MODIFIER sans prevenir l'equipe.
public static class Constantes
{
    public static class Roles
    {
        public const string Admin = "Admin";
        public const string Employe = "Employe";
    }

    public static class StatutChambre
    {
        public const string Disponible = "Disponible";
        public const string Occupee = "Occupee";
        public const string Maintenance = "Maintenance";
    }

    public static class StatutReservation
    {
        public const string EnAttente = "EnAttente";
        public const string Confirmee = "Confirmee";
        public const string Annulee = "Annulee";
        public const string Terminee = "Terminee";
    }

    public static class StatutPaiement
    {
        public const string Valide = "Valide";
        public const string Rembourse = "Rembourse";
    }

    public static class ModePaiement
    {
        public const string Especes = "Especes";
        public const string Carte = "Carte";
        public const string Virement = "Virement";
    }
}
