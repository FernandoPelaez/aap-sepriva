\set ON_ERROR_STOP on
-- Usar una cuenta técnica nueva, sin pertenencia al rol dueño del esquema.
-- psql -d sepriva -v aplicacion=sepriva_app -f database/permisos_runtime.sql
BEGIN;
GRANT USAGE ON SCHEMA sepriva TO :"aplicacion";
GRANT SELECT ON sepriva.v_estado_laboral, sepriva.v_asistencias TO :"aplicacion";
GRANT SELECT, INSERT, UPDATE ON sepriva.usuarios, sepriva.roles TO :"aplicacion";
GRANT SELECT, INSERT, DELETE ON sepriva.roles_permisos TO :"aplicacion";
GRANT SELECT, INSERT ON sepriva.registros_asistencia, sepriva.auditoria, sepriva.permisos,
    sepriva.empleados, sepriva.periodos_laborales, sepriva.servicios, sepriva.supervisores,
    sepriva.asistencias TO :"aplicacion";
GRANT SELECT, UPDATE ON sepriva.empresa TO :"aplicacion";
GRANT UPDATE (nombre_completo, curp, rfc, nss, fotografia, fecha_nacimiento, domicilio, telefono, contacto_emergencia)
    ON sepriva.empleados TO :"aplicacion";
GRANT UPDATE (fecha_baja, motivo_baja) ON sepriva.periodos_laborales TO :"aplicacion";
GRANT UPDATE (activo) ON sepriva.servicios, sepriva.supervisores TO :"aplicacion";
GRANT UPDATE (registro_asistencia_id, periodo_laboral_id, servicio_id, estado) ON sepriva.asistencias TO :"aplicacion";
-- FOR SHARE de validar_asistencia requiere autorización UPDATE sobre al menos una columna.
-- No se permite cambiar la fecha de un registro que ya contiene asistencias.
GRANT UPDATE (fecha) ON sepriva.registros_asistencia TO :"aplicacion";
GRANT USAGE ON ALL SEQUENCES IN SCHEMA sepriva TO :"aplicacion";
\ir modulos/permisos_comunicacion.sql
COMMIT;
