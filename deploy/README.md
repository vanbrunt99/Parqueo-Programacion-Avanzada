# Despliegue del sistema Parqueo

## Arquitectura

- `mvc` es la única aplicación con puerto publicado. Recibe al navegador, maneja Google OAuth y expone el tablero SignalR.
- `api` queda en la red interna. El MVC usa `http://api:8080/` y el puente SignalR del servidor recibe las actualizaciones.
- Los dos contenedores usan .NET 10. El API puede leer PostgreSQL (`BaseDatos`) o los JSON incluidos (`Json`).
- Las credenciales y cadenas de conexión se pasan como variables de entorno; no se guardan en Git.
- El volumen `claves-proteccion` conserva las claves de Data Protection que protegen las cookies de autenticación.

## Ejecución local con Docker Compose

1. Copie `.env.example` como `.env` dentro de `deploy/` y complete `PARQUEO_DB`, `GOOGLE_CLIENT_ID`, `GOOGLE_CLIENT_SECRET` y `ADMINISTRADOR_INICIAL`. La cadena PostgreSQL debe ser válida para Npgsql y debe permitir crear objetos en `user_13`. No publique ni comparta el `.env`.
2. Para revisar la migración antes de aplicarla, ejecute desde la raíz del repositorio:

   ```powershell
   dotnet ef migrations script 0 IdentityInitial --project Parqueo.Model/Parqueo.Model.csproj --startup-project Parqueo.Mvc/Parqueo.Mvc.csproj --context ParqueoIdentityContext --output deploy/identity-initial.sql
   ```

3. Aplique una sola vez las tablas Identity:

   ```powershell
   docker compose --env-file deploy/.env -f deploy/compose.yaml run --rm --no-deps mvc --migrate-identity
   ```

4. Construya y levante las dos aplicaciones:

   ```powershell
   docker compose --env-file deploy/.env -f deploy/compose.yaml up --build -d
   ```

5. Abra `http://localhost:8080/`. Para detener el sistema use `docker compose --env-file deploy/.env -f deploy/compose.yaml down`; el volumen con las claves se conserva.

Con `ORIGEN_DATOS=Json`, el API usa una copia de los JSON empacados en el contenedor y conserva sus escrituras dentro de ese contenedor. Para uso persistente seleccione PostgreSQL.

## Configuración de Google OAuth

En Google Cloud Console registre el URI de redirección de la aplicación como `https://<dominio-publico>/signin-google`. Configure el dominio exacto y use ese URI en `GOOGLE_CLIENT_ID` y `GOOGLE_CLIENT_SECRET` mediante secretos del proveedor. Defina `ADMINISTRADOR_INICIAL` con el correo Google verificado del primer administrador. Los registros de las demás cuentas nuevas reciben `ReadOnly`; el administrador cambia los perfiles desde **Usuarios**.

Para Docker local, registre también `http://localhost:8080/signin-google` en las URI de redirección autorizadas del cliente OAuth.

## Azure Container Apps

Azure Container Apps es el destino propuesto porque mantiene el API en ingress interno y el MVC en ingress externo. El equipo usado para preparar esta entrega no tiene Docker ni Azure CLI instalados y no hay una conexión de Azure Container Apps configurada; por eso los artefactos están listos, pero esta carpeta no afirma que exista una URL publicada.

El despliegue requiere construir y publicar ambas imágenes en Azure Container Registry, crear las aplicaciones `api` (ingress interno) y `mvc` (ingress externo), pasar `ConnectionStrings__ParqueoDb`, los secretos Google y `Identity__AdministradorInicial` como secretos de Container Apps, y configurar `Api__UrlBase=http://parqueo-api`. Monte un Azure Files share en `/home/app/.aspnet/DataProtection-Keys` para conservar las cookies entre reinicios. Ejecute `--migrate-identity` una vez antes de habilitar el ingreso público.

## Verificación posterior

- `/api/ingresos/estadisticas-horarias` devuelve 24 horas con totales y tres grupos de tipos.
- `/hubs/ingresos` comunica cambios del API al puente del MVC y `/hubs/graficas` actualiza las gráficas del día actual.
- Google crea el usuario local con perfil `ReadOnly`; el administrador puede asignar `Cajero` o `Administrador`.
- El API solo está publicado en la red privada de Compose; el único puerto público local es el del MVC.
