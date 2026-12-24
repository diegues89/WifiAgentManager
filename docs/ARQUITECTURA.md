# Guia de arquitectura y flujos de WifiAgentManager

Esta guia explica como esta organizado el proyecto y que servicio interviene en cada accion.
Esta pensada como punto de partida para desarrolladores que necesiten corregir, ampliar o mantener el sistema.

## Vista general

```mermaid
flowchart LR
    User[Usuario o cliente] --> API[WifiAgentManager.Api]
    User --> Swagger[Swagger]

    API --> Worker[WifiMonitoringWorker]
    API --> NetworkService[WifiNetworkService]
    API --> DiagnosticService[ConnectivityDiagnosticService]
    API --> IncidentService[WifiIncidentService]

    Worker --> NetworkRepository[IWifiNetworkRepository]
    Worker --> ConnectionProvider[IWifiConnectionProvider]
    Worker --> DiagnosticService
    Worker --> IncidentService
    Worker --> RecoveryCoordinator[IWifiRecoveryCoordinator]

    NetworkService --> NetworkRepository
    DiagnosticService --> ConnectivityChecker[IConnectivityChecker]
    DiagnosticService --> CheckRepository[IConnectivityCheckRepository]
    IncidentService --> IncidentRepository[IWifiIncidentRepository]

    NetworkMonitor[WifiNetworkMonitorService] --> NetworkRepository
    NetworkMonitor --> Scanner[IWifiScanner]
    NetworkMonitor --> ScanParser[IWifiScanParser]

    RecoveryCoordinator --> ConnectivityChecker
    RecoveryCoordinator --> NetworkMonitor
    RecoveryCoordinator --> RecoveryExecutor[IWifiRecoveryExecutor]
    RecoveryCoordinator --> Cooldown[IRecoveryCooldownService]

    NetworkRepository --> DbContext[WifiAgentDbContext]
    CheckRepository --> DbContext
    IncidentRepository --> DbContext
    DbContext --> SQL[(SQL Server)]

    ConnectionProvider --> WindowsNetsh[Windows netsh]
    Scanner --> WindowsNetsh
    RecoveryExecutor --> WindowsNetsh
    ConnectivityChecker --> WindowsApi[Windows e Internet]
```

## Responsabilidad de las capas

| Capa | Que contiene | Que debe hacer | Que no debe hacer |
|---|---|---|---|
| Domain | Redes, diagnósticos, incidentes y tipos de acción | Representar reglas y datos del negocio | Consultar Windows, SQL Server o HTTP |
| Application | Servicios, casos de uso, interfaces y modelos | Coordinar acciones y decisiones | Usar clases específicas de Windows o EF Core |
| Infrastructure | Repositorios, SQL Server y servicios de Windows | Acceder a recursos externos | Contener decisiones de negocio principales |
| Api | Configuracion, Swagger y endpoints HTTP | Recibir peticiones y devolver respuestas | Ejecutar directamente logica compleja |

## Servicios principales

### API

**`WifiAgentManager.Api/Program.cs`**

- Configura Entity Framework Core y SQL Server.
- Registra todos los servicios usados por la aplicación.
- Configura Swagger y el cliente HTTP.
- Inicializa las redes predeterminadas.
- Expone los endpoints HTTP.
- Inicia `WifiMonitoringWorker`.

Al modificar servicios o repositorios, el registro de dependencias debe revisarse en este archivo.

### Monitoreo automatico

**`WifiMonitoringWorker`**

- Se ejecuta cada 10 segundos.
- Consulta las redes habilitadas guardadas en SQL Server.
- Consulta la conexión WiFi activa.
- Activa el modo casa si la red actual esta habilitada.
- Suspende el monitoreo si la red actual es externa.
- Mantiene un período de gracia cuando se pierde temporalmente la conexión.
- Ejecuta diagnósticos e incidentes.
- Llama al coordinador de recuperación.

#### Flujo del worker

```mermaid
flowchart TD
    A[Iniciar ciclo cada 10 segundos] --> B[Leer redes habilitadas]
    B --> C[Consultar red WiFi activa]
    C --> D{La red actual pertenece a redes de casa?}
    D -->|Si| E[Activar modo casa]
    D -->|No| F[Red externa: suspender monitoreo]
    E --> G{La red sigue conectada?}
    G -->|Si| H[Reiniciar período de gracia]
    G -->|No| I[Aplicar período de gracia]
    I --> J{Período expirado?}
    J -->|Si| K[Desactivar modo casa]
    J -->|No| L[Conservar modo casa]
    H --> M[Ejecutar diagnóstico]
    L --> M
    M --> N[Guardar y evaluar incidente]
    N --> O[Ejecutar recuperación]
    F --> P[Terminar ciclo]
    K --> P
    O --> P
```

