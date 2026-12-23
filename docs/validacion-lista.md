# Revisión previa a la importación

**Decisión actual.** Cero personas importadas. No se ha asignado un estado laboral. El origen cubre del 6 al 20 de diciembre de 2026 y contiene 13 páginas. Los encabezados de trabajadores se encuentran en las páginas 1 a 11. Esta revisión no contiene nombres, códigos, identificadores ni fechas individuales.

## Resultado de la extracción

| Campo | Identificados | Resultado |
| --- | ---: | --- |
| Número de empleado | 54 | 54 distintos, todos de tres caracteres. 20 empiezan en cero. |
| Nombre completo | 54 | 54 nombres distintos por coincidencia literal. |
| CURP | 54 | 54 distintas de 18 caracteres. |
| RFC personal | 54 | 54 distintos de 13 caracteres. Se excluyó el RFC del encabezado general. |
| NSS | 54 | 54 distintos de 11 dígitos. Dos empiezan en cero. |
| Ingreso | 43 | Existe una fecha rotulada como ingreso. |
| Reingreso | 11 | Solo consta la fecha rotulada como reingreso, sin fecha de ingreso original ni baja previa. |
| Estado laboral confirmado | 0 | El documento no permite decidir si el periodo sigue abierto. |

Dos lectores independientes, PyMuPDF y pdfplumber, produjeron los mismos valores para los siete campos permitidos. La lectura se hizo en memoria, por coordenadas de encabezados y etiquetas. El último registro de la página 1 continúa en la 2 y el último de la página 4 continúa en la 5. Una división rígida por página habría separado esas CURP de sus respectivos encabezados.

Los códigos y NSS se trataron como texto. Solo se retiraron separadores de presentación y se aplicaron mayúsculas a los identificadores. Se comprobaron longitud, caracteres, duplicados y validez de las fechas del movimiento. Todas las fechas leídas son anteriores o iguales al cierre del documento. La revisión de formato no certifica identidad, vigencia ni autenticidad ante organismos externos.

## Casos a verificar

Las primeras cuatro posiciones de CURP y RFC difieren en tres registros. Los segmentos de seis dígitos coinciden en los 54 casos. La diferencia de letras justifica una revisión documental. No demuestra por sí sola que exista un error.

| Orden en el documento | Página de inicio | Posición entre los encabezados que comienzan en esa página | Letras diferentes |
| ---: | ---: | ---: | ---: |
| 10 | 2 | 5 | 1 |
| 12 | 3 | 2 | 2 |
| 17 | 4 | 2 | 2 |

Los números de orden de la tabla solo localizan los casos en el PDF. No son números de empleado. Conserva ambos valores originales hasta comprobarlos. No se infirieron fechas de nacimiento, contactos, fotografías, servicios, supervisores ni información financiera.

## Condiciones para una carga posterior

1. El responsable de personal confirma el estado de cada expediente al corte. Para periodos cerrados hace falta una fecha de baja verificable. Un periodo con baja nula aparece activo en la vista. Un expediente sin periodo aparece inactivo. Ninguna de las dos opciones representa un estado desconocido.
2. Validar las tres discrepancias y contrastar número, CURP, RFC y NSS contra la base destino. Una coincidencia no debe crear un segundo expediente. Ante cruces contradictorios, detener el registro afectado.
3. En los once reingresos, no fabricar fechas previas. El SQL admite un primer periodo histórico de tipo reingreso con fecha original desconocida. El flujo ordinario de reingreso sí exige una baja previa.
4. Presentar para autorización la lista de registros elegibles y pendientes. Ejecutar una carga transaccional y auditable solo después de la aprobación. El ID de cada empleado se genera en PostgreSQL. Conciliar cantidades al finalizar.
5. El PDF, cualquier archivo de trabajo con identificadores y un eventual respaldo de la base real se mantienen fuera del proyecto, del repositorio y de los registros de depuración.

No se incluyó una ruta pública de carga de nóminas. Para una carga autorizada se requerirá el original privado y el resultado de la conciliación de personal.
