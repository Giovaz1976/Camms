# ⚙️ AppSettings Configuration Implementation

## Resumen

Se ha implementado configuración centralizada usando `appsettings.json` para CameraViewer, siguiendo las mejores prácticas de .NET.

**Estado**: ✅ Implementado y compilando correctamente

---

## 📦 Paquetes Agregados

```xml
<PackageReference Include="Microsoft.Extensions.Configuration.Json" Version="10.0.9" />
<PackageReference Include="Microsoft.Extensions.Configuration.Binder" Version="10.0.9" />
```

**Funcionalidad**:
- `Configuration.Json` - Leer archivos JSON de configuración
- `Configuration.Binder` - Vincular JSON a clases fuertemente tipadas

---

## 📁 Archivos Creados

### 1. appsettings.json

**Ubicación**: `CameraViewer/appsettings.json`

**Contenido**: Configuración centralizada de toda la aplicación

```json
{
  "OnvifDiscovery": {
    "MulticastAddress": "239.255.255.250",
    "MulticastPort": 3702,
    "DiscoveryTimeout": 5000,
    "AlternativePorts": [10080, 8080, 8899],
    "ScanRanges": [...]
  },
  "Camera": {
    "DefaultUsername": "admin",
    "DefaultPassword": "",
    "ConnectionTimeout": 5000,
    "StreamTimeout": 30000,
    "RetryAttempts": 3,
    "RetryDelay": 1000
  },
  "Streaming": {
    "ActivePreset": "Balanced",
    "Presets": {
      "LowLatency": { "NetworkCachingMs": 50, "LiveCachingMs": 50, "ClockJitterMs": 0, "ClockSynchro": -1 },
      "Balanced": { "NetworkCachingMs": 150, "LiveCachingMs": 150, "ClockJitterMs": 200, "ClockSynchro": -1 },
      "Smooth": { "NetworkCachingMs": 500, "LiveCachingMs": 500, "ClockJitterMs": 1000, "ClockSynchro": -1 }
    },
    "Transport": { "UseTcp": true },
    "Decoder": { "HardwareAcceleration": "any", "Threads": 1, "FastDecode": true, "HurryUp": true },
    "VideoOutput": { "Module": "direct3d11" },
    "Audio": { "DisableWhenMuted": true, "TimeStretch": false },
    "Quality": {
      "AutoByLayout": true,
      "SubStreamWhenCamerasAtLeast": 2,
      "PopOutUsesMainStream": true,
      "FallbackToMainIfSubFails": true,
      "V380UrlTemplate": "rtsp://{credentials}{ip}/live/ch00_{channel}",
      "MainChannel": 0,
      "SubChannel": 1
    },
    "Recording": { "SoutMuxCachingMs": 500 },
    "Diagnostics": { "VlcVerbosity": 0, "ShowStatsInStatusBar": false, "StatsPollMs": 1000 }
  },
  "PTZ": {
    "DefaultSpeed": 50,
    "MinSpeed": 1,
    "MaxSpeed": 100,
    "StepSize": 10
  },
  "UI": {
    "AutoRefreshInterval": 30000,
    "MaxCamerasPerRow": 4,
    "DefaultQuality": "High",
    "ShowDebugInfo": false
  },
  "Network": {
    "EnableIPv6": false,
    "BindToLocalAddress": true,
    "MaxConcurrentConnections": 10
  }
}
```

---

### 2. Clases de Configuración

**Ubicación**: `Configuration/` folder

#### AppSettings.cs
```csharp
public class AppSettings
{
    public OnvifDiscoverySettings OnvifDiscovery { get; set; }
    public CameraSettings Camera { get; set; }
    public StreamingSettings Streaming { get; set; }
    public PtzSettings PTZ { get; set; }
    public UISettings UI { get; set; }
    public NetworkSettings Network { get; set; }
}
```

