# Coffee API en Dokploy

Preparado para una base MySQL NUEVA y vacía en tu EC2. La configuración parte del repositorio Marceloski1/coffee-backend-net, commit
`b58b3df11a22785d9343e228562f6236cd916a3d`. El despliegue en EC2 se realiza
desde la interfaz de Dokploy siguiendo estos pasos.

## Qué incluye

- `mysql`: MySQL 8.4, red privada y volumen persistente `mysql_data`.
- `migrate`: ejecuta `Coffee.Api.dll --migrate` una vez, después del healthcheck
  de MySQL. Salir con código 0 es su estado normal; no debe quedar ejecutándose.
- `coffee-api`: .NET 8 en Production, espera al éxito de `migrate`.
- Swagger en `/swagger`, configurable con `SWAGGER_ENABLED`.
- `/health` comprueba también la conexión con MySQL.
- Ningún puerto se publica en el host. Traefik accede a la API por
  `dokploy-network`, puerto interno 80. MySQL no se conecta a esa red compartida.

La base de datos de este Compose sustituye para esta prueba a un servicio MySQL
creado por separado en la UI. No despliegues otra copia de MySQL para esta API.

## Archivos que deben estar en el repositorio de GitHub

Sube los archivos nuevos y modificados antes de seleccionar el repositorio en Dokploy:

- `docker-compose.yml`, `.dockerignore`, `.env.example`, `DEPLOY-DOKPLOY.md`.
- `Dockerfile` y `src/Coffee.Api/Program.cs`.
- `src/Coffee.Api/appsettings.json`: sin las credenciales de ejemplo publicadas.
- `src/Coffee.Persistence/Migrations/20260101000000_InitialCreate.cs`.

No es suficiente subir solo el Compose: el modo `--migrate` y la opción Swagger
necesitan los cambios de código. No subas un archivo `.env` con secretos.

## Variables privadas

Genera por separado tres valores ejecutando `openssl rand -hex 32` tres veces en
tu terminal. Usa uno para cada contraseña y otro para JWT. Los valores hexadecimales
evitan caracteres especiales que separarían campos de la cadena MySQL.

En la pestaña Environment de tu servicio Compose introduce estas claves, tomando
`.env.example` como plantilla y completando los tres valores vacíos:

```dotenv
MYSQL_DATABASE=CoffeeDb
MYSQL_USER=coffeeuser
MYSQL_PASSWORD=
MYSQL_ROOT_PASSWORD=
JWT_SECRET_KEY=
SWAGGER_ENABLED=true
```

El Compose rechaza contraseñas o clave JWT vacías. No uses el usuario `root` como
`MYSQL_USER`. Mantén los nombres de usuario/base con letras, números y guion bajo.

## Desplegar desde GitHub

1. Proyecto Coffee, entorno production: Create Service > Docker Compose.
2. Selecciona el proveedor GitHub y `Marceloski1/coffee-backend-net`, rama `main`
   (o la rama a la que hayas subido estos archivos).
3. Utiliza Docker Compose, no Docker Stack. Ruta de Compose: `./docker-compose.yml`,
   desde la raíz del repositorio.
4. Guarda las variables de Environment.
5. En DuckDNS, configura `marcelo-api-net.duckdns.org` con la IP pública actual
   de tu EC2. La última IP confirmada en esta sesión fue `18.223.122.116`.
6. En Domains del servicio Compose añade:

   | Campo | Valor |
   |---|---|
   | Service Name | `coffee-api` |
   | Host | `marcelo-api-net.duckdns.org` |
   | Path | `/` |
   | Container Port | `80` |
   | HTTPS | Activado |
   | Certificate Provider | Let's Encrypt |

7. Save y Deploy. En Compose hay que desplegar después de cambiar Domains para
   que Dokploy aplique las etiquetas de Traefik.
8. Comprueba que `mysql` y `coffee-api` estén healthy y que `migrate` termine con 0.

La instancia debe tener asociado su grupo web con TCP 80/443 entrantes; no hace
falta añadir puertos para esta API ni abrir 3306. Conserva el dominio de tu página
estática y la configuración del panel de Dokploy.

## Comprobación

```bash
curl --fail --show-error https://marcelo-api-net.duckdns.org/health
curl --fail --show-error https://marcelo-api-net.duckdns.org/swagger/v1/swagger.json
curl --fail --show-error https://marcelo-api-net.duckdns.org/api/v1.0/coffee
```

Abre `https://marcelo-api-net.duckdns.org/swagger` para las pruebas interactivas.
En Production la raíz `/` puede devolver 404: no es el endpoint de Swagger.

Para verificar persistencia: crea un café de prueba, registra su ID, redespliega
el mismo servicio Compose y comprueba que siga existiendo. No elimines el volumen
`mysql_data` ni utilices `docker compose down -v` si quieres conservar los datos.
Cambiar una contraseña en Environment después del primer arranque NO cambia
automáticamente la contraseña almacenada en MySQL; requiere una rotación dentro
de MySQL y actualizar después las variables.

## Alcance de los ajustes

La migración inicial añadida crea el esquema previo que exige la primera migración
del repositorio (Coffees/Categories y su relación). No se reescribieron las otras
migraciones. Esta secuencia debe probarse desde cero antes de usar datos reales.
No conectes esta inicialización a una base existente sin revisar su historial.

La API confía en los encabezados reenviados por Traefik para reconocer HTTPS;
no publiques directamente su puerto y mantén `dokploy-network` como red de
servicios de confianza. El TLS se termina en Traefik.

