# Accesos y seguridad

## Matriz para revisión de Sepriva

**Pendiente de autorización.** Esta propuesta no se carga desde el SQL, los controladores ni un script de inicio. La administración de usuarios y el catálogo de 20 operaciones funcionan de forma independiente. Un rol nuevo empieza sin permisos seleccionados. La cuenta inicial recibe únicamente los códigos que el operador indique expresamente. El rol integral de las pruebas solo se usa con datos ficticios.

| Operación | Administración | Personal | Captura |
| --- | :---: | :---: | :---: |
| Resumen con movimientos nominales | — | Sí | — |
| Listar empleados y consultar expedientes | — | Sí | — |
| Editar expedientes y fotografías | — | Sí | — |
| Registrar altas, bajas y reingresos | — | Sí | — |
| Consultar asistencias | — | Sí | Sí |
| Registrar al seleccionar al empleado | — | — | Sí |
| Corregir asistencias con motivo y auditoría | — | Sí | — |
| Consultar reportes nominales | — | Sí | — |
| Crear usuarios, cambiar roles y activar o desactivar cuentas | Sí | — | — |
| Administrar roles y permisos | Sí | — | — |
| Configurar empresa, servicios y supervisores | Sí | — | — |
| Ver auditoría | Sí | — | — |
| Solicitar, consultar y descargar respaldos | Sí | — | — |
| Mi cuenta y cierre de sesión | Sí | Sí | Sí |

El guion representa acceso denegado. La búsqueda para capturar incluye número, ID y nombre de empleados con periodo vigente para la fecha, sin acceso al expediente. La consulta de asistencias permite consultar otras cabeceras. El sistema no conoce el vínculo entre una cuenta y un supervisor. Si se desea limitar consultas por supervisor, hay que acordar ese vínculo antes de modificar el diseño.

La descarga de un respaldo implica acceso a la totalidad de la base, incluso a hashes e identificadores. Conviene valorar si esa operación debe separarse de la administración ordinaria. Quien pueda gestionar roles y usuarios tiene capacidad indirecta de delegar nuevos privilegios. Autorizar ambos permisos solo a responsables de confianza. No hay rol automático por ser supervisor.

## Operaciones disponibles

| Módulo | Códigos |
| --- | --- |
| Inicio | `inicio.consultar` |
| Personal | `empleados.listar`, `expedientes.consultar`, `expedientes.editar`, `empleados.alta`, `empleados.baja`, `empleados.reingreso` |
| Asistencias | `asistencias.consultar`, `asistencias.registrar`, `asistencias.corregir`, `asistencias.pdf` |
| WhatsApp | `whatsapp.consultar`, `whatsapp.enviar`, `whatsapp.documentos`, `whatsapp.archivos`, `whatsapp.notificaciones`, `whatsapp.configurar` |
| Reportes | `reportes.consultar` |
| Seguridad | `usuarios.gestionar`, `roles.gestionar`, `auditoria.consultar` |
| Configuración | `empresa.gestionar`, `servicios.gestionar`, `supervisores.gestionar` |
| Respaldos | `respaldos.consultar`, `respaldos.generar`, `respaldos.descargar` |

Para recuperar una lista se requiere `asistencias.consultar`. La captura con solo `asistencias.registrar` permite guardar selecciones, y el resumen se limita a lo confirmado en esa pantalla. El historial en el expediente exige tanto `expedientes.consultar` como `asistencias.consultar`. El permiso `reportes.consultar` por sí solo permite consultar presencias y excluye las faltas. La API audita las altas como `asistencia.registrar` o `falta.registrar` y los cambios como `asistencia.corregir`, con referencias, estado anterior, estado nuevo y motivo predefinido.

Para usar la edición y los movimientos desde la interfaz, incluye listado y consulta del expediente. Las correcciones necesitan consulta de asistencias y las descargas de respaldos requieren consultar el historial para seleccionar el archivo. La cuenta sin acceso al resumen inicia en Mi cuenta. Una sesión autenticada puede cambiar sus propios datos y contraseña. Las pantallas y la API comprueban las operaciones por separado.

Los [permisos de comunicación y PDF](whatsapp.md) son de asignación explícita. La lectura de conversaciones no basta para descargar archivos, enviar contenido o consultar avisos. Los permisos se comprueban en la API además de la interfaz.

