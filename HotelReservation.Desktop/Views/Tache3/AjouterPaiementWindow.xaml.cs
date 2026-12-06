using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace HotelReservation.Desktop.Views.Tache3;

public partial class AjouterPaiementWindow : Window
{
    public decimal Montant { get; private set; }
    public string Mode { get; private set; }

    public AjouterPaiementWindow()
    {
        InitializeComponent();
    }

    private void BtnValider_Click(object sender, RoutedEventArgs e)
    {
        if (!decimal.TryParse(TxtMontant.Text.Replace(',', '.'), NumberStyles.Float,
                CultureInfo.InvariantCulture, out decimal montant) || montant <= 0)
        {
            MessageBox.Show("Saisissez un montant supérieur à 0.", "Erreur", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        Montant = montant;
        Mode = (CboMode.SelectedItem as ComboBoxItem)?.Content?.ToString();
        DialogResult = true;
        Close();
    }
}
