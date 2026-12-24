-- Ejecutar mediante psql desde una base PostgreSQL vacía.
\set ON_ERROR_STOP on
BEGIN;
\ir 001_esquema.sql
\ir 002_integridad.sql
\ir 003_consultas.sql
\ir 004_datos_iniciales.sql
\ir modulos/comunicacion.sql
COMMIT;
