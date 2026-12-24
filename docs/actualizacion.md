# Actualizar Sepriva en Windows

## 1. Actualizar el proyecto y la base existente

Esta guía supone PostgreSQL 17 en `127.0.0.1:5432`, base `sepriva`, propietario `postgres` y rol de la API `sepriva_app`. Ajusta estos valores si tu instalación es distinta. En una base con datos **evita ejecutar `instalar.sql` e `inicializar`**. Para una base nueva sigue el [README](../README.md). El instalador nuevo ya incluye las estructuras de 005 y 006.

### Descargar el código en Git Bash

En VS Code detén Angular y la API con Ctrl+C y evita otras escrituras durante la actualización. Conserva tus variables de conexión y tu carpeta privada. Abre Git Bash en el proyecto.

```bash
cd /c/proyecto/app-sepriva
git status --short --branch
git remote get-url origin
```

Confirma que estás en `main`, que el remoto es `FernandoPelaez/aap-sepriva` y que no hay cambios locales pendientes. Si hay cambios, revísalos antes de avanzar. Deja que Git se detenga si la historia ha divergido.

```bash
git pull --ff-only origin main
git log -1 --oneline
```

### Respaldar y verificar antes de migrar

Mantén PostgreSQL encendido. El siguiente bloque guarda el respaldo fuera del repositorio. Introduce la contraseña solo cuando la solicite la herramienta. Conserva la misma terminal durante los pasos de base de datos.

```bash
export PATH="/c/Program Files/PostgreSQL/17/bin:$PATH"
export PGHOST=127.0.0.1 PGPORT=5432 PGUSER=postgres PGDATABASE=sepriva
umask 077
carpeta=$(mktemp -d "$HOME/sepriva-resguardo-XXXXXXXX")
printf 'Carpeta privada %s\n' "$carpeta"
pg_dump -Fc -f "$carpeta/sepriva.dump" && pg_restore -l "$carpeta/sepriva.dump" > "$carpeta/contenido.txt" && test -s "$carpeta/contenido.txt" && echo "Catálogo del respaldo legible"
```

Si falla algún comando, detente antes de migrar. Guarda además una copia privada completa de la ruta real `Archivos__Directorio`, incluidas las subcarpetas. En una instalación estándar es `%LOCALAPPDATA%\Sepriva\Imagenes`. Usa el Explorador de Windows para copiarla a la carpeta de resguardo. Limita los permisos de Windows y conserva las copias cifradas. PostgreSQL guarda referencias a estos archivos. La comprobación del catálogo del respaldo no comprueba una restauración completa. Para ensayarla utiliza el procedimiento de recuperación de esta guía.

Anota los totales actuales, incluidos los empleados incorporados después de la importación inicial. Los permisos de catálogo aumentarán, las asignaciones se mantienen.

```bash
conteos_sepriva() {
  psql -X -v ON_ERROR_STOP=1 -At -c "SELECT 'empleados',count(*) FROM sepriva.empleados
  UNION ALL SELECT 'periodos',count(*) FROM sepriva.periodos_laborales
  UNION ALL SELECT 'servicios',count(*) FROM sepriva.servicios
  UNION ALL SELECT 'supervisores',count(*) FROM sepriva.supervisores
  UNION ALL SELECT 'listas',count(*) FROM sepriva.registros_asistencia
  UNION ALL SELECT 'marcas',count(*) FROM sepriva.asistencias
  UNION ALL SELECT 'usuarios',count(*) FROM sepriva.usuarios
  UNION ALL SELECT 'roles',count(*) FROM sepriva.roles
  UNION ALL SELECT 'asignaciones',count(*) FROM sepriva.roles_permisos
  UNION ALL SELECT 'auditoria',count(*) FROM sepriva.auditoria
  UNION ALL SELECT 'empresa',count(*) FROM sepriva.empresa"
}
conteos_sepriva > "$carpeta/antes.txt" && cat "$carpeta/antes.txt"
psql -X -v ON_ERROR_STOP=1 -c "SELECT current_database(), current_user, current_setting('server_version')"
psql -X -v ON_ERROR_STOP=1 -c "SELECT EXISTS (SELECT FROM information_schema.columns WHERE table_schema='sepriva' AND table_name='v_asistencias' AND column_name='estado') AS aplicada_005"
```

