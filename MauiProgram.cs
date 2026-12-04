using BarcodeScanning;
using FilaVirtual.Data;
using FilaVirtual.Pages;
using FilaVirtual.Services;
using FilaVirtual.ViewModels;
using Microsoft.Extensions.Logging;

namespace FilaVirtual;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();

        builder
            .UseMauiApp<App>()
            .UseBarcodeScanning()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont(
                    "OpenSans-Regular.ttf",
                    "OpenSansRegular");

                fonts.AddFont(
                    "OpenSans-Semibold.ttf",
                    "OpenSansSemibold");
            });

        // BASE DE DATOS SQLITE
        // Singleton mantiene una sola conexión durante la aplicación.
        builder.Services.AddSingleton<SQLiteDataService>();

        // SESIÓN, AUTENTICACIÓN Y TICKETS
        builder.Services.AddSingleton<ISesionService, SesionService>();
        builder.Services.AddSingleton<AuthService>();
        builder.Services.AddSingleton<TicketService>();
        builder.Services.AddSingleton<QrTicketService>();
        builder.Services.AddSingleton<EstimacionService>();
        builder.Services.AddSingleton<AvisoTurnoService>();
        builder.Services.AddSingleton<EstadisticasService>();
        builder.Services.AddSingleton<DatosEjemploService>();

        // SERVICIO DE ALERTAS
        builder.Services.AddSingleton<
            IAppDialogService,
            AppDialogService>();

        // VIEWMODELS
        builder.Services.AddTransient<ClienteViewModel>();
        builder.Services.AddTransient<NegocioViewModel>();
        builder.Services.AddTransient<ServicioViewModel>();
        builder.Services.AddTransient<RegistroNegocioViewModel>();
        builder.Services.AddTransient<NuevoTicketViewModel>();
        builder.Services.AddTransient<HomeViewModel>();
        builder.Services.AddTransient<RegistroClienteViewModel>();
        builder.Services.AddTransient<ColaNegocioViewModel>();
        builder.Services.AddTransient<QrScannerViewModel>();
        builder.Services.AddTransient<EstadisticasViewModel>();
        builder.Services.AddSingleton<TurnoViewModel>();

        // PÁGINAS DE LISTADOS
        builder.Services.AddTransient<ClientesPage>();
        builder.Services.AddTransient<NegociosPage>();
        builder.Services.AddTransient<ServiciosPage>();
        builder.Services.AddTransient<TurnosPage>();

        // PÁGINAS DE FORMULARIOS
        builder.Services.AddTransient<ClienteFormPage>();
        builder.Services.AddTransient<NegocioFormPage>();
        builder.Services.AddTransient<ServicioFormPage>();
        builder.Services.AddTransient<TurnoFormPage>();
        builder.Services.AddTransient<RegistroNegocioPage>();
        builder.Services.AddTransient<NuevoTicketPage>();
        builder.Services.AddTransient<RegistroClientePage>();
        builder.Services.AddTransient<ColaNegocioPage>();

        // SHELL (recibe ISesionService)
        builder.Services.AddTransient<AppShell>();

        // OTRAS PÁGINAS
        builder.Services.AddTransient<HomePage>();
        builder.Services.AddTransient<LoginPage>();
        builder.Services.AddTransient<QrScannerPage>();
        builder.Services.AddTransient<QrSucursalPage>();
        builder.Services.AddTransient<EstadisticasPage>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}