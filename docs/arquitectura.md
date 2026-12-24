# Plan técnico y decisiones de implementación

## Secuencia de trabajo

| Fase | Trabajo y criterio de verificación |
| --- | --- |
| 1. Análisis | Contrastar documentos, campos permitidos, requisitos y decisiones pendientes. |
| 2. Base y modelos | Instalar cada alternativa en una base temporal independiente, comparar DDL, ejecutar las pruebas del ZIP y comprobar tipos en C#. |
| 3. Estructura | Conservar el esquema y separar dominio, aplicación, infraestructura y API. |
| 4. Backend | Casos de uso transaccionales, seguridad, auditoría, proyecciones y contrato OpenAPI. |
| 5. Frontend | Angular por funcionalidad, estilos globales y rutas diferidas. |
| 6. Integración | Angular y ASP.NET Core conectados a una base con permisos de ejecución restringidos. |
| 7. Pruebas | SQL, xUnit, compilación, validación de plantillas, Vitest, Chromium y revisión de dependencias. |
| 8. Operación | Guías de instalación, configuración, pruebas, protección de datos y recuperación. |
| 9. AWS | Diseño propuesto y adaptador de respaldos. La provisión y validación remota quedan pendientes de autorización. |

## Responsabilidades

| Ubicación | Responsabilidad |
| --- | --- |
| `backend/src/Sepriva.Domain` | Modelos de personal y comunicación, proyecciones, enumeraciones, reglas laborales y transiciones de entrega. |
| `backend/src/Sepriva.Application` | Casos de uso, DTO, validaciones, consultas LINQ, operaciones autorizables e interfaces de persistencia, imágenes y respaldos. |
| `backend/src/Sepriva.Infrastructure` | DbContext, mapeos de las tablas y vistas, transacciones, almacenamiento privado, protección de contraseñas, documentos, clientes de Meta y adaptador de AWS. |
| `backend/src/Sepriva.Api` | Controladores por módulo, cookies, permisos, protección CSRF, rate limiting, composición y tratamiento de errores. |
| `backend/tests` | Proyectos separados para reglas unitarias e integración con PostgreSQL real. |
| `frontend/src/app` | Núcleo HTTP y sesión, estructura de navegación, componentes compartidos y páginas con carga diferida. |
| `database` | Instalador original, scripts de esquema, permisos técnicos y pruebas SQL. |

La aplicación es un monolito modular. Domain no depende del proveedor de datos. Application depende de Domain. Infrastructure implementa las interfaces de Application. La API compone los servicios. El adaptador `IStore` materializa expresiones traducibles por EF y restringe la eliminación al vínculo rol-permiso. No hay un segundo repositorio que replique todas las funciones de EF.

## PostgreSQL

El instalador modular prepara 18 tablas y 2 vistas. Las seis tablas de comunicación y sus permisos técnicos están en `database/modulos`. La instalación nueva y la migración 006 incluyen los mismos módulos. El despliegue en una base existente se describe en la [guía de actualización](actualizacion.md).

La única estrategia de evolución son scripts SQL numerados revisados y ejecutados en orden por la cuenta de instalación. La API no llama a `EnsureCreated` o `Migrate`. No hay tablas para migraciones EF, reportes, sesiones ni respaldos. `database/permisos_runtime.sql` solo otorga privilegios sobre objetos existentes. Mantener el historial de versiones de despliegue fuera del esquema. Una modificación de diseño requiere revisión antes de añadir otra versión.

Los mapeos declaran esquema y nombres explícitos, identidad BIGINT, identificador fijo de empresa, clave compuesta de roles, columnas automáticas y JSONB. Los enums se convierten a los textos minúsculos de los CHECK. Los días civiles se representan con DateOnly. Los instantes se persisten en UTC. Las vistas son de solo lectura. Las restricciones, índices, referencias y triggers siguen siendo responsabilidad del SQL original.

## Reglas y límites

