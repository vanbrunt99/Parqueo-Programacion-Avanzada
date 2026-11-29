# Parqueo — Programación Avanzada (BSI-19)

- Estudiante: Jonathan Van Brunt Valerio
- Profesor: MSc. Héctor Egérico Fernández Méndez
- Tecnología: C# · .NET 10 · ASP.NET Core (API y MVC con Razor) · JavaScript · Entity Framework Core 10 · Npgsql · PostgreSQL · xUnit · Postman · Playwright

| Trabajo | Tema | Rama |
|---|---|---|
| Trabajo en Clase N.º 2 | Diseño de tablas en el motor default y clases de modelo repositorio en C# | `feature/trabajo-en-clase-02` (fusionada en `main`) |
| Trabajo en Clase N.º 3 | Diseño de API's en C# | `feature/trabajo-en-clase-03` |
| Trabajo en Clase N.º 4 | Diseño de controladores MVC utilizando JavaScript en C# | `feature/trabajo-en-clase-04` (creada desde `feature/trabajo-en-clase-03`) |
| Trabajo en Clase N.º 5 | Gráficas horarias en tiempo real con SignalR | `feature/trabajos-en-clase-05-06-07` |
| Trabajo en Clase N.º 6 | Autenticación y autorización por perfiles | `feature/trabajos-en-clase-05-06-07` |
| Trabajo en Clase N.º 7 | Preparación para publicación en la nube | `feature/trabajos-en-clase-05-06-07` |

## Entregas de los Trabajos 05, 06 y 07

- [Informe del Trabajo 05](docs/entregas/2026-3-Programacion-Avanzada-Trabajo-En-Clase-05-Jonathan-Van-Brunt.docx)
- [Informe del Trabajo 06](docs/entregas/2026-3-Programacion-Avanzada-Trabajo-En-Clase-06-Jonathan-Van-Brunt.docx)
- [Informe del Trabajo 07](docs/entregas/2026-3-Programacion-Avanzada-Trabajo-En-Clase-07-Jonathan-Van-Brunt.docx)
- [Resultados y evidencia de verificación](docs/evidencias/TC05-TC06-TC07/README.md)
- [Registro de interacción con el agente](docs/conversacion-agente-tc5-tc7.md)

El código, los informes y las pruebas se publicaron en la rama indicada. Las pruebas que
requieren PostgreSQL quedaron omitidas por falta de una conexión válida; el Trabajo 06
necesita registrar el cliente OAuth real y aplicar su migración, y el Trabajo 07 contiene
los archivos de contenedor pero todavía no se publicó en un proveedor de nube.

Sistema de parqueo de automóviles con tablas de prefijo `PRQ`, scaffold de Entity
Framework Core, campos calculados de la estadía, repositorios para PostgreSQL y archivos
JSON, API REST, pantallas MVC con JavaScript, gráficas horarias con SignalR e identidad
con perfiles de acceso.

## Estructura

```
Parqueo-Programacion-Avanzada/
├── BaseDatos/
│   ├── diseño-bd.sql                 # tablas, llaves, restricciones e índices
│   ├── insertar-registros.sql        # 6 automóviles, 3 parqueos, 17 ingresos
│   └── verificar-restricciones.sql   # casos que deben ser rechazados (opcional)
├── Datos/                            # un JSON por tabla (mismos datos que el SQL)
│   ├── automoviles.json
│   ├── parqueos.json
│   └── ingresos-automoviles.json
├── Parqueo.Model/                    # proyecto de modelo (sin secretos)
│   ├── Contexto/ParqueoContext.cs    # generado por scaffold
│   ├── Contexto/ParqueoIdentityContext.cs # usuarios y roles en user_13
│   ├── Entidades/Prq*.cs             # generado por scaffold
│   └── Personalizados/               # campos calculados (clase parcial, no la toca el scaffold)
├── Parqueo.BusinessLogic/            # repositorios
│   ├── Interfaces/                   # IRepositorio<T>, IAutomovilRepositorio, IParqueoRepositorio, IIngresoAutomovilRepositorio
│   ├── Consultas/                    # filtros, paginación, resumen y estadísticas horarias
│   ├── Validacion/                   # reglas comunes a EF y JSON, ReglaNegocioException
│   ├── Repositorios/BaseDatos/       # implementación con el contexto de EF Core
│   ├── Repositorios/Json/            # implementación con archivos JSON
│   └── ConfiguracionServicios.cs     # inyección de dependencias: elige JSON o BaseDatos
├── Parqueo.Api/                      # API REST, estadísticas y hub de movimientos
│   ├── Controladores/                # CrudControllerBase, Automoviles, Parqueos, Ingresos
│   ├── Dtos/                         # solicitudes, respuestas y conversión desde las entidades
│   ├── Infraestructura/              # manejo de errores (ProblemDetails)
│   └── Program.cs                    # origen de datos, secreto, controladores
├── Parqueo.Mvc/                      # MVC, gráficas, SignalR y autenticación
│   ├── Controladores/                # parqueo, gráficas, cuenta y administración
│   ├── Servicios/ClienteApiParqueo.cs# cliente HTTP tipado (IHttpClientFactory) y contratos del API
│   ├── Infraestructura/              # formatos es-CR, tipos permitidos, filtro "API no disponible"
│   ├── Modelos/                      # modelos de vista con validaciones
│   ├── Views/                        # Razor: listados, formularios, confirmaciones, maestro/detalle
│   └── wwwroot/js/maestro-detalle.js # consulta del detalle con fetch
├── Parqueo.Mvc.Tests/                # integración MVC → API en memoria (JSON y PostgreSQL) y cliente HTTP
├── pruebas-navegador/                # pruebas reales en Chromium con Playwright (Node.js)
├── Parqueo.AppConsole/               # consola de verificación del Trabajo 02
├── Parqueo.Tests/                    # pruebas de modelo y repositorios (JSON y PostgreSQL)
├── Parqueo.Api.Tests/                # pruebas HTTP del API (JSON y PostgreSQL)
├── Postman/                          # colección y entorno de Postman
├── deploy/                           # Dockerfiles, Compose y guía de publicación cloud
├── docs/                             # informes, conversación con el agente y evidencias
├── dotnet-tools.json                 # herramienta local dotnet-ef 10.0.13
└── Parqueo.slnx
```

