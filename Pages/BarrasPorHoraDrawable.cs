namespace FilaVirtual.Pages;

// Gráfico de barras dibujado a mano con Microsoft.Maui.Graphics (sin paquetes extra).
public class BarrasPorHoraDrawable : IDrawable
{
    public int[] Datos { get; set; } = new int[24];

    public void Draw(ICanvas canvas, RectF area)
    {
        canvas.SaveState();

        int maximo = Datos.Length > 0 ? Datos.Max() : 0;

        if (maximo == 0)
        {
            canvas.FontColor = Color.FromArgb("#98A2B3");
            canvas.FontSize = 13;
            canvas.DrawString(
                "Sin tickets en este periodo",
                area.X, area.Y, area.Width, area.Height,
                HorizontalAlignment.Center, VerticalAlignment.Center);

            canvas.RestoreState();
            return;
        }

        // Solo se dibujan las horas con actividad (con un margen de una hora).
        int primera = Math.Max(0, Array.FindIndex(Datos, d => d > 0) - 1);
        int ultima = Math.Min(23, Array.FindLastIndex(Datos, d => d > 0) + 1);

        // Mínimo 6 columnas para que las barras no queden enormes.
        while (ultima - primera + 1 < 6)
        {
            if (ultima < 23) ultima++;
            if (ultima - primera + 1 < 6 && primera > 0) primera--;
            if (primera == 0 && ultima == 23) break;
        }

        int columnas = ultima - primera + 1;

        const float margenArriba = 20f;
        const float margenAbajo = 24f;
        const float margenLado = 8f;

        float ancho = area.Width - margenLado * 2;
        float altoUtil = area.Height - margenArriba - margenAbajo;
        float ranura = ancho / columnas;
        float anchoBarra = ranura * 0.62f;
        float baseY = area.Y + margenArriba + altoUtil;

        canvas.FontSize = 10;

        for (int i = 0; i < columnas; i++)
        {
            int hora = primera + i;
            int valor = Datos[hora];

            float x = area.X + margenLado + i * ranura + (ranura - anchoBarra) / 2;
            float alto = valor / (float)maximo * altoUtil;

            if (valor > 0)
            {
                // La hora con más demanda se resalta en naranja.
                canvas.FillColor = valor == maximo
                    ? Color.FromArgb("#F79009")
                    : Color.FromArgb("#087BF5");

                canvas.FillRoundedRectangle(x, baseY - alto, anchoBarra, alto, 4);

                canvas.FontColor = Color.FromArgb("#344054");
                canvas.DrawString(
                    valor.ToString(),
                    x - 6, baseY - alto - 15, anchoBarra + 12, 14,
                    HorizontalAlignment.Center, VerticalAlignment.Bottom);
            }

            canvas.FontColor = Color.FromArgb("#667085");
            canvas.DrawString(
                hora.ToString(),
                x - 6, baseY + 4, anchoBarra + 12, 16,
                HorizontalAlignment.Center, VerticalAlignment.Top);
        }

        canvas.RestoreState();
    }
}
