using SQLite;
using System;
using System.Collections.Generic;
using System.Text;

namespace FilaVirtual.Models
{
    [Table("Turno")]
    public class Turno
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }

        public string Numero { get; set; } = string.Empty;

        public string Negocio { get; set; } = string.Empty;

        public string Servicio { get; set; } = string.Empty;

        public string Estado { get; set; } = string.Empty;

        public DateTime Fecha { get; set; }

        public TimeSpan Hora { get; set; }

        public int PersonasDelante { get; set; }

        // ---- Campos nuevos para el sistema de tickets ----
        // Las filas antiguas quedan con 0 / "" y siguen funcionando.

        [Indexed]
        public int UsuarioId { get; set; }

        public int NegocioId { get; set; }

        [Indexed]
        public int SucursalId { get; set; }

        public int ServicioId { get; set; }

        public string Sucursal { get; set; } = string.Empty;

        // Número secuencial del día dentro de la sucursal (1, 2, 3...).
        public int Secuencia { get; set; }

        // Los rellena el operador del negocio.
        public DateTime? AtendidoEn { get; set; }

        public DateTime? FinalizadoEn { get; set; }

        // ---- Calculados: [Ignore] = NO se guardan en la base de datos ----
        // (sqlite-net intentaría mapear cualquier propiedad pública a una columna.)

        [Ignore]
        public bool EstaActivo =>
            Estado == EstadoTurno.EnEspera || Estado == EstadoTurno.Atendiendo;

        // Momento en que se generó el ticket.
        [Ignore]
        public DateTime CreadoEn => Fecha.Date + Hora;

        // Minutos que esperó hasta que lo empezaron a atender.
        [Ignore]
        public double? MinutosEspera =>
            AtendidoEn.HasValue
                ? Math.Max(0, (AtendidoEn.Value - CreadoEn).TotalMinutes)
                : null;

        // Minutos que duró la atención (solo tickets completados).
        [Ignore]
        public double? MinutosAtencion =>
            AtendidoEn.HasValue && FinalizadoEn.HasValue && Estado == EstadoTurno.Completado
                ? Math.Max(0, (FinalizadoEn.Value - AtendidoEn.Value).TotalMinutes)
                : null;
    }
}