## Base del curso (esquema `user_13`)

La instancia PostgreSQL del profesor está en Azure (base `advanced_programming`) y cada
estudiante trabaja en su propio esquema; el de este trabajo es `user_13`. Las tablas PRQ
se crearon allí el 19 de octubre de 2026 con los scripts de `BaseDatos/` y contienen 6
automóviles, 3 parqueos y 17 ingresos (dos sin salida). Evidencia:
`docs/evidencias/11-verificacion-nube-2026-10-19.txt` (231 pruebas contra la nube, sin
omisiones).

- El modelo generado por el scaffold incluye explícitamente el esquema `user_13`
  (`ToTable("prq_automovil", "user_13", ...)`). Para repetir el scaffold use los nombres
  calificados `user_13.prq_automovil`, `user_13.prq_parqueo` y `user_13.prq_ingreso_automovil`
  en las opciones `--table`. El proveedor agrega metadatos de ENUM de otros esquemas aunque
  se limiten las tablas; se retiraron del contexto porque ninguna tabla PRQ usa ENUM.
- La conexión se guarda en User Secrets con la clave `ConnectionStrings:ParqueoDb`; Azure
  exige SSL (`SSL Mode=VerifyFull` o `Require`).
- Para una base local de pruebas, cree el esquema `user_13` y ejecute los scripts con
  `search_path` apuntando a él (ver "Pruebas automatizadas").
- Las evidencias 01 a 10 corresponden a la ejecución local del agente; la 11, a la base del
  curso; las de `docs/evidencias/tc3/equipo-estudiante-*` se generaron en el equipo del
  estudiante.

## Requisitos e instalación

- .NET SDK 10 (`dotnet --list-sdks`)
- Postman (aplicación de escritorio o web) para las pruebas del API
- Para el origen `BaseDatos`: acceso a la base PostgreSQL del curso con las tablas PRQ
- Opcional, para las pruebas en navegador del MVC: Node.js 18 o superior

```powershell
dotnet tool restore     # instala dotnet-ef 10.0.13 desde dotnet-tools.json
dotnet restore
dotnet build Parqueo.slnx
```

---

# Trabajo en Clase N.º 4 — Controladores MVC con JavaScript

## Recorrido de una consulta

```
Navegador (vista Razor o maestro-detalle.js)
  → controlador MVC (Parqueo.Mvc, puerto 5130)
  → ClienteApiParqueo: HttpClient tipado de IHttpClientFactory, URL base = Api:UrlBase
  → API REST (Parqueo.Api, puerto 5246)
  → repositorios (Parqueo.BusinessLogic)
  → JSON (Datos/) o PostgreSQL (esquema user_13), según el origen configurado para cada repositorio
```

El MVC no referencia los repositorios, el contexto de EF ni la cadena de conexión: todo lo
obtiene del API. La duración, las horas y el monto llegan calculados por el API; el MVC
solo les da formato (`es-CR`, colones).

## Ejecutar el API y el MVC

Cada comando en su propia ventana, desde la carpeta de la solución:

```powershell
dotnet build Parqueo.slnx
dotnet run --project Parqueo.Api --launch-profile http --no-build     # http://localhost:5246
dotnet run --project Parqueo.Mvc --launch-profile http --no-build     # http://localhost:5130
```

Abra `http://localhost:5130`. Si el API no está levantado, el MVC responde con la página
"API no disponible" (503) en lugar de una excepción.

## Dónde se configura cada cosa

Son dos responsabilidades distintas, en dos archivos distintos:

| Qué | Dónde | Valor entregado |
|---|---|---|
| Origen de cada repositorio | `Parqueo.Api/appsettings.json` → `OrigenDatosPorRepositorio` | Automóviles: `Json`; Parqueos: `BaseDatos`; Ingresos: `Json` |
| URL del API que consume el MVC | `Parqueo.Mvc/appsettings.json` → `"Api": { "UrlBase" }` | `http://localhost:5246/` |

