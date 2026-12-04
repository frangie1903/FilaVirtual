using FilaVirtual.Data;
using FilaVirtual.Models;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace FilaVirtual.Services;

public class QrServicioDto
{
    [JsonPropertyName("n")] public string Nombre { get; set; } = string.Empty;
    [JsonPropertyName("m")] public int Minutos { get; set; } = 10;
}

// Contenido de un QR de FilaVirtual (JSON corto). Lleva los datos suficientes para
// que, si el negocio aún no existe en este teléfono, se pueda crear al escanear.
public class QrTicketDto
{
    public const string Marca = "filavirtual";

    [JsonPropertyName("app")] public string App { get; set; } = Marca;
    [JsonPropertyName("v")] public int Version { get; set; } = 1;

    [JsonPropertyName("neg")] public string Negocio { get; set; } = string.Empty;
    [JsonPropertyName("dir")] public string Direccion { get; set; } = string.Empty;
    [JsonPropertyName("tel")] public string Telefono { get; set; } = string.Empty;

    [JsonPropertyName("suc")] public string Sucursal { get; set; } = string.Empty;
    [JsonPropertyName("loc")] public string Localidad { get; set; } = string.Empty;
    [JsonPropertyName("pre")] public string Prefijo { get; set; } = "A";

    // Horario semanal en el formato de HorarioHelper: "1|08:00|17:00;2|..."
    [JsonPropertyName("hor")] public string Horario { get; set; } = string.Empty;

    [JsonPropertyName("srv")] public List<QrServicioDto> Servicios { get; set; } = new();
}

public record QrImportado(
    Negocio Negocio,
    Sucursal Sucursal,
    List<Servicio> Servicios,
    bool NegocioCreado,
    bool SucursalCreada);

public class QrTicketService
{
    private const int MaxServicios = 8;

