using SQLite;

namespace FilaVirtual.Models;

[Table("Negocio")]
public class Negocio
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    // Campo ÚNICO: no puede haber dos negocios con el mismo nombre.
    [Unique, Collation("NOCASE")]
    public string Nombre { get; set; } = string.Empty;
    public string Direccion { get; set; } = string.Empty;
    public string Telefono { get; set; } = string.Empty;
}
