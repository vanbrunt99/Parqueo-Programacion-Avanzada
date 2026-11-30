# Evidencia de verificación de los Trabajos 05, 06 y 07

Ejecución local del 29 de noviembre de 2026, sobre los ensamblados .NET 10 de la rama `feature/trabajos-en-clase-05-06-07`.

## Resultados

| Suite | Aprobadas | Omitidas | Fallidas | Total |
|---|---:|---:|---:|---:|
| `Parqueo.Tests` | 154 | 107 | 0 | 261 |
| `Parqueo.Api.Tests` | 104 | 97 | 0 | 201 |
| `Parqueo.Mvc.Tests` | 69 | 58 | 0 | 127 |
| **Total** | **327** | **262** | **0** | **589** |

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

`AutorizacionMvcPruebas` comprueba los permisos de visitante, lector, cajero y administrador en MVC. `AutorizacionApiPruebas` verifica que las lecturas sean anónimas, las escrituras sin sesión respondan 401, los perfiles sin permiso reciban 403 y el cajero solo registre entradas o salidas mediante la operación limitada `/api/ingresos/{id}/salida`. También comprueba que una cookie `Identity.Application` protegida con el anillo de Data Protection del API autorice una escritura de administrador. `ClienteApiParqueo_ReenviaCookieDeSesionAlHostDelApi` verifica el reenvío de la cookie desde MVC. Estas pruebas no usan una cuenta real de Google.

## Fuente de datos y migración

La aplicación permite configurar cada repositorio en `Parqueo.Api/appsettings.json`. La rama de entrega configura Automóviles e Ingresos con JSON y Parqueos con PostgreSQL; el encabezado `X-Origen-Datos` informa la fuente que atiende cada ruta. Las pruebas PostgreSQL se omitieron en esta ejecución. La migración de Identity está generada para `user_13`, pero no se aplicó: la conexión almacenada en el equipo no pudo ser interpretada por Npgsql, así que no se afirma que las tablas existan en la base remota.

## Despliegue

`deploy/README.md` documenta el flujo de la transcripción: App Services separados para MVC y API, ZIP Release, PostgreSQL, Key Vault, callback Google y Azure Files compartido para Data Protection. No se crearon recursos ni una URL pública. La publicación cloud queda pendiente; las pruebas registradas son locales y los casos PostgreSQL se omiten si `PARQUEO_PRUEBAS_BD` no está configurada.
