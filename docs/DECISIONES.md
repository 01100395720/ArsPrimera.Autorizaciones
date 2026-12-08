# Decisiones técnicas

## 1. Arquitectura: Clean Architecture + CQRS liviano

- **Domain** no depende de nada. Contiene las invariantes: al menos un servicio, montos positivos con dos decimales, porcentaje entre 0 y 100, y una distribución que siempre cuadra (`MontoArs + MontoAfiliado = MontoReclamado`).
- **Application** define comandos y consultas (MediatR), validaciones (FluentValidation) y los puertos `IAutorizacionRepositorio` (escritura) e `IAutorizacionConsultas` (lectura). Dos behaviors transversales: validación y logging con alerta de solicitudes lentas (más de 500 ms).
- **CQRS** sin dos bases de datos: el lado de escritura valida y calcula en el dominio y el de lectura proyecta directo a DTO. Separar los modelos permite optimizar cada lado sin agregar infraestructura.
- **Minimal APIs** con `TypedResults`: contratos explícitos en OpenAPI y menos ceremonia que los controladores.
- **Mapster** convierte contratos HTTP en comandos/consultas, para que la capa de aplicación no dependa de cómo llega la solicitud.

## 2. Persistencia: procedimientos almacenados + Dapper

Requisito del cliente: toda operación de negocio pasa por un procedimiento almacenado.

| Procedimiento | Qué garantiza |
|---|---|
| `usp_Autorizacion_Crear` | Transacción única: encabezado, servicios (TVP) y evento en el outbox. Idempotencia con `UPDLOCK, HOLDLOCK` sobre la `IdempotencyKey`. Valida que las referencias existan y estén activas. Número `AUT-AAAA-##########` desde una `SEQUENCE`. |
| `usp_Autorizacion_Actualizar` | Bloqueo de fila, verificación de estado y de `rowversion` (concurrencia optimista), reemplazo de servicios y evento. |
| `usp_Autorizacion_Inactivar` | Borrado lógico con usuario, fecha y motivo. El registro se conserva. |
| `usp_Autorizacion_Obtener` / `_Listar` | Lecturas con `OPTION (RECOMPILE)` para los filtros opcionales. Paginación sobre un índice cubriente. |
| `usp_Catalogo_Listar` | Un solo contrato para los seis catálogos, con escape de comodines en la búsqueda. |
| `usp_Outbox_Reservar` / `_RegistrarResultado` | Reserva con `READPAST` (varias réplicas sin competir por el mismo mensaje) y reintentos con espera exponencial. |

- Los procedimientos usan `SET XACT_ABORT ON` y `THROW 50xxx`. `ErroresSql` traduce cada código a una excepción de aplicación (404 / 409 / 412 / 422).
- **Cálculo de montos fuera del procedimiento.** El porcentaje lo decide `IPoliticaCobertura` en .NET y el procedimiento recibe los montos ya calculados. La base los vuelve a verificar con restricciones `CHECK`. Así la regla se cambia sin tocar SQL.
- **Dapper** en lugar de EF para ejecutar los procedimientos: mapeo directo, soporte de TVP y lecturas de varios conjuntos de resultados (`QueryMultiple`).
- **EF Core solo para el esquema.** Las migraciones crean tablas, índices, `CHECK`s, llaves foráneas y datos iniciales. Una migración adicional despliega los procedimientos desde scripts `.sql` incrustados (`CREATE OR ALTER`), así que todo queda versionado y se aplica con un solo comando.
- **Resiliencia:** `EjecutorSql` reintenta errores transitorios (deadlock 1205, cortes de conexión, failover) con backoff y jitter. Reintentar es seguro porque cada procedimiento es atómico y la creación es idempotente.

### Modelo de datos

`Autorizaciones` 1—N `AutorizacionesDetalle` N—1 `TiposServicios`; `Autorizaciones` N—1 `Afiliados` N—1 `Contratantes` N—0..1 `Intermediarios`; `Autorizaciones` N—1 `Prestadores` N—1 `TiposPrestadores`. Todas las llaves foráneas usan `NO ACTION`: nada se borra en cascada, para preservar el histórico.

Índices principales:

- `IX_Autorizaciones_FechaServicio (FechaServicio DESC, Id DESC) INCLUDE (...)`: cubre el listado por defecto;
- `(AfiliadoId, FechaServicio)`, `(PrestadorId, FechaServicio)` y `(Estado, FechaServicio)` para los filtros;
- únicos en `NumeroAutorizacion` y en `IdempotencyKey` (filtrado `IS NOT NULL`).

## 3. Reglas de negocio y escenarios adicionales