El API permite combinar fuentes en `OrigenDatosPorRepositorio`: por ejemplo, automóviles e
ingresos desde JSON y parqueos desde PostgreSQL. El valor global `OrigenDatos` sirve de
predeterminado si se omite una de esas tres entradas. La cadena de conexión sigue en User
Secrets (`ConnectionStrings:ParqueoDb`), nunca en `appsettings.json`.

ASP.NET Core aplica las fuentes de configuración en este orden (la última gana):
`appsettings.json` → `appsettings.Development.json` → User Secrets (solo en Development) →
variables de entorno → argumentos de línea de comandos. Por eso, para demostrar el valor de
`appsettings.json`, el API se inicia **sin** `--OrigenDatos` y sin una variable de entorno
`OrigenDatos` ni `OrigenDatosPorRepositorio`. Al arrancar, el API registra el origen configurado
para cada repositorio y cada respuesta trae `X-Origen-Datos` con la fuente usada por esa ruta.
El pie de
las páginas del MVC y el estado del maestro/detalle muestran el valor de ese encabezado
recibido en cada respuesta, no una etiqueta fija.

Alternativa con los dos orígenes a la vez (dos procesos del API en puertos distintos y un
segundo MVC que apunta al segundo API):

```powershell
dotnet run --project Parqueo.Api --launch-profile http --no-build -- --OrigenDatosPorRepositorio:Automoviles=BaseDatos --OrigenDatosPorRepositorio:Parqueos=BaseDatos --OrigenDatosPorRepositorio:Ingresos=BaseDatos --urls=http://localhost:5247
dotnet run --project Parqueo.Mvc --launch-profile http --no-build -- --Api:UrlBase=http://localhost:5247/ --urls=http://localhost:5131
```

## Pantallas

| Ruta | Contenido |
|---|---|
| `/` | Estado del API y accesos a las tres secciones |
| `/Automoviles` | Filtro por intervalo de años inclusivo (`anioDesde`, `anioHasta`) con validación de números, rango 1886–2100 e intervalo invertido; paginación que conserva el filtro; detalles con los ingresos del automóvil; crear, editar y borrar con confirmación. Si el automóvil tiene ingresos, el API responde 409 y el MVC muestra el motivo. |
| `/Ingresos` | Listado paginado, detalles, registro, edición y borrado de ingresos. Automóvil y parqueo se eligen de combos; la salida es opcional (estadía en curso). Las fechas se envían sin zona horaria (una fecha con zona se rechaza en lugar de convertirla) y conservan los segundos cuando el registro los tiene. |
| `/MaestroDetalle` | Combo con los tipos permitidos (`sedán`, `4x4`, `moto`) y botón **Consultar**; tabla maestra de automóviles del tipo y panel de detalle con los ingresos del automóvil seleccionado (id del parqueo, entrada, salida, minutos, horas y monto), actualizado con JavaScript sin recargar la página. |

Detalles de implementación:

- Todos los formularios POST llevan token antifalsificación (`AutoValidateAntiforgeryToken`
  global); borrar siempre pasa por una página de confirmación.
- Si el API no responde al guardar, el formulario se vuelve a mostrar con lo escrito y el
  motivo (503); los errores del API (400, 404, 409, 503) se muestran con su mensaje.
- `maestro-detalle.js` usa `fetch` contra `/MaestroDetalle/Automoviles?tipo=` y
  `/MaestroDetalle/Ingresos/{id}` (JSON generado por el MVC a partir del API). Muestra estados
  de carga, vacío y error; cada consulta nueva o cancelación (cambio de tipo) aborta la
  anterior con `AbortController` e invalida su número de solicitud, así una respuesta tardía
  nunca se muestra; escribe las celdas con `textContent` (un
  texto con HTML se muestra como texto) y presenta los valores nulos de una estadía en curso
  como "Sin salida (en curso)", "En curso" y "Pendiente (sin salida)", nunca como 0.
- Las fechas se muestran tal como las envía el API, sin conversión de zona horaria.

## Ampliación compatible del API

Los listados del API ahora informan el total de registros que cumplen el filtro en el
encabezado **`X-Total-Registros`** (el cuerpo sigue siendo el mismo arreglo, así que la
colección de Postman del Trabajo 03 no cambia). El MVC lo usa para calcular el número de
páginas. Los repositorios JSON y de base de datos tienen un método `ContarAsync` con los
mismos filtros que el listado.

## Pruebas del Trabajo 04

```powershell
dotnet test Parqueo.slnx      # incluye Parqueo.Mvc.Tests
```

`Parqueo.Mvc.Tests` (121 pruebas) levanta el API y el MVC en memoria con
`WebApplicationFactory` y conecta el `HttpClient` del MVC al API de prueba, así que cada
prueba recorre MVC → API → repositorio. Las pruebas se ejecutan con JSON (copia temporal) y,
si existe `PARQUEO_PRUEBAS_BD`, también con PostgreSQL; sin esa variable las de PostgreSQL
aparecen como **omitidas** (65 aprobadas y 56 omitidas). Incluyen pruebas unitarias del
cliente HTTP con un manejador simulado (recorrer páginas de 100 registros, codificar
`sedán` en la URL, errores que no son JSON) y casos con el API o la base de datos caídos.

