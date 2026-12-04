using FilaVirtual.Data;
using FilaVirtual.Models;

namespace FilaVirtual.Services;

public record EstimacionEspera(
    int MinutosEspera,
    int MinutosTramite,
    int PersonasDelante,
    int Muestras,
    DateTime HoraEstimada)
{
    public string Resumen =>
        (PersonasDelante == 0
            ? "Sin personas delante"
            : PersonasDelante == 1 ? "1 persona delante" : $"{PersonasDelante} personas delante")
        + $" · espera aprox. {MinutosEspera} min · tu trámite ~{MinutosTramite} min";

    public string Fuente =>
        Muestras >= 3
            ? $"Calculado con {Muestras} atenciones reales recientes."
            : "Según la duración configurada (aún hay pocos datos reales).";
}

/// <summary>
/// INNOVACIÓN 1 – Espera estimada que APRENDE: en vez de usar siempre la duración
/// configurada del servicio, mide cuánto tardaron en realidad las últimas atenciones
/// (AtendidoEn -> FinalizadoEn) en esa sucursal y la mezcla con la configurada
/// (promedio bayesiano). Cuantos más tickets se completan, más precisa es.
/// </summary>
public class EstimacionService
{
    private const int MaxMuestrasPorServicio = 20;
    private const int DiasDeHistorial = 30;

    // "Peso" de la duración configurada, expresado en atenciones: con pocos datos
    // reales manda lo configurado; con muchos, manda la realidad.
    private const double PesoPrevio = 3;

    private const int MinutosPorDefecto = 10;

    private readonly SQLiteDataService _data;

    public EstimacionService(SQLiteDataService data)
    {
        _data = data;
    }

    // Para un ticket que AÚN NO existe (pantalla "Nuevo ticket" / confirmar QR).
    public Task<EstimacionEspera> EstimarNuevoAsync(int sucursalId, int servicioId) =>
        CalcularAsync(sucursalId, servicioId, null);

    // Para un ticket que ya existe (tarjeta de Inicio).
    public Task<EstimacionEspera> EstimarTicketAsync(Turno ticket) =>
        CalcularAsync(ticket.SucursalId, ticket.ServicioId, ticket);

    private async Task<EstimacionEspera> CalcularAsync(
        int sucursalId, int servicioId, Turno? propio)
    {
        DateTime ahora = DateTime.Now;
        DateTime hoy = ahora.Date;
        DateTime desde = hoy.AddDays(-DiasDeHistorial);

        var turnos = await _data.ObtenerDondeAsync<Turno>(t => t.SucursalId == sucursalId);
        var servicios = (await _data.ObtenerTodosAsync<Servicio>()).ToDictionary(s => s.Id);

        // Duraciones REALES de atención, por servicio (las más recientes primero).
        var reales = turnos
            .Where(t => t.Fecha >= desde && t.MinutosAtencion is > 0.2 and < 240)
            .GroupBy(t => t.ServicioId)
            .ToDictionary(
                g => g.Key,
                g => g.OrderByDescending(t => t.FinalizadoEn)
                      .Take(MaxMuestrasPorServicio)
                      .Select(t => t.MinutosAtencion!.Value)
                      .ToList());

        double Estimar(int id, out int muestras)
        {
            double configurado =
                servicios.TryGetValue(id, out var s) && s.DuracionMinutos > 0
                    ? s.DuracionMinutos
                    : MinutosPorDefecto;

            if (!reales.TryGetValue(id, out var lista) || lista.Count == 0)
            {
                muestras = 0;
                return configurado;
            }

            muestras = lista.Count;
            return (lista.Sum() + PesoPrevio * configurado) / (lista.Count + PesoPrevio);
        }

        // Quién está delante: para un ticket nuevo, todos los activos de hoy;
        // para uno existente, los que esperan con número menor y el que se atiende.
        bool propioEnAtencion = propio?.Estado == EstadoTurno.Atendiendo;

        var delante = propioEnAtencion
            ? new List<Turno>()
            : turnos.Where(t =>
                    t.Fecha == hoy &&
                    t.Id != (propio?.Id ?? -1) &&
                    (propio is null
                        ? t.EstaActivo
                        : t.Estado == EstadoTurno.Atendiendo ||
                          (t.Estado == EstadoTurno.EnEspera && t.Secuencia < propio.Secuencia)))
                .ToList();

        double espera = 0;
        int muestrasTotales = 0;
        var contados = new HashSet<int>();

        foreach (var t in delante)
        {
            double estimada = Estimar(t.ServicioId, out int m);

            if (contados.Add(t.ServicioId))
                muestrasTotales += m;

            if (t.Estado == EstadoTurno.Atendiendo)
            {
                // Al que ya se está atendiendo solo le queda lo que falta.
                double transcurrido = t.AtendidoEn.HasValue
                    ? (ahora - t.AtendidoEn.Value).TotalMinutes
                    : 0;

                espera += Math.Max(estimada - transcurrido, 1);
            }
            else
            {
                espera += estimada;
            }
        }

        double tramite = Estimar(servicioId, out int muestrasPropias);

        if (contados.Add(servicioId))
            muestrasTotales += muestrasPropias;

        return new EstimacionEspera(
            (int)Math.Round(espera),
            (int)Math.Round(tramite),
            delante.Count,
            muestrasTotales,
            ahora.AddMinutes(espera));
    }
}
