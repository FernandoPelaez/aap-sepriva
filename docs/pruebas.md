# Pruebas y verificación

Las pruebas deben usar bases separadas y una cuenta ficticia. Los comandos siguientes se ejecutan desde `C:\proyecto\app-sepriva` en PowerShell 7.1 o posterior, después de instalar dependencias y compilar como indica el README. En cada terminal de prueba apunta a la instancia local de desarrollo. Evita heredar secretos o configuración de AWS.

## 1. Pruebas SQL y API

El rol `sepriva_app` debe existir previamente. Elige una base **nueva**, con nombre terminado en `_pruebas`. El sufijo se comprueba también desde el proyecto de integración. La prueba no elimina la base ni borra datos anteriores.

```powershell
$env:PGHOST = '127.0.0.1'
$env:PGPORT = '5432'
$base = 'sepriva_' + (Get-Date -Format 'yyyyMMddHHmmss') + '_pruebas'
createdb -U postgres -E UTF8 $base
psql -X -U postgres -d $base -v ON_ERROR_STOP=1 -f .\database\instalar.sql
psql -X -U postgres -d $base -v ON_ERROR_STOP=1 -f .\database\tests\integridad.sql
psql -X -U postgres -d $base -v ON_ERROR_STOP=1 -v aplicacion=sepriva_app -f .\database\permisos_runtime.sql
$cs = [System.Data.Common.DbConnectionStringBuilder]::new()
$cs['Host'] = '127.0.0.1'
$cs['Port'] = 5432
$cs['Database'] = $base
$cs['Username'] = 'sepriva_app'
$cs['Password'] = Read-Host 'Contraseña técnica para las pruebas' -MaskInput
$env:ConnectionStrings__Sepriva = $cs.ConnectionString
$env:ASPNETCORE_ENVIRONMENT = 'Testing'
Set-Location .\backend
dotnet test -c Release --no-build
dotnet package list --vulnerable --include-transitive --no-restore
Set-Location ..\frontend
npm run check
npm run build
npm test
npm audit
Set-Location ..
```

`integridad.sql` termina con ROLLBACK y puede avanzar las secuencias. El proyecto de integración crea su propio usuario con contraseña aleatoria, rol de prueba y registros ficticios. Para repetir una corrida crea otra base. No inicialices una cuenta real en ella.

## 2. Navegador con API y base reales

Crea **otra** base de pruebas con las instrucciones anteriores, sin ejecutar `dotnet test` contra ella. Conserva la cadena de conexión de esa base. Usa tres terminales, todas desde la raíz. La configuración que sigue es exclusiva para pruebas. La cuenta desechable recibe solo los accesos que utiliza el recorrido automatizado.

**Primera terminal**. Genera una contraseña de prueba con tu gestor local e introdúcela de forma oculta en las terminales primera y tercera. El proceso de prueba requiere una cuenta sin relación con empleados reales.

```powershell
if (-not $cs['Database'].EndsWith('_pruebas')) { throw 'Se necesita una base de pruebas' }
$env:ASPNETCORE_ENVIRONMENT = 'Testing'
$env:ASPNETCORE_URLS = 'http://127.0.0.1:5138'
$env:Inicial__Usuario = 'prueba.e2e'
$env:Inicial__Nombre = 'Pruebas de interfaz'
$env:Inicial__Correo = 'pruebas@example.invalid'
$env:Inicial__Rol = 'Pruebas de navegador'
$env:Inicial__Clave = Read-Host 'Contraseña desechable para la prueba' -MaskInput
$env:Inicial__Permisos = 'inicio.consultar,empleados.listar,expedientes.consultar,empleados.alta,empleados.baja,empleados.reingreso,servicios.gestionar,supervisores.gestionar,asistencias.registrar,asistencias.consultar,reportes.consultar,auditoria.consultar'
Set-Location .\backend
dotnet run --project .\src\Sepriva.Api --no-launch-profile -c Release --no-build -- inicializar
Remove-Item Env:Inicial__Clave
dotnet run --project .\src\Sepriva.Api --no-launch-profile -c Release --no-build
```

**Segunda terminal**

```powershell
Set-Location .\frontend
npm start
```

**Tercera terminal**. Confirma que la API local apunta a la base de prueba.

```powershell
Set-Location .\frontend
npx playwright install chromium
$env:E2E_USUARIO = 'prueba.e2e'
$env:E2E_CLAVE = Read-Host 'Contraseña desechable para la prueba' -MaskInput
$env:E2E_BASE_PRUEBAS = 'si'
try {
    npm run test:e2e
} finally {
    Remove-Item Env:E2E_CLAVE, Env:E2E_USUARIO, Env:E2E_BASE_PRUEBAS
}
```

Si ya dispones de un Chromium compatible, indica en `CHROMIUM_PATH` la ruta absoluta al ejecutable en lugar de instalarlo. No se necesita un navegador en el servidor de producción.

## 3. Evidencia en la nube

| Comprobación | Resultado observado |
| --- | --- |
| Archivo SQL consolidado y ZIP | 2 instalaciones separadas en PostgreSQL 17.12 con btree_gist 1.7. DDL equivalente y pruebas originales completadas en ambas. |
| Modelos C# originales | Compilación independiente sin advertencias y cotejo de 93 propiedades con el esquema y sus vistas. |
| Compilación .NET 10 Release | 6 proyectos, analizadores del SDK habilitados, 0 errores y 0 advertencias de compilación. |
| xUnit | 6 casos unitarios y 1 recorrido integral con servidor de pruebas y PostgreSQL. |
| Angular | Comprobación estricta de plantillas y tipos, compilación de producción y 6 pruebas Vitest en 2 archivos. |
| Navegador | 1 recorrido Playwright con Chromium 158, Angular, API Release y PostgreSQL. Se revisaron vistas de escritorio y móvil. |
| Dependencias | npm audit y NuGet con transitivas no informaron vulnerabilidades conocidas en las fuentes consultadas durante la revisión. |
| AWS | Se verificó la respuesta 503 sin configuración. No se solicitó, generó ni descargó un respaldo real. |

La prueba integral comprueba creación, edición, código con ceros, alta fallida con reversión, baja, reingreso, reinicio de antigüedad, historial, supervisor, activación de servicios, asistencia concurrente, corrección, reportes, auditoría, protección CSRF, permisos retirados en una sesión, desactivación de cuenta, cierre y rechazo de la cookie anterior. Se solicitó también el documento OpenAPI.

El navegador cubre acceso, dos altas ficticias, baja, reingreso, servicio temporal, vinculación de supervisor, registro automático por selección, consulta diaria y semanal, auditoría, inicio, menú móvil y salida. La prueba produce datos ficticios en la base dedicada.

## 4. Límites de la verificación

La ejecución se realizó en Linux, sin acceso al equipo Windows del usuario. Se usaron un SDK y PostgreSQL temporales, ejecución de MSBuild en un único nodo y un binario independiente de Chromium por indisponibilidad de la descarga del navegador de Playwright en este entorno. El ejecutor de xUnit notificó que usaría un directorio temporal privado para sus resultados. No se adjuntan binarios, registros, capturas ni directorios generados.

No se ha probado la carga definitiva, la ejecución en Windows, la provisión de AWS, una restauración real, el rendimiento bajo carga sostenida ni una auditoría de seguridad externa. La interacción manual con todos los campos de perfiles, imágenes y administración no está cubierta por el recorrido de navegador. Antes de usar datos reales se deben revisar esos flujos, la retención y la disponibilidad de respaldos.
