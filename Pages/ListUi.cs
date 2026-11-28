namespace FilaVirtual.Pages;

// Piezas comunes de las listas (Negocios, Servicios, Clientes).
internal static class ListUi
{
    // Botón de eliminar pequeño (icono) para cada fila.
    public static Button BotonEliminarPequeno(EventHandler alTocar)
    {
        var boton = new Button
        {
            Text = "🗑",
            FontSize = 14,
            Padding = 0,
            WidthRequest = 38,
            HeightRequest = 38,
            CornerRadius = 19,
            BackgroundColor = Color.FromArgb("#FEE4E2"),
            TextColor = Color.FromArgb("#B42318"),
            VerticalOptions = LayoutOptions.Start
        };

        boton.Clicked += alTocar;
        return boton;
    }

    // Tocar la tarjeta abre el registro en modo edición.
    public static void TocarParaEditar(
        View tarjeta,
        EventHandler<TappedEventArgs> alTocar)
    {
        var gesto = new TapGestureRecognizer();
        gesto.Tapped += alTocar;
        tarjeta.GestureRecognizers.Add(gesto);
    }
}
