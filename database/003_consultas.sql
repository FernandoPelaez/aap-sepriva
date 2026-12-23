-- Resumen laboral: el periodo más reciente determina estado y antigüedad.
-- La fecha civil se calcula en la zona de operación propuesta (Los Mochis).
CREATE VIEW sepriva.v_estado_laboral AS
WITH hoy AS (
    SELECT (CURRENT_TIMESTAMP AT TIME ZONE 'America/Mazatlan')::date AS fecha
)
SELECT
    e.id AS empleado_id,
    e.numero_empleado,
    e.nombre_completo,
    inicial.fecha_ingreso_original,
    p.id AS periodo_laboral_id,
    p.fecha_ingreso AS fecha_ingreso_actual,
    CASE WHEN p.tipo_ingreso = 'reingreso'
        THEN p.fecha_ingreso END AS fecha_reingreso,
    p.fecha_baja,
    p.motivo_baja,
    (p.id IS NOT NULL AND p.fecha_baja IS NULL) AS activo,
    CASE WHEN p.id IS NOT NULL THEN
        GREATEST(0, LEAST(COALESCE(p.fecha_baja, hoy.fecha), hoy.fecha) - p.fecha_ingreso)
    END AS antiguedad_dias
FROM sepriva.empleados e
CROSS JOIN hoy
LEFT JOIN LATERAL (
    SELECT MIN(fecha_ingreso) FILTER (WHERE tipo_ingreso = 'ingreso') AS fecha_ingreso_original
    FROM sepriva.periodos_laborales WHERE empleado_id = e.id
) inicial ON TRUE
LEFT JOIN LATERAL (
    SELECT id, fecha_ingreso, tipo_ingreso, fecha_baja, motivo_baja
    FROM sepriva.periodos_laborales
    WHERE empleado_id = e.id
    ORDER BY fecha_ingreso DESC, id DESC
    LIMIT 1
) p ON TRUE;

-- Proyección para listados diarios, búsquedas y reportes por fecha o servicio.
CREATE VIEW sepriva.v_asistencias AS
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
