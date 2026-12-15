# 🎯 Guía de Ajuste de Latencia

> Reescrita tras investigar por qué el video iba ~1s por detrás del tiempo real. La versión
> anterior de este documento recomendaba ajustar valores directamente en `MainWindow.xaml.cs`
> y afirmaba cosas que resultaron ser incorrectas (ver "Correcciones" abajo) — ya no aplica.

## Dónde se configura ahora

Ya **no** se edita código para ajustar la latencia. Todo vive en `appsettings.json`, sección
`Streaming`, y lo consumen tres clases puras en `Implementation/Streaming/`:

- `StreamOptionsBuilder` — arma las opciones de LibVLC (globales y por-stream).
- `RtspUrlBuilder` — arma la URL RTSP directa (formato V380) para forzar SD.
- `StreamQualityPolicy` — decide HD o SD según cuántas cámaras están activas.

```jsonc
"Streaming": {
  "ActivePreset": "Balanced",            // "LowLatency" | "Balanced" | "Smooth"
  "Presets": {
    "LowLatency": { "NetworkCachingMs": 50,  "LiveCachingMs": 50,  "ClockJitterMs": 0 },
    "Balanced":   { "NetworkCachingMs": 150, "LiveCachingMs": 150, "ClockJitterMs": 200 },
    "Smooth":     { "NetworkCachingMs": 500, "LiveCachingMs": 500, "ClockJitterMs": 1000 }
  },
  "Decoder": { "Threads": 1 },
  "Audio": { "DisableWhenMuted": true },
  "Quality": { "AutoByLayout": true, "SubStreamWhenCamerasAtLeast": 2 }
}
```

Cambiar `ActivePreset` (o los valores de un preset) y reiniciar la app es todo lo que hace falta
para probar otro punto del balance latencia/estabilidad — ya no hay que tocar `MainWindow.xaml.cs`.

## Qué causaba el segundo de retraso (no era el buffer)

El buffer de red **ya estaba en el mínimo** (`network-caching=50`) antes de este cambio, así que
el retraso no venía de ahí. Las causas reales, de mayor a menor impacto:

1. **`clock-jitter` nunca se configuraba.** El default de VLC 3 es **5000 ms** — es el techo de
   cuánto delay adicional puede acumular el algoritmo de reloj de entrada por encima del caching.
   Con WiFi con jitter, VLC crecía el `pts_delay` hacia ~1 s y se quedaba ahí. Ahora se fija
   explícitamente (`ClockJitterMs`, 200 ms en el preset Balanced).
2. **El audio era el reloj maestro del stream.** Aunque todos los paneles arrancan muteados,
   `MediaPlayer.Mute` solo silencia — no quita la salida de audio (`aout`), y en VLC 3 el audio
   manda el reloj si existe. La opción `:no-audio` por-stream (`Audio.DisableWhenMuted`) elimina
   ese reloj maestro, pero **se verificó con hardware real que es riesgosa**: con una cámara V380
   real, `:no-audio` dejó el stream colgado en silencio — `MediaPlayer` reportaba "Playing" pero
   nunca llegaba un solo frame, y `EncounteredError` nunca se disparaba, así que no hay forma de
   detectarlo ni recuperarse automáticamente. Causa probable: la cámara anuncia audio en su SDP
   y espera que el cliente haga `SETUP` de esa pista antes de aceptar `PLAY`; si el cliente omite
   el audio, el servidor RTSP embebido se queda esperando. **Por eso el default es `false`** —
   actívala solo si confirmaste que tu cámara específica tolera esto.
3. **`:sout-keep` en la grabación.** Esa opción le pedía a VLC mantener viva la cadena de `sout`
   entre medias; como el `MediaPlayer` se reutiliza al parar una grabación, el stream "en vivo"
   podía seguir pasando por `sout display` + `sout-mux-caching` (1500 ms por defecto) hasta cerrar
   la app. Se quitó por completo — no aportaba nada, cada grabación ya crea un `Media` nuevo.
