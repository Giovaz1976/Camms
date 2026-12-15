using System.Collections.Generic;
using System.Globalization;
using CameraViewer.Configuration;
using CameraViewer.Interfaces.Streaming;

namespace CameraViewer.Implementation.Streaming
{
    /// <summary>
    /// Implementación de IStreamOptionsBuilder sobre StreamingSettings.
    /// </summary>
    public class StreamOptionsBuilder : IStreamOptionsBuilder
    {
        private readonly StreamingSettings _settings;

        public StreamOptionsBuilder(StreamingSettings settings)
        {
            _settings = settings;
        }

        public string[] BuildInstanceOptions()
        {
            var preset = _settings.GetActivePreset();
            var options = new List<string>
            {
                // Caching del preset activo, como respaldo de instancia por si alguna opción
                // por-Media resultase no ser efectiva a ese nivel (ver BuildMediaOptions).
                $"--network-caching={preset.NetworkCachingMs}",
                $"--live-caching={preset.LiveCachingMs}",
                $"--clock-jitter={preset.ClockJitterMs}",
                $"--clock-synchro={preset.ClockSynchro}",
            };

            if (_settings.Transport.UseTcp)
                options.Add("--rtsp-tcp");

            if (_settings.Decoder.HardwareAcceleration != "any")
                options.Add($"--avcodec-hw={_settings.Decoder.HardwareAcceleration}");

            if (_settings.Decoder.Threads > 0)
                options.Add($"--avcodec-threads={_settings.Decoder.Threads}");

            if (_settings.Decoder.FastDecode)
                options.Add("--avcodec-fast");

            if (_settings.Decoder.HurryUp)
                options.Add("--avcodec-hurry-up");

            options.Add($"--vout={_settings.VideoOutput.Module}");

            if (!_settings.Audio.TimeStretch)
                options.Add("--no-audio-time-stretch");

            // Higiene: evita módulos/overlays innecesarios para una app WinExe sin consola.
            options.Add("--no-video-title-show");
            options.Add("--no-snapshot-preview");
            options.Add("--no-stats");
            options.Add("--no-sub-autodetect-file");
            options.Add("--no-lua");

            if (_settings.Diagnostics.VlcVerbosity > 0)
                options.Add($"--verbose={_settings.Diagnostics.VlcVerbosity}");

            return options.ToArray();
        }

        public IReadOnlyList<string> BuildMediaOptions(StreamOptionsContext context)
        {
            var preset = _settings.GetActivePreset();
            var options = new List<string>
            {
                $":network-caching={preset.NetworkCachingMs}",
                $":live-caching={preset.LiveCachingMs}",
                $":clock-jitter={preset.ClockJitterMs}",
                $":clock-synchro={preset.ClockSynchro}",
            };

            options.Add(_settings.Transport.UseTcp ? ":rtsp-tcp" : ":no-rtsp-tcp");

            if (_settings.Decoder.HardwareAcceleration != "any")
                options.Add($":avcodec-hw={_settings.Decoder.HardwareAcceleration}");

            if (_settings.Decoder.Threads > 0)
                options.Add($":avcodec-threads={_settings.Decoder.Threads.ToString(CultureInfo.InvariantCulture)}");

            if (_settings.Decoder.FastDecode)
                options.Add(":avcodec-fast");

            if (_settings.Decoder.HurryUp)
                options.Add(":avcodec-hurry-up");

            if (!context.WithAudio && _settings.Audio.DisableWhenMuted)
                options.Add(":no-audio");

            return options;
        }
    }
}
