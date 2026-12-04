using FilaVirtual.ViewModels;

namespace FilaVirtual.Pages;

public partial class EstadisticasPage : ContentPage
{
    private readonly EstadisticasViewModel _viewModel;
    private readonly BarrasPorHoraDrawable _grafico = new();

    public EstadisticasPage(EstadisticasViewModel viewModel)
    {
        InitializeComponent();

        _viewModel = viewModel;
        BindingContext = viewModel;

        Grafico.Drawable = _grafico;

        // Cada vez que se recalculan las métricas, se redibuja el gráfico.
        _viewModel.ResumenActualizado += (_, _) =>
        {
            _grafico.Datos = _viewModel.PorHora;
            Grafico.Invalidate();
        };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        await _viewModel.CargarCommand.ExecuteAsync(null);
    }
}
