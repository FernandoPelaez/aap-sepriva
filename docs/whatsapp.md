# WhatsApp, avisos y PDF institucionales

## Operación en Sepriva

- En **Empleados**, abre los tres puntos del registro. Desde el expediente utiliza **Acciones**. La baja se ofrece para una persona activa y el reingreso para una inactiva.
- En **Asistencias → Registrar asistencia**, elige fecha, supervisor y clasificación. **Agregar servicio** permite buscar por clave o nombre. Con `servicios.gestionar` aparece también **Registrar nuevo servicio**. La clave es única y el servicio queda activo como permanente, que es el valor predeterminado del catálogo. Para un servicio temporal sigue disponible **Configuración → Servicios → Registrar temporal**. Un servicio nuevo queda en el catálogo aunque aún no tenga personal en la lista.
- En **Diurnas**, **Nocturnas** o **Faltas**, aplica los filtros con **Consultar**. Si hay resultados y tienes permisos, abre **Documentos → Descargar PDF**. La lista cubre todas las páginas del día y turno. En **Faltas**, `Hasta` permite ampliar el periodo de consulta hasta un año. Cada registro representa una marca explícita por persona, servicio y lista. No se calculan ausencias a partir de personas omitidas.
- Para compartir, abre **Enviar por WhatsApp** en el menú del expediente o la consulta. Elige una única conversación existente, comprueba el nombre y número del contacto, pulsa **Revisar PDF** y verifica que el destinatario esté autorizado para recibir esa información. Solo el botón **Enviar** solicita el envío. Los documentos externos se eligen con **Adjuntar PDF**. La selección queda en memoria durante el flujo y se pierde al recargar la página.
- En **WhatsApp**, busca por nombre o número. El historial muestra los mensajes más recientes y permite ir a los anteriores. Los archivos disponibles tienen un menú para abrirlos o descargarlos. La reproducción depende de los formatos del navegador. Se muestran como texto los datos de ubicación, contactos, reacciones y referencias disponibles. Un tipo desconocido conserva su registro con un aviso informativo.
- La campana está junto al perfil. Abrir una notificación marca ese aviso y lleva a la conversación. Abrir el chat directamente no marca las notificaciones. Marcar todos los avisos tampoco modifica las lecturas de conversación. Estos indicadores internos son independientes de los estados de entrega y lectura que Meta informa para los envíos.

## Habilitar los permisos

La [migración 006](../database/006_whatsapp.sql) registra los códigos en una instalación inicializada. En una base nueva el inicializador crea el catálogo completo. Las asignaciones actuales se conservan. En **Usuarios y seguridad → Roles y permisos**, una cuenta con `roles.gestionar` puede habilitar funciones para un rol distinto al propio. Si solo hay una cuenta, crea un rol operativo con los permisos necesarios y asígnalo a otra cuenta autorizada con `usuarios.gestionar`. Para modificar el rol original debe intervenir otra cuenta autorizada de un rol diferente. Cierra y abre la sesión del usuario afectado para actualizar la navegación.

| Permiso nuevo | Función | Requiere además |
| --- | --- | --- |
| `asistencias.pdf` | Descargar listas y faltas | `asistencias.consultar` |
| `whatsapp.consultar` | Abrir conversaciones, historial y conexión SignalR | Sesión activa |
| `whatsapp.enviar` | Responder por texto o plantilla | `whatsapp.consultar` |
| `whatsapp.documentos` | Enviar un PDF | Consulta y envío de WhatsApp |
| `whatsapp.archivos` | Ver o descargar archivos del chat | `whatsapp.consultar` |
| `whatsapp.notificaciones` | Campana y lectura de avisos propios | `whatsapp.consultar` |
| `whatsapp.configurar` | Verificar la conexión y el número en Configuración | Sesión activa |

Para compartir un PDF generado se necesita también el permiso de origen, `expedientes.consultar` o los dos de asistencia. Los permisos del rol de PostgreSQL `sepriva_app` son independientes. Solo el servidor maneja las credenciales de la integración.

## Conectar el número institucional