Pruebas reales en Chromium (con el API y el MVC ya levantados):

```powershell
cd pruebas-navegador
npm install
npx playwright install chromium
node etapa1-automoviles-ingresos.cjs http://localhost:5130 Json salida-etapa1.txt capturas
node etapa2-maestro-detalle.cjs http://localhost:5130 http://localhost:5246 Json salida-etapa2.txt capturas
node verificacion-origen.cjs http://localhost:5130 Json salida-verificacion.txt capturas
```

El argumento `Json` o `BaseDatos` es el origen que se espera ver en `X-Origen-Datos`. Las
pruebas esperan los datos iniciales (6 automóviles, 3 parqueos, 17 ingresos); los registros
temporales que crean se borran al final. La etapa 2 levanta además un proxy local que demora
el cuerpo de las respuestas para probar el cambio de tipo durante una carga.

## Evidencias del Trabajo 04

En `docs/evidencias/tc4/` (salidas reales; PostgreSQL es la base **local** del agente, no la
instancia del profesor):

- `00-linea-base.txt`: compilación y pruebas antes de modificar.
- `etapa1-*`, `etapa2-*`: `dotnet test`, prueba en navegador para cada origen y registro de
  las llamadas del MVC al API, por checkpoint.
- `verificacion-origen-json.txt` y `verificacion-origen-basedatos.txt`: cambio de
  `OrigenDatos` en `appsettings.json`, proceso y entorno del API, `X-Origen-Datos`, consultas
  por el MVC y conexiones del proceso del API a PostgreSQL.
- `verificacion-equivalencia.txt` y `verificacion-respuestas-*.json`: las mismas consultas
  devuelven los mismos datos con ambos orígenes.
- `verificacion-newman-*.txt`: la colección de Postman del Trabajo 03 sigue pasando.
- `verificacion-nube-*.txt` y `verificacion-nube-respuestas-*.json`: consultas GET a la base del curso desde Windows, el 1 de noviembre de 2026, con `scripts/Verificar-Nube-TC4.ps1`. Las 12 respuestas comparadas coinciden con JSON y la conexión TCP del API coincide con la IP DNS del servidor del curso.
- `equipo-estudiante-compilacion-windows.txt` y `equipo-estudiante-pruebas-json.txt`: compilación con cero errores y advertencias; 311 pruebas aprobadas, 0 fallidas y 252 omitidas por requerir PostgreSQL. No se ejecutaron pruebas de escritura contra la nube.
- `revision-js-anterior-etapa2.txt`: la prueba en navegador falla con el JavaScript previo a
  la corrección de la revisión independiente (reproduce el hallazgo).
- `final-dotnet-test.txt` y `final-navegador-*`: pruebas de toda la solución y en navegador
  al cerrar el trabajo, en ambos orígenes.
- `capturas/`: capturas de Chromium de cada checkpoint, de la verificación por configuración y
  de la corrida final (prefijo `final-`, las que usa el informe).

---

# Trabajo en Clase N.º 3 — API REST

## Ejecutar el API

```powershell
dotnet run --project Parqueo.Api --launch-profile http --no-build # mezcla del appsettings.json
dotnet run --project Parqueo.Api --launch-profile http --no-build -- --OrigenDatosPorRepositorio:Automoviles=BaseDatos --OrigenDatosPorRepositorio:Parqueos=BaseDatos --OrigenDatosPorRepositorio:Ingresos=BaseDatos
```

Para tener los dos orígenes levantados a la vez, compile una vez y use otro puerto para
PostgreSQL (cada comando en su propia ventana):

```powershell
dotnet build Parqueo.slnx
dotnet run --project Parqueo.Api --launch-profile http --no-build -- --OrigenDatos=Json
dotnet run --project Parqueo.Api --launch-profile http --no-build -- --OrigenDatos=BaseDatos --urls=http://localhost:5247
```

El API escucha en `http://localhost:5246`. Cada respuesta, incluidas las de error, trae el
encabezado **`X-Origen-Datos`** con `Json` o `BaseDatos`, para comprobar desde Postman qué
origen atendió esa ruta. En ambiente Development el documento OpenAPI queda en
`http://localhost:5246/openapi/v1.json`.

- **Origen JSON**: lee y escribe la copia de `Datos/` que el compilador coloca junto al
  ejecutable (`Parqueo.Api/bin/Debug/net10.0/Datos`). Los archivos entregados en `Datos/`
  nunca se modifican. Los cambios hechos por el API se conservan entre ejecuciones; para
  volver a los datos originales borre esa carpeta `bin/.../Datos` y compile de nuevo, o
  indique otra carpeta con `--RutaDatosJson=<ruta>`.
- **Origen BaseDatos**: usa la cadena `ConnectionStrings:ParqueoDb` de User Secrets. El
  API comparte el `UserSecretsId` de `Parqueo.AppConsole`, así que el secreto del Trabajo 02
  sirve sin configurar nada más (ver la sección "Guardar la cadena de conexión"). ASP.NET Core
  carga User Secrets solo en el ambiente `Development`, que es el que fija el perfil `http`;
  una variable de entorno `ConnectionStrings__ParqueoDb` o el argumento
  `--ConnectionStrings:ParqueoDb=...` tienen prioridad sobre el secreto.

