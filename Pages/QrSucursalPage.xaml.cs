using FilaVirtual.Data;
using FilaVirtual.Models;
using FilaVirtual.Services;
using QRCoder;

namespace FilaVirtual.Pages;

// ADMIN: muestra el código QR de una sucursal (llega "?id=5").
public partial class QrSucursalPage : ContentPage, IQueryAttributable
{
    private readonly QrTicketService _qr;
    private readonly SQLiteDataService _data;
    private string _payload = string.Empty;

    public QrSucursalPage(QrTicketService qr, SQLiteDataService data)
    {
        InitializeComponent();

        _qr = qr;
        _data = data;
    }

    public async void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (!query.TryGetValue("id", out var valor) ||
            !int.TryParse(valor?.ToString(), out int sucursalId))
        {
            return;
        }

        try
        {
            var sucursal = await _data.ObtenerPorIdAsync<Sucursal>(sucursalId);
            var negocio = sucursal is null
                ? null
                : await _data.ObtenerPorIdAsync<Negocio>(sucursal.NegocioId);

            NegocioLabel.Text = negocio?.Nombre ?? "Negocio";
            SucursalLabel.Text = sucursal?.Nombre ?? string.Empty;

            _payload = await _qr.CrearPayloadAsync(sucursalId);

            // QRCoder dibuja el PNG sin depender de librerías gráficas de cada sistema.
            using var generador = new QRCodeGenerator();
            using var datos = generador.CreateQrCode(_payload, QRCodeGenerator.ECCLevel.M);

            byte[] png = new PngByteQRCode(datos).GetGraphic(10);

            QrImagen.Source = ImageSource.FromStream(() => new MemoryStream(png));
            ErrorLabel.Text = string.Empty;
        }
        catch (Exception ex)
        {
            ErrorLabel.Text = $"No se pudo generar el código: {ex.Message}";
        }
    }

    private async void OnCopiarClicked(object? sender, EventArgs e)
    {
        if (string.IsNullOrEmpty(_payload))
            return;

        await Clipboard.Default.SetTextAsync(_payload);
        await DisplayAlert("Copiado", "El contenido del QR se copió al portapapeles.", "Aceptar");
    }

    private async void OnVolverClicked(object? sender, EventArgs e)
        => await Shell.Current.GoToAsync("..");
}