    private static readonly JsonSerializerOptions Opciones = new()
    {
        // Sin escapar tildes (\u00F3...): el QR queda más corto y fácil de leer.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly SQLiteDataService _data;

    public QrTicketService(SQLiteDataService data)
    {
        _data = data;
    }

    // ---------------------------------------------------------------
    //  LEER (cliente): valida y limpia lo que trae el QR
    // ---------------------------------------------------------------
    public static bool TryLeer(string? texto, out QrTicketDto? dto, out string error)
    {
        dto = null;
        error = "Este código QR no es de FilaVirtual.";

        // El QR es contenido NO confiable: se valida todo antes de usarlo.
        if (string.IsNullOrWhiteSpace(texto) || texto.Length > 4000)
            return false;

        try
        {
            dto = JsonSerializer.Deserialize<QrTicketDto>(texto);
        }
        catch (JsonException)
        {
            dto = null;
        }

        if (dto is null || dto.App != QrTicketDto.Marca || dto.Version != 1)
        {
            dto = null;
            return false;
        }

        dto.Negocio = Limpiar(dto.Negocio, 80);
        dto.Direccion = Limpiar(dto.Direccion, 200);
        dto.Telefono = Limpiar(dto.Telefono, 20);
        dto.Sucursal = Limpiar(dto.Sucursal, 80);
        dto.Localidad = Limpiar(dto.Localidad, 200);

        if (dto.Negocio.Length == 0 || dto.Sucursal.Length == 0)
        {
            dto = null;
            error = "El código QR está incompleto.";
            return false;
        }

        dto.Prefijo = Regex.IsMatch(dto.Prefijo ?? string.Empty, "^[A-Za-z]{1,3}$")
            ? dto.Prefijo!.ToUpperInvariant()
            : "A";

        if (HorarioHelper.Leer(dto.Horario).Count == 0)
            dto.Horario = HorarioPorDefecto();

        dto.Servicios = (dto.Servicios ?? new())
            .Select(s => new QrServicioDto
            {
                Nombre = Limpiar(s.Nombre, 60),
                Minutos = Math.Clamp(s.Minutos, 1, 240)
            })
            .Where(s => s.Nombre.Length > 0)
            .GroupBy(s => s.Nombre, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
            .Take(MaxServicios)
            .ToList();

        error = string.Empty;
        return true;
    }

    // ---------------------------------------------------------------
    //  IMPORTAR (cliente): crea lo que falte y devuelve todo listo
    //  para generar el turno. Todo en una transacción.
    // ---------------------------------------------------------------
    public async Task<QrImportado> ImportarAsync(QrTicketDto dto)
    {
        Negocio? negocio = null;
        Sucursal? sucursal = null;
        var servicios = new List<Servicio>();
        bool negocioCreado = false;
        bool sucursalCreada = false;

        await _data.EjecutarEnTransaccionAsync(db =>
        {
            // 1) Negocio: se busca por nombre; si no existe, se crea.
            negocio = db.Table<Negocio>().ToList().FirstOrDefault(n =>
                string.Equals(n.Nombre.Trim(), dto.Negocio, StringComparison.OrdinalIgnoreCase));

            if (negocio is null)
            {
                negocio = new Negocio
                {
                    Nombre = dto.Negocio,
                    Direccion = dto.Direccion,
                    Telefono = dto.Telefono
                };

                db.Insert(negocio);
                negocioCreado = true;
            }

            int negocioId = negocio.Id;

            // 2) Sucursal dentro de ese negocio.
            sucursal = db.Table<Sucursal>()
                .Where(s => s.NegocioId == negocioId)
                .ToList()
                .FirstOrDefault(s =>
                    string.Equals(s.Nombre.Trim(), dto.Sucursal, StringComparison.OrdinalIgnoreCase));

            if (sucursal is null)
            {
                var tramos = HorarioHelper.Leer(dto.Horario);

                sucursal = new Sucursal
                {
                    NegocioId = negocioId,
                    Nombre = dto.Sucursal,
                    Localidad = dto.Localidad,
                    Prefijo = dto.Prefijo,
                    HorarioSemanal = HorarioHelper.Serializar(tramos),
                    // Campos antiguos, sincronizados por compatibilidad.
                    HoraApertura = tramos.Min(t => t.Apertura),
                    HoraCierre = tramos.Max(t => t.Cierre),
                    DiasAtencion = string.Join(",", tramos.Select(t => (int)t.Dia))
                };

                db.Insert(sucursal);
                sucursalCreada = true;
            }

            // 3) Servicios (tipos de diligencia) que ofrece el QR.
            var existentes = db.Table<Servicio>().ToList();

            var enlaces = db.Table<NegocioServicio>()
                .Where(x => x.NegocioId == negocioId)
                .ToList();

            foreach (var s in dto.Servicios)
            {
                var servicio = existentes.FirstOrDefault(x =>
                    string.Equals(x.Nombre.Trim(), s.Nombre, StringComparison.OrdinalIgnoreCase));

                if (servicio is null)
                {
                    servicio = new Servicio
                    {
                        Nombre = s.Nombre,
                        Descripcion = string.Empty,
                        DuracionMinutos = s.Minutos
                    };

                    db.Insert(servicio);
                    existentes.Add(servicio);
                }

                servicios.Add(servicio);

                // Solo se vinculan a negocios NUEVOS: a uno que ya existe no se le
                // cambia su configuración desde un QR.
                if (negocioCreado && enlaces.All(e => e.ServicioId != servicio.Id))
                {
                    db.Insert(new NegocioServicio
                    {
                        NegocioId = negocioId,
                        ServicioId = servicio.Id
                    });
                }
            }

            // 4) Si el QR no trae servicios: los del negocio, o todos, o uno "General".
            if (servicios.Count == 0)
            {
                var ids = enlaces.Select(e => e.ServicioId).ToHashSet();

                servicios = ids.Count > 0
                    ? existentes.Where(s => ids.Contains(s.Id)).ToList()
                    : existentes.ToList();

                if (servicios.Count == 0)
                {
                    var general = new Servicio
                    {
                        Nombre = "General",
                        Descripcion = string.Empty,
                        DuracionMinutos = 10
                    };

                    db.Insert(general);
                    servicios.Add(general);
                }
            }
        });

        return new QrImportado(negocio!, sucursal!, servicios, negocioCreado, sucursalCreada);
    }

    // ---------------------------------------------------------------
    //  CREAR (admin): contenido del QR de una sucursal
    // ---------------------------------------------------------------
    public async Task<string> CrearPayloadAsync(int sucursalId)
    {
        var sucursal = await _data.ObtenerPorIdAsync<Sucursal>(sucursalId)
            ?? throw new InvalidOperationException("No se encontró la sucursal.");

        var negocio = await _data.ObtenerPorIdAsync<Negocio>(sucursal.NegocioId)
            ?? throw new InvalidOperationException("No se encontró el negocio.");

        var enlaces = await _data.ObtenerDondeAsync<NegocioServicio>(
            x => x.NegocioId == negocio.Id);

        var todos = await _data.ObtenerTodosAsync<Servicio>();
        var ids = enlaces.Select(e => e.ServicioId).ToHashSet();

        var ofrecidos = ids.Count > 0
            ? todos.Where(s => ids.Contains(s.Id))
            : todos;

        var dto = new QrTicketDto
        {
            Negocio = negocio.Nombre,
            Direccion = negocio.Direccion,
            Telefono = negocio.Telefono,
            Sucursal = sucursal.Nombre,
            Localidad = sucursal.Localidad,
            Prefijo = sucursal.Prefijo,
            Horario = HorarioHelper.Serializar(sucursal.ObtenerTramos()),
            Servicios = ofrecidos
                .OrderBy(s => s.Nombre)
                .Take(MaxServicios)
                .Select(s => new QrServicioDto
                {
                    Nombre = s.Nombre,
                    Minutos = s.DuracionMinutos > 0 ? s.DuracionMinutos : 10
                })
                .ToList()
        };

        return JsonSerializer.Serialize(dto, Opciones);
    }

    private static string Limpiar(string? texto, int max)
    {
        string limpio = (texto ?? string.Empty).Trim();
        return limpio.Length > max ? limpio[..max] : limpio;
    }

    // Lunes a viernes, 8:00 a 17:00.
    private static string HorarioPorDefecto() =>
        HorarioHelper.Serializar(
            new[]
            {
                DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday,
                DayOfWeek.Thursday, DayOfWeek.Friday
            }.Select(d => new TramoDia(d, new TimeSpan(8, 0, 0), new TimeSpan(17, 0, 0))));
}
