# Sepriva

Sistema web para expedientes, movimientos laborales, servicios, listas de asistencia y comunicación institucional por WhatsApp. La interfaz consulta una API de ASP.NET Core que trabaja con el esquema `sepriva` de PostgreSQL. La empresa queda inicializada con el nombre Sepriva. No hay contraseñas, usuarios, permisos asignados, expedientes ni servicios precargados.

**Estado de la entrega.** Compilación y flujo integrado verificados en la nube con datos ficticios. La importación definitiva, las reglas operativas señaladas en [la revisión](docs/validacion-lista.md), la [matriz propuesta](docs/seguridad.md) y el despliegue requieren confirmación. Los respaldos permanecen sin conexión a AWS.

Si ya utilizas Sepriva, sigue la [actualización en Git Bash](docs/actualizacion.md). **Respalda primero la base y la carpeta privada.** Aplica 005 solo si está pendiente y después [006_whatsapp.sql](database/006_whatsapp.sql). Consulta los [nuevos permisos, documentos y configuración de Meta](docs/whatsapp.md).

## 1. Preparación en Windows

Descomprime el ZIP en `C:\proyecto`. La carpeta que contiene este README debe quedar en `C:\proyecto\app-sepriva`. Usa PowerShell 7.1 o posterior con el SDK .NET 10, Node.js 24.15 o posterior de la rama 24, npm 11, PostgreSQL 17 y las herramientas `psql`, `createdb` y `createuser` en PATH. La instalación necesita la extensión `btree_gist`. No hace falta instalar Angular CLI globalmente.

```powershell
Set-Location C:\proyecto\app-sepriva
dotnet --list-sdks
node --version
npm --version
psql --version
Set-Location .\backend
dotnet restore --locked-mode
dotnet build -c Release --no-restore
Set-Location ..\frontend
npm ci
npm run check
npm run build
Set-Location ..
```

El código está separado en `backend/`, `frontend/`, `database/` y `docs/`. Consulta [arquitectura y dependencias](docs/arquitectura.md) para las versiones, capas y límites de cada módulo.

## 2. PostgreSQL desde la raíz

Ejecuta los siguientes comandos para una instalación **nueva y vacía**, una sola vez. Se asume una instancia local en el puerto 5432 con la cuenta de instalación `postgres`. Sustituye esa cuenta si utilizas otro administrador. El rol técnico será un usuario independiente sin privilegios administrativos. Si ya existe, comprueba sus permisos y omite `createuser`.

```powershell
$env:PGHOST = '127.0.0.1'
$env:PGPORT = '5432'
createuser -U postgres --login --no-superuser --no-createdb --no-createrole --pwprompt sepriva_app
createdb -U postgres -E UTF8 sepriva
psql -X -U postgres -d sepriva -v ON_ERROR_STOP=1 -f .\database\instalar.sql
psql -X -U postgres -d sepriva -v ON_ERROR_STOP=1 -v aplicacion=sepriva_app -f .\database\permisos_runtime.sql
psql -X -U postgres -d sepriva -c "SELECT count(*) FROM pg_tables WHERE schemaname='sepriva'"
```

Verifica que el resultado sea 18. En una base existente usa la [guía de actualización](docs/actualizacion.md). Los permisos de PostgreSQL de `permisos_runtime.sql` son técnicos y no conceden acceso a ninguna pantalla.

## 3. Configuración local

