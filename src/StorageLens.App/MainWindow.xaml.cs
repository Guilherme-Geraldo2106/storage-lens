using System.Windows;
using System.Windows.Input;
using StorageLens.App.ViewModels;

namespace StorageLens.App;

public partial class MainWindow : Window
{
    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }

    private void DataGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is MainViewModel vm && vm.SelectedItem?.IsFolder == true)
            vm.NavigateIntoCommand.Execute(vm.SelectedItem);
    }
}