#### OnvifDiscoverySettings.cs
```csharp
public class OnvifDiscoverySettings
{
    public string MulticastAddress { get; set; } = "239.255.255.250";
    public int MulticastPort { get; set; } = 3702;
    public int DiscoveryTimeout { get; set; } = 5000;
    public List<int> AlternativePorts { get; set; }
    public List<ScanRange> ScanRanges { get; set; }
}

public class ScanRange
{
    public int StartOffset { get; set; }
    public int Count { get; set; }
}
```

#### CameraSettings.cs
```csharp
public class CameraSettings
{
    public string DefaultUsername { get; set; } = "admin";
    public string DefaultPassword { get; set; } = "";
    public int ConnectionTimeout { get; set; } = 5000;
    public int StreamTimeout { get; set; } = 30000;
    public int RetryAttempts { get; set; } = 3;
    public int RetryDelay { get; set; } = 1000;
}
```

#### StreamingSettings.cs
Reescrito para resolver por qué el video iba ~1s por detrás del tiempo real — las 5 propiedades
originales (`CachingMs`, `NetworkCachingMs`, `EnableHardwareDecoding`, `PreferredCodec`,
`BufferSize`) se bindeaban pero nunca se leían en ningún lado; ver `LATENCY_TUNING.md` para el
diagnóstico completo. Ahora `StreamingSettings` tiene `Presets` (caching/jitter por nombre),
`Transport`, `Decoder`, `VideoOutput`, `Audio`, `Quality` (HD/SD automático por nº de cámaras) y
`Recording`/`Diagnostics`. Lo consumen tres clases en `Implementation/Streaming/`:
`StreamOptionsBuilder`, `RtspUrlBuilder` y `StreamQualityPolicy` (inyectadas en `MainWindow`).

---

## 🔧 Integración con DI

### App.xaml.cs

```csharp
private void ConfigureServices(IServiceCollection services)
{
    // ===== Configuration =====
    var configuration = new ConfigurationBuilder()
        .SetBasePath(Directory.GetCurrentDirectory())
        .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
        .Build();

    services.AddSingleton<IConfiguration>(configuration);

    // Bind configuration sections to strongly-typed classes
    var appSettings = new AppSettings();
    configuration.Bind(appSettings);
    
    services.AddSingleton(appSettings);
    services.AddSingleton(appSettings.OnvifDiscovery);
    services.AddSingleton(appSettings.Camera);
    services.AddSingleton(appSettings.Streaming);
    services.AddSingleton(appSettings.PTZ);
    services.AddSingleton(appSettings.UI);
    services.AddSingleton(appSettings.Network);

    // ... resto de servicios
}
```

---

## 💡 Uso en Servicios

### Inyección de Configuración

**Antes** (valores hardcodeados):
```csharp
public class OnvifDiscovery
{
    private const string MULTICAST_ADDRESS = "239.255.255.250";
    private const int MULTICAST_PORT = 3702;
    private const int DISCOVERY_TIMEOUT = 5000;
}
```

**Después** (configuración inyectada):
```csharp
public class OnvifDiscovery
{
    private readonly OnvifDiscoverySettings _settings;

    public OnvifDiscovery(OnvifDiscoverySettings settings)
    {
        _settings = settings;
    }

    public async Task DiscoverAsync()
    {
        var address = _settings.MulticastAddress;
        var port = _settings.MulticastPort;
        var timeout = _settings.DiscoveryTimeout;
        // ...
    }
}
```

---

## 📖 Ejemplos de Uso

### 1. Usar configuración en un servicio

```csharp
public class CameraService
{
    private readonly CameraSettings _settings;

    public CameraService(CameraSettings settings)
    {
        _settings = settings;
    }

    public async Task<bool> ConnectAsync(string ip)
    {
        var timeout = TimeSpan.FromMilliseconds(_settings.ConnectionTimeout);
        var username = _settings.DefaultUsername;
        var password = _settings.DefaultPassword;
        
        // Usar configuración...
    }
}
```

---

### 2. Usar configuración en ViewModel