### Migrar en orden

1. Si `aplicada_005` muestra `t`, salta directamente al paso 2. Si muestra `f`, ejecuta [005_estado_asistencias.sql](../database/005_estado_asistencias.sql) y espera `COMMIT`.

```bash
psql -X -v ON_ERROR_STOP=1 -v aplicacion=sepriva_app -f database/005_estado_asistencias.sql
```

2. Ejecuta [006_whatsapp.sql](../database/006_whatsapp.sql) y espera `COMMIT`. Es el único script necesario si ya utilizas las pestañas de diurnas, nocturnas y faltas con la migración 005. Conserva la carpeta `database/modulos` junto al script. La migración incluye las tablas, restricciones, índices, permisos técnicos de `sepriva_app` y los siete códigos de acceso para una base inicializada. No asigna permisos a roles.

```bash
psql -X -v ON_ERROR_STOP=1 -v aplicacion=sepriva_app -f database/006_whatsapp.sql
```

3. Valida antes de iniciar la API. `diff` debe terminar sin diferencias. Espera seis tablas `wa_`, siete códigos si ya había cuentas, lectura y actualización de estado permitidas y borrado denegado.

```bash
conteos_sepriva > "$carpeta/despues.txt" && diff -u "$carpeta/antes.txt" "$carpeta/despues.txt"
psql -X -v ON_ERROR_STOP=1 <<'SQL'
SELECT estado,count(*) FROM sepriva.v_asistencias GROUP BY estado;
SELECT tablename FROM pg_tables WHERE schemaname='sepriva' AND left(tablename,3)='wa_' ORDER BY 1;
SELECT codigo FROM sepriva.permisos WHERE codigo LIKE 'whatsapp.%' OR codigo='asistencias.pdf' ORDER BY 1;
SELECT has_table_privilege('sepriva_app','sepriva.wa_mensajes','SELECT') AS lectura,
       has_column_privilege('sepriva_app','sepriva.wa_mensajes','estado','UPDATE') AS estado,
       has_table_privilege('sepriva_app','sepriva.wa_mensajes','DELETE') AS borrar;
SQL
```

### Recuperar ante errores

Cada script usa su propia transacción. Si falla antes del `COMMIT`, `psql` cierra la conexión y revierte ese script. Conserva el último paso confirmado. Corrige el error de conexión, permisos o bloqueo y repite el paso fallido. Si tienes dudas sobre el resultado, conserva la base actual, deja detenida la API y comprueba los datos en una base separada. En la misma terminal, con los roles originales disponibles, usa un nombre nuevo y único.

```bash
recuperada="sepriva_revision_$(date +%Y%m%d_%H%M%S)"
createdb -E UTF8 "$recuperada" &&
pg_restore --exit-on-error --single-transaction -d "$recuperada" "$carpeta/sepriva.dump" &&
PGDATABASE="$recuperada" conteos_sepriva > "$carpeta/restaurado.txt" &&
diff -u "$carpeta/antes.txt" "$carpeta/restaurado.txt"
```

Valida los archivos privados y los registros antes de cambiar la conexión. Utiliza la versión de la API correspondiente a esa copia o aplica allí las migraciones pendientes. Conserva la base original mientras se investigan las diferencias. No sobrescribas la base de trabajo ni restaures una copia antigua sobre movimientos nuevos.

### Compilar y ejecutar en Git Bash

