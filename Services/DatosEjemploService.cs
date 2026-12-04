using FilaVirtual.Data;
using FilaVirtual.Models;

namespace FilaVirtual.Services;

/// <summary>
/// Carga datos de demostración (negocios, sucursales, servicios y 6 días de historial
/// de tickets) para probar la app, tomar capturas y ver las estadísticas con datos.
/// Es segura de repetir: un negocio que ya existe (mismo nombre) no se vuelve a crear.
/// </summary>
public class DatosEjemploService
{
    private record NegocioEjemplo(
        string Nombre, string Direccion, string Telefono,
        (string Nombre, string Localidad, string Prefijo)[] Sucursales,
        string[] Servicios);

    private static readonly (string Nombre, int Minutos)[] Servicios =
    {
        ("Caja", 5),
        ("Atención al cliente", 10),
        ("Reclamaciones", 15),
        ("Consulta general", 20)
    };

    private static readonly NegocioEjemplo[] Negocios =
    {
        new("Banco BHD", "Av. 27 de Febrero #100", "809-555-0101",
            new[] { ("Sede Central", "Santo Domingo Este", "A"),
                    ("Megacentro", "Santo Domingo Este", "B") },
            new[] { "Caja", "Atención al cliente", "Reclamaciones" }),

        new("Clínica Central", "Av. Winston Churchill #45", "809-555-0102",
            new[] { ("Sede Principal", "Piantini", "C"),
                    ("Sede Norte", "Santiago", "D") },
            new[] { "Consulta general", "Atención al cliente" }),

        new("Farmacia Carol", "Calle Duarte #12", "809-555-0103",
            new[] { ("Local Los Mina", "Los Mina", "F") },
            new[] { "Caja", "Atención al cliente" })
    };

    private readonly SQLiteDataService _data;

    public DatosEjemploService(SQLiteDataService data)
    {
        _data = data;
    }

    /// <returns>Cantidad de negocios y de tickets de historial creados.</returns>
    public async Task<(int Negocios, int Tickets)> CargarAsync()
    {
        int negociosCreados = 0;
        int ticketsCreados = 0;

        await _data.EjecutarEnTransaccionAsync(db =>
        {
            var azar = new Random(2026);

            // Lunes a sábado, 8:00 a 18:00.
            var tramos = new[]
            {
                DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday,
                DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday
            }.Select(d => new TramoDia(d, new TimeSpan(8, 0, 0), new TimeSpan(18, 0, 0))).ToList();

            // --- Servicios (el nombre es único) ---
            var existentes = db.Table<Servicio>().ToList();
            var porNombre = new Dictionary<string, Servicio>(StringComparer.OrdinalIgnoreCase);

            foreach (var e in existentes)
                porNombre[e.Nombre.Trim()] = e;

            foreach (var (nombre, minutos) in Servicios)
            {
                if (porNombre.ContainsKey(nombre))
                    continue;

                var nuevo = new Servicio
                {
                    Nombre = nombre,
                    Descripcion = $"{nombre} (dato de ejemplo)",
                    DuracionMinutos = minutos
                };

                db.Insert(nuevo);
                porNombre[nombre] = nuevo;
            }

            // --- Negocios, sucursales y vínculos ---
            var yaExisten = db.Table<Negocio>().ToList()
                .Select(n => n.Nombre.Trim())
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            foreach (var ej in Negocios)
            {
                if (yaExisten.Contains(ej.Nombre))
                    continue;

                var negocio = new Negocio
                {
                    Nombre = ej.Nombre,
                    Direccion = ej.Direccion,
                    Telefono = ej.Telefono
                };

                db.Insert(negocio);
                negociosCreados++;

                var ofrecidos = ej.Servicios.Select(n => porNombre[n]).ToList();

                foreach (var s in ofrecidos)
                    db.Insert(new NegocioServicio { NegocioId = negocio.Id, ServicioId = s.Id });

                foreach (var (nombre, localidad, prefijo) in ej.Sucursales)
                {
                    var sucursal = new Sucursal
                    {
                        NegocioId = negocio.Id,
                        Nombre = nombre,
                        Localidad = localidad,
                        Prefijo = prefijo,
                        HorarioSemanal = HorarioHelper.Serializar(tramos),
                        HoraApertura = new TimeSpan(8, 0, 0),
                        HoraCierre = new TimeSpan(18, 0, 0),
                        DiasAtencion = "1,2,3,4,5,6"
                    };

                    db.Insert(sucursal);

                    ticketsCreados += CrearHistorial(db, azar, negocio, sucursal, ofrecidos);
                }
            }
        });

        return (negociosCreados, ticketsCreados);
    }

    // Tickets de los 6 días anteriores, ya atendidos, con tiempos de espera y atención
    // realistas: alimentan las estadísticas y la espera estimada.
    private static int CrearHistorial(
        SQLite.SQLiteConnection db,
        Random azar,
        Negocio negocio,
        Sucursal sucursal,
        List<Servicio> servicios)
    {
        int total = 0;

        for (int diasAtras = 6; diasAtras >= 1; diasAtras--)
        {
            DateTime dia = DateTime.Today.AddDays(-diasAtras);

            if (dia.DayOfWeek == DayOfWeek.Sunday)
                continue;

            int cantidad = azar.Next(6, 13);

            // Más movimiento a media mañana y a primera hora de la tarde.
            var llegadas = Enumerable.Range(0, cantidad)
                .Select(_ =>
                {
                    int hora = azar.Next(0, 10) switch
                    {
                        < 4 => azar.Next(9, 12),
                        < 7 => azar.Next(13, 16),
                        _ => azar.Next(8, 18)
                    };

                    return dia.AddHours(hora).AddMinutes(azar.Next(0, 60));
                })
                .OrderBy(d => d)
                .ToList();

            int secuencia = 0;

            foreach (var creado in llegadas)
            {
                secuencia++;

                var servicio = servicios[azar.Next(servicios.Count)];
                double espera = azar.Next(3, 26);
                double atencion = Math.Max(2, servicio.DuracionMinutos * (0.7 + azar.NextDouble() * 0.7));
                bool cancelado = azar.Next(0, 10) == 0;

                var atendido = creado.AddMinutes(espera);

                db.Insert(new Turno
                {
                    Numero = $"{sucursal.Prefijo}-{secuencia:000}",
                    Negocio = negocio.Nombre,
                    Sucursal = sucursal.Nombre,
                    Servicio = servicio.Nombre,
                    Estado = cancelado ? EstadoTurno.Cancelado : EstadoTurno.Completado,
                    Fecha = dia,
                    Hora = new TimeSpan(creado.Hour, creado.Minute, 0),
                    PersonasDelante = azar.Next(0, 5),
                    UsuarioId = 0, // sin dueño: no aparece en "Mis tickets" de nadie
                    NegocioId = negocio.Id,
                    SucursalId = sucursal.Id,
                    ServicioId = servicio.Id,
                    Secuencia = secuencia,
                    AtendidoEn = cancelado ? null : atendido,
                    FinalizadoEn = cancelado ? atendido : atendido.AddMinutes(atencion)
                });

                total++;
            }
        }

        return total;
    }
}