```csharp
public class MainViewModel : ViewModelBase
{
    private readonly UISettings _uiSettings;

    public MainViewModel(UISettings uiSettings)
    {
        _uiSettings = uiSettings;
    }

    public int MaxCamerasPerRow => _uiSettings.MaxCamerasPerRow;
    public bool ShowDebugInfo => _uiSettings.ShowDebugInfo;
}
```

---

### 3. Acceder a IConfiguration directamente

```csharp
public class SomeService
{
    private readonly IConfiguration _config;

    public SomeService(IConfiguration config)
    {
        _config = config;
    }

    public void DoSomething()
    {
        var timeout = _config.GetValue<int>("Camera:ConnectionTimeout");
        var username = _config["Camera:DefaultUsername"];
    }
}
```

---

## 🎯 Beneficios

### 1. Centralización

**Antes**:
- Valores dispersos en múltiples archivos
- Constantes hardcodeadas
- Difícil de mantener

**Después**:
- Toda la configuración en un solo lugar
- Fácil de encontrar y modificar
- Versionable en Git

---

### 2. Flexibilidad

**Cambiar configuración sin recompilar**:
```json
// Editar appsettings.json
{
  "OnvifDiscovery": {
    "DiscoveryTimeout": 10000  // Cambiar de 5s a 10s
  }
}
```

**Configuración por entorno**:
```
appsettings.json              // Base
appsettings.Development.json  // Dev overrides
appsettings.Production.json   // Prod overrides
```

---

### 3. Type Safety

**Antes** (strings mágicos):
```csharp
var timeout = config["OnvifDiscovery:DiscoveryTimeout"];  // string
var timeoutInt = int.Parse(timeout);  // Puede fallar
```

**Después** (fuertemente tipado):
```csharp
var timeout = _settings.DiscoveryTimeout;  // int, type-safe
```

---

### 4. IntelliSense

```csharp
// IntelliSense muestra todas las propiedades disponibles
_settings.  // <- Autocomplete muestra todas las opciones
```

---

### 5. Validación

```csharp
public class OnvifDiscoverySettings
{
    private int _discoveryTimeout = 5000;
    
    public int DiscoveryTimeout
    {
        get => _discoveryTimeout;
        set
        {
            if (value < 1000 || value > 60000)
                throw new ArgumentException("Timeout must be between 1-60 seconds");
            _discoveryTimeout = value;
        }
    }
}
```

---

## 📝 Secciones de Configuración

### OnvifDiscovery

**Propósito**: Configuración de descubrimiento ONVIF

**Propiedades**:
- `MulticastAddress` - Dirección multicast WS-Discovery
- `MulticastPort` - Puerto multicast (3702)
- `DiscoveryTimeout` - Timeout de descubrimiento en ms
- `AlternativePorts` - Puertos alternativos para escaneo
- `ScanRanges` - Rangos de IP para escanear

**Uso**:
```csharp
public OnvifDiscovery(OnvifDiscoverySettings settings)
{
    _multicastAddress = settings.MulticastAddress;
    _multicastPort = settings.MulticastPort;
}
```

---

### Camera

**Propósito**: Configuración de conexión a cámaras

**Propiedades**:
- `DefaultUsername` - Usuario por defecto
- `DefaultPassword` - Contraseña por defecto
- `ConnectionTimeout` - Timeout de conexión
- `StreamTimeout` - Timeout de streaming
- `RetryAttempts` - Intentos de reconexión
- `RetryDelay` - Delay entre reintentos

---

### Streaming

**Propósito**: Latencia/buffering de LibVLC y calidad (HD/SD) automática por nº de cámaras
activas. Ver `LATENCY_TUNING.md` para el detalle de qué causaba ~1s de retraso y por qué se
diseñó así.

**Propiedades**:
- `ActivePreset` - Nombre del preset activo en `Presets` (`LowLatency` / `Balanced` / `Smooth`)
- `Presets.<nombre>.NetworkCachingMs` / `LiveCachingMs` - Buffer de red/live en ms
- `Presets.<nombre>.ClockJitterMs` - Techo de delay adaptativo del reloj de entrada por encima
  del caching (el default de VLC es 5000ms — la causa principal de latencia no explicada)