4. La sección `Streaming` de `appsettings.json` **estaba bindeada pero nunca se leía**: los
   valores del JSON no tenían ningún efecto real. Ahora sí se consumen.

## Correcciones a mitos previos de este documento

- **`--avcodec-threads=8` no ayuda con cortes** (el documento anterior lo sugería). Es una
  opción por *decoder*, no compartida entre streams: con 9 cámaras son ~18+ hilos, no 8. Y el
  *frame-level threading* de libavcodec retiene hasta `threads-1` frames antes de emitir el
  primero — más threads probablemente **añade** latencia. El default actual es `Decoder.Threads=1`.
- **`--avcodec-hurry-up`, `--drop-late-frames`, `--skip-frames`, `--audio-desync=0`,
  `--audio-time-stretch`, `--audio-resampler=soxr` eran no-ops**: ya son los defaults de VLC 3.
  Seguían en el array anterior sin hacer nada; se limpiaron.
- La decodificación por hardware **ya estaba intentándose por defecto** (`avcodec-hw=any`).
  No había que "activarla" — solo tiene sentido forzar un backend concreto (`d3d11va`) si se
  mide headroom real de CPU, nunca como default (riesgo de pantalla negra sin fallback).

## Sub-stream (SD) automático en multi-cámara

Con 1 cámara en pantalla (o despegada a su propia ventana, pop-out) se usa HD. Con
`Quality.SubStreamWhenCamerasAtLeast` o más cámaras activas en el grid, se usa automáticamente
el sub-stream SD (`/live/ch00_1`) — menos bitrate, menos trabajo de decodificación, típicamente
menos latencia. El botón **⚙️** en la barra superior cicla `Auto → HD → SD → Auto`: en `Auto`
decide `StreamQualityPolicy`; `HD`/`SD` fuerzan la calidad manualmente para todas las cámaras.

Si una cámara ONVIF no-V380 no sirve `/live/ch00_1`, la celda cae automáticamente de vuelta a HD
(`Quality.FallbackToMainIfSubFails`) en vez de quedar negra.

## Factores que siguen fuera del control de la app

1. **Red WiFi vs Ethernet** — WiFi añade jitter variable; Ethernet es la opción más predecible.
2. **El encoder de la propia cámara** (GOP/keyframe interval, buffer interno) — si `ffplay`/`vlc`
   apuntados directo a la cámara ya muestran ~1s, el techo lo pone la cámara, no la app. Medir
   esto primero (ver sección de verificación) antes de tocar cualquier preset.
3. **Hardware del PC** — una GPU con buen soporte de decodificación por hardware da más margen
   con 4-9 streams simultáneos, pero no es la causa típica de ~1s de retraso en 1 sola cámara.

## Solución de problemas

### Video se congela / se ve entrecortado
Sube de preset: `LowLatency` → `Balanced` → `Smooth`. `Smooth` sube caching y jitter tolerado a
costa de más retraso — es la opción correcta en WiFi inestable, no un `avcodec-threads` alto.

### Latencia alta a pesar de `LowLatency`
1. Confirma que no sea el encoder de la cámara (`ffplay -fflags nobuffer -flags low_delay
   -rtsp_transport tcp rtsp://<ip>/live/ch00_0` directo, sin pasar por la app).
2. Si grabaste alguna vez en esta sesión, reinicia la app — aunque ya no se usa `:sout-keep`,
   es la primera sospecha si la latencia sube justo después de parar una grabación.

### Quiero medir si de verdad bajó
Método "glass-to-glass": abre un cronómetro con milisegundos en pantalla completa, apunta la
cámara hacia esa pantalla, pon la ventana de CameraViewer al lado, y fotografía ambos con el
celular (no uses captura de pantalla: el `VideoView` pinta con una ventana nativa propia y una
captura GDI puede salir negra donde está el video). Latencia = cronómetro real − cronómetro en
el video de la foto.
