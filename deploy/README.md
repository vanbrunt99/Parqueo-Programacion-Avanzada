# Publicación del parqueo en Azure App Service

Esta guía sigue el flujo explicado en clase: dos aplicaciones de App Service, una para MVC y otra para el API, PostgreSQL administrado, secretos en Key Vault y un Azure Files compartido para las claves de autenticación. El API permite lecturas anónimas y exige la sesión de Identity y el rol correspondiente para modificar datos.

## Arquitectura y configuración

- `parqueo-mvc` recibe el tráfico de los usuarios, ejecuta Google OAuth y consume el API por HTTPS.
- `parqueo-api` expone las consultas y operaciones del parqueo. MVC reenvía la cookie `.Parqueo.Identity` en sus llamadas de servidor a servidor; el API valida el ticket y los roles.
- Azure Database for PostgreSQL Flexible Server almacena los datos del parqueo y las tablas de ASP.NET Identity.
- Key Vault contiene la cadena de PostgreSQL, el ID y el secreto de Google, y la credencial necesaria para montar Azure Files. Cada App Service usa una identidad administrada con acceso de lectura a los secretos que necesita.
- Un mismo Azure Files share se monta en ambas aplicaciones. `DataProtection__KeysPath` apunta a ese directorio compartido para que el API pueda descifrar las cookies creadas por MVC después de reinicios.

La guía oficial describe los [planes y niveles de App Service](https://learn.microsoft.com/azure/app-service/overview-hosting-plans), las [referencias de Key Vault en la configuración](https://learn.microsoft.com/azure/app-service/app-service-key-vault-references) y el [montaje de Azure Files](https://learn.microsoft.com/azure/app-service/configure-connect-to-azure-storage). El plan B1 que aparece en la demostración de clase es de pago. F1 es un nivel gratuito con límites y funciones diferentes; no se debe asumir que la combinación completa de PostgreSQL, Key Vault y almacenamiento compartido tiene costo cero. Antes de crear recursos hay que revisar el precio estimado y la suscripción disponible.

## Publicación de MVC y API

Desde la raíz del repositorio, genere cada publicación Release por separado y comprima el contenido de cada carpeta, sin incluir la carpeta contenedora:

```powershell
dotnet publish Parqueo.Api/Parqueo.Api.csproj -c Release -o .\publish\api
Compress-Archive -Path .\publish\api\* -DestinationPath .\publish\parqueo-api.zip -Force

dotnet publish Parqueo.Mvc/Parqueo.Mvc.csproj -c Release -o .\publish\mvc
Compress-Archive -Path .\publish\mvc\* -DestinationPath .\publish\parqueo-mvc.zip -Force
```

Despliegue `parqueo-api.zip` en el App Service del API y `parqueo-mvc.zip` en el App Service MVC. La documentación de Microsoft explica el [despliegue de archivos ZIP](https://learn.microsoft.com/azure/app-service/deploy-zip). Puede hacerse con Azure CLI (`az webapp deploy`) o con el método de publicación ZIP disponible para la aplicación.

## Valores de configuración de las aplicaciones

Configure los valores en **App Service → Settings → Environment variables**. Use referencias de Key Vault para secretos; no pegue credenciales en archivos del repositorio.

| Aplicación | Clave | Valor |
|---|---|---|
| API | `OrigenDatos` | `BaseDatos` |
| API | `OrigenDatosPorRepositorio__Automoviles` | `BaseDatos` |
| API | `OrigenDatosPorRepositorio__Parqueos` | `BaseDatos` |
| API | `OrigenDatosPorRepositorio__Ingresos` | `BaseDatos` |
| API y MVC | `ConnectionStrings__ParqueoDb` | Referencia de Key Vault a la cadena TLS de PostgreSQL |
| API y MVC | `DataProtection__KeysPath` | La misma ruta de montaje, por ejemplo `/mounts/parqueo-keys` |
| MVC | `Api__UrlBase` | `https://<nombre-api>.azurewebsites.net/` |
| MVC | `Authentication__Google__ClientId` | Referencia de Key Vault al ID OAuth |
| MVC | `Authentication__Google__ClientSecret` | Referencia de Key Vault al secreto OAuth |
| MVC | `Identity__AdministradorInicial` | Correo Google verificado que recibirá el rol Administrador en el primer ingreso |

Active una identidad administrada para cada App Service y otorgue `Key Vault Secrets User` únicamente sobre los secretos que ese proceso usa. La conexión de PostgreSQL requiere TLS y usa el puerto 5432.

## Azure Files y cookies de sesión

1. Cree un Azure Files share y una credencial de acceso guardada en Key Vault.
2. Monte el mismo share en ambos App Services con la misma ruta Linux, por ejemplo `/mounts/parqueo-keys`.
3. Asigne `DataProtection__KeysPath=/mounts/parqueo-keys` en MVC y API.
4. Mantenga en ambos procesos el nombre de aplicación Data Protection `Parqueo-Programacion-Avanzada` y el esquema/cookie `Identity.Application` / `.Parqueo.Identity`, que ya están configurados en el código.

La cookie del navegador pertenece al host MVC. El código reenvía esa cookie únicamente en las llamadas salientes del MVC al API; el API no necesita compartir el dominio del navegador para validarla.

## OAuth y PostgreSQL

En el cliente OAuth de Google registre exactamente este URI de retorno:

```text
https://<nombre-mvc>.azurewebsites.net/signin-google
```

Después de crear o seleccionar la base PostgreSQL, configure la conexión anterior en Key Vault. Aplique una sola vez la migración de Identity con `dotnet Parqueo.Mvc.dll --migrate-identity` desde una consola de App Service con la configuración de producción disponible. No habilite la aplicación pública hasta comprobar que las tablas Identity quedaron en el esquema `user_13`.

Para acceso público de PostgreSQL, permita las direcciones de salida de ambos App Services. No habilite la regla general que permite conexiones desde cualquier servicio de Azure: incluye suscripciones de otros clientes. Microsoft documenta las [reglas de firewall de PostgreSQL Flexible Server](https://learn.microsoft.com/azure/postgresql/security/security-firewall-rules).

## Comprobaciones posteriores

- `GET https://<nombre-api>.azurewebsites.net/api/automoviles` responde `200` sin sesión.
- Una escritura anónima al API responde `401`; un usuario autenticado sin el rol requerido responde `403`.
- La portada MVC responde por HTTPS, Google devuelve a `/signin-google` y una cuenta nueva obtiene `ReadOnly`.
- Cajero registra una entrada, registra su salida por la operación limitada del API y consulta cobros; Administrador mantiene catálogos y usuarios.
- `GET /api/ingresos/estadisticas-horarias?...` devuelve las 24 horas y `X-Origen-Datos: BaseDatos`.
- Una actualización de ingresos transmite el evento SignalR y la gráfica del día actual vuelve a consultar los datos.

## Estado de esta entrega

El código de autenticación compartida, el control de roles en la API y las instrucciones de publicación están preparados y tienen pruebas locales. Los paquetes Release de MVC y API se incluyen con la entrega. No se creó un App Service, una base PostgreSQL ni una URL pública; por tanto, el despliegue descrito en esta guía aún no está publicado.
