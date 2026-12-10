using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using HotelReservation.Data.Common;
using HotelReservation.Data.Models;
using HotelReservation.Data.Repositories;
using Microsoft.Win32;

namespace HotelReservation.Desktop.Views.Tache2;

// Proprietaire : TACHE 2
// Ecran WPF de gestion des types de chambres et de leurs images.
public partial class TypesChambreView : UserControl
{
    private const int TaillePage = 10;

    private readonly TypeChambreRepository _types = new TypeChambreRepository();
    private readonly ImageChambreRepository _images = new ImageChambreRepository();

    private int _page = 1;
    private int _nbPages = 1;
    private string _colonneTri = "Nom";
    private bool _croissant = true;
    private TypeChambre _typeCourant;

    // Element affiche en vignette dans la ListBox.
    private class VignetteImage
    {
        public ImageChambre Image { get; set; }
        public BitmapImage Apercu { get; set; }
        public string Etiquette => Image.EstPrincipale ? "★ Principale" : Path.GetFileName(Image.Chemin);
        public Brush CouleurBordure => Image.EstPrincipale ? Brushes.ForestGreen : Brushes.LightGray;
        public Brush CouleurEtiquette => Image.EstPrincipale ? Brushes.ForestGreen : Brushes.DimGray;
    }

    public TypesChambreView()
    {
        InitializeComponent();

        // Droits par role : suppression reservee a l'Admin.
        if (!SessionAdmin.EstAdmin)
            BtnSupprimer.Visibility = Visibility.Collapsed;

        ChargerListe();
        MettreAJourBoutonsImages();
    }

    private void ChargerListe(int? selectionnerId = null)
    {
        try
        {
            var res = _types.Lister(TxtRecherche.Text, _colonneTri, _croissant, _page, TaillePage);
            _nbPages = Math.Max(1, res.NbPages);
            if (_page > _nbPages)
            {
                _page = _nbPages;
                res = _types.Lister(TxtRecherche.Text, _colonneTri, _croissant, _page, TaillePage);
            }

            DgTypes.ItemsSource = res.Items;
            TxtPage.Text = "Page " + _page + " / " + _nbPages + " (" + res.Total + " type(s))";
            BtnPrecedent.IsEnabled = _page > 1;
            BtnSuivant.IsEnabled = _page < _nbPages;

            if (selectionnerId.HasValue)
            {
                var cible = res.Items.FirstOrDefault(t => t.Id == selectionnerId.Value);
                if (cible != null) DgTypes.SelectedItem = cible;
            }
        }
        catch (Exception ex)
        {
            MessagesUiT2.Erreur(ex);
        }
    }

    private void RemplirFormulaire(TypeChambre t)
    {
        _typeCourant = t;
        if (t == null)
        {
            TxtTitreForm.Text = "Nouveau type de chambre";
            TxtNom.Text = "";
            TxtDescription.Text = "";
            TxtCapacite.Text = "1";
            TxtPrixBase.Text = "";
            LstImages.ItemsSource = null;
            TxtInfoImages.Text = "Sélectionnez un type existant pour gérer ses photos.";
        }
        else
        {
            TxtTitreForm.Text = "Modifier : " + t.Nom;
            TxtNom.Text = t.Nom;
            TxtDescription.Text = t.Description ?? "";
            TxtCapacite.Text = t.Capacite.ToString();
            TxtPrixBase.Text = t.PrixBase.ToString("0.00");
            ChargerImages(t.Id);
        }
        MettreAJourBoutonsImages();
    }

    private void ChargerImages(int typeId)
    {
        try
        {
            var images = _images.GetByType(typeId);
            var vignettes = new List<VignetteImage>();
            foreach (var img in images)
            {
                vignettes.Add(new VignetteImage
                {
                    Image = img,
                    Apercu = ChargerBitmapSansVerrou(Path.Combine(Chemins.DossierImages, Path.GetFileName(img.Chemin)))
                });
            }
            LstImages.ItemsSource = vignettes;
            TxtInfoImages.Text = images.Count == 0
                ? "Aucune photo enregistrée pour ce type."
                : images.Count + " photo(s) enregistrée(s).";
        }
        catch (Exception ex)
        {
            MessagesUiT2.Erreur(ex);
        }
        MettreAJourBoutonsImages();
    }

    // Charge l'image en memoire pour ne pas verrouiller le fichier sur disque lors de la suppression.
    private static BitmapImage ChargerBitmapSansVerrou(string chemin)
    {
        if (string.IsNullOrWhiteSpace(chemin) || !File.Exists(chemin)) return null;
        try
        {
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
            bmp.DecodePixelWidth = 220;
            bmp.UriSource = new Uri(chemin, UriKind.Absolute);
            bmp.EndInit();
            bmp.Freeze();
            return bmp;
        }
        catch
        {
            return null;
        }
    }

    private void MettreAJourBoutonsImages()
    {
        bool aType = _typeCourant != null && _typeCourant.Id > 0;
        bool aImage = aType && LstImages.SelectedItem is VignetteImage;
        BtnAjouterImage.IsEnabled = aType;
        BtnDefinirPrincipale.IsEnabled = aImage;
        BtnSupprimerImage.IsEnabled = aImage;
    }