## Aplicacion: servicios de diagnostico e incidentes

### `ConnectivityDiagnosticService`

- Pide un diagnóstico a `IConnectivityChecker`.
- Convierte el resultado en una entidad `ConnectivityCheck`.
- Guarda el diagnóstico mediante `IConnectivityCheckRepository`.
- Devuelve el resultado al worker o al endpoint.

Modificar qué información se prueba implica normalmente cambiar `WindowsConnectivityChecker`.
Modificar cómo se guarda implica cambiar `IConnectivityCheckRepository` y su implementación.

### `WindowsConnectivityChecker`

- Comprueba si Windows esta conectado a WiFi.
- Obtiene el gateway.
- Ejecuta ping al gateway.
- Comprueba DNS.
- Comprueba Internet con una petición HTTP.
- Construye un `ConnectivityDiagnostic`.

### `WifiIncidentService`

- Busca si existe un incidente abierto.
- Abre un incidente cuando hay una falla.
- Incrementa el contador si el incidente sigue activo.
- Actualiza la red y el estado observados.
- Resuelve el incidente cuando Internet vuelve.

### `WifiNetworkMonitorService`

- Obtiene las redes configuradas en SQL Server.
- Ejecuta el escaneo de Windows.
- Interpreta las redes disponibles.
- Combina ambas listas.
- Indica si una red configurada esta habilitada y visible.

## Escaneo y acceso a Windows

| Servicio | Interfaz | Responsabilidad |
|---|---|---|
| `WindowsWifiScanner` | `IWifiScanner` | Ejecuta `netsh wlan show networks mode=bssid` |
| `WindowsWifiScanParser` | `IWifiScanParser` | Convierte la salida de texto en redes disponibles |
| `WindowsWifiConnectionProvider` | `IWifiConnectionProvider` | Ejecuta `netsh wlan show interfaces` |
| `WindowsWifiRecoveryExecutor` | `IWifiRecoveryExecutor` | Conecta redes y reinicia el adaptador |
| `WindowsConnectivityChecker` | `IConnectivityChecker` | Comprueba gateway, DNS e Internet |

Si cambia el idioma de Windows, estos componentes pueden necesitar ajustes porque actualmente leen etiquetas españolas de `netsh`.

## Flujo de recuperación

**`WifiRecoveryCoordinator`** es el coordinador principal de failover y failback.

```mermaid
flowchart TD
    A[RecoverAsync] --> B[Diagnosticar red actual]
    B --> C{Internet disponible?}
    C -->|Si| D[Evaluar failback]
    C -->|No| E{Diagnóstico concluyente?}
    E -->|No| Z[No ejecutar acciones]
    E -->|Si| F{Failover en cooldown?}
    F -->|Si| Z
    F -->|No| G[Registrar intento]
    G --> H[Buscar redes alternativas visibles y habilitadas]
    H --> I[Ordenar por prioridad]
    I --> J[Conectar a alternativa]
    J --> K[Esperar 8 segundos]
    K --> L{Internet recuperado en esa red?}
    L -->|Si| M[Fin: recuperación exitosa]
    L -->|No| N[Probar siguiente alternativa]
    N --> I
    I -->|No quedan alternativas| O[Reiniciar adaptador WiFi]
    O --> P[Esperar y escanear redes]
    P --> Q[Intentar redes detectadas por prioridad]
    Q --> R{Internet recuperado?}
    R -->|Si| M
    R -->|No| S[Fin: recuperación fallida]

    D --> T{Hay red prioritaria disponible?}
    T -->|No| U[Conservar conexión actual]
    T -->|Si| V{Failback en cooldown?}
    V -->|Si| U
    V -->|No| W[Registrar intento de failback]
    W --> X[Conectar red prioritaria]
    X --> Y{Tiene Internet y es la red objetivo?}
    Y -->|Si| AA[Failback exitoso]
    Y -->|No| AB[Intentar restaurar red original]
    AB --> AC{Red original restaurada con Internet?}
    AC -->|Si| AD[Conservar red original]
    AC -->|No| AE[Fin: conexión original no restaurada]
```

## Reglas de prioridad

- Los números menores representan una prioridad mayor.
- Una red alternativa se elige por prioridad, después de estar habilitada y visible.
- Un failback ocurre cuando Internet funciona y existe una red habilitada y visible con prioridad menor que la red actual.
- El failback se verifica después de esperar.
- Si falla, se intenta volver a la red que estaba usando antes.

## Cooldown

**`RecoveryCooldownService`**

- Mantiene dos temporizadores independientes:
  - `failover`;
  - `failback`.
- Usa bloqueo para evitar carreras entre ejecuciones concurrentes.
- Cooldown predeterminado: 2 minutos.

Cambiar el cooldown debe hacerse en `appsettings.json`, mediante `WifiRecovery:Cooldown`.

