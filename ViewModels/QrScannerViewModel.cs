using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FilaVirtual.Models;
using FilaVirtual.Services;
using System.Collections.ObjectModel;

namespace FilaVirtual.ViewModels;

/// <summary>
/// CLIENTE: escanea el QR de una sucursal -> se crea el negocio (si no existía en
/// este teléfono) -> se genera el turno.
/// </summary>
public partial class QrScannerViewModel : BaseViewModel
{
    private readonly QrTicketService _qr;
    private readonly TicketService _tickets;
    private readonly ISesionService _sesion;
    private readonly IAppDialogService _dialog;
    private readonly EstimacionService _estimacion;

    public ObservableCollection<Servicio> Servicios { get; } = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Confirmando))]
    private bool escaneando = true;

    public bool Confirmando => !Escaneando;

    [ObservableProperty] private string aviso = string.Empty;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayAvisoNuevo))]
    private string avisoNuevo = string.Empty;

    public bool HayAvisoNuevo => AvisoNuevo.Length > 0;

    // INNOVACIÓN: espera estimada que aprende de las atenciones reales.
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayEstimacion))]
    private string estimacionTexto = string.Empty;

    [ObservableProperty]
    private string estimacionFuente = string.Empty;

    public bool HayEstimacion => EstimacionTexto.Length > 0;
    [ObservableProperty] private string negocioTexto = string.Empty;
    [ObservableProperty] private string sucursalTexto = string.Empty;
    [ObservableProperty] private string horarioTexto = string.Empty;
    [ObservableProperty] private Servicio? servicioSeleccionado;

    private Negocio? _negocio;
    private Sucursal? _sucursal;

    public QrScannerViewModel(
        QrTicketService qr,
        TicketService tickets,
        ISesionService sesion,
        IAppDialogService dialog,
        EstimacionService estimacion)
    {
        _estimacion = estimacion;
        _qr = qr;
        _tickets = tickets;
        _sesion = sesion;
        _dialog = dialog;
    }

    partial void OnServicioSeleccionadoChanged(Servicio? value) =>
        _ = ActualizarEstimacionAsync(value);

    private async Task ActualizarEstimacionAsync(Servicio? servicio)
    {
        if (_sucursal is null || servicio is null)
        {
            EstimacionTexto = string.Empty;
            EstimacionFuente = string.Empty;
            return;
        }

        try
        {
            var e = await _estimacion.EstimarNuevoAsync(_sucursal.Id, servicio.Id);

            if (ServicioSeleccionado?.Id != servicio.Id)
                return;

            EstimacionTexto = e.Resumen;
            EstimacionFuente = e.Fuente;
        }
        catch
        {
            EstimacionTexto = string.Empty;
        }
    }

    /// <summary>true = el QR era válido y se procesó; false = se puede seguir escaneando.</summary>
    public async Task<bool> ProcesarAsync(string texto)
    {
        if (!QrTicketService.TryLeer(texto, out var dto, out string error))
        {
            Aviso = error;
            return false;
        }

        try
        {
            var r = await _qr.ImportarAsync(dto!);

            _negocio = r.Negocio;
            _sucursal = r.Sucursal;

            Servicios.Clear();

            foreach (var s in r.Servicios.OrderBy(s => s.Nombre))
                Servicios.Add(s);

            ServicioSeleccionado = Servicios.FirstOrDefault();

            NegocioTexto = r.Negocio.Nombre;

            SucursalTexto = string.IsNullOrWhiteSpace(r.Sucursal.Localidad)
                ? r.Sucursal.Nombre
                : $"{r.Sucursal.Nombre} · {r.Sucursal.Localidad}";

            HorarioTexto = r.Sucursal.DescribirHorario();

            AvisoNuevo = r.NegocioCreado
                ? "Negocio agregado a tu lista desde el código QR."
                : r.SucursalCreada
                    ? "Sucursal agregada a este negocio desde el código QR."
                    : string.Empty;

            Aviso = string.Empty;
            Escaneando = false;

            // Un solo tipo de diligencia: no hay nada que elegir, se genera el turno ya.
            if (Servicios.Count == 1)
                await GenerarTicketAsync();

            return true;
        }
        catch (Exception ex)
        {
            Aviso = $"No se pudo leer el código: {ex.Message}";
            return false;
        }
    }

    [RelayCommand]
    private async Task GenerarTicketAsync()
    {
        var usuario = _sesion.UsuarioActual;

        if (usuario is null)
        {
            await Shell.Current.DisplayAlert(
                "Sesión", "Vuelve a iniciar sesión para generar un ticket.", "Aceptar");
            return;
        }

        if (_negocio is null || _sucursal is null || ServicioSeleccionado is null)
            return;

        try
        {
            var ticket = await _tickets.GenerarAsync(
                usuario, _negocio, _sucursal, ServicioSeleccionado);

            await _dialog.MostrarExitoAsync(
                $"Tu ticket es {ticket.Numero}. " +
                $"Personas delante de ti: {ticket.PersonasDelante}.");

            // La tarjeta de Inicio ya muestra el ticket nuevo.
            await Shell.Current.GoToAsync("//ClienteMenu/HomePage");
        }
        catch (InvalidOperationException ex)
        {
            // Reglas de negocio: sucursal cerrada, ticket duplicado...
            await Shell.Current.DisplayAlert(
                "No se pudo generar el ticket", ex.Message, "Aceptar");
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlert(
                "Error", $"No se pudo generar el ticket: {ex.Message}", "Aceptar");
        }
    }

    // Vuelve al modo "escaneando" (también al abrir la pantalla).
    public void Reiniciar()
    {
        _negocio = null;
        _sucursal = null;

        Servicios.Clear();
        ServicioSeleccionado = null;

        Aviso = string.Empty;
        AvisoNuevo = string.Empty;
        NegocioTexto = string.Empty;
        SucursalTexto = string.Empty;
        HorarioTexto = string.Empty;
        EstimacionTexto = string.Empty;
        EstimacionFuente = string.Empty;

        Escaneando = true;
    }
}
