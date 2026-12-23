# Actualizar Sepriva Gestión en Windows

La actualización conserva el esquema que utiliza la aplicación. **Si la base ya funciona y se corrigió la Ñ del RFC, no ejecutes ningún SQL de instalación, ni vuelvas a inicializar cuentas.** La corrección `U&'...\00D1...'` en `database/001_esquema.sql` afecta a instalaciones nuevas. Las pruebas de integridad se reservan para bases de pruebas.

## 1. Actualizar y compilar

Detén la API y Angular. Conserva tu configuración privada y el directorio de fotos fuera del proyecto. Si tienes archivos locales en `frontend/src/app/features/configuracion/respaldos/`, guárdalos aparte antes de actualizar. Git ignoraba esa carpeta y ahora el repositorio incluye el componente que requiere Angular.

Desde la carpeta raíz del clon, usa PowerShell 7. Si tienes cambios locales, consérvalos antes de actualizar. Si utilizas una copia descargada como ZIP, descarga la nueva versión en otra carpeta y comienza en el paso de compilación.

```powershell
git status --short --branch
git switch main
$errores = 'backend/src/Sepriva.Api/Configuracion/Errores.cs'
if (git status --porcelain -- $errores) {
    git stash push -m 'Diagnóstico local previo de PostgreSQL' -- $errores
    if ($LASTEXITCODE -ne 0) { throw 'No se pudo guardar la copia de Errores.cs.' }
}
git pull --ff-only origin main
```

El bloque guarda en Git cualquier ajuste local de `Errores.cs` antes de actualizar. La versión publicada ya incluye el registro seguro de SQLSTATE y el identificador de solicitud para errores de servidor. Si tenías otros ajustes propios en ese archivo, revisa las diferencias con `git stash list` y `git stash show -p 'stash@{0}'` antes de recuperarlos.

Compila con el SDK .NET 10, Node 24.15 o posterior de la rama 24 y npm 11. Si algún comando falla, resuelve el error antes de continuar.

```powershell
Set-Location .\backend
dotnet restore --locked-mode
dotnet build -c Release --no-restore
dotnet test .\tests\Sepriva.UnitTests -c Release --no-build
Set-Location ..\frontend
npm ci
npm run check
npm run build
npm test
Set-Location ..
```

Para los PDF en Windows, la API usa Arial regular y negrita de la carpeta de fuentes del sistema. En un servidor Debian o Ubuntu instala `fonts-dejavu-core` e incluye los dos archivos DejaVu Sans de `/usr/share/fonts/truetype/dejavu/` en la imagen de ejecución.

Las [pruebas de integración y navegador](pruebas.md) requieren bases separadas, vacías y con sufijo `_pruebas`. Nunca las apuntes a la base de trabajo.

## 2. Elegir la fuente de códigos postales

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

## 3. Iniciar y comprobar

En la primera terminal, conserva la conexión de la base ya instalada y la ruta privada de imágenes. Puedes recuperar las variables con la sección 3 del [README](../README.md#3-configuración-local). Desde `backend`, ejecuta lo siguiente.

```powershell
dotnet run --project .\src\Sepriva.Api --no-launch-profile -c Release --no-build
```

En una segunda terminal, desde la raíz del clon, inicia la interfaz.

```powershell
Set-Location .\frontend
npm start
```

Abre la ruta `/acceso` del servidor Angular del puerto 4200. Usa tu cuenta existente. Puedes verificar el total de activos en **Inicio** y consultar un expediente anterior sin modificarlo.

- En **Registrar empleado**, la fotografía es opcional y requiere `expedientes.editar`. Se sube al endpoint privado después del alta. Si falla el envío, el empleado queda registrado y se puede reintentar desde su expediente.
- En el alta o en **Editar expediente**, pulsa **Siguiente**. Prueba `81220` para ver las colonias de Los Mochis o usa **Consultar colonias** si el código ya estaba capturado. Puedes cancelar antes de guardar. Si el catálogo no responde, la captura queda disponible manualmente.
- El domicilio sigue en la columna de texto existente. Si no lo modificas se conserva íntegro. Las direcciones en texto libre que no se puedan separar se muestran completas y requieren confirmación para sustituirlas. Las capturas nuevas admiten hasta 500 caracteres una vez combinados.
- Con permiso de consulta del expediente, **Descargar PDF** genera un archivo tamaño carta en memoria. Verifica el nombre y el logotipo en la configuración de empresa. Si no hay logotipo se utiliza el emblema de Sepriva Gestión. Guarda las descargas únicamente en ubicaciones privadas autorizadas.
- Usa **Registrar asistencia** desde **Inicio** o desde el encabezado de **Asistencias**. Seleccionar un resultado con **Agregar empleado** registra automáticamente la asistencia. Los filtros de consulta siguen en **Asistencias**. La clasificación diurna o nocturna pertenece a la lista. La clave de duplicado conserva fecha, supervisor, clasificación, periodo laboral del empleado y servicio.
- El expediente y el reporte calculan la antigüedad al consultar. Se usa el periodo más reciente hasta la baja o el día civil de Mazatlán. Cada aniversario mensual se ajusta al último día del mes si falta el día original. Antes de cumplir un mes se muestran quincenas de 15 días, semanas y días. A partir de un mes se muestran años, meses y días sobrantes.
