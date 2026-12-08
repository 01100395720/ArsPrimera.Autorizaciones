# ARS Primera — API de Autorizaciones

API REST (.NET 10 / ASP.NET Core) para registrar, consultar, modificar e inactivar autorizaciones de servicios de salud, con cálculo de la distribución de montos ARS / afiliado (70 % / 30 %).

El acceso a datos se hace con **procedimientos almacenados de SQL Server** invocados con Dapper. EF Core se usa solo para versionar el esquema, cargar los datos iniciales y desplegar los procedimientos mediante migraciones.

## Requisitos

- .NET SDK 10.0.100 o superior
- SQL Server 2019+ o LocalDB (`(localdb)\MSSQLLocalDB`, incluido con Visual Studio)

## Ejecución local

```powershell
dotnet tool restore
dotnet run --project src/ArsPrimera.Autorizaciones.Api --launch-profile http
```

En el entorno `Development` la API:

- usa LocalDB (`appsettings.Development.json`, base `ArsAutorizaciones`);
- aplica las migraciones al iniciar (tablas, índices, datos iniciales y procedimientos almacenados);
- expone la documentación en **http://localhost:5080/swagger** (OpenAPI en `/openapi/v1.json`).

Para usar otro SQL Server, cambie `ConnectionStrings:Autorizaciones` (o la variable de entorno `ConnectionStrings__Autorizaciones`).

### Base de datos sin la aplicación

`database/ArsAutorizaciones.sql` es el script idempotente completo (esquema + datos iniciales + procedimientos). Se regenera con:

```powershell
dotnet ef migrations script --idempotent -p src/ArsPrimera.Autorizaciones.Infrastructure -s src/ArsPrimera.Autorizaciones.Api -o database/ArsAutorizaciones.sql
```

Los procedimientos fuente están en `src/ArsPrimera.Autorizaciones.Infrastructure/Persistence/Scripts`.

## Autenticación

En desarrollo, `POST /api/v1/auth/token` emite tokens JWT para usuarios de demostración:

| Usuario      | Clave           | Rol        | Puede                                  |
|--------------|-----------------|------------|----------------------------------------|
| `consulta`   | `Consulta123!`  | Consulta   | Consultar autorizaciones y catálogos   |
| `operador`   | `Operador123!`  | Operador   | Lo anterior + crear y modificar        |
| `supervisor` | `Supervisor123!`| Supervisor | Lo anterior + inactivar                |

En Swagger: ejecute el endpoint de token, copie `accessToken` y péguelo en **Authorize**. Fuera de desarrollo, la emisión local está desactivada y la clave JWT debe venir de un secreto.

## Endpoints

| Método | Ruta | Descripción |
|---|---|---|
| `POST` | `/api/v1/autorizaciones` | Crea. Requiere header `Idempotency-Key`. 201 + `Location` + `ETag`; si se repite la clave, 200 + `Idempotent-Replayed: true`. |
| `GET` | `/api/v1/autorizaciones` | Lista paginada. Filtros: `numeroAutorizacion`, `afiliadoId`, `prestadorId`, `estado`, `fechaDesde`, `fechaHasta`, `pagina`, `tamanoPagina` (máx. 100). |
| `GET` | `/api/v1/autorizaciones/{id}` | Detalle con servicios. Devuelve `ETag`. |
| `PUT` | `/api/v1/autorizaciones/{id}` | Modifica prestador, fecha, observaciones y servicios. Requiere `If-Match` (428 si falta, 412 si está desactualizado). |
| `POST` | `/api/v1/autorizaciones/{id}/inactivacion` | Inactivación lógica con motivo (204). `If-Match` opcional. |
| `GET` | `/api/v1/catalogos/{tipo}` | `Afiliados`, `Intermediarios`, `Prestadores`, `Contratantes`, `TiposPrestadores`, `TiposServicios`. Parámetros `buscar`, `soloActivos`. |
| `GET` | `/health/live`, `/health/ready` | Salud del proceso / de la base de datos. |

Errores en formato ProblemDetails (RFC 9457) con `traceId`: 400 validación, 401/403 seguridad, 404 no existe, 409 estado inválido (p. ej. inactiva), 412 versión vieja, 422 regla de negocio (afiliado/prestador inexistente o inactivo, clave de idempotencia reutilizada con otro contenido), 429 límite de solicitudes.

Ejemplo de creación:

```json
{
  "afiliadoId": 1,
  "prestadorId": 5,
  "fechaServicio": "2026-11-30",
  "observaciones": "Dolor abdominal",
  "servicios": [
    { "tipoServicioId": 1, "montoReclamado": 1500.55, "descripcion": "Consulta" },
    { "tipoServicioId": 4, "montoReclamado": 999.99, "descripcion": "Hemograma" }
  ]
}
```

## Datos iniciales

Catálogos ficticios: 4 tipos de prestador (médico, farmacia, clínica, laboratorio), 5 tipos de servicio (consulta, emergencia, hospitalización, laboratorio, imágenes), 3 intermediarios, 4 contratantes, 8 prestadores y 10 afiliados. Cada catálogo tiene un registro inactivo para probar las validaciones (afiliado 10, prestador 8).

## Pruebas y cobertura

```powershell
dotnet test ArsPrimera.Autorizaciones.slnx --settings coverage.runsettings --results-directory TestResults
dotnet reportgenerator -reports:"TestResults/**/coverage.cobertura.xml" -targetdir:coverage -reporttypes:"Html;TextSummary"
```

- **Unitarias** (69): dominio, validadores, handlers, behaviors, política de cobertura, emisión de tokens, mapeo de errores.
- **Integración** (40): la API completa contra un SQL Server real (una base temporal en LocalDB que se crea y elimina en cada ejecución). Cubren seguridad, idempotencia (incluidas solicitudes simultáneas), concurrencia optimista, reglas de negocio, filtros, catálogos y el outbox. Para usar otro servidor defina `AUTORIZACIONES_TEST_SQL` con una cadena de conexión sin nombre de base de datos.

Resultado actual: 109 pruebas en verde, **89.4 % de cobertura de líneas**.

## Estructura

```
src/
  Domain          Entidades, reglas de distribución de montos, IPoliticaCobertura
  Application     Comandos/consultas (MediatR), validaciones (FluentValidation), DTOs, behaviors
  Infrastructure  Procedimientos almacenados + Dapper, migraciones EF, outbox, RabbitMQ, política configurable
  Api             Minimal APIs, JWT, ProblemDetails, correlación, rate limiting, OpenAPI, OpenTelemetry
tests/
  UnitTests, IntegrationTests
database/         Script SQL completo generado
docs/             Decisiones técnicas
```

Las decisiones técnicas están en [docs/DECISIONES.md](docs/DECISIONES.md).

> Docker, el pipeline CI/CD y la estructura GitOps quedaron fuera del alcance de esta entrega.
