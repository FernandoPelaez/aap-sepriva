# Actualizar Sepriva Gestión en Windows

**Si ya utilizas Sepriva, aplica únicamente la migración [005_estado_asistencias.sql](../database/005_estado_asistencias.sql) antes de arrancar la API nueva.** Conserva los empleados, periodos, cuentas y fotografías. No vuelvas a instalar la base ni a inicializar cuentas. Las instalaciones nuevas ya incluyen el cambio.

## 1. Actualizar el proyecto y la base existente

En VS Code, detén la API y Angular con Ctrl+C. Mantén tus variables de conexión y de imágenes. En la terminal Git Bash ejecuta lo siguiente.

```bash
cd /c/proyecto/app-sepriva
git status --short --branch
git remote get-url origin
```

Comprueba que estás en `main` y que el remoto corresponde a `FernandoPelaez/aap-sepriva`. Si hay cambios locales, revísalos antes de continuar. Para obtener la actualización sin crear una fusión, ejecuta desde la raíz del proyecto lo siguiente.

```bash
git pull --ff-only origin main
git log -1 --oneline
```

### Migrar con PostgreSQL 17

Deja PostgreSQL encendido. Usa el propietario del esquema o un administrador y el rol real de la API. Estos comandos suponen la configuración del README con la base `sepriva`, el propietario `postgres` y el rol `sepriva_app`. Si tus nombres o el puerto son distintos, ajústalos antes de ejecutar. Introduce la contraseña de PostgreSQL solo cuando la solicite la terminal.

```bash
export PATH="/c/Program Files/PostgreSQL/17/bin:$PATH"
psql -X -h 127.0.0.1 -p 5432 -U postgres -d sepriva -v ON_ERROR_STOP=1 -v aplicacion=sepriva_app -f database/005_estado_asistencias.sql
```

Espera el mensaje `COMMIT`. Si se produce un error, detente y revisa la conexión y el rol indicados. El script usa una transacción. El único permiso adicional es actualizar la columna `estado`. Las asistencias anteriores quedan clasificadas como `asistencia`. Si repites la migración, las faltas registradas se conservan.

Puedes comprobar el total de empleados activos y de periodos, sin consultar datos personales.

```bash
psql -X -h 127.0.0.1 -p 5432 -U postgres -d sepriva -c "SELECT (SELECT count(*) FROM sepriva.v_estado_laboral WHERE activo) AS activos, (SELECT count(*) FROM sepriva.periodos_laborales) AS periodos" -c "SELECT estado, count(*) FROM sepriva.v_asistencias GROUP BY estado"
```

### Compilar y ejecutar en Git Bash

Desde la terminal donde ya tienes la conexión y el directorio de imágenes configurados, ejecuta lo siguiente. Si necesitas recuperar esas variables, usa el bloque de PowerShell de la [sección 3 del README](../README.md#3-configuración-local) y el arranque de la sección 3 de esta guía.

```bash
cd /c/proyecto/app-sepriva/backend
export ASPNETCORE_ENVIRONMENT=Development
export ASPNETCORE_URLS=http://127.0.0.1:5138
dotnet restore --locked-mode && dotnet build -c Release --no-restore && dotnet run --project src/Sepriva.Api -c Release --no-build --no-launch-profile
```

En otra terminal Git Bash, inicia Angular con Node 24.15 o posterior de la rama 24 y npm 11.

```bash
cd /c/proyecto/app-sepriva/frontend
npm ci && npm start
```

Entra en [Asistencias](http://127.0.0.1:4200/asistencias) con tu cuenta habitual. Si ya utilizas el catálogo postal local, conserva su configuración actual.

Para los PDF en Windows, la API usa Arial regular y negrita de la carpeta de fuentes del sistema. En un servidor Debian o Ubuntu instala `fonts-dejavu-core` e incluye los dos archivos DejaVu Sans de `/usr/share/fonts/truetype/dejavu/` en la imagen de ejecución.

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
- Con permiso de consulta del expediente, **Descargar PDF** genera un archivo tamaño carta en memoria. Verifica el nombre y el logotipo en la configuración de empresa. Si no hay logotipo se utiliza el emblema de Sepriva Gestión. Guarda las descargas únicamente en ubicaciones privadas autorizadas.
- En **Configuración → Supervisores**, pulsa **Agregar supervisor** y busca al empleado activo por número o nombre. En **Servicios**, registra cada clave y nombre una sola vez. **Registrar temporal** conserva la opción de un servicio temporal.
- En **Registrar asistencia**, verifica fecha, supervisor y clasificación. Pulsa **Agregar servicio** y elige el servicio por clave o nombre. En su sección usa **Agregar asistencia** o **Registrar falta** y selecciona al empleado. Espera la confirmación y repite para cada persona o servicio.
- En **Diurnas**, **Nocturnas** o **Faltas**, consulta la fecha deseada. **Continuar lista** recupera todos los servicios guardados de ese encabezado. Para corregir, selecciona **Corregir**, revisa el estado y elige el motivo. El expediente permite **Consultar historial de faltas** con los permisos correspondientes.
- El expediente y el reporte calculan la antigüedad al consultar. Se usa el periodo más reciente hasta la baja o el día civil de Mazatlán. Cada aniversario mensual se ajusta al último día del mes si falta el día original. Antes de cumplir un mes se muestran quincenas de 15 días, semanas y días. A partir de un mes se muestran años, meses y días sobrantes.