- **70/30 configurable:** `Cobertura:PorcentajeArsPorDefecto` y `Cobertura:PorcentajeArsPorTipoServicio` (por ejemplo, hospitalización al 80 %). La configuración se valida al iniciar. Si mañana la regla depende del plan o del contratante, basta otra implementación de `IPoliticaCobertura`.
- **Redondeo:** se redondea la parte ARS (`AwayFromZero`, dos decimales) y la del afiliado se calcula por diferencia, para que nunca se pierda un centavo.
- **Duplicados por reintentos:** header `Idempotency-Key` obligatorio. Repetir la clave con el mismo contenido devuelve el original (200 + `Idempotent-Replayed`). Repetirla con contenido distinto devuelve 422, detectado por un hash SHA-256 de la solicitud.
- **Escrituras simultáneas:** `ETag`/`If-Match` sobre `rowversion`. Si falta `If-Match` en la modificación se responde 428, para que nadie sobrescriba cambios sin darse cuenta.
- **Entidades inexistentes o inactivas:** el procedimiento valida y la llave foránea es la última barrera. Ambas devuelven 422.
- **Autorizaciones inactivas:** no se pueden modificar ni volver a inactivar (409).
- **Fecha de servicio:** entre 365 días atrás y 90 días adelante. Ambos límites son constantes de la validación.
- **Límites:** 50 servicios por autorización, páginas de hasta 100 registros, cuerpo de 1 MB.

## 4. Seguridad

- JWT HS256 con emisor, audiencia, algoritmo y vigencia validados. Política de respaldo (fallback): todo requiere autenticación salvo salud, OpenAPI y emisión de token.
- Roles: Consulta (lectura), Operador (crear y modificar) y Supervisor (además, inactivar).
- El endpoint de token es solo para la demostración y está apagado por defecto. En producción lo reemplaza el proveedor de identidad corporativo; solo cambian emisor y llave.
- Comparación de claves en tiempo constante, rate limiting (global por usuario y estricto para el token), cabeceras `nosniff`/`DENY`, sin header `Server`.
- Los errores 500 no exponen detalles; se registran con `traceId` para el diagnóstico.

## 5. Observabilidad y recuperación

- **Logs estructurados** con `LoggerMessage` (sin costo cuando el nivel está apagado) e identificador de correlación (`X-Correlation-ID`) en el scope de cada solicitud.
- **OpenTelemetry:** trazas y métricas de ASP.NET Core, HttpClient, runtime y del procesador del outbox. Se exportan por OTLP si se define `OTEL_EXPORTER_OTLP_ENDPOINT`.
- **Health checks:** `live` (el proceso responde) y `ready` (la base de datos responde), pensados para las sondas de un orquestador.
- **Outbox:** si el broker cae, los eventos quedan en la base y se reintentan. Si una réplica muere con mensajes reservados, se liberan solos al vencer `BloqueadoHasta`.

## 6. Integración con otros sistemas

- **Transactional outbox:** el evento se escribe en la misma transacción que el cambio. Así no hay eventos de cambios que no se confirmaron, ni cambios sin evento.
- **RabbitMQ:** exchange `topic` `ars.autorizaciones` con las claves de ruteo `autorizacion.creada`, `autorizacion.actualizada` y `autorizacion.inactivada`. Cada sistema consumidor crea su propia cola sin afectar a los demás. Si no se configura `RabbitMq:Uri`, se usa un publicador que solo registra en el log.
- Agregar una integración nueva (Service Bus, webhooks, SignalR) consiste en implementar `IPublicadorEventos`. La entrega es "al menos una vez": los consumidores deduplican por `MessageId`.
- **No se usaron Redis ni MongoDB.** Los catálogos se cachean en memoria (cambian poco y caben en memoria). Redis tendría sentido como caché distribuida si hubiera muchas réplicas o si la invalidación entre nodos fuera crítica. MongoDB no aporta frente a un modelo relacional con integridad estricta.

## 7. Calidad

- `TreatWarningsAsErrors`, analizadores .NET (`AnalysisLevel=latest`) y estilo aplicado en la compilación (`EnforceCodeStyleInBuild`).
- Versiones de paquetes centralizadas. NuGet audit activo: una vulnerabilidad conocida rompe la compilación (se actualizó OpenTelemetry por este motivo).
- Las pruebas de integración usan SQL Server real (no un proveedor en memoria), porque la lógica crítica vive en los procedimientos almacenados.

## 8. Fuera de alcance

Por indicación del cliente se omitieron Docker, el pipeline CI/CD (Azure DevOps), los manifiestos de Kubernetes y el repositorio GitOps.
