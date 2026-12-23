-- Sepriva: esquema inicial. Ejecutar una sola vez sobre una base nueva.
CREATE SCHEMA sepriva;
CREATE EXTENSION IF NOT EXISTS btree_gist;
REVOKE ALL ON SCHEMA sepriva FROM PUBLIC;

-- Identidad estable y datos del expediente; la información laboral se deriva de los periodos.
CREATE TABLE sepriva.empleados (
    id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    numero_empleado varchar(20) NOT NULL UNIQUE CHECK (btrim(numero_empleado) <> ''),
    nombre_completo varchar(200) NOT NULL CHECK (btrim(nombre_completo) <> ''),
    curp varchar(18) UNIQUE CHECK (curp ~ '^[A-Z0-9]{18}$'),
    rfc varchar(13) UNIQUE CHECK (rfc ~ U&'^[A-Z\00D1&]{4}[0-9]{6}[A-Z0-9]{3}$'),
    nss varchar(11) UNIQUE CHECK (nss ~ '^[0-9]{11}$'),
    fotografia text,
    fecha_nacimiento date,
    domicilio text,
    telefono varchar(20),
    contacto_emergencia varchar(20),
    creado_en timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP,
    actualizado_en timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- Cada contratación o reingreso inicia otro periodo. Fecha de baja = último día laboral.
CREATE TABLE sepriva.periodos_laborales (
    id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    empleado_id bigint NOT NULL REFERENCES sepriva.empleados(id) ON DELETE RESTRICT,
    fecha_ingreso date NOT NULL,
    tipo_ingreso varchar(10) NOT NULL CHECK (tipo_ingreso IN ('ingreso', 'reingreso')),
    fecha_baja date,
    motivo_baja text,
    CONSTRAINT ck_periodos_fechas CHECK (fecha_baja IS NULL OR fecha_baja >= fecha_ingreso),
    CONSTRAINT ck_periodos_motivo CHECK (fecha_baja IS NOT NULL OR motivo_baja IS NULL),
    CONSTRAINT ex_periodos_sin_solapamiento EXCLUDE USING gist (
        empleado_id WITH =,
        daterange(fecha_ingreso, fecha_baja, '[]') WITH &&
    )
);

CREATE UNIQUE INDEX ux_periodos_empleado_abierto
    ON sepriva.periodos_laborales (empleado_id) WHERE fecha_baja IS NULL;
CREATE INDEX ix_periodos_empleado_ingreso
    ON sepriva.periodos_laborales (empleado_id, fecha_ingreso DESC);

CREATE TABLE sepriva.servicios (
    id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    clave varchar(20) NOT NULL UNIQUE CHECK (btrim(clave) <> ''),
    nombre varchar(150) NOT NULL CHECK (btrim(nombre) <> ''),
    tipo varchar(15) NOT NULL CHECK (tipo IN ('permanente', 'temporal')),
    activo boolean NOT NULL DEFAULT TRUE
);

-- Un supervisor es un empleado, no un expediente independiente.
CREATE TABLE sepriva.supervisores (
    id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    empleado_id bigint NOT NULL UNIQUE REFERENCES sepriva.empleados(id) ON DELETE RESTRICT,
    activo boolean NOT NULL DEFAULT TRUE
);

CREATE TABLE sepriva.roles (
    id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    nombre varchar(50) NOT NULL CHECK (btrim(nombre) <> '')
);

CREATE UNIQUE INDEX ux_roles_nombre ON sepriva.roles (lower(nombre));

CREATE TABLE sepriva.permisos (
    id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    codigo varchar(100) NOT NULL UNIQUE CHECK (btrim(codigo) <> ''),
    nombre varchar(100) NOT NULL CHECK (btrim(nombre) <> '')
);

CREATE TABLE sepriva.roles_permisos (
    rol_id bigint NOT NULL REFERENCES sepriva.roles(id) ON DELETE CASCADE,
    permiso_id bigint NOT NULL REFERENCES sepriva.permisos(id) ON DELETE CASCADE,
    PRIMARY KEY (rol_id, permiso_id)
);

CREATE INDEX ix_roles_permisos_permiso ON sepriva.roles_permisos (permiso_id);

CREATE TABLE sepriva.usuarios (
    id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    rol_id bigint NOT NULL REFERENCES sepriva.roles(id) ON DELETE RESTRICT,
    nombre_completo varchar(200) NOT NULL CHECK (btrim(nombre_completo) <> ''),
    nombre_usuario varchar(50) NOT NULL CHECK (btrim(nombre_usuario) <> ''),
    correo varchar(254) NOT NULL CHECK (btrim(correo) <> ''),
    password_hash text NOT NULL CHECK (btrim(password_hash) <> ''),
    activo boolean NOT NULL DEFAULT TRUE,
    creado_en timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP,
    actualizado_en timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE UNIQUE INDEX ux_usuarios_nombre ON sepriva.usuarios (lower(nombre_usuario));
CREATE UNIQUE INDEX ux_usuarios_correo ON sepriva.usuarios (lower(correo));
CREATE INDEX ix_usuarios_rol ON sepriva.usuarios (rol_id);

-- La jornada clasifica la lista, no define horarios de trabajo de los empleados.
CREATE TABLE sepriva.registros_asistencia (
    id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    fecha date NOT NULL,
    supervisor_id bigint NOT NULL REFERENCES sepriva.supervisores(id) ON DELETE RESTRICT,
    jornada varchar(10) NOT NULL CHECK (jornada IN ('diurna', 'nocturna')),
    usuario_id bigint NOT NULL REFERENCES sepriva.usuarios(id) ON DELETE RESTRICT,
    creado_en timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT uq_registro_asistencia UNIQUE (fecha, supervisor_id, jornada)
);

CREATE INDEX ix_registros_supervisor ON sepriva.registros_asistencia (supervisor_id);
CREATE INDEX ix_registros_usuario ON sepriva.registros_asistencia (usuario_id);

-- Hay una sola marca por lista, periodo y servicio, independientemente de su estado.
CREATE TABLE sepriva.asistencias (
    id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    registro_asistencia_id bigint NOT NULL REFERENCES sepriva.registros_asistencia(id) ON DELETE RESTRICT,
    periodo_laboral_id bigint NOT NULL REFERENCES sepriva.periodos_laborales(id) ON DELETE RESTRICT,
    servicio_id bigint NOT NULL REFERENCES sepriva.servicios(id) ON DELETE RESTRICT,
    registrado_en timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP,
    estado varchar(10) NOT NULL DEFAULT 'asistencia'
        CONSTRAINT ck_asistencias_estado CHECK (estado IN ('asistencia', 'falta')),
    CONSTRAINT uq_asistencia UNIQUE (registro_asistencia_id, periodo_laboral_id, servicio_id)
);

CREATE INDEX ix_asistencias_periodo ON sepriva.asistencias (periodo_laboral_id);
CREATE INDEX ix_asistencias_servicio ON sepriva.asistencias (servicio_id);

-- Configuración de una sola empresa.
CREATE TABLE sepriva.empresa (
    id bigint PRIMARY KEY DEFAULT 1 CHECK (id = 1),
    nombre varchar(150) NOT NULL CHECK (btrim(nombre) <> ''),
    logotipo text,
    rfc varchar(13),
    domicilio text,
    telefono varchar(20),
    correo varchar(254)
);

CREATE TABLE sepriva.auditoria (
    id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    usuario_id bigint REFERENCES sepriva.usuarios(id) ON DELETE RESTRICT,
    accion varchar(50) NOT NULL CHECK (btrim(accion) <> ''),
    entidad varchar(100) NOT NULL CHECK (btrim(entidad) <> ''),
    entidad_id varchar(100),
    detalle jsonb CHECK (detalle IS NULL OR jsonb_typeof(detalle) = 'object'),
    fecha timestamptz NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE INDEX ix_auditoria_fecha ON sepriva.auditoria (fecha DESC);
CREATE INDEX ix_auditoria_usuario ON sepriva.auditoria (usuario_id);
CREATE INDEX ix_auditoria_entidad ON sepriva.auditoria (entidad, entidad_id);
