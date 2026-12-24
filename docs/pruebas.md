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
$env:Inicial__Permisos = 'inicio.consultar,empleados.listar,expedientes.consultar,expedientes.editar,empleados.alta,empleados.baja,empleados.reingreso,servicios.gestionar,supervisores.gestionar,asistencias.registrar,asistencias.consultar,reportes.consultar,auditoria.consultar'
$env:Archivos__Directorio = Join-Path $env:LOCALAPPDATA ('Sepriva\Pruebas\' + $cs['Database'])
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

## 3. Evidencia de la actualización en la nube

| Comprobación | Resultado observado |
| --- | --- |
| Instalador SQL | Bases de pruebas nuevas en PostgreSQL 17.12 con btree_gist 1.7. Se comprobó la aceptación de Ñ y el rechazo de caracteres inválidos en el RFC. |
| Compilación .NET 10 Release | 6 proyectos, analizadores del SDK habilitados, 0 errores y 0 advertencias de compilación. |
| xUnit | 22 casos unitarios y 10 de integración, incluido el recorrido con ASP.NET Core y PostgreSQL. El contrato HTTP de Postali se prueba con respuestas simuladas. |
| Angular | Comprobación estricta de plantillas y tipos, compilación de producción y 21 pruebas Vitest en 5 archivos. |
| Navegador | 1 recorrido Playwright con Chromium 156, Angular, API Release y PostgreSQL. Revisión adicional de captura, búsqueda, corrección, diurnas y faltas en diez anchos entre 320 y 1536 píxeles. |
| Dependencias | npm audit y NuGet con transitivas no informaron vulnerabilidades conocidas en las fuentes consultadas durante la revisión. |
| AWS | Se verificó la respuesta 503 sin configuración. No se solicitó, generó ni descargó un respaldo real. |

### Listas de asistencia

- Se instaló el esquema de `b750a0a` en una base aislada con 54 empleados activos ficticios, 54 periodos y 54 asistencias. Después de aplicar `database/005_estado_asistencias.sql` se compararon los empleados, los periodos y los identificadores, relaciones y fechas de registro de las asistencias. Coincidieron íntegramente. La vista devolvió 54 asistencias. Se registró una falta y se corrigió otro estado con el rol de la API. Al repetir la migración se mantuvieron las dos faltas y el rol siguió sin permiso de eliminación.
- `database/tests/integridad.sql` comprueba el valor predeterminado, la restricción de estados y la unicidad independiente del estado. En el recorrido de integración, un envío concurrente de asistencia y falta para la misma clave produce un éxito y un conflicto HTTP 409. Se comprueban el periodo sin empleo entre dos altas, los catálogos inactivos, el historial de ambos periodos, la corrección auditada y la denegación de accesos parciales.
- Vitest simula una respuesta tardía, un doble clic y un fallo de guardado. Comprueba la separación de filtros por sesión, el resumen y los servicios inactivos. Playwright verifica los avisos sin catálogos, la vinculación y reactivación del supervisor, servicios permanente y temporal, búsquedas por número y nombre, faltas de ambas clasificaciones, filtros, reanudación, expediente y exclusión de faltas en Inicio y Reportes.
- En una comprobación adicional con Chromium se recargó la página, se simuló un error 503 al guardar y se recuperó una lista anterior con 30 asistencias y una falta desde la segunda página de resultados. Se verificaron el cambio de estado con motivo, la auditoría y la navegación restringida con un rol de consulta.

### Cobertura general

La prueba integral comprueba creación, edición, código con ceros, alta fallida con reversión, baja, reingreso, reinicio de antigüedad, historial, supervisor, activación de servicios, asistencia concurrente, corrección, reportes, auditoría, protección CSRF, permisos retirados en una sesión, desactivación de cuenta, cierre y rechazo de la cookie anterior. Se solicitó también el documento OpenAPI. El middleware se probó con excepciones de PostgreSQL simuladas para 28P01, 23505 y 23514, verificando el estado HTTP, el cuerpo y los datos de diagnóstico.

El navegador cubre acceso, dos altas ficticias, fotografía sintética, navegación entre pasos, búsqueda, edición, descarga de PDF, baja, reingreso, servicio temporal, supervisor, dos empleados en la misma lista, rechazo de duplicados, clasificación nocturna, consultas diaria y semanal, antigüedad, auditoría, inicio, menú móvil y salida. Se simulan dos respuestas postales en Playwright para probar el selector y la captura manual sin depender de internet. La consulta durante la edición con el código 01030 se verificó por separado con el catálogo local de SEPOMEX. También se comprobó la conservación literal del texto libre, la confirmación para sustituirlo, la selección automática de asistencia, el filtro de servicios y supervisores activos, la corrección con motivo y una sesión con permisos limitados.

Se abrieron cuatro PDF descargados por Chromium con datos ficticios. Se comprobaron las dimensiones de 612 × 792 puntos, el texto seleccionable, acentos y Ñ, la fotografía de prueba, el emblema, la numeración y los márgenes. Los ejemplos de 1, 10 y 29 periodos ocuparon respectivamente 1, 2 y 3 páginas. Se verificó que el expediente no pudiera descargarse sin sesión (401) ni sin permiso (403) y que una generación autorizada produjera un evento de auditoría. La prueba de PDF en .NET vuelve a abrir un documento con texto histórico largo y verifica cada página carta.

### Documentos, WhatsApp y notificaciones

La prueba SQL comprueba además claves externas, estados y duplicados de comunicación. La prueba de flujo en .NET genera los tres PDF, comprueba permisos y usa un transporte HTTP en memoria con la implementación real del cliente de Meta. Verifica el reto, firma incorrecta, webhooks simultáneos, lectura independiente, archivos privados, estados fuera de orden, solicitudes repetidas, consentimiento, errores y resultados sin confirmación. Las pruebas de contenido comprueban mensajes sin visor y tipos de medios.

Playwright prueba la contraseña con teclado, los menús del expediente, el rechazo de una clave duplicada, el alta de un servicio sin perder la lista y la conservación de filtros. `whatsapp.spec.ts` intercepta la API y el WebSocket del navegador para probar el flujo en móvil sin credenciales. Para un recorrido con SignalR y PostgreSQL reales, utiliza únicamente un entorno aislado, envía eventos de prueba firmados al webhook y confirma que, al desconectar el WebSocket y volver a conectarlo, la campana y el historial se ponen al día. Intercepta la salida a Meta en las pruebas. El ensayo oficial requiere el número de prueba, las credenciales, los permisos y el webhook HTTPS descritos en [WhatsApp](whatsapp.md).

## 4. Límites de la verificación

La ejecución se realizó en Linux con el SDK 10.0.405, PostgreSQL aislado y Chromium del sistema. El ejecutor de xUnit usó un directorio temporal privado para sus resultados. El proxy de la nube bloqueó el acceso directo a Postali. No se adjuntan binarios, registros, capturas ni directorios generados.

No se ha probado la carga definitiva, la ejecución en Windows, la provisión de AWS, una restauración de datos operativos, la entrega real de Meta, el rendimiento bajo carga sostenida ni una auditoría de seguridad externa. La interacción manual con todos los campos de perfiles, imágenes y administración no está cubierta por el recorrido de navegador. Antes de usar datos reales se deben revisar esos flujos, la retención y la disponibilidad de respaldos.