## Modo casa

**`WifiHomeOptions`**

- El período de gracia predeterminado es 5 minutos.
- Se configura mediante `WifiHome:GracePeriod`.
- El worker considera redes de casa a las redes habilitadas en SQL Server.
- Una red externa causa suspensión del monitoreo.

Esta separación evita que el agente modifique automáticamente la red cuando el equipo se lleva a otra ubicación.

## Persistencia

**`WifiAgentDbContext`**

Representa las tablas principales:

| Tabla | Entidad | Uso |
|---|---|---|
| `WifiNetworks` | `WifiNetwork` | Redes configuradas, habilitadas y prioridades |
| `ConnectivityChecks` | `ConnectivityCheck` | Historial de diagnósticos |
| `WifiIncidents` | `WifiIncident` | Fallos continuos y cierres |

Los repositorios EF Core forman el limite entre Application e Infrastructure.
Para cambiar consultas o persistencia, modificar el repositorio correspondiente y no el servicio de coordinación.

## Endpoints HTTP

| Endpoint | Servicio principal | Acción |
|---|---|---|
| `GET /api/networks` | `WifiNetworkService` | Lista redes configuradas |
| `GET /api/wifi/scan` | `IWifiScanner` | Ejecuta escaneo sin interpretar |
| `GET /api/wifi/available-networks` | `IWifiScanner` + `IWifiScanParser` | Devuelve redes disponibles |
| `GET /api/wifi/status` | `WifiNetworkMonitorService` | Combina redes configuradas y visibles |
| `GET /api/wifi/connection` | `IWifiConnectionProvider` | Devuelve la conexión actual |
| `GET /api/wifi/diagnostic` | `ConnectivityDiagnosticService` | Diagnostica y guarda |
| `GET /api/wifi/diagnostic/history` | `ConnectivityDiagnosticService` | Consulta historial |
| `GET /api/wifi/incidents` | `WifiIncidentService` | Consulta incidentes |

## Endpoints y flujo completo

```mermaid
sequenceDiagram
    participant C as Cliente
    participant A as API
    participant D as ConnectivityDiagnosticService
    participant G as IConnectivityChecker
    participant R as IConnectivityCheckRepository
    participant I as WifiIncidentService
    participant W as IWifiRecoveryCoordinator

    C->>A: GET /api/wifi/diagnostic
    A->>D: DiagnoseAndSaveAsync
    D->>G: DiagnoseAsync
    G-->>D: ConnectivityDiagnostic
    D->>R: AddAsync ConnectivityCheck
    R-->>D: Guardado
    D-->>A: Resultado
    A-->>C: HTTP 200

    Note over C,W: Monitoreo automático

    A->>I: ProcessDiagnosticAsync
    I-->>A: Incidente abierto, actualizado o cerrado
    A->>W: RecoverAsync
    W-->>A: WifiRecoveryReport
```

## Guia para futuras modificaciones

### Cambiar el diagnóstico

Modificar primero `IConnectivityChecker` o `WindowsConnectivityChecker`.
Actualizar `ConnectivityDiagnostic`, `ConnectivityDiagnosticService` y las pruebas si cambia el contrato.

### Cambiar cómo se elige una red

Modificar `WifiRecoveryCoordinator` para fallover/failback.
Modificar `WifiNetworkMonitorService` si cambia la manera de combinar redes visibles y configuradas.

### Cambiar la estrategia de reinicio

Modificar `WindowsWifiRecoveryExecutor`.
Mantener la separación entre iniciar una acción y verificar si tuvo éxito.

### Cambiar SQL Server

Modificar `WifiAgentDbContext`, las entidades y los repositorios.
Crear una migración EF Core.
No mover SQL Server directamente a los servicios Application.

### Cambiar la configuración

- Cooldown: `WifiRecovery`.
- Período de gracia: `WifiHome`.
- Cadena de conexión: `ConnectionStrings:DefaultConnection`.
- Los servicios deben consumir clases de opciones mediante `IOptions<T>`.

### Agregar una nueva plataforma

Conservar las interfaces Application.
Crear una implementación nueva para:

- escaneo;
- lectura de conexión;
- diagnóstico;
- recuperación.

Registrar la nueva implementación en `Program.cs`.

## Pruebas recomendadas

| Area | Casos importantes |
|---|---|
| Incidentes | abrir, actualizar, cerrar y rechazar modificaciones tras cerrar |
| Diagnóstico | WiFi desconectado, gateway caído, DNS caído e Internet disponible |
| Failover | red alternativa disponible, ninguna red y cooldown activo |
| Failback | red prioritaria disponible, failback fallido y restauración original |
| Modo casa | red de casa, red externa, desconexion durante gracia y fin de gracia |
| Windows | escaneo, parser por idioma y reinicio del adaptador |
