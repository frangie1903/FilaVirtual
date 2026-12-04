using FilaVirtual.Data;
using FilaVirtual.Models;
using System.Text;

namespace FilaVirtual.Services;

public enum PeriodoEstadisticas
{
    Hoy,
    Semana,
    Mes
}

public record FilaServicio(string Servicio, int Cantidad);

public class EstadisticasResumen
{
    public int Total { get; init; }
    public int Completados { get; init; }
    public int Cancelados { get; init; }
    public int EnCurso { get; init; }

    // Promedios REALES calculados con los tiempos que registra el operador.
    public double? EsperaPromedio { get; init; }
    public double? AtencionPromedio { get; init; }

    // Tickets creados en cada hora del día (0..23) y la hora con más demanda.
    public int[] PorHora { get; init; } = new int[24];
    public int? HoraPico { get; init; }

    public List<FilaServicio> TopServicios { get; init; } = new();

    // Los tickets del filtro, para poder exportarlos.
    public List<Turno> Tickets { get; init; } = new();
}

/// <summary>
/// INNOVACIÓN 3 – Panel de estadísticas: convierte los tickets guardados en SQLite en
/// métricas útiles para el negocio (espera y atención promedio, hora pico, servicios
/// más pedidos) y permite exportar el detalle a CSV para abrirlo en Excel.
/// </summary>
public class EstadisticasService
{
    private readonly SQLiteDataService _data;

    public EstadisticasService(SQLiteDataService data)
    {
        _data = data;
    }

    public async Task<EstadisticasResumen> CalcularAsync(
        int? negocioId,
        int? sucursalId,
        PeriodoEstadisticas periodo)
    {
        DateTime hoy = DateTime.Today;

        DateTime desde = periodo switch
        {
            PeriodoEstadisticas.Hoy => hoy,
            PeriodoEstadisticas.Semana => hoy.AddDays(-6),
            _ => hoy.AddDays(-29)
        };

        var todos = await _data.ObtenerDondeAsync<Turno>(t => t.Fecha >= desde);

        var tickets = todos
            .Where(t => (negocioId is null || t.NegocioId == negocioId) &&
                        (sucursalId is null || t.SucursalId == sucursalId))
            .OrderBy(t => t.CreadoEn)
            .ToList();

        var porHora = new int[24];

        foreach (var t in tickets)
            porHora[Math.Clamp(t.Hora.Hours, 0, 23)]++;

        int maximo = porHora.Max();

        int? horaPico = maximo > 0
            ? Array.IndexOf(porHora, maximo)
            : null;

        var esperas = tickets.Where(t => t.MinutosEspera.HasValue)
            .Select(t => t.MinutosEspera!.Value).ToList();

        var atenciones = tickets.Where(t => t.MinutosAtencion.HasValue)
            .Select(t => t.MinutosAtencion!.Value).ToList();

        return new EstadisticasResumen
        {
            Total = tickets.Count,
            Completados = tickets.Count(t => t.Estado == EstadoTurno.Completado),
            Cancelados = tickets.Count(t => t.Estado == EstadoTurno.Cancelado),
            EnCurso = tickets.Count(t => t.EstaActivo),
            EsperaPromedio = esperas.Count > 0 ? esperas.Average() : null,
            AtencionPromedio = atenciones.Count > 0 ? atenciones.Average() : null,
            PorHora = porHora,
            HoraPico = horaPico,
            TopServicios = tickets
                .Where(t => !string.IsNullOrWhiteSpace(t.Servicio))
                .GroupBy(t => t.Servicio)
                .Select(g => new FilaServicio(g.Key, g.Count()))
                .OrderByDescending(f => f.Cantidad)
                .Take(5)
                .ToList(),
            Tickets = tickets
        };
    }

    // Escribe un CSV (separador ";" y UTF-8 con BOM: Excel lo abre bien en español)
    // y devuelve su ruta para compartirlo.
    public async Task<string> ExportarCsvAsync(IEnumerable<Turno> tickets)
    {
        var sb = new StringBuilder();

        sb.AppendLine(string.Join(';',
            "Numero", "Negocio", "Sucursal", "Servicio", "Estado", "Fecha", "Hora",
            "Atendido", "Finalizado", "Espera (min)", "Atencion (min)"));

        foreach (var t in tickets)
        {
            sb.AppendLine(string.Join(';',
                Csv(t.Numero),
                Csv(t.Negocio),
                Csv(t.Sucursal),
                Csv(t.Servicio),
                Csv(t.Estado),
                t.Fecha.ToString("yyyy-MM-dd"),
                t.Hora.ToString(@"hh\:mm"),
                t.AtendidoEn?.ToString("HH:mm") ?? string.Empty,
                t.FinalizadoEn?.ToString("HH:mm") ?? string.Empty,
                t.MinutosEspera?.ToString("0.0") ?? string.Empty,
                t.MinutosAtencion?.ToString("0.0") ?? string.Empty));
        }

        string ruta = Path.Combine(
            FileSystem.CacheDirectory,
            $"tickets_{DateTime.Now:yyyyMMdd_HHmm}.csv");

        await File.WriteAllTextAsync(ruta, sb.ToString(), new UTF8Encoding(true));

        return ruta;
    }

    private static string Csv(string? valor)
    {
        valor ??= string.Empty;

        if (valor.Contains(';') || valor.Contains('\n') || valor.Contains('\"'))
        {
            string escapado = valor.Replace("\"", "\"\"");
            return "\"" + escapado + "\"";
        }

        return valor;
    }
}
