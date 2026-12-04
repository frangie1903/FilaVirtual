using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FilaVirtual.Data;
using FilaVirtual.Models;
using FilaVirtual.Services;

namespace FilaVirtual.ViewModels;

/// <summary>
/// Tarjeta "Tu turno actual" de Inicio: muestra el ticket activo REAL del cliente,
/// con espera estimada (EstimacionService) y avisos por voz/vibración (AvisoTurnoService)
/// cuando se acerca su turno. La página la refresca sola cada 15 segundos.
/// </summary>
public partial class HomeViewModel : BaseViewModel
{
    private readonly SQLiteDataService _data;
    private readonly ISesionService _sesion;
    private readonly EstimacionService _estimacion;
    private readonly AvisoTurnoService _aviso;

    // Ticket que se está siguiendo y el nivel de aviso más bajo ya anunciado
    // (así cada aviso se dice UNA sola vez, no en cada refresco).
    private int _ticketSeguidoId;
    private int _nivelAvisado = int.MaxValue;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayTicket))]
    private Turno? ticket;

    [ObservableProperty] private string numero = "--";
    [ObservableProperty] private string estado = string.Empty;
    [ObservableProperty] private string personasTexto = "Sin ticket activo";
    [ObservableProperty] private string negocioTexto = "Genera uno con «Nuevo turno»";
    [ObservableProperty] private string horaTexto = string.Empty;
    [ObservableProperty] private Color estadoFondo = Color.FromArgb("#DDFBE5");
    [ObservableProperty] private Color estadoColor = Color.FromArgb("#15803D");

    public bool HayTicket => Ticket is not null;

    public HomeViewModel(
        SQLiteDataService data,
        ISesionService sesion,
        EstimacionService estimacion,
        AvisoTurnoService aviso)
    {
        _data = data;
        _sesion = sesion;
        _estimacion = estimacion;
        _aviso = aviso;
    }

    [RelayCommand]
    private async Task CargarAsync()
    {
        try
        {
            int usuarioId = _sesion.UsuarioActual?.Id ?? -1;

            var activos = await _data.ObtenerDondeAsync<Turno>(t =>
                t.UsuarioId == usuarioId &&
                (t.Estado == EstadoTurno.EnEspera || t.Estado == EstadoTurno.Atendiendo));

            var actual = activos
                .OrderByDescending(t => t.Fecha)
                .ThenByDescending(t => t.Id)
                .FirstOrDefault();

            if (actual is null)
            {
                // ¿Se terminó el ticket que seguíamos? Se avisa una vez.
                await AnunciarCierreAsync();
                MostrarSinTicket();
                return;
            }

            bool atendiendo = actual.Estado == EstadoTurno.Atendiendo;

            int delante = atendiendo ? 0 : actual.PersonasDelante;
            DateTime estimada = DateTime.Now;
            string detalle = string.Empty;

            // Los tickets creados con el sistema nuevo tienen sucursal: se estima con datos reales.
            if (actual.SucursalId > 0)
            {
                var e = await _estimacion.EstimarTicketAsync(actual);

                delante = e.PersonasDelante;
                estimada = e.HoraEstimada;
                detalle = $"Espera aprox. {e.MinutosEspera} min · {e.HoraEstimada:h:mm tt}";
            }

            Ticket = actual;
            Numero = actual.Numero;
            Estado = actual.Estado;

            PersonasTexto = atendiendo ? "Te están atendiendo"
                : delante == 0 ? "Eres el siguiente"
                : delante == 1 ? "1 persona delante"
                : $"{delante} personas delante";

            NegocioTexto = string.IsNullOrWhiteSpace(actual.Sucursal)
                ? actual.Negocio
                : $"{actual.Negocio} · {actual.Sucursal}";

            HoraTexto = atendiendo
                ? "En atención ahora"
                : string.IsNullOrEmpty(detalle)
                    ? $"Hora estimada: {estimada:h:mm tt}"
                    : detalle;

            EstadoFondo = Color.FromArgb(atendiendo ? "#FEF0C7" : "#DDFBE5");
            EstadoColor = Color.FromArgb(atendiendo ? "#B54708" : "#15803D");

            await AvisarSiSeAcercaAsync(actual, atendiendo, delante);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error al cargar el ticket activo: {ex.Message}");
            MostrarSinTicket();
        }
    }

    // Niveles: 3 = faltan 2, 2 = falta 1, 1 = eres el siguiente, 0 = te atienden.
    // Solo se anuncia cuando el nivel BAJA respecto al último anunciado.
    private async Task AvisarSiSeAcercaAsync(Turno actual, bool atendiendo, int delante)
    {
        if (_ticketSeguidoId != actual.Id)
        {
            _ticketSeguidoId = actual.Id;
            _nivelAvisado = int.MaxValue;
        }

        int nivel = atendiendo ? 0
            : delante == 0 ? 1
            : delante == 1 ? 2
            : delante == 2 ? 3
            : int.MaxValue;

        if (nivel >= _nivelAvisado)
            return;

        _nivelAvisado = nivel;

        string texto = nivel switch
        {
            0 => $"¡Es tu turno! Ticket {actual.Numero}. Pasa a ser atendido.",
            1 => $"Eres el siguiente. Ticket {actual.Numero}. Prepárate.",
            2 => "Falta una persona delante de ti.",
            _ => "Faltan dos personas delante de ti."
        };

        await _aviso.AnunciarAsync(texto);
    }

    private async Task AnunciarCierreAsync()
    {
        if (_ticketSeguidoId == 0)
            return;

        int id = _ticketSeguidoId;

        _ticketSeguidoId = 0;
        _nivelAvisado = int.MaxValue;

        var cerrado = await _data.ObtenerPorIdAsync<Turno>(id);

        if (cerrado is null)
            return;

        if (cerrado.Estado == EstadoTurno.Completado)
        {
            await _aviso.AnunciarAsync(
                $"Tu turno {cerrado.Numero} finalizó. Gracias por tu visita.");
        }
        else if (cerrado.Estado == EstadoTurno.Cancelado)
        {
            await _aviso.AnunciarAsync($"Tu ticket {cerrado.Numero} fue cancelado.");
        }
    }

    private void MostrarSinTicket()
    {
        Ticket = null;
        Numero = "--";
        Estado = string.Empty;
        PersonasTexto = "Sin ticket activo";
        NegocioTexto = "Genera uno con «Nuevo turno»";
        HoraTexto = string.Empty;
    }
}
