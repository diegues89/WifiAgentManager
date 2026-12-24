# Registro del proceso de desarrollo

## Objetivo

Documentar de forma cronologica los pasos realizados durante el desarrollo y validacion de **WifiAgentManager**.

## Estado actual

- Fecha de inicio: 23/12/2026
- SDK de .NET detectado: 10.0.401
- Tipo de proyecto: solucion .NET con API, Application, Domain e Infrastructure
- Hay carpetas para pruebas y frontend

## Paso 1: Inspeccion inicial del repositorio

Se identificaron los componentes principales del proyecto:

- `WifiAgentManager.slnx`: solucion principal.
- `src/WifiAgentManager.Api`: API y punto de entrada.
- `src/WifiAgentManager.Application`: casos de uso, servicios y contratos.
- `src/WifiAgentManager.Domain`: entidades y conceptos del dominio.
- `src/WifiAgentManager.Infrastructure`: persistencia y servicios externos.
- `tests/WifiAgentManager.Tests`: pruebas del proyecto.
- `frontend`: aplicacion cliente.

## Paso 2: Inspeccion del entorno

Se comprobo el entorno de desarrollo disponible:

- Se encuentra instalado el SDK de .NET.
- El repositorio no contenia archivos Markdown antes de crear este registro.
- Se utilizara este documento para anadir el detalle de las siguientes acciones.

## Funcionalidades ya desarrolladas

### Arquitectura base

- Solucion separada en API, Application, Domain e Infrastructure.
- Uso de interfaces para abstraer escaneo, conectividad, persistencia y recuperación.
- Configuracion de SQL Server mediante Entity Framework Core.
- Inicializacion de datos de redes WiFi al arrancar la API.

### Dominio

- Entidad `WifiNetwork` para redes configuradas.
- Entidad `ConnectivityCheck` para guardar resultados de diagnóstico.
- Entidad `WifiIncident` para registrar fallos continuos y resolución.
- Enum `RecoveryActionType` para las acciones de recuperación.
- Campos de prioridad, estado habilitado y disponibilidad.

### Escaneo y estado de WiFi

- Escaneo de redes disponibles mediante `netsh wlan show networks mode=bssid`.
- Interpretacion de SSID, BSSID, señal, tipo de radio, banda, canal y seguridad.
- Consulta del estado de la conexión activa mediante `netsh wlan show interfaces`.
- Comparacion entre redes configuradas y redes visibles.
- Endpoints para listar redes configuradas, escanear, consultar disponibles y ver estado.

### Diagnóstico de conectividad

- Deteccion de si el equipo esta conectado al WiFi.
- Obtencion del SSID, interfaz y gateway.
- Comprobacion de alcance del gateway mediante ping.
- Comprobacion de DNS consultando `www.microsoft.com`.
- Comprobacion de acceso a Internet mediante una peticion HTTP.
- Clasificacion del estado como disponible, no disponible, fallo DNS o WiFi desconectado.
- Persistencia del historial de diagnósticos.

### Monitoreo automatico

- Servicio hospedado `WifiMonitoringWorker`.
- Ejecucion periodica cada 10 segundos.
- Lectura de las redes habilitadas desde SQL Server para identificar las redes consideradas de casa.
- Si la red conectada pertenece a las redes habilitadas, se activa el modo casa.
- Si se detecta una red externa, el monitoreo y la recuperación quedan suspendidos.
- Durante una desconexion temporal con modo casa activo se mantiene un período de gracia configurable.
- Al superar el período de gracia, el modo casa se desactiva hasta volver a conectarse a una red de casa.
- Guardado de cada diagnóstico.
- Procesamiento de incidentes WiFi.
- Apertura y actualización de incidentes ante fallos.
- Resolucion de incidentes cuando Internet vuelve a estar disponible.
- Activacion automática de recuperación solamente mientras el modo casa esta activo.

### Recuperacion WiFi

- Intento de conexion a redes alternativas habilitadas y visibles.
- Priorizacion de redes segun el campo `Priority`.
- Reconexion a la red actual.
- Reinicio del adaptador WiFi `Wi-Fi` mediante `netsh`.
- Espera y verificacion posterior de la restauracion de Internet.
- Cooldown configurable de dos minutos para failover y failback.
- Failover: cambio a otra red habilitada cuando la conexión actual pierde Internet.
- Failback: regreso automático a una red disponible de mayor prioridad cuando Internet vuelve a funcionar.
- Verificacion obligatoria de que la red prioritaria tenga Internet antes de confirmar el failback.
- Si el failback falla, se intenta restaurar la red alternativa original.
- Si no es posible restaurar la conexión original, se detiene el proceso sin seguir probando destinos adicionales.
- Control seguro de cooldown mediante bloqueos en memoria para evitar intentos concurrentes.
- Validacion de que la red destino este configurada y habilitada.
- Reportes con diagnóstico inicial, diagnóstico final, acciones y mensaje.

