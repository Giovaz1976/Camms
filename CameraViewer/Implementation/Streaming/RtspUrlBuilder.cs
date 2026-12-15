using CameraViewer.Configuration;
using CameraViewer.Interfaces.Streaming;
using CameraViewer.Models;

namespace CameraViewer.Implementation.Streaming
{
    /// <summary>
    /// Implementación de IRtspUrlBuilder sobre StreamingSettings.Quality.
    /// </summary>
    public class RtspUrlBuilder : IRtspUrlBuilder
    {
        private readonly StreamingSettings _settings;

        public RtspUrlBuilder(StreamingSettings settings)
        {
            _settings = settings;
        }

        public string BuildDirectUrl(CameraInfo camera, StreamQuality quality)
        {
            var q = _settings.Quality;
            int channel = quality == StreamQuality.Sub ? q.SubChannel : q.MainChannel;

            string credentials = string.IsNullOrEmpty(camera.RtspPassword)
                ? $"{camera.RtspUsername}:@"
                : $"{camera.RtspUsername}:{camera.RtspPassword}@";

            return q.V380UrlTemplate
                .Replace("{credentials}", credentials)
                .Replace("{ip}", camera.IpAddress)
                .Replace("{channel}", channel.ToString());
        }
    }
}
