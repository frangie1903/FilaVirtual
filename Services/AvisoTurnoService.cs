namespace FilaVirtual.Services;

/// <summary>
/// INNOVACIÓN 2 – Avisos de turno: vibra y HABLA en voz alta ("Faltan 2 turnos",
/// "¡Es tu turno!", "Ticket A-005, pase a ventanilla") usando solo las APIs del
/// teléfono (Vibration y TextToSpeech), sin servidores ni paquetes extra.
/// </summary>
public class AvisoTurnoService
{
    private Locale? _espanol;
    private bool _buscado;

    public async Task AnunciarAsync(string texto, bool vibrar = true)
    {
        if (vibrar)
        {
            try
            {
                if (Vibration.Default.IsSupported)
                    Vibration.Default.Vibrate(TimeSpan.FromMilliseconds(400));
            }
            catch
            {
                // Sin vibrador o sin permiso: el aviso por voz sigue funcionando.
            }
        }

        try
        {
            var locale = await ObtenerEspanolAsync();

            await TextToSpeech.Default.SpeakAsync(
                texto,
                new SpeechOptions { Locale = locale });
        }
        catch
        {
            // Sin motor de voz en el dispositivo: el aviso visual ya está en pantalla.
        }
    }

    private async Task<Locale?> ObtenerEspanolAsync()
    {
        if (_buscado)
            return _espanol;

        _buscado = true;

        try
        {
            var locales = await TextToSpeech.Default.GetLocalesAsync();

            _espanol = locales.FirstOrDefault(l =>
                string.Equals(l.Language, "es", StringComparison.OrdinalIgnoreCase));
        }
        catch
        {
            _espanol = null;
        }

        return _espanol;
    }
}
