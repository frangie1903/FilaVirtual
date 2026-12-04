using FilaVirtual.Data;
using Microsoft.Extensions.DependencyInjection;

namespace FilaVirtual;

public partial class App : Application
{
    private readonly SQLiteDataService _database;
    private readonly IServiceProvider _services;

    public App(SQLiteDataService database, IServiceProvider services)
    {
        InitializeComponent();

        _database = database;
        _services = services;
    }

    protected override Window CreateWindow(
        IActivationState? activationState)
    {
        // AppShell ahora recibe ISesionService, así que se crea desde DI.
        return new Window(_services.GetRequiredService<AppShell>());
    }
}
