using CameraViewer.Models;

namespace CameraViewer.Interfaces.Streaming
{
    /// <summary>
    /// Decide HD (Main) o SD (Sub) según el nº de cámaras activas, si el panel está
    /// despegado (pop-out) y un posible override manual del usuario.
    /// </summary>
    public interface IStreamQualityPolicy
    {
        /// <summary>
        /// Resuelve la calidad a usar.
        /// Precedencia: manualOverride (si no es null) &gt; !AutoByLayout → Main &gt;
        /// isPoppedOut &amp;&amp; PopOutUsesMainStream → Main &gt;
        /// activeCameraCount &gt;= SubStreamWhenCamerasAtLeast → Sub &gt; Main.
        /// </summary>
        StreamQuality Resolve(int activeCameraCount, bool isPoppedOut, StreamQuality? manualOverride);
    }
}