El módulo utiliza [WhatsApp Cloud API](https://developers.facebook.com/docs/whatsapp/cloud-api/). Sin los datos de conexión, **Configuración → WhatsApp** indica **Sin configurar**. La consulta de estado comprueba el número mediante la cuenta de WhatsApp Business. La suscripción al webhook y la entrega deben verificarse por separado.

1. En Meta for Developers configura la aplicación del negocio con el producto WhatsApp. Asocia la cuenta empresarial de WhatsApp (WABA), registra el número y completa los requisitos de Meta, incluida la verificación que corresponda. Usa primero un número de prueba autorizado.
2. Otorga al usuario del sistema acceso a los activos concretos. Revisa `whatsapp_business_messaging` para mensajes y multimedia, y `whatsapp_business_management` para número, plantillas y suscripción. Usa un token válido, con rotación y acceso mínimo. Obtén la versión vigente de Graph API admitida para la aplicación en el panel de Meta.
3. Configura las variables siguientes en el proceso de la API. Emplea un almacén de secretos o captura privada en la terminal. Evita guardar valores en Angular, Git, archivos compartidos, capturas o registros. Reinicia la API después de cualquier cambio.

| Variable del servidor | Valor |
| --- | --- |
| `ConnectionStrings__Sepriva` | Conexión de la aplicación con el rol técnico existente |
| `Archivos__Directorio` | Ruta absoluta privada y persistente con permisos de escritura y lectura de la API |
| `WhatsApp__Token` | Token de acceso a Graph API |
| `WhatsApp__NumeroId` | Identificador numérico del número de teléfono en Meta |
| `WhatsApp__CuentaId` | Identificador numérico de la WABA |
| `WhatsApp__Secreto` | Secreto de la aplicación de Meta para validar firmas HMAC |
| `WhatsApp__Verificacion` | Token privado elegido para verificar el webhook, igual al que se configura en Meta |
| `WhatsApp__Version` | Versión vigente con formato `vNN.0` |
| `WhatsApp__Plantilla` | Opcional. Nombre aprobado para texto de utilidad |
| `WhatsApp__PlantillaPdf` | Opcional. Nombre aprobado para utilidad con cabecera de documento |
| `WhatsApp__Idioma` | Código exacto del idioma de las plantillas aprobadas |
| `Web__Origen` y `AllowedHosts` | Origen autorizado del navegador y hosts de la API. En desarrollo se incluye `http://127.0.0.1:4200` |

4. Sirve Angular y `/api` por el mismo origen HTTPS con certificado válido. Mantén la cookie segura, el encabezado de origen, las solicitudes WebSocket a `/api/whatsapp/tiempo-real` y los límites de carga pertinentes. Si hay proxy inverso, conserva HTTPS hasta la API o configura correctamente los encabezados reenviados desde proxies de confianza. Excluye de caché el tráfico de la API. No registres parámetros de URL, cabeceras ni cuerpos. Para la salida de la API se requiere HTTPS a `graph.facebook.com` y, para los medios, `lookaside.fbsbx.com`.
5. En el [panel de webhooks de WhatsApp](https://developers.facebook.com/docs/whatsapp/cloud-api/webhooks/), usa la URL HTTPS pública de la API terminada en `/api/whatsapp/webhook`. Puedes usar un host institucional existente. Solo el webhook debe ser accesible desde Meta. El token de verificación permite que el GET responda al reto. Suscribe el campo `messages` y asegúrate de que la aplicación esté suscrita a la WABA. El POST valida `X-Hub-Signature-256` sobre el cuerpo original y descarta eventos de otra cuenta o número. No alteres el cuerpo en el proxy.
6. Verifica el número en Configuración. Desde un contacto de prueba con consentimiento, envía un mensaje al número de prueba y comprueba conversación, campana y adjunto. Responde desde Sepriva y confirma aceptación, entrega y posibles errores en ambos extremos. Comprueba una plantilla fuera de la ventana antes de autorizar el uso operativo. Una dirección local `127.0.0.1` por sí sola no recibe llamadas públicas de Meta.

## Envíos y límites

El backend calcula 24 horas desde el último mensaje entrante. Dentro de esa ventana permite hasta 4096 caracteres de texto o un PDF con descripción de hasta 1024. Fuera de la ventana solo admite las plantillas configuradas, validadas contra Meta como `APPROVED` de categoría `UTILITY`, con cuerpo fijo, pie opcional y cabecera `DOCUMENT` para PDF. Quedan excluidos parámetros variables, botones y contenido promocional. Si no se dispone de plantilla, espera una nueva entrada. La persona operadora debe confirmar el consentimiento y conservar su evidencia conforme a la política institucional.

La aceptación por Meta requiere un identificador externo. El envío puede pasar a enviado, entregado, leído o error según los eventos recibidos. Si queda pendiente o sin confirmar, comprueba el historial y el resultado en Meta antes de decidir si repetirlo. El sistema conserva la solicitud y evita reintentar automáticamente una publicación incierta. Una desconexión no implica que el mensaje haya fallado.

Se conservan el historial y las notificaciones en PostgreSQL. SignalR avisa de cambios sin incluir cuerpos ni teléfonos. La interfaz recupera la información con solicitudes autorizadas después de reconectar. Los avisos se crean para las cuentas activas con permisos al recibir cada mensaje. No hay notificaciones push con el navegador cerrado.

## Custodia de archivos y operación

- Los archivos viven en la subcarpeta privada `whatsapp` de `Archivos__Directorio` con identificadores aleatorios. El acceso HTTP requiere sesión y permisos. Protege igualmente la carpeta temporal de ASP.NET Core, el volumen, los respaldos y las descargas. La ruta nunca debe formar parte de una raíz pública.
- El servidor comprueba tipo, firma del formato, límites y, para los medios entrantes, la huella cuando está disponible. Admite PDF de hasta 100 MB legibles por el servidor. Rechaza PDF dañados, protegidos o con indicadores de contenido activo o incrustado. Límites de recepción según formato, hasta 5 MB en JPEG/PNG, 500 KB en stickers WebP, 16 MB en audio o video y 100 MB en documentos compatibles. Meta puede imponer límites adicionales. El procesamiento utiliza memoria y espacio temporal. Dimensiona recursos y concurrencia antes de producción.
- Los adjuntos se procesan en segundo plano con reserva temporal y hasta seis intentos para errores transitorios. Se informa si un archivo está pendiente, no es compatible o dejó de estar disponible. No se descargan URL arbitrarias. Las comprobaciones de formato no sustituyen un antivirus. Antes de una apertura general, establece análisis antimalware, cuarentena y revisión segura de documentos externos.
- Define responsables, plazos de conservación, tratamiento de solicitudes de eliminación y revisión de archivos huérfanos. No hay purga automática. Respalda base y volumen de forma coordinada. Para AWS, sustituye el adaptador `IArchivosWa` por almacenamiento privado cifrado con permisos mínimos y revisa la estrategia de sesiones y SignalR antes de escalar a más de una instancia. No se requiere contratar infraestructura para probar localmente.