## Controles implementados

- Solo el POST del webhook tiene excepción explícita de CSRF y exige HMAC-SHA256 con el secreto de la aplicación. El GET del reto verifica el token. En ambas rutas, la integración incompleta devuelve 503.
- La auditoría de comunicación conserva identificadores de operación, estado, usuario cuando procede y fecha. Excluye texto de mensajes, archivos, credenciales y teléfonos. Las lecturas de chat y campana se guardan por usuario.

- Contraseñas mediante PasswordHasher de ASP.NET Core con 220 000 iteraciones configuradas. Longitud de 12 a 128 caracteres, sin contraseñas predeterminadas. Se limita el ritmo de acceso y de cambios de contraseña por dirección de origen.
- Sesión de cuatro horas sin renovación automática. Cookie HttpOnly y SameSite Strict, marcada Secure en producción. El servidor conserva los tickets en memoria y elimina el ticket al salir. Se verifica en la base que la cuenta siga activa, su versión coincida y los permisos del rol sigan vigentes.
- GET `/api/sesion/csrf` emite la cookie legible de solicitud. Angular envía el encabezado `X-XSRF-TOKEN` para operaciones de escritura del mismo origen. La API verifica el token incluso al iniciar sesión. Se vuelve a emitir después de la autenticación.
- `GET /api/empleados/{id}/pdf` requiere `expedientes.consultar`. El servidor procesa el expediente y las imágenes en memoria. La respuesta usa `no-store` y descarga adjunta. La generación registra `expediente.descargar` con el identificador del empleado. No se registra el contenido. El acceso a la foto privada también se audita.
- Ante un error de servidor de PostgreSQL, el middleware registra SQLSTATE y el identificador de solicitud. Un código `28P01` indica que el servidor rechazó la contraseña del rol. Comprueba el rol y su secreto en el entorno de la API sin imprimirlos. Las violaciones de integridad siguen traduciéndose a sus respuestas 409 o 422.
- La cuenta no puede cambiar su propio rol, deshabilitarse ni editar los permisos de su propio rol. Los cambios de correo, usuario o contraseña requieren un nuevo inicio de sesión. Los errores de autenticación no confirman si el usuario existe.
- Las entidades no se devuelven directamente. La auditoría conserva identificadores técnicos, acción, fecha y referencias de corrección. Los cambios de datos personales se registran sin conservar los valores de los campos. Se prohíbe editar, eliminar y truncar la auditoría en el SQL original.
- No habilitar trazas con contenido de peticiones, respuestas, parámetros, cabeceras, cookies ni cadenas de conexión. En el proxy, omitir también las cadenas de consulta que pueden contener nombres. No incorporar copias de imágenes, documentos, volcados o datos de producción a los ambientes de desarrollo y pruebas.
- Las imágenes se vuelven a codificar en el navegador. La API admite PNG con firma, cabecera, dimensiones y final comprobados, de hasta 1 MiB y 1600 × 1600. Los archivos viven en un directorio privado con nombres aleatorios y se entregan por un endpoint autorizado. La validación de estructura básica no equivale a decodificación completa ni a análisis antimalware. Evaluar una validación adicional en el servidor para producción.
- El sistema conserva las imágenes previas en almacenamiento privado cuando se reemplazan. Un fallo entre la escritura del archivo y el commit también puede dejar un archivo huérfano. Definir la retención y la conciliación de archivos con la base antes de operar con expedientes reales.

## Pendientes antes de producción

Aprobar la matriz y las reglas, retirar accesos técnicos innecesarios, asegurar claves de Data Protection y secretos, probar restauraciones, restringir orígenes y hosts, validar copias privadas y revisar la exposición de registros. El mínimo privilegio de PostgreSQL se aplica al proceso de la API. Las funciones de negocio de los usuarios se controlan en la API.

Documentación de referencia de Microsoft sobre [cookies](https://learn.microsoft.com/aspnet/core/security/authentication/cookie?view=aspnetcore-10.0), [protección antifalsificación](https://learn.microsoft.com/aspnet/core/security/anti-request-forgery?view=aspnetcore-10.0) y [Data Protection](https://learn.microsoft.com/aspnet/core/security/data-protection/configuration/overview?view=aspnetcore-10.0).