## Endpoints

| Método | Ruta | Descripción |
|---|---|---|
| GET | `/api/automoviles?color=&anioDesde=&anioHasta=&fabricante=&tipo=&pagina=&tamanoPagina=` | Listado con filtros opcionales y combinables |
| GET | `/api/automoviles/{id}` | Automóvil con sus ingresos y el parqueo de cada ingreso |
| POST | `/api/automoviles` | Crea (`{ "color", "anio", "fabricante", "tipo" }`) → 201 |
| PUT | `/api/automoviles/{id}` | Actualiza → 200 con el registro actualizado |
| DELETE | `/api/automoviles/{id}` | Borra → 204; 409 si tiene ingresos |
| GET | `/api/parqueos?provincia=&nombre=&precioMinimo=&precioMaximo=&pagina=&tamanoPagina=` | Listado con filtros |
| GET | `/api/parqueos/{id}` | Parqueo con sus ingresos y el automóvil de cada ingreso |
| POST / PUT / DELETE | `/api/parqueos[/{id}]` | `{ "nombreProvincia", "nombre", "precioPorHora" }` |
| GET | `/api/ingresos?pagina=&tamanoPagina=` | Ingresos con automóvil, parqueo y campos calculados |
| GET | `/api/ingresos/{id}` | Ingreso con automóvil, parqueo y campos calculados |
| GET | `/api/ingresos/por-tipo?tipo=&desde=&hasta=` | Automóviles de un tipo que ingresaron en el intervalo, con entrada, salida y monto |
| GET | `/api/ingresos/por-provincia?provincia=&desde=&hasta=` | Igual, por provincia del parqueo |
| GET | `/api/ingresos/precio-por-hora/{idParqueo}` | `ObtenerPrecioPorHoraPorParqueo` |
| POST / PUT / DELETE | `/api/ingresos[/{id}]` | `{ "idParqueo", "idAutomovil", "fechaHoraEntrada", "fechaHoraSalida" }` |

- Paginación de los listados como en la clase 6: `pagina` (por defecto 1) y `tamanoPagina`
  (por defecto 10, máximo 100).
- Fechas sin zona horaria, en hora local de Costa Rica: `2026-10-18T09:00:00`. Una fecha
  con zona (`...Z` o `...-06:00`) se rechaza con 400 en lugar de convertirla, para que JSON y
  PostgreSQL guarden exactamente la misma hora. Las fechas del ingreso deben estar entre
  2000-01-01 y 2100-12-31.
- Los campos personalizados del ingreso son `duracionEstadiaMinutos` (2 decimales),
  `duracionEstadiaHoras` (4 decimales, solo presentación) y `montoTotalAPagar`; los tres
  son `null` cuando `fechaHoraSalida` es `null`. El monto se calcula con la duración exacta.
- Las propiedades de navegación se devuelven con un solo nivel y sin referencias de regreso
  (un ingreso dentro de un automóvil trae su parqueo, pero no vuelve a traer el automóvil),
  por eso el JSON no tiene ciclos.

Respuestas de error (formato ProblemDetails):

| Código | Cuándo |
|---|---|
| 400 | Datos o parámetros inválidos: campos faltantes, tipo o provincia no permitidos, precio ≤ 0, salida no posterior a la entrada, intervalos invertidos, fechas mal escritas, con zona horaria o fuera de 2000–2100, caracteres de control en los textos, paginación fuera de rango |
| 404 | El id no existe |
| 409 | Conflicto con los datos: borrar un automóvil o parqueo con ingresos, ingreso que apunta a un parqueo o automóvil inexistente (en PostgreSQL, solo las violaciones de integridad, SQLSTATE clase 23) |
| 503 | No hay conexión con PostgreSQL |

## Pruebas con Postman

1. En Postman, **Import** → `Postman/Parqueo-API.postman_collection.json` y
   `Postman/Parqueo-Local.postman_environment.json`.
2. Importe también `Postman/Parqueo-Local-BaseDatos.postman_environment.json` y seleccione el
   entorno del origen que va a probar: **Parqueo API local — Json (5246)** o
   **Parqueo API local — BaseDatos (5247)**.
3. Inicie el API con el origen que quiere probar y ejecute la colección completa
   (**Run collection**) o carpeta por carpeta, en orden:
   1. Automóviles · 2. Parqueos · 3. Ingresos · 4. Consultas especializadas · 5. Pruebas negativas y de borde.
4. Cada POST guarda el id creado en una variable de colección que usan el GET, PUT y DELETE
   siguientes; al final el registro creado se borra, así que los datos quedan como estaban.
   Cada solicitud trae pruebas (pestaña **Test Results**) y la primera de ellas muestra el
   origen de datos que respondió.
5. Protecciones de la colección: el POST limpia el id de una corrida anterior, y si el POST
   no se ejecutó o falló, las solicitudes que dependen de ese id se **omiten** (mensaje en la
   consola de Postman) en lugar de llamar a `/api/.../` con el id vacío. Los listados
   completos exigen los registros iniciales pero toleran registros adicionales; los filtros
   esperan exactamente los datos de `BaseDatos/insertar-registros.sql`.