    private void DgTypes_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (DgTypes.SelectedItem is TypeChambre t) RemplirFormulaire(t);
    }

    private void DgTypes_Sorting(object sender, DataGridSortingEventArgs e)
    {
        e.Handled = true;
        string col = e.Column.SortMemberPath;
        if (string.IsNullOrWhiteSpace(col)) return;

        if (string.Equals(_colonneTri, col, StringComparison.OrdinalIgnoreCase))
            _croissant = !_croissant;
        else
        {
            _colonneTri = col;
            _croissant = true;
        }
        e.Column.SortDirection = _croissant ? ListSortDirection.Ascending : ListSortDirection.Descending;
        _page = 1;
        ChargerListe();
    }

    private void BtnRechercher_Click(object sender, RoutedEventArgs e)
    {
        _page = 1;
        ChargerListe();
    }

    private void TxtRecherche_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            _page = 1;
            ChargerListe();
        }
    }

    private void BtnPrecedent_Click(object sender, RoutedEventArgs e)
    {
        if (_page > 1) { _page--; ChargerListe(); }
    }

    private void BtnSuivant_Click(object sender, RoutedEventArgs e)
    {
        if (_page < _nbPages) { _page++; ChargerListe(); }
    }

    private void BtnNouveau_Click(object sender, RoutedEventArgs e)
    {
        DgTypes.SelectedItem = null;
        RemplirFormulaire(null);
        TxtNom.Focus();
    }

    private void BtnEnregistrer_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(TxtNom.Text))
                throw new InvalidOperationException("Le nom du type de chambre est obligatoire.");
            if (!int.TryParse(TxtCapacite.Text.Trim(), out int capacite) || capacite <= 0)
                throw new InvalidOperationException("La capacité doit être un nombre entier supérieur à 0.");
            if (!MessagesUiT2.TryParseDecimal(TxtPrixBase.Text, out decimal prixBase) || prixBase < 0)
                throw new InvalidOperationException("Le prix de base doit être un nombre supérieur ou égal à 0.");

            var type = new TypeChambre
            {
                Id = _typeCourant?.Id ?? 0,
                Nom = TxtNom.Text.Trim(),
                Description = TxtDescription.Text?.Trim(),
                Capacite = capacite,
                PrixBase = prixBase
            };

            int idCible;
            if (type.Id == 0)
            {
                idCible = _types.Ajouter(type);
                MessagesUiT2.Info("Type de chambre ajouté.");
            }
            else
            {
                _types.Modifier(type);
                idCible = type.Id;
                MessagesUiT2.Info("Type de chambre modifié.");
            }

            ChargerListe(idCible);
            var recharge = _types.GetById(idCible);
            if (recharge != null) RemplirFormulaire(recharge);
        }
        catch (Exception ex)
        {
            MessagesUiT2.Erreur(ex);
        }
    }

    private void BtnSupprimer_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (!SessionAdmin.EstAdmin)
                throw new InvalidOperationException("Action réservée à l'administrateur.");

            var selection = DgTypes.SelectedItem as TypeChambre ?? _typeCourant;
            if (selection == null || selection.Id <= 0)
                throw new InvalidOperationException("Sélectionnez un type de chambre à supprimer.");

            if (!MessagesUiT2.Confirmer("Supprimer le type « " + selection.Nom + " » ainsi que ses images ?"))
                return;

            _types.Supprimer(selection.Id);
            MessagesUiT2.Info("Type de chambre supprimé.");
            RemplirFormulaire(null);
            ChargerListe();
        }
        catch (Exception ex)
        {
            MessagesUiT2.Erreur(ex);
        }
    }

    private void LstImages_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        MettreAJourBoutonsImages();
    }

    private void BtnAjouterImage_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (_typeCourant == null || _typeCourant.Id <= 0)
                throw new InvalidOperationException("Enregistrez ou sélectionnez d'abord un type de chambre.");

            var dlg = new OpenFileDialog
            {
                Title = "Choisir une image",
                Filter = "Images (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png"
            };
            if (dlg.ShowDialog() != true) return;

            string ext = Path.GetExtension(dlg.FileName).ToLowerInvariant();
            if (ext != ".jpg" && ext != ".jpeg" && ext != ".png")
                throw new InvalidOperationException("Format non pris en charge (jpg, jpeg ou png uniquement).");

            string nomUnique = Guid.NewGuid().ToString("N") + ext;
            string destination = Path.Combine(Chemins.DossierImages, nomUnique);
            File.Copy(dlg.FileName, destination, overwrite: false);

            try
            {
                _images.Ajouter(new ImageChambre
                {
                    TypeChambreId = _typeCourant.Id,
                    Chemin = nomUnique,
                    EstPrincipale = false
                });
            }
            catch
            {
                if (File.Exists(destination)) File.Delete(destination);
                throw;
            }

            ChargerImages(_typeCourant.Id);
        }
        catch (Exception ex)
        {
            MessagesUiT2.Erreur(ex);
        }
    }

    private void BtnDefinirPrincipale_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (_typeCourant == null || !(LstImages.SelectedItem is VignetteImage vignette))
                throw new InvalidOperationException("Sélectionnez une image.");

            _images.DefinirPrincipale(vignette.Image.Id);
            ChargerImages(_typeCourant.Id);
        }
        catch (Exception ex)
        {
            MessagesUiT2.Erreur(ex);
        }
    }

    private void BtnSupprimerImage_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (_typeCourant == null || !(LstImages.SelectedItem is VignetteImage vignette))
                throw new InvalidOperationException("Sélectionnez une image à supprimer.");

            if (!MessagesUiT2.Confirmer("Supprimer cette image définitivement ?"))
                return;

            _images.Supprimer(vignette.Image.Id);
            ChargerImages(_typeCourant.Id);
        }
        catch (Exception ex)
        {
            MessagesUiT2.Erreur(ex);
        }
    }
}
