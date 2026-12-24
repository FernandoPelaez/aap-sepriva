-- Las identidades de WhatsApp son independientes de los expedientes laborales.
CREATE TABLE IF NOT EXISTS sepriva.wa_contactos (
    id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    numero_id varchar(40) NOT NULL,
    telefono varchar(24) NOT NULL CHECK (telefono ~ '^[0-9]{5,24}$'),
    nombre varchar(200),
    creado_en timestamptz NOT NULL DEFAULT now(),
    UNIQUE (numero_id, telefono)
);

CREATE TABLE IF NOT EXISTS sepriva.wa_conversaciones (
    id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    contacto_id bigint NOT NULL UNIQUE REFERENCES sepriva.wa_contactos,
    ultima_entrada timestamptz NOT NULL,
    actividad timestamptz NOT NULL,
    creado_en timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX IF NOT EXISTS ix_wa_actividad ON sepriva.wa_conversaciones (actividad DESC, id DESC);

CREATE TABLE IF NOT EXISTS sepriva.wa_mensajes (
    id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    conversacion_id bigint NOT NULL REFERENCES sepriva.wa_conversaciones,
    externo varchar(512) UNIQUE,
    solicitud uuid UNIQUE,
    usuario_id bigint REFERENCES sepriva.usuarios,
    tipo varchar(80) NOT NULL,
    texto text NOT NULL,
    referencia varchar(512),
    estado varchar(16) NOT NULL CHECK (estado IN
        ('recibido','pendiente','aceptado','enviado','entregado','leido','error','incierto')),
    fecha timestamptz NOT NULL,
    actualizado_en timestamptz NOT NULL,
    creado_en timestamptz NOT NULL DEFAULT now(),
    CHECK ((estado = 'recibido' AND externo IS NOT NULL AND usuario_id IS NULL AND solicitud IS NULL)
        OR (estado <> 'recibido' AND usuario_id IS NOT NULL AND solicitud IS NOT NULL))
);
CREATE INDEX IF NOT EXISTS ix_wa_historial ON sepriva.wa_mensajes (conversacion_id, fecha DESC, id DESC);
CREATE INDEX IF NOT EXISTS ix_wa_autor ON sepriva.wa_mensajes (usuario_id) WHERE usuario_id IS NOT NULL;

CREATE TABLE IF NOT EXISTS sepriva.wa_archivos (
    id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    mensaje_id bigint NOT NULL UNIQUE REFERENCES sepriva.wa_mensajes,
    media_id varchar(128),
    nombre varchar(200) NOT NULL,
    tipo varchar(150) NOT NULL,
    huella varchar(100),
    clave uuid UNIQUE,
    bytes bigint CHECK (bytes BETWEEN 1 AND 104857600),
    intentos integer NOT NULL DEFAULT 0 CHECK (intentos >= 0),
    proximo timestamptz,
    creado_en timestamptz NOT NULL DEFAULT now(),
    CHECK (media_id IS NOT NULL OR clave IS NOT NULL),
    CHECK ((clave IS NULL) = (bytes IS NULL))
);
CREATE INDEX IF NOT EXISTS ix_wa_cola ON sepriva.wa_archivos (proximo) WHERE proximo IS NOT NULL;

-- Historial de estados, incluso si el webhook se adelanta a la respuesta HTTP de Meta.
CREATE TABLE IF NOT EXISTS sepriva.wa_eventos (
    id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    numero_id varchar(40) NOT NULL,
    externo varchar(512) NOT NULL,
    estado varchar(16) NOT NULL CHECK (estado IN ('enviado','entregado','leido','error')),
    fecha timestamptz NOT NULL,
    codigo integer,
    creado_en timestamptz NOT NULL DEFAULT now(),
    UNIQUE (numero_id, externo, estado, fecha)
);

-- Una entrega por destinatario. Ambos indicadores locales son independientes.
CREATE TABLE IF NOT EXISTS sepriva.wa_lecturas (
    id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    mensaje_id bigint NOT NULL REFERENCES sepriva.wa_mensajes,
    usuario_id bigint NOT NULL REFERENCES sepriva.usuarios,
    aviso boolean NOT NULL,
    mensaje_leido timestamptz,
    aviso_leido timestamptz,
    creado_en timestamptz NOT NULL DEFAULT now(),
    UNIQUE (mensaje_id, usuario_id)
);
CREATE INDEX IF NOT EXISTS ix_wa_avisos ON sepriva.wa_lecturas (usuario_id, id DESC) WHERE aviso;
CREATE INDEX IF NOT EXISTS ix_wa_pendientes ON sepriva.wa_lecturas (usuario_id, mensaje_id) WHERE mensaje_leido IS NULL;
CREATE INDEX IF NOT EXISTS ix_wa_usuario ON sepriva.wa_lecturas (usuario_id);

-- El inicializador de cuentas crea el catálogo completo en una base vacía.
INSERT INTO sepriva.permisos (codigo, nombre)
SELECT codigo, nombre FROM (VALUES
    ('asistencias.pdf', 'Descargar listas y reportes de faltas'),
    ('whatsapp.consultar', 'Consultar conversaciones de WhatsApp'),
    ('whatsapp.enviar', 'Responder mensajes de WhatsApp'),
    ('whatsapp.documentos', 'Enviar PDF por WhatsApp'),
    ('whatsapp.archivos', 'Consultar y descargar archivos de WhatsApp'),
    ('whatsapp.notificaciones', 'Consultar notificaciones de WhatsApp'),
    ('whatsapp.configurar', 'Consultar y verificar la conexión de WhatsApp')
) AS nuevos(codigo, nombre)
WHERE EXISTS (SELECT 1 FROM sepriva.permisos)
ON CONFLICT (codigo) DO NOTHING;
