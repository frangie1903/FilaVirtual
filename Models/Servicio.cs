using SQLite;

namespace FilaVirtual.Models;

[Table("Servicio")]
public class Servicio
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    // Campo ÚNICO: no puede haber dos servicios con el mismo nombre.
    [Unique, Collation("NOCASE")]
    public string Nombre { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public int DuracionMinutos { get; set; }

    // Calculado: NO se guarda en la base de datos.
    [Ignore]
    public string DuracionTexto => $"{DuracionMinutos} min";
}
