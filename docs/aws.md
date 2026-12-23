# Propuesta de despliegue en AWS

**Estado.** Se preparó la configuración y el adaptador de respaldo. No se crearon recursos, máquinas de estados, cuentas, contratos ni despliegues. Las pruebas locales no emplearon credenciales de AWS. La región, los objetivos de recuperación, la disponibilidad exigida y los costos requieren definición y autorización.

## Topología inicial

- **Angular**. Publicar el contenido de `frontend/dist/sepriva/browser` en un bucket privado de S3 con CloudFront y acceso al origen restringido. Resolver las rutas de la SPA hacia `index.html` solo en el origen del frontend. Evitar almacenar en caché las respuestas de `/api/*`.
- **API**. Un servicio ECS en Fargate con una tarea inicial detrás de un balanceador. Servir `/api/*` bajo el mismo dominio de CloudFront y transmitir los encabezados de CSRF, cookies, métodos y parámetros necesarios. Usar HTTPS en todos los saltos y un nombre de host permitido. Configurar certificados con ACM y, en el proceso de la API, un extremo HTTPS de Kestrel alimentado con un secreto si ese es el punto de terminación. No habilitar confianza indiscriminada en encabezados reenviados.
- **PostgreSQL**. RDS PostgreSQL 17 en subredes privadas, sin IP pública, grupo de seguridad restringido a la API, migraciones y trabajo de respaldo. Verificar disponibilidad de `btree_gist` en la versión elegida. Cifrado en reposo, cadena de conexión con `SSL Mode=VerifyFull` y CA válida. Separar cuenta de instalación, cuenta de aplicación y cuenta de respaldo.
- **Fuentes del PDF**. En una imagen de ejecución Debian o Ubuntu incluye `fonts-dejavu-core`. Verifica que el proceso pueda leer `DejaVuSans.ttf` y `DejaVuSans-Bold.ttf` en `/usr/share/fonts/truetype/dejavu/`. El PDF se genera en memoria en la API.
- **Imágenes**. Montar un volumen EFS privado cifrado y con permisos restringidos en la ruta declarada en `Archivos__Directorio`. Protegerlo con una política de respaldo separada. Las imágenes no se incluyen al exportar únicamente PostgreSQL. Un almacenamiento de objetos para fotos requeriría implementar otro adaptador de `IImagenes`.
- **Secretos y observabilidad**. Secrets Manager, rol IAM de tarea, CloudWatch con retención acotada y alertas de fallos, latencia y capacidad. Omitir datos de expedientes, parámetros y tokens. Restringir claves KMS a cada finalidad. Bloquear acceso público en S3.
- **Sesiones**. Una instancia es el límite actual porque los tickets se guardan en memoria. Al reiniciar se vuelve a iniciar sesión. Para varias réplicas se requiere un almacén de tickets compartido con expiración y revocación, y un anillo compartido y protegido de claves de Data Protection. No activar escalado horizontal sin resolverlo.

## Variables

| Clave | Finalidad |
| --- | --- |
| `ASPNETCORE_ENVIRONMENT` | `Development`, `Testing` o `Production`. OpenAPI protegido solo en los dos primeros. |
| `ConnectionStrings__Sepriva` | Cadena inyectada como secreto por entorno. |
| `AllowedHosts` | Hosts exactos aceptados por ASP.NET Core. Sustituir la restricción local. |
| `Web__Origen` | Origen HTTPS exacto autorizado para CORS si hace falta. Se recomienda el mismo origen. |
| `Archivos__Directorio` | Directorio absoluto privado para fotografías y logotipos. |
| `Respaldos__Maquina` | ARN sin alias ni versión de una máquina de Step Functions Standard exclusiva de Sepriva. |
| `Respaldos__Bucket` | Bucket privado y exclusivo de copias lógicas, con SSE-KMS y bloqueo de acceso público. |
| `Respaldos__Region` | Región común del bucket y la máquina de estados. |

