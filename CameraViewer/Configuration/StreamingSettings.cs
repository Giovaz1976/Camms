using System.Collections.Generic;

namespace CameraViewer.Configuration
{
    /// <summary>
    /// Un conjunto de valores de buffering/latencia para LibVLC, identificado por nombre
    /// (p. ej. "LowLatency", "Balanced", "Smooth"). Se selecciona vía Streaming.ActivePreset.
    /// </summary>
    public class StreamingCachingPreset
    {
        /// <summary>network-caching en milisegundos.</summary>
        public int NetworkCachingMs { get; set; } = 150;

        /// <summary>live-caching en milisegundos.</summary>
        public int LiveCachingMs { get; set; } = 150;

        /// <summary>
        /// clock-jitter en milisegundos: techo de cuánto delay adaptativo puede añadir el
        /// algoritmo de reloj de entrada POR ENCIMA del caching. El default de VLC (5000ms) es
        /// la causa más probable de que la latencia crezca aunque el caching esté bajo.
        /// 0 = sin tolerancia (riesgo de drops en redes inestables).
        /// </summary>
        public int ClockJitterMs { get; set; } = 200;

        /// <summary>
        /// clock-synchro: -1 = automático (default de VLC, recomendado). 0 = desactivado.
        /// Efecto mal documentado — tratar como experimento, no como fix garantizado.
        /// </summary>
        public int ClockSynchro { get; set; } = -1;
    }

    public class StreamingTransportSettings
    {
        /// <summary>true = RTSP sobre TCP (evita pérdida, pero añade head-of-line blocking).</summary>
        public bool UseTcp { get; set; } = true;
    }

    public class StreamingDecoderSettings
    {
        /// <summary>
        /// "any" (default de VLC, ya intenta HW decoding con fallback a software),
        /// "d3d11va", "dxva2" o "none". No usar un valor distinto de "any" como default de fábrica.
        /// </summary>
        public string HardwareAcceleration { get; set; } = "any";

        /// <summary>
        /// Hilos del decodificador POR STREAM (avcodec-threads), no compartidos entre MediaPlayers.
        /// Valores altos pueden AUMENTAR la latencia por frame-level threading. 0 = auto de VLC.
        /// </summary>
        public int Threads { get; set; } = 1;

        public bool FastDecode { get; set; } = true;
        public bool HurryUp { get; set; } = true;
    }

    public class StreamingVideoOutputSettings
    {
        /// <summary>Módulo de video output global (no aplica por-Media).</summary>
        public string Module { get; set; } = "direct3d11";
    }

    public class StreamingAudioSettings
    {
        /// <summary>
        /// Si true, los paneles muteados se abren con ":no-audio" — elimina el audio como
        /// reloj maestro del stream (no solo ahorra CPU). Desmutear implica reconectar esa celda.
        /// Default false: verificado con hardware real (cámara V380) que ":no-audio" puede dejar
        /// el stream colgado en silencio — MediaPlayer reporta "Playing" pero no llega NINGÚN
        /// frame y "EncounteredError" nunca se dispara, así que no hay forma de detectarlo ni
        /// recuperarse automáticamente (a diferencia del fallback SD→HD, que sí ve el error).
        /// Activar solo si se confirma que la cámara en cuestión tolera que el cliente no haga
        /// SETUP de la pista de audio que anuncia en el SDP.
        /// </summary>
        public bool DisableWhenMuted { get; set; } = false;

        /// <summary>
        /// Si false (default), se aplica "--no-audio-time-stretch" globalmente: desactiva la
        /// resincronización de audio, que trabaja en contra de la baja latencia.
        /// </summary>
        public bool TimeStretch { get; set; } = false;
    }

    public class StreamingQualitySettings
    {
        /// <summary>Si true, la calidad (HD/SD) se decide automáticamente según el nº de cámaras activas.</summary>
        public bool AutoByLayout { get; set; } = true;