En la primera terminal, desde la raíz del proyecto, construye la conexión en memoria. Repite este bloque cuando abras una terminal nueva. El directorio de fotos debe quedar fuera del proyecto y del servidor de archivos públicos, con acceso exclusivo para la cuenta del proceso.

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:ASPNETCORE_URLS = 'http://127.0.0.1:5138'
$env:Archivos__Directorio = Join-Path $env:LOCALAPPDATA 'Sepriva\Imagenes'
$cs = [System.Data.Common.DbConnectionStringBuilder]::new()
$cs['Host'] = '127.0.0.1'
$cs['Port'] = 5432
$cs['Database'] = 'sepriva'
$cs['Username'] = 'sepriva_app'
$cs['Password'] = Read-Host 'Contraseña del rol PostgreSQL sepriva_app' -MaskInput
$env:ConnectionStrings__Sepriva = $cs.ConnectionString
Set-Location .\backend
```

## 4. Primera cuenta

El comando `permisos` lista las operaciones disponibles. Acuerda primero el nombre del rol y sus permisos. La aplicación no elige una matriz. Para que la primera cuenta pueda crear roles y usuarios, el responsable debe autorizar expresamente `roles.gestionar` y `usuarios.gestionar`. Si se omiten ambos, la cuenta no podrá delegar esos accesos desde la interfaz. El comando de inicialización se rechaza si ya existe cualquier usuario, rol o permiso.

```powershell
dotnet run --project .\src\Sepriva.Api --no-launch-profile -c Release --no-build -- permisos
$env:Inicial__Usuario = Read-Host 'Usuario de 3 a 50 caracteres'
$env:Inicial__Nombre = Read-Host 'Nombre completo'
$env:Inicial__Correo = Read-Host 'Correo electrónico'
$env:Inicial__Rol = Read-Host 'Rol autorizado'
$env:Inicial__Permisos = Read-Host 'Códigos autorizados separados por comas'
$env:Inicial__Clave = Read-Host 'Contraseña de 12 a 128 caracteres' -MaskInput
try {
    dotnet run --project .\src\Sepriva.Api --no-launch-profile -c Release --no-build -- inicializar
} finally {
    Remove-Item Env:Inicial__Clave, Env:Inicial__Usuario, Env:Inicial__Nombre, Env:Inicial__Correo, Env:Inicial__Rol, Env:Inicial__Permisos
}
```

Espera la confirmación de creación. El usuario admite letras sin acentos, números, punto, guion y guion bajo. No guardes la contraseña en un archivo del proyecto. Para la instalación de prueba usa el procedimiento separado de [pruebas](docs/pruebas.md).

## 5. Iniciar la aplicación

En la primera terminal, dentro de `backend`, conserva las variables de la sección 3.

```powershell
dotnet run --project .\src\Sepriva.Api --no-launch-profile -c Release --no-build
```

En una segunda terminal, inicia Angular.

```powershell
Set-Location C:\proyecto\app-sepriva\frontend
npm start
```

Abre [Sepriva](http://127.0.0.1:4200/acceso). Angular envía las solicitudes relativas a `/api` mediante el proxy local. Usa el mismo nombre de host en toda la sesión. El contrato OpenAPI está en [OpenAPI JSON](http://127.0.0.1:5138/openapi/v1.json) con sesión válida en desarrollo o pruebas. En producción se desactiva esa ruta. Para detener ambos procesos usa Ctrl+C en cada terminal y cierra las terminales para liberar las variables.

## 6. Operación inicial

1. En **Usuarios y seguridad**, una cuenta autorizada crea roles, selecciona permisos y asigna cada cuenta a un solo rol. Cada usuario puede editar sus datos en **Mi cuenta**.
2. En **Empleados**, busca por número o nombre antes de registrar un alta. Captura los datos personales y, con permiso de edición, la foto. Pulsa **Siguiente**, completa domicilio y fecha de ingreso, y confirma con **Dar de alta**. Puedes volver con **Anterior** sin perder lo capturado.
3. Abre los tres puntos del empleado o **Acciones** en el expediente. **Editar expediente** permite revisar los datos personales y el domicilio postal. **Descargar PDF** genera el historial en tamaño carta. Para una baja o un reingreso, abre ese mismo expediente. La antigüedad se calcula desde el último periodo.
4. En **Configuración → Supervisores**, elige **Agregar supervisor** y busca al empleado activo por nombre o número. En **Servicios**, registra cada clave y nombre con **Registrar servicio** o **Registrar temporal**. Ambos catálogos permiten desactivar y reactivar sus entradas.
5. Desde **Inicio** o **Asistencias**, pulsa **Registrar asistencia**. Elige fecha, supervisor y clasificación. Con **Agregar servicio** incorpora tantos servicios como necesites. En cada sección elige **Agregar asistencia** o **Registrar falta** y selecciona al empleado. Cada registro se guarda al seleccionarlo y aparece al confirmar el servidor. Una sección vacía se conserva solo en pantalla hasta registrar a la primera persona.
6. Consulta las pestañas **Diurnas**, **Nocturnas** o **Faltas**. **Continuar lista** recupera los registros de la misma fecha, supervisor y clasificación. **Corregir** requiere motivo y deja constancia en auditoría. Desde un expediente puedes consultar las faltas de todos los periodos del trabajador.
7. En el menú de usuario de la barra superior encontrarás **Mi cuenta** y **Cerrar sesión**. En pantallas pequeñas, abre los módulos con el botón de menú junto al logotipo.
8. En **Reportes**, elige el tipo y los filtros. La semana se calcula de lunes a domingo. El intervalo personalizado admite otros cortes.
9. **Documentos** descarga la lista diurna, la nocturna o el reporte de faltas según la consulta. Para compartir, elige **Enviar por WhatsApp**, selecciona una conversación, revisa el PDF y confirma el envío.
10. **WhatsApp** reúne conversaciones del número institucional. La campana muestra los avisos personales desde todos los módulos autorizados.

## 7. Verificación y despliegue

[Pruebas y resultados](docs/pruebas.md) incluye los comandos para SQL, xUnit, Angular y Playwright. [Preparación de AWS](docs/aws.md) describe la operación con una instancia, la gestión de secretos, la protección de imágenes, las copias de RDS y la integración de respaldos descargables. Ningún comando de esta guía crea recursos de AWS.

Si falla `btree_gist`, verifica su disponibilidad y los privilegios de instalación. Si la API devuelve 403, revisa las operaciones del rol. Si cambia la cuenta, vuelve a iniciar sesión. Si aparece un error de respaldo 503, verifica primero si existe una integración AWS autorizada.
