using FilaVirtual.ViewModels;

namespace FilaVirtual.Pages;

public partial class RegistroClientePage : ContentPage
{
    public RegistroClientePage(RegistroClienteViewModel viewModel)
    {
        InitializeComponent();

        BindingContext = viewModel;
    }

    private async void OnVolverClicked(object? sender, EventArgs e)
        => await Shell.Current.GoToAsync("..");
}