        /// <summary>Nº mínimo de cámaras activas simultáneas a partir del cual se usa el sub-stream (SD).</summary>
        public int SubStreamWhenCamerasAtLeast { get; set; } = 2;

        /// <summary>Si true, una cámara despegada a su propia ventana (pop-out) siempre usa HD.</summary>
        public bool PopOutUsesMainStream { get; set; } = true;

        /// <summary>Si true, cuando el sub-stream SD falla (p. ej. cámara ONVIF sin /live/ch00_1), reintentar con HD.</summary>
        public bool FallbackToMainIfSubFails { get; set; } = true;

        /// <summary>
        /// Plantilla de URL RTSP directa (formato V380). Placeholders: {credentials}, {ip}, {channel}.
        /// </summary>
        public string V380UrlTemplate { get; set; } = "rtsp://{credentials}{ip}/live/ch00_{channel}";

        /// <summary>Sufijo de canal para el stream principal (HD).</summary>
        public int MainChannel { get; set; } = 0;

        /// <summary>Sufijo de canal para el sub-stream (SD).</summary>
        public int SubChannel { get; set; } = 1;
    }

    public class StreamingRecordingSettings
    {
        /// <summary>sout-mux-caching en milisegundos para la grabación (stream-copy a MP4).</summary>
        public int SoutMuxCachingMs { get; set; } = 500;
    }

    public class StreamingDiagnosticsSettings
    {
        /// <summary>Verbosidad del log de libvlc (0-2). 0 = sin logging extra.</summary>
        public int VlcVerbosity { get; set; } = 0;

        /// <summary>Si true, muestra stats de streaming (bitrate, frames perdidos) en la barra de estado.</summary>
        public bool ShowStatsInStatusBar { get; set; } = false;

        /// <summary>Intervalo de refresco de las stats, en milisegundos.</summary>
        public int StatsPollMs { get; set; } = 1000;
    }

    /// <summary>
    /// Configuration settings for video streaming (latencia, transporte, decodificación,
    /// calidad por layout y diagnósticos). Loaded from appsettings.json "Streaming" section.
    /// Consumida por IStreamOptionsBuilder / IRtspUrlBuilder / IStreamQualityPolicy.
    /// </summary>
    public class StreamingSettings
    {
        /// <summary>Nombre del preset activo en <see cref="Presets"/> (p. ej. "Balanced").</summary>
        public string ActivePreset { get; set; } = "Balanced";

        public Dictionary<string, StreamingCachingPreset> Presets { get; set; } = new()
        {
            ["LowLatency"] = new StreamingCachingPreset { NetworkCachingMs = 50, LiveCachingMs = 50, ClockJitterMs = 0, ClockSynchro = -1 },
            ["Balanced"] = new StreamingCachingPreset { NetworkCachingMs = 150, LiveCachingMs = 150, ClockJitterMs = 200, ClockSynchro = -1 },
            ["Smooth"] = new StreamingCachingPreset { NetworkCachingMs = 500, LiveCachingMs = 500, ClockJitterMs = 1000, ClockSynchro = -1 },
        };

        public StreamingTransportSettings Transport { get; set; } = new();
        public StreamingDecoderSettings Decoder { get; set; } = new();
        public StreamingVideoOutputSettings VideoOutput { get; set; } = new();
        public StreamingAudioSettings Audio { get; set; } = new();
        public StreamingQualitySettings Quality { get; set; } = new();
        public StreamingRecordingSettings Recording { get; set; } = new();
        public StreamingDiagnosticsSettings Diagnostics { get; set; } = new();

        /// <summary>
        /// Devuelve el preset activo, o el preset "Balanced" embebido si <see cref="ActivePreset"/>
        /// no coincide con ninguna clave de <see cref="Presets"/> (nunca lanza por configuración inválida).
        /// </summary>
        public StreamingCachingPreset GetActivePreset()
        {
            if (Presets.TryGetValue(ActivePreset, out var preset))
                return preset;

            return new StreamingCachingPreset();
        }
    }
}