La colección tiene 74 solicitudes: 13 de automóviles, 13 de parqueos, 9 de ingresos, 7
consultas especializadas y 32 pruebas negativas y de borde.

La misma colección puede ejecutarse por línea de comandos con Newman:

```powershell
npm install -g newman
newman run Postman/Parqueo-API.postman_collection.json -e Postman/Parqueo-Local.postman_environment.json
```

---

# Trabajo en Clase N.º 2 — Base de datos y repositorios

## Modelo de datos

| Tabla | Columnas | Restricciones |
|---|---|---|
| `prq_automovil` | `id`, `color`, `anio`, `fabricante`, `tipo` | PK identidad; `tipo` ∈ {sedán, 4x4, moto}; `anio` entre 1886 y 2100; textos no vacíos |
| `prq_parqueo` | `id`, `nombre_provincia`, `nombre`, `precio_por_hora numeric(10,2)` | PK identidad; provincia de Costa Rica; precio > 0 |
| `prq_ingreso_automovil` | `consecutivo`, `id_parqueo`, `id_automovil`, `fecha_hora_entrada`, `fecha_hora_salida` (NULL = no ha salido) | PK identidad; FK a parqueo y automóvil con `ON DELETE RESTRICT`; salida posterior a la entrada |

Decisiones de diseño que el enunciado no fija (documentadas también en el script):

- Nombres en minúscula y en singular (`PRQ_AUTOMOVIL` y `prq_automovil` son el mismo
  identificador en PostgreSQL); así el scaffold genera `PrqAutomovil`, `PrqParqueo` y
  `PrqIngresoAutomovil`.
- El tipo de automóvil es `varchar` con restricción `CHECK`, no un `ENUM` nativo: evita
  el error de mapeo de enums de Npgsql visto en la clase 6 y no agrega una cuarta tabla.
- Fechas `timestamp without time zone` (hora local de Costa Rica, sin horario de verano).
- Dinero en `numeric(10,2)`, nunca en tipos de punto flotante.

## Crear las tablas y los datos en la instancia en la nube

Antes de ejecutar, confirme la base, el esquema y el usuario:

```sql
SELECT current_database(), current_schema(), current_user;
```

Luego ejecute los scripts en orden (psql pide la contraseña; no la escriba en el comando;
ajuste `sslmode` según la instancia):

```powershell
psql "host=<servidor> port=5432 dbname=<base> user=<usuario> sslmode=require" -v ON_ERROR_STOP=1 -f "BaseDatos/diseño-bd.sql"
psql "host=<servidor> port=5432 dbname=<base> user=<usuario> sslmode=require" -v ON_ERROR_STOP=1 -f "BaseDatos/insertar-registros.sql"
```

Los scripts trabajan dentro de una transacción y no borran nada: si una tabla o un
registro ya existe, fallan sin dejar cambios parciales. `insertar-registros.sql` termina
con dos consultas de verificación (conteos y montos calculados en SQL).

Sin psql, la consola ejecuta los mismos scripts con la cadena guardada en User Secrets
(desde la carpeta del repositorio):

```powershell
dotnet run --project Parqueo.AppConsole -- --EstadoBd=true      # base, usuario y tablas PRQ existentes
dotnet run --project Parqueo.AppConsole -- --EjecutarScripts="BaseDatos/diseño-bd.sql;BaseDatos/insertar-registros.sql"
```

`--EstadoBd` termina con código 0 si existen las tres tablas, 2 si no existe ninguna y 3 si
existen solo algunas. `verificar-restricciones.sql` usa comandos de psql y se ejecuta con psql.

## Guardar la cadena de conexión como secreto

El secreto se guarda en el perfil del usuario de Windows
(`%APPDATA%\Microsoft\UserSecrets\99f7960e-6480-4a43-b911-104b6ecd8154\secrets.json`), fuera
del repositorio. La clave es `ConnectionStrings:ParqueoDb` y la usan la consola y el API.

```powershell
$cadena = Read-Host "Cadena de conexión" -MaskInput   # PowerShell 7; en Windows PowerShell 5.1 omita -MaskInput
# Ejemplo: Host=<servidor>;Port=5432;Database=<base>;Username=<usuario>;Password=<contraseña>;SSL Mode=Require
dotnet user-secrets set "ConnectionStrings:ParqueoDb" $cadena --project Parqueo.AppConsole
dotnet user-secrets list --project Parqueo.AppConsole   # verificar (muestra el valor: no lo comparta)
```

## Scaffold de las tablas PRQ

El scaffold lee la cadena desde User Secrets mediante `Name=` (no se escribe en la consola
ni en el código) y solo incluye las tres tablas del parqueo:

```powershell
dotnet ef dbcontext scaffold "Name=ConnectionStrings:ParqueoDb" Npgsql.EntityFrameworkCore.PostgreSQL `
  --project Parqueo.Model --startup-project Parqueo.AppConsole `
  --table prq_automovil --table prq_parqueo --table prq_ingreso_automovil `
  --context ParqueoContext --context-dir Contexto --output-dir Entidades `
  --namespace Parqueo.Model.Entidades --context-namespace Parqueo.Model.Contexto `
  --no-onconfiguring --force
