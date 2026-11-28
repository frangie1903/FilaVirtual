using BarcodeScanning;
using FilaVirtual.ViewModels;

namespace FilaVirtual.Pages;

public partial class QrScannerPage : ContentPage
{
    private readonly QrScannerViewModel _viewModel;

    // Evita procesar varias veces el mismo código: la cámara detecta en cada fotograma.
    private bool _procesando;
    private DateTime _noAntesDe = DateTime.MinValue;

    public QrScannerPage(QrScannerViewModel viewModel)
    {
        InitializeComponent();

        _viewModel = viewModel;
        BindingContext = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        _viewModel.Reiniciar();

        // La librería pide el permiso de cámara; luego se comprueba el resultado.
        await Methods.AskForRequiredPermissionAsync();

        var permiso = await Permissions.CheckStatusAsync<Permissions.Camera>();

        if (permiso != PermissionStatus.Granted)
        {
            await DisplayAlert(
                "Cámara",
                "Necesitamos permiso de cámara para escanear el código QR. " +
                "Puedes activarlo en los ajustes de la app.",
                "Aceptar");

            await Shell.Current.GoToAsync("..");
            return;
        }

        Camara.PauseScanning = false;
        Camara.CameraEnabled = true;
    }

    protected override void OnDisappearing()
    {
        // Buena práctica: apagar la cámara al salir de la pantalla.
        Camara.CameraEnabled = false;

        base.OnDisappearing();
    }

    private async void Camara_OnDetectionFinished(object? sender, OnDetectionFinishedEventArg e)
    {
        if (_procesando || DateTime.Now < _noAntesDe)
            return;

        string? texto = e.BarcodeResults
            .Select(b => b.DisplayValue)
            .FirstOrDefault(t => !string.IsNullOrWhiteSpace(t));

        if (texto is null)
            return;

        _procesando = true;
        Camara.PauseScanning = true;

        try
        {
            bool valido = await _viewModel.ProcesarAsync(texto);

            if (valido)
            {
                // Quedó en "confirmar" (o ya generó el turno y salió de la pantalla).
                Camara.CameraEnabled = false;
            }
            else
            {
                // QR ajeno o dañado: se muestra el aviso y se sigue buscando
                // tras una pausa para no repetirlo en cada fotograma.
                _noAntesDe = DateTime.Now.AddSeconds(2);
                Camara.PauseScanning = false;
            }
        }
        finally
        {
            _procesando = false;
        }
    }

    private void OnEscanearOtroClicked(object? sender, EventArgs e)
    {
        _viewModel.Reiniciar();

        _noAntesDe = DateTime.Now.AddSeconds(1);
        Camara.PauseScanning = false;
        Camara.CameraEnabled = true;
    }

    private async void OnCancelarClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("..");
    }
}