- El alta, la baja, el reingreso, los cambios en catálogos y las asistencias se confirman con su evento en una transacción serializable. Un conflicto concurrente devuelve 409 y requiere volver a consultar antes de repetir la acción.
- El número de empleado es texto inmutable en la API. Hay una sola identidad por expediente. La vista calcula los días desde el inicio del último periodo hasta hoy o su fecha de baja. La aplicación convierte esa duración en años, meses y días mediante aniversarios de calendario. Antes del primer mes se usan quincenas de 15 días, semanas y días. El día del ingreso produce cero días transcurridos. El resultado no es un cálculo jurídico.
- En el alta y la edición, la API valida el código postal y consulta el catálogo a través de `ICatalogoPostal`. Los adaptadores de infraestructura permiten usar un archivo privado de SEPOMEX o Postali por HTTPS. El componente de domicilio reconoce la dirección formateada previamente. Se conserva la columna de texto existente. Si el formato habitual pierde información, se guarda una línea etiquetada por campo. Un domicilio nulo en la edición conserva el valor anterior. La [guía de actualización](actualizacion.md) detalla la configuración y los límites de uso.
- Se conserva la convención de los adjuntos de no programar altas ni bajas futuras. La vista determina el estado a partir del último periodo abierto. El día de baja todavía admite asistencia histórica. El siguiente periodo debe comenzar después del cierre.
- La lista se identifica por fecha, supervisor y clasificación. Cada fila en `asistencias` corresponde a esa cabecera, un periodo y un servicio. El estado puede ser `asistencia` o `falta`. La clave única excluye el estado para impedir dos resultados para la misma persona en ese contexto. La exclusión de periodos solapados garantiza un único periodo para la fecha.
- La captura en `/asistencias/registrar` solo guarda selecciones explícitas. Una sección sin empleados se mantiene en pantalla hasta el primer registro. `GET /api/asistencias/lista` recupera todas las filas del encabezado, incluso de servicios que se hayan desactivado después. Para añadir filas se requiere un supervisor y un servicio habilitados, además del periodo válido.
- La consulta paginada en `/asistencias` separa las clasificaciones y filtra las faltas mediante `estado=falta`. Cada pestaña conserva sus filtros en memoria durante la sesión. La API usa asistencia por defecto para los clientes anteriores y los reportes. El contador de Inicio suma asistencias por servicio y excluye las faltas. `GET /api/asistencias/faltas/empleado/{id}` reúne todos los periodos del expediente.
- Un cambio auditado conserva la referencia anterior y la nueva. Cuando cambia la fecha se usa otro encabezado y se preserva el original. Las opciones de motivo son categorías fijas para evitar texto sensible en auditoría.
- Un supervisor referencia a un empleado. El usuario que captura es independiente del supervisor. El esquema no vincula automáticamente una cuenta a un expediente. No puede garantizarse que una cuenta solo capture para sí misma sin una decisión adicional. No se ha creado esa asociación.
- El contacto de emergencia usa el campo de 20 caracteres existente, tratado como teléfono. No existe una columna separada para el nombre del contacto. Los documentos adjuntos de identidad quedan fuera del alcance.
- El sistema conserva la zona America/Mazatlan y admite un empleado en servicios distintos para la misma clasificación, tal como permite el original. Otro supervisor puede generar otra cabecera. Estos comportamientos y la fecha de baja inclusiva siguen pendientes de ratificación. Una unicidad transversal distinta requiere autorización y pruebas de concurrencia.
- La regla de no iniciar un reingreso ordinario sin baja se valida en Application y Domain. El SQL permite datos históricos incompletos de importación. PostgreSQL protege las fechas y el no solapamiento, sin exigir una baja previa a ese primer reingreso histórico. Tampoco bloquea por sí solo servicios desactivados o fechas futuras. No se añadieron triggers sin aprobación. Mantener los accesos de escritura restringidos a la API.

## Expedientes imprimibles

`DescargaExpediente` reutiliza la consulta autorizada, la fecha civil, la lectura de imágenes privadas y el historial existente. El adaptador `ExpedientePdf` compone el documento en memoria con texto seleccionable, separación de secciones y repetición del encabezado al continuar una tabla. El archivo `Documentos/emblema.png` reproduce el SVG de `frontend/src/assets/emblema.svg` a 220 píxeles de ancho y se incrusta en el ensamblado. El logotipo configurado por la empresa tiene prioridad.

La clase compartida `HojaCarta` prepara el encabezado institucional, fuentes, tamaño, logotipo y paginación. `DescargaListas` usa el filtro de la consulta de asistencias sin la paginación de pantalla. `ListasPdf` agrupa por servicio y repite encabezados en cada página.

