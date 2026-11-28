using FilaVirtual.ViewModels;

namespace FilaVirtual.Pages;

public partial class TurnoFormPage :
    ContentPage,
    IQueryAttributable
{
    private readonly TurnoViewModel _viewModel;

    public TurnoFormPage(TurnoViewModel viewModel)
    {
        InitializeComponent();

        _viewModel = viewModel;
        BindingContext = viewModel;
    }

    public async void ApplyQueryAttributes(
        IDictionary<string, object> query)
    {
        _viewModel.LimpiarFormularioCommand.Execute(null);

        if (query.TryGetValue("id", out object? valor) &&
            int.TryParse(valor?.ToString(), out int id))
        {
            await _viewModel.CargarTurnoAsync(id);
        }
    }

    private async void OnCancelarClicked(
        object? sender,
        EventArgs e)
    {
        _viewModel.LimpiarFormularioCommand.Execute(null);

        await Shell.Current.GoToAsync("..");
    }
}