El adaptador no crea clientes AWS hasta recibir una petición autorizada. Las tres variables de respaldo deben existir. Si falta alguna, la API devuelve 503 sin crear una copia ni inventar resultados. No colocar claves IAM en archivos de configuración.

## Contrato de respaldo lógico

1. La API valida `respaldos.generar`, registra la solicitud y llama a `StartExecution`. El nombre es un GUID con 32 dígitos hexadecimales. La entrada JSON contiene solo `id`. El estado aceptado significa que la ejecución comenzó.
2. La máquina de estados que se configure debe validar el ID y ejecutar una tarea privada con `pg_dump --format=custom --no-owner --no-acl`. Obtener la conexión con permisos mínimos desde un secreto. No colocar credenciales en la línea de comandos, en la entrada ni en la salida del flujo.
3. La tarea debe comprobar el resultado de pg_dump, verificar el índice con `pg_restore --list`, transferir a `sepriva/{id}.dump` con SSE-KMS, validar tamaño e integridad y retirar los archivos temporales. Marcar éxito únicamente después de terminar la verificación. El trabajador de respaldo tiene permiso para escribir. La API no lo tiene.
4. El historial obtiene hasta 100 ejecuciones recientes mediante `ListExecutions`. La descarga exige permiso independiente. El servidor valida el GUID, consulta `DescribeExecution`, exige la misma máquina, nombre y estado SUCCEEDED, y devuelve el flujo de `GetObject` únicamente si está cifrado con SSE-KMS. No se reciben rutas del usuario ni se entregan credenciales o enlaces públicos.
5. Asignar a la API solo `states:StartExecution`, `states:ListExecutions`, `states:DescribeExecution`, `s3:GetObject` para el prefijo y `kms:Decrypt` para la clave necesaria. Delimitar ARN de máquina, ejecuciones, objetos y clave. Usar una máquina exclusiva y evitar que otros productores escriban en su prefijo.
6. Mantener en paralelo los respaldos administrados y recuperación a un instante de RDS. Una exportación de snapshot a Parquet no sustituye un archivo restaurable de pg_dump. Conciliar la retención de respaldos, ejecuciones e imágenes.

Para validar, restaurar primero en un entorno aislado con `pg_restore --exit-on-error --no-owner --no-acl` sobre una base vacía, revisar permisos, funciones, restricciones, vistas y secuencias, y cotejar recuentos e imágenes. Ejecutar las pruebas de humo sin datos de producción en registros. Documentar duración y pérdida máxima tolerable antes de autorizar el uso real.

## Costos y validación

Para una plantilla pequeña, iniciar con una tarea y dimensionar RDS con mediciones. Comparar Single-AZ frente a Multi-AZ según tiempo de recuperación. Estimar en la región elegida los cargos de balanceador, red privada y salida, RDS, EFS, KMS, almacenamiento, respaldos y registros. Evaluar endpoints privados frente a NAT según tráfico. Presupuestar y configurar alertas antes de aprovisionar. Una tarea única no proporciona alta disponibilidad. No se han calculado importes sin región, consumo y nivel de servicio.

Documentación oficial de [roles de tarea](https://docs.aws.amazon.com/AmazonECS/latest/developerguide/task-iam-roles.html), [copias automáticas RDS](https://docs.aws.amazon.com/AmazonRDS/latest/UserGuide/USER_WorkingWithAutomatedBackups.html), [exportación a Parquet](https://docs.aws.amazon.com/AmazonRDS/latest/UserGuide/USER_ExportSnapshot.html), [ejecuciones de Step Functions](https://docs.aws.amazon.com/step-functions/latest/apireference/API_DescribeExecution.html), [cifrado SSE-KMS](https://docs.aws.amazon.com/AmazonS3/latest/userguide/UsingKMSEncryption.html) y [pg_dump](https://www.postgresql.org/docs/17/app-pgdump.html).