## Comunicación

La API autentica cada consulta, envío y descarga. Solo el webhook recibe llamadas de Meta sin sesión. El reto usa el token de verificación y las entradas requieren una firma válida. `EventoMeta` traduce los eventos de la cuenta y el número configurados. `Recepcion` confirma el lote después de persistir mensajes, archivos pendientes, destinatarios, estados y auditoría. La unicidad de los identificadores y las transacciones locales reintentables cubren recepciones concurrentes.

`Envios` reserva la solicitud en una transacción antes de contactar a Meta. La confirmación usa otra transacción, que incorpora los eventos ya recibidos. El cliente `MetaCloud` realiza solo las llamadas solicitadas y no reenvía publicaciones inciertas. `TrabajadorMedios` reserva un elemento de la cola, libera la transacción antes de descargarlo y guarda el contenido privado mediante `IArchivosWa`. Una reserva abandonada caduca en cinco minutos.

`CentroWa` y el cliente oficial de SignalR comunican cambios de información mediante WebSockets. Angular vuelve a consultar la API al reconectar. El histórico de entrega de Meta se separa de las lecturas de mensajes y avisos de cada usuario. Ver [configuración y límites](whatsapp.md).

## Versiones y dependencias

| Componente | Selección y motivo |
| --- | --- |
| .NET y ASP.NET Core 10 LTS | SDK de verificación 10.0.405 y runtime 10.0.16. La rama 10 ofrece soporte de largo plazo. |
| Entity Framework Core y Relational 10.0.16, Npgsql EF 10.0.4 | Consultas parametrizadas, transacciones y tipos del esquema PostgreSQL. Mismo nivel mayor del ORM y el proveedor. |
| PostgreSQL 17.12 | Rama mantenida, probada con `btree_gist` 1.7 para la exclusión de periodos. |
| `@microsoft/signalr` 10.0.11 | Cliente oficial para la conexión autenticada con ASP.NET Core SignalR. |
| Microsoft.AspNetCore.OpenApi | Contrato JSON nativo del API. Cookies, antiforgery, PasswordHasher, límites de peticiones y memoria caché usan la plataforma ASP.NET Core. |
| AWSSDK.StepFunctions y AWSSDK.S3 | Clientes oficiales para solicitar, verificar y descargar respaldos sin claves incrustadas. |
| [PDFsharp 6.2.4](https://www.nuget.org/packages/PDFsharp/6.2.4) | Biblioteca de empira, edición multiplataforma con destino nativo `net10.0` y licencia MIT para esta versión. No inicia un navegador ni requiere un servicio externo. Revisar cambios de licencia, mantenimiento y compatibilidad antes de actualizar. |
| System.Security.Cryptography.Pkcs 10.0.16 | Se fija la dependencia de PDFsharp para evitar la versión 8.0.1 afectada por GHSA-846f-f764-76mx y GHSA-2fmv-rv2c-59x7. |
| Angular 22.3.4, CLI y builder 22.3.2 | Componentes, formularios, enrutamiento y compilación. Sin biblioteca visual externa. |
| TypeScript 6.0.3, Node 24.22.3, npm 11.19.1 | Combinación utilizada en la compilación. RxJS gestiona HTTP y tslib aporta las utilidades del compilador. |
| xUnit, su adaptador, Microsoft.NET.Test.Sdk y Microsoft.AspNetCore.Mvc.Testing | Pruebas de dominio y servidor ASP.NET Core real en memoria enlazado a PostgreSQL. |
| Vitest, jsdom, Playwright y tipos de Node | Pruebas Angular y automatización del navegador. Solo desarrollo. |

Las versiones exactas están en los archivos de bloqueo. Mantener las actualizaciones de seguridad dentro de ramas compatibles y repetir las pruebas al cambiar paquetes.

## Referencias técnicas

[Soporte de .NET](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core) · [EF Core 10](https://learn.microsoft.com/ef/core/what-is-new/ef-core-10.0/whatsnew) · [Npgsql 10](https://www.npgsql.org/efcore/release-notes/10.0.html) · [Compatibilidad Angular](https://angular.dev/reference/versions) · [Versiones de PostgreSQL](https://www.postgresql.org/support/versioning/)
