using System.Windows;
using StorageLens.App.ViewModels;

namespace StorageLens.App.Views;

public partial class DeletionConfirmationWindow : Window
{
    public DeletionConfirmationWindow(DeletionConfirmationViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }

    private void Confirm_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is DeletionConfirmationViewModel vm && vm.CanConfirmPermanent)
        {
            DialogResult = true;
            Close();
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