En Compose se desactiva solo la redirección HTTPS dentro de .NET mediante
`HttpsRedirection__Enabled=false`; la redirección pública debe permanecer activa
en Domains/HTTPS de Dokploy. Así `/health` responde por HTTP en la red interna
sin buscar un certificado ni un puerto HTTPS dentro del contenedor. Fuera de
Compose, la redirección .NET conserva su valor predeterminado activado.
También se vacía `ASPNETCORE_HTTP_PORTS`, heredado como 8080 de la imagen base,
porque `ASPNETCORE_URLS=http://+:80` ya determina el puerto de escucha.

El proyecto configura JWT pero los controladores actuales no exigen autorización.
Esta prueba permite modificar datos desde Internet: utiliza únicamente datos de
prueba. Habilitar Swagger no añade autenticación. Puedes ocultarlo posteriormente
con `SWAGGER_ENABLED=false` y un nuevo despliegue.

## Validación de esta entrega

### Recuperación del fallo `Invalid default value for 'CreatedAt'`

Las columnas `datetime(6)` requieren `CURRENT_TIMESTAMP(6)` también en sus
valores predeterminados y cláusulas `ON UPDATE`. Las migraciones, sus modelos
y la configuración actual de EF utilizan la misma precisión.

MySQL conserva las instrucciones DDL completadas antes de un error. La migración
`RemoveCategoryAndCleanCoffee` comprueba ahora cada objeto antes de modificarlo,
de modo que pueda continuar si el intento anterior ya había eliminado CategoryId
o creado alguna de las dos fechas. No se elimina la tabla Coffees ni se modifica
manualmente `__EFMigrationsHistory`; EF registra la migración después de terminar.
La eliminación de la antigua Categories sigue siendo parte de esa migración
original: este cambio no recupera categorías ya eliminadas en el intento anterior.

Se utiliza un procedimiento temporal que se elimina al finalizar. El usuario
de migraciones necesita permisos CREATE ROUTINE y ALTER ROUTINE sobre CoffeeDb;
el usuario creado por la imagen MySQL de este Compose recibe permisos sobre esa
base. No hace falta eliminar el volumen ni reinicializar MySQL para reintentarlo.

#### Pruebas en EC2 cuando la conexión local tiene pocos datos

No es necesario descargar imágenes Docker ni paquetes NuGet en tu computadora:

1. Desactiva temporalmente Autodeploy del servicio Compose de la API si está activo,
   para que la subida del código no modifique la base antes de terminar las pruebas.
2. Sube únicamente los commits de código a GitHub. El script
   `/home/marcelo/subir-coffee-github.py` no ejecuta Docker ni descarga imágenes.
3. En Dokploy crea OTRO servicio Docker Compose temporal, llamado por ejemplo
   `coffee-migration-check`, conectado al mismo repositorio y rama main.
4. Selecciona como archivo Compose `./compose.migration-tests.yml`. Usa modo
   Compose, no Stack. Este servicio no requiere dominio ni variables privadas.
5. Pulsa Deploy. EC2 construye la imagen de pruebas y ejecuta los ocho escenarios
   en su MySQL desechable. Puede reutilizar las imágenes .NET/MySQL que ya tenga
   en caché. Las descargas necesarias se realizan en EC2, no en tu computadora.
6. En Containers abre los logs del contenedor `tests`: debe terminar con código 0
   y mostrar `PASS: all eight migration scenarios.`. Un contenedor de pruebas
   terminado con 0 es normal; el estado Deploy por sí solo no demuestra que pasaron.
7. Detén o elimina únicamente `coffee-migration-check` para liberar sus recursos.
   No elimines ni reinicialices el servicio original de Coffee.
8. Solo entonces pulsa Deploy/Rebuild en la API original y comprueba migrate=0,
   coffee-api=healthy, `/health` y `/swagger`. Puedes reactivar Autodeploy después.

#### Alternativa: pruebas locales con Docker

Si dispones de conexión suficiente, ejecuta desde la raíz del repositorio:

```bash
sh deploy/test-migrations.sh
```

La prueba usa un proyecto Compose único, MySQL en tmpfs y bases de nombre aleatorio
`coffee_migration_test_*`. No utiliza las contraseñas ni el volumen de Dokploy.
Comprueba ocho estados: base vacía, migración inicial y cada interrupción posible
de la migración que falló. Verifica las tres migraciones, las seis fechas con
precisión 6, el funcionamiento de los defaults, la conservación de un café de
prueba y la repetición de las migraciones ya completadas.

Después de pasar esa prueba y subir el commit a GitHub, utiliza Deploy/Rebuild en
el servicio Compose de Dokploy. El job migrate debe terminar con 0 y coffee-api
pasar a healthy. Comprueba después `/health` y `/swagger` en el dominio de la API.

Se validó la estructura del Compose con `docker compose config` usando valores
ficticios. No se ejecutó una compilación ni un arranque integral: el SDK instalado
localmente es .NET 10 (el proyecto requiere .NET 8) y esta sesión no tiene permiso
para acceder al motor Docker ni conexión de red para descargar dependencias.
En EC2 el Dockerfile utilizará las imágenes SDK/runtime .NET 8 para construirlo.

Referencias:
- https://docs.dokploy.com/docs/core/docker-compose
- https://docs.docker.com/compose/how-tos/startup-order/
- https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/applying
