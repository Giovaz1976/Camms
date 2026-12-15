using CameraViewer.Configuration;
using CameraViewer.Interfaces.Streaming;
using CameraViewer.Models;

namespace CameraViewer.Implementation.Streaming
{
    /// <summary>
    /// Implementación de IStreamQualityPolicy sobre StreamingSettings.Quality.
    /// </summary>
    public class StreamQualityPolicy : IStreamQualityPolicy
    {
        private readonly StreamingSettings _settings;

        public StreamQualityPolicy(StreamingSettings settings)
        {
            _settings = settings;
        }

        public StreamQuality Resolve(int activeCameraCount, bool isPoppedOut, StreamQuality? manualOverride)
        {
            if (manualOverride.HasValue)
                return manualOverride.Value;

            var q = _settings.Quality;

            if (!q.AutoByLayout)
                return StreamQuality.Main;

            if (isPoppedOut && q.PopOutUsesMainStream)
                return StreamQuality.Main;

            if (activeCameraCount >= q.SubStreamWhenCamerasAtLeast)
                return StreamQuality.Sub;

            return StreamQuality.Main;
        }
    }
}
