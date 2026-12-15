using CameraViewer.Models;

namespace CameraViewer.Interfaces.Streaming
{
    /// <summary>
    /// Construye URLs RTSP directas en formato V380 (rtsp://.../live/ch00_&lt;canal&gt;),
    /// sin pasar por ONVIF. Usado para forzar el sub-stream (SD) ignorando a propósito
    /// cualquier CustomRtspUrl cacheada desde ONVIF.
    /// </summary>
    public interface IRtspUrlBuilder
    {
        /// <summary>Construye la URL RTSP directa para la calidad indicada.</summary>
        string BuildDirectUrl(CameraInfo camera, StreamQuality quality);
    }
}
