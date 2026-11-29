# Registro de interacciones y trabajo asistido

Este registro documenta los mensajes del estudiante que dieron inicio y contexto a los Trabajos en Clase 05, 06 y 07, junto con las decisiones y acciones técnicas relevantes. Resume las respuestas de trabajo del agente; no reproduce razonamiento privado ni instrucciones internas.

## Mensajes del estudiante

**29 de noviembre de 2026 — solicitud inicial**

> Tenemos 3 trabajos pendientes de programacion, el profesor nos da libertad de usar IA entonces hay que hacer un trabajo de excelencia para cada trabajo tienes total libertad de usar mi PC para completarlos, necesito que se haga exactamente lo que pide el profesor, por favor tomate todo el tiempo que necesitas para resolverlo

**29 de noviembre de 2026 — contexto adicional**

> Aqui tienes todo lo del cuatrimestre por si lo ocupas

## Resumen de las respuestas y decisiones del agente

1. Se leyeron los tres documentos del profesor antes de modificar el programa. El Trabajo 05 pide consultas por hora, API, cuatro series, filtros y actualización mediante SignalR, además de mezclar fuentes JSON y PostgreSQL. El Trabajo 06 pide usuarios, roles, OAuth, acceso de solo lectura por defecto y permisos de cajero y administrador. El Trabajo 07 se titula despliegue en la nube, pero la línea «Cambie el esquema de» está truncada y el resto del cuerpo repite en gran parte el Trabajo 06.
2. Se inspeccionó el ZIP del cuatrimestre y se continuó el repositorio existente del parqueo, en lugar de crear un proyecto independiente. El trabajo se hizo en la rama `feature/trabajos-en-clase-05-06-07`.
3. Para el Trabajo 05 se agregaron consultas de entradas y salidas por hora, endpoint, cuatro grupos, fuentes configurables por repositorio, gráficas MVC, filtros y SignalR. La verificación automatizada cubre el API, MVC y repositorios con JSON. La ruta y el resultado comprobado se describen en `evidencias/TC05-TC06-TC07/README.md`.
4. Para el Trabajo 06 se agregaron Identity, una migración para el esquema `user_13`, ingreso con Google condicionado a configuración, perfil `ReadOnly` por defecto y permisos para `Cajero` y `Administrador`. Las pruebas de roles usan autenticación simulada. No se registró un cliente OAuth real ni se aplicó la migración a PostgreSQL, por lo que esas integraciones externas quedan pendientes de credenciales y conexión válidas.
5. Para el Trabajo 07 se prepararon Dockerfiles, Compose y una guía para Azure Container Apps. No se afirmó que hubiera un despliegue público: Docker y Azure CLI no están instalados y no se encontró una conexión configurada para Container Apps.
6. Se ejecutaron las suites de repositorios, API y MVC; los resultados, archivos TRX y alcance de los casos omitidos se documentan en `evidencias/TC05-TC06-TC07/README.md`.
7. Se registraron commits separados para el backend del Trabajo 05, la interfaz y autorización de los Trabajos 05–06, y los artefactos del Trabajo 07. La rama se publicó en el repositorio del curso.

## Alcance de la conversación

La plantilla del profesor solicita incluir preguntas, respuestas y sugerencias relevantes. Este registro conserva literalmente los mensajes del estudiante disponibles en esta sesión y resume las respuestas y decisiones que produjeron el código y las evidencias. Los informes de cada trabajo distinguen los requisitos completados de los que requieren una cuenta, una conexión o infraestructura externa.