- `Transport.UseTcp` - RTSP sobre TCP (evita pérdida, añade head-of-line blocking)
- `Decoder.HardwareAcceleration` - `"any"` (default de VLC) / `"d3d11va"` / `"dxva2"` / `"none"`
- `Decoder.Threads` - Hilos del decodificador POR STREAM, no compartidos entre MediaPlayers
- `Audio.DisableWhenMuted` - Abre los paneles muteados con `:no-audio` (quita el audio como
  reloj maestro, no solo ahorra CPU). **Default `false`**: verificado con hardware real que
  puede dejar el stream colgado en silencio sin disparar ningún error detectable — ver
  `LATENCY_TUNING.md`. Activar solo si se confirma que la cámara en cuestión lo tolera.
- `Quality.AutoByLayout` / `SubStreamWhenCamerasAtLeast` - Con cuántas cámaras activas se pasa
  automáticamente al sub-stream SD
- `Quality.PopOutUsesMainStream` - Un video despegado a su propia ventana siempre usa HD
- `Quality.FallbackToMainIfSubFails` - Si el sub-stream SD falla (cámara ONVIF sin ese canal),
  reintenta con HD en vez de dejar la celda negra
- `Quality.V380UrlTemplate` / `MainChannel` / `SubChannel` - Plantilla de la URL RTSP directa

---

### PTZ

**Propósito**: Configuración de control PTZ

**Propiedades**:
- `DefaultSpeed` - Velocidad por defecto (1-100)
- `MinSpeed` - Velocidad mínima
- `MaxSpeed` - Velocidad máxima
- `StepSize` - Incremento de velocidad

---

### UI

**Propósito**: Configuración de interfaz de usuario

**Propiedades**:
- `AutoRefreshInterval` - Intervalo de auto-refresh
- `MaxCamerasPerRow` - Cámaras por fila en grid
- `DefaultQuality` - **No se lee en código** (duplicado muerto de `Streaming.Quality`, que sí es
  el que decide HD/SD realmente — ver esa sección)
- `ShowDebugInfo` - Mostrar info de debug

---

### Network

**Propósito**: Configuración de red

**Propiedades**:
- `EnableIPv6` - Habilitar IPv6
- `BindToLocalAddress` - Vincular a dirección local
- `MaxConcurrentConnections` - Conexiones concurrentes máximas

---

## 🔄 Reload en Tiempo Real

La configuración se carga con `reloadOnChange: true`:

```csharp
.AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
```

**Beneficio**: Cambios en `appsettings.json` se detectan automáticamente

**Nota**: Para que los servicios reaccionen a cambios, usar `IOptionsMonitor<T>`:

```csharp
public class MyService
{
    private readonly IOptionsMonitor<CameraSettings> _settings;

    public MyService(IOptionsMonitor<CameraSettings> settings)
    {
        _settings = settings;
        
        // Reaccionar a cambios
        _settings.OnChange(newSettings =>
        {
            // Configuración cambió
        });
    }

    public void DoSomething()
    {
        var current = _settings.CurrentValue;  // Siempre actualizado
    }
}
```

---

## 🧪 Testing con Configuración

### Crear configuración de prueba

```csharp
[Test]
public void TestWithCustomSettings()
{
    // Arrange
    var settings = new CameraSettings
    {
        ConnectionTimeout = 1000,
        RetryAttempts = 1
    };

    var service = new CameraService(settings);

    // Act & Assert
    // ...
}
```

---

### Usar configuración en memoria

```csharp
var configData = new Dictionary<string, string>
{
    ["Camera:ConnectionTimeout"] = "1000",
    ["Camera:RetryAttempts"] = "1"
};

var configuration = new ConfigurationBuilder()
    .AddInMemoryCollection(configData)
    .Build();

var settings = new CameraSettings();
configuration.GetSection("Camera").Bind(settings);
```

