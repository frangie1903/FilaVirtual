using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FilaVirtual.Data;
using FilaVirtual.Models;
using FilaVirtual.Services;
using System.Collections.ObjectModel;

namespace FilaVirtual.ViewModels;

// Opción de un filtro ("Todos" tiene Id = null).
public class OpcionFiltro
{
    public OpcionFiltro(int? id, string nombre)
    {
        Id = id;
        Nombre = nombre;
    }

    public int? Id { get; }
    public string Nombre { get; }

    public override string ToString() => Nombre;
}

/// <summary>
/// Admin: ve todos los negocios (con filtros). Operador de sucursal: ve solo la suya.
/// </summary>
public partial class EstadisticasViewModel : BaseViewModel
{
    private readonly SQLiteDataService _data;
    private readonly EstadisticasService _estadisticas;
    private readonly ISesionService _sesion;

    private EstadisticasResumen? _ultimo;
    private bool _cargando;

    // La página escucha este evento para volver a dibujar el gráfico.
    public event EventHandler? ResumenActualizado;

    public List<string> Periodos { get; } =
        new() { "Hoy", "Últimos 7 días", "Últimos 30 días" };

    public ObservableCollection<OpcionFiltro> Negocios { get; } = new();
    public ObservableCollection<OpcionFiltro> Sucursales { get; } = new();
    public ObservableCollection<string> TopServicios { get; } = new();

    [ObservableProperty] private string titulo = "Estadísticas";
    [ObservableProperty] private bool mostrarFiltros = true;

    [ObservableProperty] private string periodoSeleccionado = "Hoy";
    [ObservableProperty] private OpcionFiltro? negocioFiltro;
    [ObservableProperty] private OpcionFiltro? sucursalFiltro;

    [ObservableProperty] private int total;
    [ObservableProperty] private int completados;
    [ObservableProperty] private int cancelados;
    [ObservableProperty] private int enCurso;
    [ObservableProperty] private string esperaTexto = "—";
    [ObservableProperty] private string atencionTexto = "—";
    [ObservableProperty] private string horaPicoTexto = "—";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SinDatos))]
    private bool hayDatos;

    public bool SinDatos => !HayDatos;

    public int[] PorHora => _ultimo?.PorHora ?? new int[24];

    public EstadisticasViewModel(
        SQLiteDataService data,
        EstadisticasService estadisticas,
        ISesionService sesion)
    {
        _data = data;
        _estadisticas = estadisticas;
        _sesion = sesion;
    }

    [RelayCommand]
    private async Task CargarAsync()
    {
        _cargando = true;

        try
        {
            var usuario = _sesion.UsuarioActual;

            if (usuario?.Rol == RolUsuario.Negocio)
            {
                // Operador: solo su negocio/sucursal, sin filtros.
                MostrarFiltros = false;

                var negocio = await _data.ObtenerPorIdAsync<Negocio>(usuario.NegocioId);
                Titulo = negocio?.Nombre ?? "Estadísticas";

                if (usuario.SucursalId > 0)
                {
                    var sucursal = await _data.ObtenerPorIdAsync<Sucursal>(usuario.SucursalId);

                    if (sucursal is not null)
                        Titulo = $"{Titulo} · {sucursal.Nombre}";
                }
            }
            else
            {
                MostrarFiltros = true;
                Titulo = "Estadísticas";

                Negocios.Clear();
                Negocios.Add(new OpcionFiltro(null, "Todos los negocios"));

                var negocios = await _data.ObtenerTodosAsync<Negocio>();

                foreach (var n in negocios.OrderBy(n => n.Nombre))
                    Negocios.Add(new OpcionFiltro(n.Id, n.Nombre));

                NegocioFiltro = Negocios[0];
                await CargarSucursalesAsync(null);
            }
        }
        finally
        {
            _cargando = false;
        }

        await RecalcularAsync();
    }

    partial void OnPeriodoSeleccionadoChanged(string value) => _ = RecalcularAsync();

    partial void OnSucursalFiltroChanged(OpcionFiltro? value) => _ = RecalcularAsync();

    partial void OnNegocioFiltroChanged(OpcionFiltro? value) => _ = CambioDeNegocioAsync(value);

    private async Task CambioDeNegocioAsync(OpcionFiltro? negocio)
    {
        if (_cargando)
            return;

        _cargando = true;

        try
        {
            await CargarSucursalesAsync(negocio?.Id);
        }
        finally
        {
            _cargando = false;
        }

        await RecalcularAsync();
    }

    private async Task CargarSucursalesAsync(int? negocioId)
    {
        Sucursales.Clear();
        Sucursales.Add(new OpcionFiltro(null, "Todas las sucursales"));

        if (negocioId is int id)
        {
            var sucursales = await _data.ObtenerDondeAsync<Sucursal>(s => s.NegocioId == id);

            foreach (var s in sucursales.OrderBy(s => s.Nombre))
                Sucursales.Add(new OpcionFiltro(s.Id, s.Nombre));
        }

        SucursalFiltro = Sucursales[0];
    }

    private async Task RecalcularAsync()
    {
        if (_cargando)
            return;

        try
        {
            int? negocioId;
            int? sucursalId;

            var usuario = _sesion.UsuarioActual;

            if (usuario?.Rol == RolUsuario.Negocio)
            {
                negocioId = usuario.NegocioId;
                sucursalId = usuario.SucursalId > 0 ? usuario.SucursalId : null;
            }
            else
            {
                negocioId = NegocioFiltro?.Id;
                sucursalId = SucursalFiltro?.Id;
            }

            var periodo = PeriodoSeleccionado switch
            {
                "Últimos 7 días" => PeriodoEstadisticas.Semana,
                "Últimos 30 días" => PeriodoEstadisticas.Mes,
                _ => PeriodoEstadisticas.Hoy
            };

            var r = await _estadisticas.CalcularAsync(negocioId, sucursalId, periodo);

            _ultimo = r;

            Total = r.Total;
            Completados = r.Completados;
            Cancelados = r.Cancelados;
            EnCurso = r.EnCurso;

            EsperaTexto = r.EsperaPromedio is double e ? $"{e:0.#} min" : "—";
            AtencionTexto = r.AtencionPromedio is double a ? $"{a:0.#} min" : "—";

            HoraPicoTexto = r.HoraPico is int h
                ? $"{DateTime.Today.AddHours(h):h tt} – {DateTime.Today.AddHours(h + 1):h tt}"
                : "—";

            TopServicios.Clear();

            foreach (var f in r.TopServicios)
                TopServicios.Add($"{f.Servicio} — {f.Cantidad}");

            HayDatos = r.Total > 0;

            OnPropertyChanged(nameof(PorHora));
            ResumenActualizado?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlert(
                "Error", $"No se pudieron calcular las estadísticas: {ex.Message}", "Aceptar");
        }
    }

    [RelayCommand]
    private async Task ExportarAsync()
    {
        if (_ultimo is null || _ultimo.Tickets.Count == 0)
        {
            await Shell.Current.DisplayAlert(
                "Sin datos", "No hay tickets en el periodo seleccionado para exportar.", "Aceptar");
            return;
        }

        try
        {
            string ruta = await _estadisticas.ExportarCsvAsync(_ultimo.Tickets);

            await Share.Default.RequestAsync(new ShareFileRequest
            {
                Title = "Reporte de tickets",
                File = new ShareFile(ruta)
            });
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlert(
                "Error", $"No se pudo exportar: {ex.Message}", "Aceptar");
        }
    }
}
