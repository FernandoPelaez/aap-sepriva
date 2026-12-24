-- Para una instalación existente con 005 aplicada. Usar psql como propietario.
\set ON_ERROR_STOP on
\if :{?aplicacion}
\else
  \set aplicacion sepriva_app
\endif
BEGIN;
SET LOCAL lock_timeout = '10s';
SELECT estado FROM sepriva.v_asistencias LIMIT 0;
\ir modulos/comunicacion.sql
\ir modulos/permisos_comunicacion.sql
COMMIT;