Usa la terminal de la API con `ConnectionStrings__Sepriva` y `Archivos__Directorio` ya configuradas. Si necesitas reconstruir las variables, sigue el bloque de PowerShell de la [sección 3 del README](../README.md#3-configuración-local) y el arranque de la sección 3 de esta guía. No pegues las contraseñas en el historial de la terminal.

```bash
cd /c/proyecto/app-sepriva/backend
export ASPNETCORE_ENVIRONMENT=Development
export ASPNETCORE_URLS=http://127.0.0.1:5138
dotnet restore --locked-mode && dotnet build -c Release --no-restore && dotnet run --project src/Sepriva.Api -c Release --no-build --no-launch-profile
```

En otra terminal Git Bash, utiliza Node 24.15 o posterior de la rama 24 y npm 11.

```bash
cd /c/proyecto/app-sepriva/frontend
npm ci && npm run check && npm run build && npm start
```

Inicia sesión en [Sepriva](http://127.0.0.1:4200/acceso). La [guía de WhatsApp y documentos](whatsapp.md) explica cómo habilitar los permisos y configurar Meta. El sistema permite utilizar las demás funciones sin credenciales de WhatsApp.

Para los PDF en Windows, la API usa Arial regular y negrita de la carpeta de fuentes del sistema. En Debian o Ubuntu instala `fonts-dejavu-core` e incluye DejaVu Sans y su variante en negrita en `/usr/share/fonts/truetype/dejavu/`.

Las [pruebas de integración y navegador](pruebas.md) requieren bases separadas, vacías y con sufijo `_pruebas`. Nunca las apuntes a la base de trabajo.

## 2. Elegir la fuente de códigos postales (opcional, PowerShell)

El formulario consulta el endpoint autenticado `GET /api/codigos-postales/{codigo}` con permisos de alta o edición. Solo acepta cinco dígitos. Hay dos modos de operación.

- **Catálogo local de SEPOMEX**, verificado en la nube. La API de Sepriva indexa una copia privada del catálogo al hacer la primera consulta. No hay solicitudes a terceros por empleado, credenciales ni cuota por consulta. Los datos son una versión fija. Para actualizarlos, verifica el origen y la suma del archivo nuevo y reinicia la API.
- **Postali por HTTPS**, si no defines `CodigosPostales__Archivo`. Se envía únicamente el código postal al proveedor, sin nombre, teléfono, calle, otros datos del expediente ni cookies de la sesión. La API conserva las respuestas satisfactorias en memoria hasta 24 horas y espera hasta cuatro segundos. Si el proveedor no responde o limita las peticiones, puedes escribir los datos manualmente.

Para usar el modo local en Windows, ejecuta este bloque una vez en la terminal de la API. Guarda el catálogo fuera del repositorio y verifica la suma antes de activarlo. El archivo pesa unos 42 MB.

```powershell
$carpeta = Join-Path $env:LOCALAPPDATA 'Sepriva\Catalogos'
New-Item -ItemType Directory -Force -Path $carpeta | Out-Null
$archivo = Join-Path $carpeta 'sepomex-catalogmx-0.10.0.json'
if (-not (Test-Path -LiteralPath $archivo)) {
    Invoke-WebRequest -Uri 'https://cdn.jsdelivr.net/npm/catalogmx@0.10.0/dist/shared-data/sepomex/codigos_postales_completo.json' -OutFile $archivo
}
$esperado = '20c49797fdc98b2011f26ab02fd2fab87f35ad3f00a98d7716be2aeb5771077c'
if ((Get-FileHash -LiteralPath $archivo -Algorithm SHA256).Hash -ne $esperado) {
    throw 'El catálogo no coincide con el archivo verificado.'
}
$env:CodigosPostales__Archivo = $archivo
```

En cada terminal nueva que use el catálogo local, recupera la ruta antes de iniciar el backend.

```powershell
$env:CodigosPostales__Archivo = Join-Path $env:LOCALAPPDATA 'Sepriva\Catalogos\sepomex-catalogmx-0.10.0.json'
```

### Fuentes, disponibilidad y condiciones

| Opción | Verificación y límites |
| --- | --- |
| [CatalogMX 0.10.0](https://www.npmjs.com/package/catalogmx/v/0.10.0) | La descarga de jsDelivr devolvió HTTP 200 y coincidió con el JSON del paquete publicado en npm. Contiene 157.252 asentamientos y 31.928 códigos en 32 estados. El acceso local evita depender de la disponibilidad del proveedor durante el alta. |
| [Postali](https://postali.app/api/docs) | El [cliente oficial 0.1.0](https://www.npmjs.com/package/postali/v/0.1.0) documenta SEPOMEX para México, acceso gratuito sin clave ni registro, sin cuota mensual y respuesta 429 por límite de IP. El proxy de la nube rechazó el acceso directo con 403. Se probó el contrato con respuestas simuladas. Quedan por confirmar en la red de destino la disponibilidad en vivo, las condiciones de uso empresarial y el límite por minuto, que el cliente no especifica. |
| [OsoPostal](https://www.npmjs.com/package/@osopostal/js) | Su cliente requiere una integración y clave asociada a los dominios permitidos. Se descartó para evitar pedir credenciales. |
| [Webrek](https://www.npmjs.com/package/@webrek/mx-cp) | Funciona sin clave y sin consultas remotas por empleado. Se descartó por la antigüedad del catálogo declarado, de abril de 2016. |

El [catálogo de Correos de México](https://www.correosdemexico.gob.mx/SSLServicios/ConsultaCP/CodigoPostal_Exportar.aspx) es gratuito para uso particular. Su aviso prohíbe comercializarlo y distribuirlo a terceros. Las licencias del software no sustituyen esas condiciones. Mantén la copia privada y confirma el uso autorizado para la organización antes de producción. Este repositorio no distribuye el catálogo.

## 3. Inicio alternativo en PowerShell y comprobaciones

En la primera terminal, conserva la conexión de la base ya instalada y la ruta privada de imágenes. Puedes recuperar las variables con la sección 3 del [README](../README.md#3-configuración-local). Si ya iniciaste el sistema en Git Bash, omite este arranque. Desde `backend`, con el SDK .NET 10, ejecuta lo siguiente.

```powershell
dotnet restore --locked-mode
dotnet build -c Release --no-restore
dotnet run --project .\src\Sepriva.Api --no-launch-profile -c Release --no-build
```

En una segunda terminal, desde la raíz del clon, inicia la interfaz.

```powershell
Set-Location .\frontend
npm ci
npm start
```

Abre la ruta `/acceso` del servidor Angular del puerto 4200. Usa tu cuenta existente. Puedes verificar el total de activos en **Inicio** y consultar un expediente anterior sin modificarlo.

- En **Registrar empleado**, la fotografía es opcional y requiere `expedientes.editar`. Se sube al endpoint privado después del alta. Si falla el envío, el empleado queda registrado y se puede reintentar desde su expediente.
- En el alta o en **Editar expediente**, pulsa **Siguiente**. Prueba `81220` para ver las colonias de Los Mochis o usa **Consultar colonias** si el código ya estaba capturado. Puedes cancelar antes de guardar. Si el catálogo no responde, la captura queda disponible manualmente.
- El domicilio sigue en la columna de texto existente. Si no lo modificas se conserva íntegro. Las direcciones en texto libre que no se puedan separar se muestran completas y requieren confirmación para sustituirlas. Las capturas nuevas admiten hasta 500 caracteres una vez combinados.
- Con permiso de consulta del expediente, **Descargar PDF** genera un archivo tamaño carta en memoria. Verifica el nombre y el logotipo en la configuración de empresa. Si no hay logotipo se utiliza el emblema de Sepriva. Guarda las descargas únicamente en ubicaciones privadas autorizadas.
- En **Configuración → Supervisores**, pulsa **Agregar supervisor** y busca al empleado activo por número o nombre. En **Servicios**, registra cada clave y nombre una sola vez. **Registrar temporal** conserva la opción de un servicio temporal.
- En **Registrar asistencia**, verifica fecha, supervisor y clasificación. Pulsa **Agregar servicio** y selecciona por clave o nombre. Con permiso de servicios también puedes darlo de alta en la misma lista. En su sección usa **Agregar asistencia** o **Registrar falta** y selecciona al empleado. Espera la confirmación y repite para cada persona o servicio.
- En **Diurnas**, **Nocturnas** o **Faltas**, consulta la fecha deseada. **Continuar lista** recupera todos los servicios guardados de ese encabezado. Para corregir, selecciona **Corregir**, revisa el estado y elige el motivo. El expediente permite **Consultar historial de faltas** con los permisos correspondientes.
- El expediente y el reporte calculan la antigüedad al consultar. Se usa el periodo más reciente hasta la baja o el día civil de Mazatlán. Cada aniversario mensual se ajusta al último día del mes si falta el día original. Antes de cumplir un mes se muestran quincenas de 15 días, semanas y días. A partir de un mes se muestran años, meses y días sobrantes.