### Configuracion reciente

- `WifiRecovery:Cooldown` controla el tiempo minimo entre intentos de failover y failback.
- `WifiHome:GracePeriod` controla el tiempo permitido de desconexion antes de salir del modo casa.
- Ambos valores se cargan desde `appsettings.json`.
- Los valores predeterminados son dos minutos de cooldown y cinco minutos de período de gracia.
- `WifiHomeOptions` define el período de gracia con soporte de configuracion mediante `IOptions`.

### API

- Swagger disponible en entorno de desarrollo.
- `GET /api/networks`.
- `GET /api/wifi/scan`.
- `GET /api/wifi/available-networks`.
- `GET /api/wifi/status`.
- `GET /api/wifi/connection`.
- `GET /api/wifi/diagnostic`.
- `GET /api/wifi/diagnostic/history?take=N`.
- `GET /api/wifi/incidents?take=N`.

### Persistencia

- SQL Server como almacenamiento principal.
- Contexto EF Core con tablas de redes, diagnósticos e incidentes.
- Migraciones iniciales para las entidades actuales.
- Repositorios para redes, diagnósticos e incidentes.
- Historial limitado por parametro `take`, con un rango de 1 a 500 elementos.

### Pruebas

- Pruebas unitarias con xUnit y Moq.
- Pruebas del ciclo de vida de incidentes.
- Pruebas de decisiones de recuperación.
- Pruebas del coordinador de recuperación.
- Casos cubiertos para Internet disponible, redes alternativas, adaptador reiniciado y cooldown.
- Falta actualizar las pruebas para cubrir explicitamente modo casa, período de gracia y failback.

## Funcionalidades futuras

- Completar una interfaz `frontend` utilizable por el usuario.
- Anadir endpoints para crear, modificar y deshabilitar redes configuradas.
- Permitir agregar credenciales o perfiles WiFi de forma segura.
- Hacer configurable el nombre del adaptador WiFi.
- Hacer configurable el intervalo de monitoreo; actualmente esta fijo en 10 segundos.
- Hacer configurables los tiempos de espera de reconexion y verificacion.
- Mejorar el soporte cuando Windows presenta nombres de interfaz o etiquetas en otros idiomas.
- Anadir reintentos con espera de estabilizacion configurable.
- Guardar y consultar los resultados de cada acción de recuperación.
- Exponer métricas, alertas y un resumen operativo.
- Incorporar autenticacion y autorizacion a la API.
- Migrar a una configuracion de base de datos preparada para entornos y despliegues.
- Ampliar pruebas de integracion y pruebas del acceso real a Windows.
- Anadir logs estructurados y trazabilidad de recuperación.
- Incorporar dashboard con historial de diagnósticos e incidentes.
- Agregar despliegue como servicio de Windows.

## Pendientes de validacion

- [ ] Revisar la solucion y sus proyectos.
- [ ] Ejecutar una compilacion inicial.
- [ ] Ejecutar las pruebas existentes.
- [ ] Validar el funcionamiento con SQL Server local.
- [ ] Validar el reinicio y reconexion real del adaptador WiFi.
- [ ] Validar el comportamiento del frontend o decidir su alcance.

## Registro de cambios

### 23/12/2026

- Se creo la carpeta `docs`.
- Se creo este archivo `docs/PROCESO.md`.
- Se registro la estructura principal del repositorio y el SDK disponible.
- Se clasificaron las funcionalidades ya desarrolladas y las futuras mejoras.
- Se incorporaron las funcionalidades observadas en API, Application, Domain e Infrastructure.
- Se incorporaron las pruebas unitarias existentes y los pendientes de validacion.
- Se creo la guia visual de arquitectura y flujos en `docs/ARQUITECTURA.md`.
- Se incorporo el modo casa para limitar el monitoreo y la recuperación a redes habilitadas.
- Se agregó un período de gracia configurable mediante `WifiHome:GracePeriod`.
- Se redujo el intervalo de monitoreo de 30 a 10 segundos.
- Se incorporo failback automático hacia redes disponibles de mayor prioridad.
- Se separo el cooldown de failover y el cooldown de failback.
- Se agrego restauracion de la red alternativa original cuando falla un failback.
- Se registro la configuracion de cooldown y período de gracia en `appsettings.json`.
- Se marco como pendiente actualizar las pruebas para los nuevos escenarios.
- Se creo [ARQUITECTURA.md](./ARQUITECTURA.md) como guia de diagramas, responsabilidades y puntos de modificacion.
