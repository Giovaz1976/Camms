using System.Collections.Generic;
using CameraViewer.Models;

namespace CameraViewer.Interfaces.Streaming
{
    /// <summary>
    /// Contexto para resolver las opciones por-Media de un stream concreto.
    /// </summary>
    public class StreamOptionsContext
    {
        public StreamQuality Quality { get; set; } = StreamQuality.Main;

        /// <summary>Si false, se añade ":no-audio" (quita el audio como reloj maestro del stream).</summary>
        public bool WithAudio { get; set; } = true;
    }

    /// <summary>
    /// Construye las opciones de LibVLC a partir de StreamingSettings: el array de instancia
    /// (para "new LibVLC(...)") y las opciones por-Media (para "Media.AddOption(...)").
    /// Pura: no depende de LibVLC ni de ningún estado de UI.
    /// </summary>
    public interface IStreamOptionsBuilder
    {
        /// <summary>Opciones globales de instancia de LibVLC (caching del preset activo como respaldo + opciones que solo aplican a nivel de instancia).</summary>
        string[] BuildInstanceOptions();

        /// <summary>Opciones ":clave=valor" a aplicar sobre un Media concreto vía AddOption.</summary>
        IReadOnlyList<string> BuildMediaOptions(StreamOptionsContext context);
    }
}
