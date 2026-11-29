# Evidencia de verificación de los Trabajos 05, 06 y 07

Ejecución local del 29 de noviembre de 2026, sobre los ensamblados .NET 10 de la rama `feature/trabajos-en-clase-05-06-07`.

## Resultados

| Suite | Aprobadas | Omitidas | Fallidas | Total |
|---|---:|---:|---:|---:|
| `Parqueo.Tests` | 154 | 107 | 0 | 261 |
| `Parqueo.Api.Tests` | 101 | 97 | 0 | 198 |
| `Parqueo.Mvc.Tests` | 68 | 58 | 0 | 126 |
| **Total** | **323** | **262** | **0** | **585** |

Los archivos `.trx` son los resultados estructurados de VSTest e incluyen el motivo de las omisiones. Los `.txt` conservan la salida de consola y el resumen de cada suite. Los casos omitidos ejercitan PostgreSQL y requieren una cadena de conexión válida; no se cuentan como pruebas aprobadas ni como evidencia de escritura en la base del curso.

## Llamada comprobada al API para gráficas

La prueba de integración `Get_EstadisticasHorarias_Devuelve24HorasYLosCuatroGrupos` llama al endpoint usando JSON mediante `WebApplicationFactory`:

```http
GET /api/ingresos/estadisticas-horarias?idParqueo=1&fecha=2026-10-01&movimiento=Entrada&tipoPrimario=sed%C3%A1n&tipoSecundario=4x4
```

La respuesta comprobada tiene estado `200`, encabezado `X-Origen-Datos: Json`, 24 filas en `horas` y este registro a las 07:00:

```json
{"hora":7,"total":1,"tipoPrimario":1,"tipoSecundario":0,"otros":0}
```

La prueba de salida verifica que se utilice la hora de salida y que los ingresos sin salida no se cuenten. También se comprueban parámetros inválidos, el origen indicado por respuesta, la página MVC y la ruta de datos que consume el API. Esta evidencia es de ejecución local en pruebas; no representa una URL pública ni una consulta real a PostgreSQL.

## Verificación de roles

`AutorizacionMvcPruebas` comprueba el comportamiento de visitante, lector, cajero y administrador mediante una identidad de prueba. El cajero puede registrar entrada y salida y consultar cobros; las acciones de mantenimiento se restringen al administrador. Esta prueba valida las reglas MVC, no el inicio de sesión con una cuenta real de Google.

## Fuente de datos y migración

La aplicación permite configurar cada repositorio en `Parqueo.Api/appsettings.json`. La rama de entrega configura Automóviles e Ingresos con JSON y Parqueos con PostgreSQL; el encabezado `X-Origen-Datos` informa la fuente que atiende cada ruta. Las pruebas PostgreSQL se omitieron en esta ejecución. La migración de Identity está generada para `user_13`, pero no se aplicó: la conexión almacenada en el equipo no pudo ser interpretada por Npgsql, así que no se afirma que las tablas existan en la base remota.

## Despliegue

`deploy/` contiene Dockerfiles, `compose.yaml`, un ejemplo de variables de entorno y las instrucciones para Azure Container Apps. No se validó con `docker compose config` ni se construyeron imágenes porque Docker no está instalado. Tampoco se publicaron imágenes ni se creó una Container App. El despliegue se mantiene como tarea pendiente.
