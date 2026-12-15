using LibVLCSharp.Shared;
using System.Windows.Controls;

namespace CameraViewer.Models
{
    /// <summary>
    /// Representa una vista de cámara individual con su reproductor
    /// </summary>
    public class CameraView
    {
        public CameraInfo Camera { get; set; }
        public MediaPlayer MediaPlayer { get; set; }
        public Media? CurrentMedia { get; set; }
        public bool IsRecording { get; set; }
        public string? RecordingPath { get; set; }
        public bool IsMuted { get; set; }
        public Button? AudioButton { get; set; } // Referencia al botón de audio individual
        public Border? IdleOverlay { get; set; } // Cubre el VideoView mientras no hay stream reproduciéndose

        // Última calidad (HD/SD) con la que se pidió arrancar esta celda. Se usa para el
        // fallback automático a HD si el sub-stream SD falla (ver EncounteredError en MainWindow).
        public StreamQuality? LastRequestedQuality { get; set; }

        // Se incrementa cada vez que StartCamera arranca para esta celda; una continuación async
        // (tras un await a ONVIF) se descarta si el valor cambió mientras esperaba — evita que
        // dos StartCamera concurrentes sobre la misma celda hagan Play() en orden invertido.
        public int StartGeneration { get; set; }

        // true si el Media actualmente reproduciéndose se abrió CON audio (sin ":no-audio").
        // Si es false y el usuario desmutea, ToggleAudio debe reconectar la celda para que el
        // audio exista de verdad (ver StartCamera / IStreamOptionsBuilder.BuildMediaOptions).
        public bool MediaHasAudio { get; set; } = true;

        public CameraView(CameraInfo camera, MediaPlayer mediaPlayer)
        {
            Camera = camera;
            MediaPlayer = mediaPlayer;
            IsRecording = false;
            IsMuted = true; // Start muted by default
        }

        public void Dispose()
        {
            CurrentMedia?.Dispose();
            MediaPlayer?.Stop();
            MediaPlayer?.Dispose();
        }
    }
}
