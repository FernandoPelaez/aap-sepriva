-- Ejecutar con psql como propietario. El parámetro aplicacion identifica el rol de la API.
\set ON_ERROR_STOP on
\if :{?aplicacion}
\else
  \set aplicacion sepriva_app
\endif

BEGIN;
SET LOCAL lock_timeout = '10s';

-- La clave única original excluye tanto duplicados como estados contradictorios.
ALTER TABLE sepriva.asistencias
    ADD COLUMN IF NOT EXISTS estado varchar(10) NOT NULL DEFAULT 'asistencia'
        CONSTRAINT ck_asistencias_estado CHECK (estado IN ('asistencia', 'falta'));

-- Se agrega el campo al final para conservar columnas, propietario y permisos de la vista.
CREATE OR REPLACE VIEW sepriva.v_asistencias AS
SELECT
    a.id,
    r.id AS registro_asistencia_id,
    r.fecha,
    r.jornada,
    r.supervisor_id,
    se.nombre_completo AS supervisor,
    e.id AS empleado_id,
    e.numero_empleado,
    e.nombre_completo AS empleado,
    a.periodo_laboral_id,
    s.id AS servicio_id,
    s.clave AS clave_servicio,
    s.nombre AS servicio,
    a.registrado_en,
    a.estado
FROM sepriva.asistencias a
JOIN sepriva.registros_asistencia r ON r.id = a.registro_asistencia_id
JOIN sepriva.supervisores sp ON sp.id = r.supervisor_id
JOIN sepriva.empleados se ON se.id = sp.empleado_id
JOIN sepriva.periodos_laborales p ON p.id = a.periodo_laboral_id
JOIN sepriva.empleados e ON e.id = p.empleado_id
JOIN sepriva.servicios s ON s.id = a.servicio_id;

GRANT UPDATE (estado) ON sepriva.asistencias TO :"aplicacion";
COMMIT;