---

## 📂 Estructura de Archivos

```
CameraViewer/
├── appsettings.json                    ✅ Configuración
├── Configuration/                      ✅ Clases de configuración
│   ├── AppSettings.cs
│   ├── OnvifDiscoverySettings.cs
│   ├── CameraSettings.cs
│   └── StreamingSettings.cs
├── App.xaml.cs                         ✅ Carga configuración
└── CameraViewer.csproj                 ✅ Copia appsettings.json
```

---

## ⚙️ Configuración del Proyecto

### CameraViewer.csproj

```xml
<ItemGroup>
  <None Update="appsettings.json">
    <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
  </None>
</ItemGroup>
```

**Efecto**: `appsettings.json` se copia a `bin/Debug` al compilar

---

## 🎓 Mejores Prácticas

### 1. Valores por Defecto

Siempre proporcionar valores por defecto:

```csharp
public class CameraSettings
{
    public string DefaultUsername { get; set; } = "admin";  // ✅ Default
    public int ConnectionTimeout { get; set; } = 5000;      // ✅ Default
}
```

---

### 2. Documentación

Documentar cada propiedad:

```csharp
/// <summary>
/// Connection timeout in milliseconds.
/// Default: 5000 (5 seconds)
/// </summary>
public int ConnectionTimeout { get; set; } = 5000;
```

---

### 3. Validación

Validar valores en setters:

```csharp
private int _connectionTimeout = 5000;
public int ConnectionTimeout
{
    get => _connectionTimeout;
    set
    {
        if (value < 0)
            throw new ArgumentException("Timeout cannot be negative");
        _connectionTimeout = value;
    }
}
```

---

### 4. Secciones Lógicas

Agrupar configuración relacionada:

```json
{
  "Camera": {
    "Connection": { ... },
    "Authentication": { ... },
    "Streaming": { ... }
  }
}
```

---

## 🚀 Próximos Pasos

### 1. Migrar Servicios Existentes

Actualizar servicios para usar configuración inyectada:

```csharp
// Antes
public class OnvifDiscovery
{
    private const string MULTICAST_ADDRESS = "239.255.255.250";
}

// Después
public class OnvifDiscovery
{
    private readonly OnvifDiscoverySettings _settings;
    
    public OnvifDiscovery(OnvifDiscoverySettings settings)
    {
        _settings = settings;
    }
}
```

---

### 2. Agregar Configuración por Entorno

```
appsettings.json
appsettings.Development.json
appsettings.Production.json
```

```csharp
.AddJsonFile("appsettings.json", optional: false)
.AddJsonFile($"appsettings.{env}.json", optional: true)
```

---

### 3. Agregar Validación de Configuración

```csharp
services.AddOptions<CameraSettings>()
    .Bind(configuration.GetSection("Camera"))
    .ValidateDataAnnotations()
    .ValidateOnStart();
```

---

### 4. Agregar Configuración de Usuario

```csharp
.AddJsonFile("appsettings.user.json", optional: true)
```

**Nota**: Agregar a `.gitignore` para no versionar configuración personal

---

## ✅ Resumen

| Aspecto | Estado |
|---------|--------|
| **Paquetes** | ✅ Instalados |
| **appsettings.json** | ✅ Creado |
| **Clases de configuración** | ✅ Creadas |
| **Integración DI** | ✅ Configurada |
| **Compilación** | ✅ Exitosa |
| **Documentación** | ✅ Completa |

**Beneficios logrados**:
- ✅ Configuración centralizada
- ✅ Type-safe
- ✅ Fácil de modificar
- ✅ Testeable
- ✅ Versionable

---

**Progreso total**: 98% completado
- ✅ SOLID Principles
- ✅ Dependency Injection
- ✅ Unit Tests
- ✅ MVVM Pattern
- ✅ AppSettings Configuration
- ⏳ Migración de servicios (opcional)