```

`--no-onconfiguring` evita que la cadena quede escrita en el contexto; la conexión se
configura por inyección de dependencias. `--force` permite regenerar: los campos
personalizados están en `Parqueo.Model/Personalizados/` y no se sobrescriben.

## Consola de verificación

```powershell
dotnet run --project Parqueo.AppConsole                                   # origen JSON (predeterminado)
dotnet run --project Parqueo.AppConsole -- --OrigenDatos=BaseDatos         # PostgreSQL con el secreto
dotnet run --project Parqueo.AppConsole -- --OrigenDatos=BaseDatos --Crud=true
```

## Repositorios e interfaces

| Interfaz | Métodos |
|---|---|
| `IRepositorio<T>` | `ObtenerPorIdAsync`, `InsertarAsync`, `ActualizarAsync`, `BorrarAsync` |
| `IAutomovilRepositorio` | `BuscarAsync(FiltroAutomovil)`: color, intervalo de años, fabricante y tipo |
| `IParqueoRepositorio` | `BuscarAsync(FiltroParqueo)`: provincia, nombre y rango de precio por hora |
| `IIngresoAutomovilRepositorio` | `ListarAsync`, `ObtenerPrecioPorHoraPorParqueo(idParqueo)`, `ListarPorTipoAsync(tipo, desde, hasta)`, `ListarPorProvinciaAsync(provincia, desde, hasta)` |

Cada interfaz tiene dos implementaciones: `...RepositorioEf` (contexto de EF Core) y
`...RepositorioJson` (archivos). `ConfiguracionServicios.AgregarRepositoriosParqueo`
registra la implementación elegida para cada interfaz; quien usa las interfaces (los
controladores del API y la consola) no cambia. La consulta por id carga las propiedades de navegación con
`Include`/`ThenInclude` en EF; la versión JSON lee los otros archivos y enlaza los objetos.

Reglas de las consultas:

- **Búsquedas aproximadas**: el texto puede aparecer en cualquier parte del valor, sin
  distinguir mayúsculas ni tildes (`"sedan"` encuentra `sedán`, `"san jose"` encuentra
  `San José`). La misma expresión regular se usa en JSON y en PostgreSQL (Npgsql la
  traduce al operador `~`).
- **Intervalos** de años, precios y fechas: ambos extremos incluidos. Los listados de
  ingresos filtran por la fecha y hora de **entrada** y se ordenan por ella. El extremo
  `hasta` es un instante exacto: para incluir todo un día use, por ejemplo,
  `2026-10-08T23:59:59` (con `2026-10-08` a secas se toma la medianoche de ese día).
- Los filtros son opcionales y se combinan; un intervalo invertido produce `ArgumentException` (400 en el API).
- `ObtenerPrecioPorHoraPorParqueo` devuelve `null` si el parqueo no existe. Los listados
  por tipo y por provincia la invocan (una vez por parqueo distinto) para calcular el monto.

## Campos calculados

En `Parqueo.Model/Personalizados/PrqIngresoAutomovil.CamposPersonalizados.cs`:
`DuracionEstadiaMinutos`, `DuracionEstadiaHoras` y `MontoTotalAPagar` (`[NotMapped]`).
Los tres son `null` cuando `FechaHoraSalida` es `null`.

**Política de cobro provisional** (el enunciado no la define): cobro proporcional al tiempo
exacto (`horas × precio por hora`), redondeado a 2 decimales alejándose de cero, igual que
`round(numeric, 2)` en PostgreSQL. Ejemplo: 80 minutos a ₡1 250/h = ₡1 666,67. Si el
profesor indica cobrar horas completas, solo cambia `CalcularMontoTotal`.

## CRUD

- La llave primaria la asigna el origen: identidad en PostgreSQL y siguiente consecutivo en
  JSON. Insertar con una llave existente produce `ReglaNegocioException` (409 en el API);
  con otra llave distinta de 0, `ArgumentException` (400). En el API la llave nunca viene
  en el cuerpo: se toma de la URL.
- `ActualizarAsync` y `BorrarAsync` devuelven `false` si el registro no existe (404 en el API).
- No se puede borrar un automóvil o parqueo con ingresos, ni guardar un ingreso que apunte
  a registros inexistentes (en ambos orígenes).
- Las validaciones (`Validacion/ValidadorEntidades.cs`) replican las restricciones `CHECK`
  del SQL, así JSON acepta exactamente los mismos datos que PostgreSQL.
- Diferencia esperada: después de borrar el último registro, JSON reutiliza el número y
  PostgreSQL no (las secuencias no retroceden).
- En JSON, cada lectura-modificación-escritura (con sus validaciones) se ejecuta con un
  semáforo compartido por los tres archivos, así dos solicitudes simultáneas no se pisan.
  El bloqueo es dentro de un mismo proceso: no ejecute dos instancias del API sobre la
  misma carpeta de datos.

---

## Pruebas automatizadas

```powershell
dotnet test Parqueo.slnx
```

Sin configuración adicional se ejecutan las pruebas de JSON y de los campos calculados;
las de PostgreSQL aparecen como **omitidas** (Skipped). Para ejecutarlas, defina una base
con los dos scripts cargados en un esquema `user_13`, porque el modelo apunta a ese esquema
(se recomienda una base local, no la del profesor):

```powershell
# Una vez, en la base local: CREATE SCHEMA user_13; y luego los dos scripts con
#   --ConnectionStrings:ParqueoDb="...;Search Path=user_13" --EjecutarScripts="BaseDatos/diseño-bd.sql;BaseDatos/insertar-registros.sql"
$env:PARQUEO_PRUEBAS_BD = "Host=localhost;Port=5432;Database=parqueo_local;Username=<usuario>;Password=<contraseña>;Search Path=user_13"
dotnet test Parqueo.slnx
```

- `Parqueo.Tests`: modelo y repositorios. Las mismas aserciones se ejecutan contra JSON y
  contra PostgreSQL; la escritura en PostgreSQL ocurre dentro de una transacción que se revierte.
- `Parqueo.Api.Tests`: llamadas HTTP reales al API levantado en memoria con
  `WebApplicationFactory`, una vez con JSON (copia temporal de los datos) y otra con
  PostgreSQL. Las pruebas que crean registros los borran al final, aunque falle una
  aserción (`try/finally`). El API de prueba usa el ambiente `Pruebas`, así que nunca lee
  los User Secrets del desarrollador; una prueba sin base de datos comprueba que con una
  conexión inválida el API responde 503 sin exponer la cadena.
- Ambos proyectos toman un candado consultivo de PostgreSQL (`pg_advisory_lock`) durante
  sus pruebas de base de datos, para no ejecutarlas al mismo tiempo.

## Flujo de trabajo en Git

- `feature/trabajo-en-clase-02`, fusionada en `main`: esquema y datos; scaffold y campos
  personalizados; repositorios y consultas; CRUD; correcciones; documentación.
- `feature/trabajo-en-clase-03`, creada desde `main`: un commit por API, en el orden del
  enunciado (automóviles, parqueos, ingresos), cada uno con su carpeta de Postman ejecutada;
  un commit con las correcciones de una revisión independiente del código y uno de
  documentación. Después: herramientas de base de datos en la consola, ajustes para Windows,
  merge de `main` (verificación del 19 de octubre en el esquema `user_13`), `.gitattributes`
  y correcciones encontradas al ejecutar en el equipo del estudiante. Al terminar se fusiona
  en `main` con `merge --no-ff`, igual que la rama del Trabajo 02.
- `feature/trabajo-en-clase-04`, creada desde `feature/trabajo-en-clase-03` (20e073b): un
  commit con la ampliación del API (`X-Total-Registros`), el checkpoint 1 (MVC de automóviles
  e ingresos), el checkpoint 2 (maestro/detalle con JavaScript), una corrección de diseño del
  detalle, la verificación de ambos orígenes, las correcciones de una revisión independiente
  y la documentación.
- Repositorio: https://github.com/vanbrunt99/Parqueo-Programacion-Avanzada

## Evidencias

`docs/evidencias` guarda salidas reales de la ejecución en el entorno de desarrollo del
agente (PostgreSQL 16 **local**, no la instancia del profesor). En `docs/evidencias/tc3`
están, por etapa (`etapa1` a `etapa3`, una por commit de API), la ejecución de la colección
con Newman contra JSON y contra PostgreSQL, las respuestas HTTP reales extraídas de esas
ejecuciones y el resultado de `dotnet test`. Los archivos `final-*` repiten todo después
de las correcciones de la revisión; `final-newman-guardia-variable-vacia.txt` muestra que
una solicitud dependiente se omite si falta el id. Newman es el ejecutor de línea de
comandos de Postman: estas salidas **no** sustituyen las capturas de la aplicación Postman.
Las evidencias del Trabajo 04 están en `docs/evidencias/tc4` (ver la sección del Trabajo 04).
`docs/conversacion-agente.md`, `docs/conversacion-agente-tc3.md` y
`docs/conversacion-agente-tc4.md` contienen los prompts y el resumen de las sesiones con el
agente de IA.

## Seguridad

- Ninguna contraseña ni cadena de conexión real está en el repositorio. El `.gitignore`
  excluye `bin/`, `obj/`, `secrets.json` y archivos `.env`.
- La consola solo muestra servidor, base y usuario de la conexión, nunca la contraseña.
- Los errores 500 del API devuelven un mensaje genérico; el detalle queda en el registro
  del servidor.
- El MVC no conoce la cadena de conexión: su `appsettings.json` solo contiene la URL del API.
  Los formularios llevan token antifalsificación y el JavaScript escribe los datos con
  `textContent`, no con `innerHTML`.

## Limitaciones conocidas

- La verificación inicial del Trabajo 04 usó JSON y PostgreSQL local. El 1 de noviembre de 2026, Codex completó desde el equipo del estudiante la consulta a la base del profesor en Azure, exclusivamente con GET. Las pruebas automatizadas de escritura en la nube se mantuvieron omitidas; no se presentan como aprobadas.
- No se valida que un mismo automóvil tenga dos estadías que se traslapan en el tiempo;
  el enunciado no lo pide y el script SQL tampoco lo restringe.
- La política de cobro proporcional es provisional hasta que el profesor la confirme.
