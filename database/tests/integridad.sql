-- Pruebas de integración: ejecutar en una base de pruebas ya instalada.
-- Todos los datos son ficticios y se descartan al terminar.
\set ON_ERROR_STOP on
BEGIN;
DO $$
DECLARE
    empleado bigint;
    supervisor_empleado bigint;
    supervisor bigint;
    rol bigint;
    usuario bigint;
    servicio bigint;
    primer_periodo bigint;
    segundo_periodo bigint;
    registro bigint;
    registro_invalido bigint;
    contacto bigint;
    chat bigint;
    mensaje bigint;
BEGIN
    INSERT INTO sepriva.empleados (numero_empleado, nombre_completo, rfc)
    VALUES ('TEST-001', 'Empleado ficticio', U&'X\00D1XX000101ZZZ') RETURNING id INTO empleado;

    BEGIN
        UPDATE sepriva.empleados SET rfc = 'X!XX000101ZZZ' WHERE id = empleado;
        RAISE EXCEPTION 'Se aceptó un RFC con un símbolo inválido';
    EXCEPTION WHEN check_violation THEN NULL;
    END;

    INSERT INTO sepriva.empleados (numero_empleado, nombre_completo)
    VALUES ('TEST-002', 'Supervisor ficticio') RETURNING id INTO supervisor_empleado;

    INSERT INTO sepriva.supervisores (empleado_id)
    VALUES (supervisor_empleado) RETURNING id INTO supervisor;

    INSERT INTO sepriva.roles (nombre) VALUES ('rol-test') RETURNING id INTO rol;

    INSERT INTO sepriva.usuarios (rol_id, nombre_completo, nombre_usuario, correo, password_hash)
    VALUES (rol, 'Usuario de pruebas', 'usuario-test', 'test@example.invalid', 'hash-solo-prueba')
    RETURNING id INTO usuario;

    INSERT INTO sepriva.servicios (clave, nombre, tipo)
    VALUES ('R-TEST', 'Servicio ficticio', 'temporal') RETURNING id INTO servicio;

    INSERT INTO sepriva.periodos_laborales (empleado_id, fecha_ingreso, tipo_ingreso, fecha_baja)
    VALUES (empleado, DATE '2024-01-01', 'ingreso', DATE '2024-01-31')
    RETURNING id INTO primer_periodo;

    INSERT INTO sepriva.periodos_laborales (empleado_id, fecha_ingreso, tipo_ingreso)
    VALUES (empleado, DATE '2024-02-15', 'reingreso')
    RETURNING id INTO segundo_periodo;

    -- Una importación puede conocer el reingreso pero no el ingreso original.
    INSERT INTO sepriva.periodos_laborales (empleado_id, fecha_ingreso, tipo_ingreso)
    VALUES (supervisor_empleado, DATE '2024-02-15', 'reingreso');

    IF NOT EXISTS (
        SELECT 1 FROM sepriva.v_estado_laboral
        WHERE empleado_id = supervisor_empleado
          AND fecha_ingreso_original IS NULL
          AND fecha_reingreso = DATE '2024-02-15'
    ) THEN
        RAISE EXCEPTION 'Falló el reingreso histórico sin fecha original';
    END IF;

    -- Reingreso: mismo empleado, nuevo periodo y antigüedad reiniciada.
    IF NOT EXISTS (
        SELECT 1 FROM sepriva.v_estado_laboral
        WHERE empleado_id = empleado AND activo
          AND fecha_ingreso_original = DATE '2024-01-01'
          AND fecha_reingreso = DATE '2024-02-15'
          AND periodo_laboral_id = segundo_periodo
    ) THEN
        RAISE EXCEPTION 'Falló el estado laboral de reingreso';
    END IF;

    BEGIN
        INSERT INTO sepriva.periodos_laborales (empleado_id, fecha_ingreso, tipo_ingreso)
        VALUES (empleado, DATE '2024-02-16', 'reingreso');
        RAISE EXCEPTION 'No se rechazaron periodos que se solapan';
    EXCEPTION WHEN exclusion_violation OR unique_violation THEN NULL;
    END;

    INSERT INTO sepriva.registros_asistencia (fecha, supervisor_id, jornada, usuario_id)
    VALUES (DATE '2024-02-20', supervisor, 'diurna', usuario)
    RETURNING id INTO registro;

    INSERT INTO sepriva.asistencias (registro_asistencia_id, periodo_laboral_id, servicio_id)
    VALUES (registro, segundo_periodo, servicio);

    IF NOT EXISTS (SELECT 1 FROM sepriva.v_asistencias
                   WHERE registro_asistencia_id = registro AND estado = 'asistencia') THEN
        RAISE EXCEPTION 'La asistencia predeterminada no aparece en la vista';
    END IF;

    BEGIN
        INSERT INTO sepriva.asistencias (registro_asistencia_id, periodo_laboral_id, servicio_id, estado)
        VALUES (registro, segundo_periodo, servicio, 'falta');
        RAISE EXCEPTION 'Se aceptó una falta y una asistencia en el mismo servicio';
    EXCEPTION WHEN unique_violation THEN NULL;
    END;

    BEGIN
        UPDATE sepriva.asistencias SET estado = 'invalido' WHERE registro_asistencia_id = registro;
        RAISE EXCEPTION 'Se aceptó un estado desconocido';
    EXCEPTION WHEN check_violation THEN NULL;
    END;

    BEGIN
        INSERT INTO sepriva.asistencias (registro_asistencia_id, periodo_laboral_id, servicio_id)
        VALUES (registro, segundo_periodo, servicio);
        RAISE EXCEPTION 'No se rechazó asistencia duplicada';
    EXCEPTION WHEN unique_violation THEN NULL;
    END;

    INSERT INTO sepriva.registros_asistencia (fecha, supervisor_id, jornada, usuario_id)
    VALUES (DATE '2024-02-01', supervisor, 'nocturna', usuario)
    RETURNING id INTO registro_invalido;

    BEGIN
        INSERT INTO sepriva.asistencias (registro_asistencia_id, periodo_laboral_id, servicio_id)
        VALUES (registro_invalido, segundo_periodo, servicio);
        RAISE EXCEPTION 'No se rechazó asistencia fuera del periodo';
    EXCEPTION WHEN check_violation THEN NULL;
    END;

    BEGIN
        UPDATE sepriva.periodos_laborales SET fecha_baja = DATE '2024-02-19'
        WHERE id = segundo_periodo;
        RAISE EXCEPTION 'No se protegió la asistencia histórica';
    EXCEPTION WHEN check_violation THEN NULL;
    END;

    INSERT INTO sepriva.auditoria (usuario_id, accion, entidad, entidad_id)
    VALUES (usuario, 'prueba', 'empleados', empleado::text);

    BEGIN
        DELETE FROM sepriva.auditoria WHERE usuario_id = usuario;
        RAISE EXCEPTION 'No se protegió la auditoría';
    EXCEPTION WHEN check_violation THEN NULL;
    END;

    INSERT INTO sepriva.wa_contactos(numero_id,telefono) VALUES('101','00001') RETURNING id INTO contacto;
    INSERT INTO sepriva.wa_conversaciones(contacto_id,actividad,ultima_entrada)
    VALUES(contacto,now(),now()) RETURNING id INTO chat;
    INSERT INTO sepriva.wa_mensajes(conversacion_id,externo,tipo,texto,estado,fecha,actualizado_en)
    VALUES(chat,'prueba','text','Prueba','recibido',now(),now()) RETURNING id INTO mensaje;
    INSERT INTO sepriva.wa_lecturas(mensaje_id, usuario_id, aviso) VALUES(mensaje,usuario,true);
    BEGIN
        INSERT INTO sepriva.wa_mensajes(conversacion_id,externo,tipo,texto,estado,fecha,actualizado_en)
        VALUES(chat,'prueba','text','Prueba','recibido',now(),now());
        RAISE EXCEPTION 'Se duplicó el identificador externo';
    EXCEPTION WHEN unique_violation THEN NULL;
    END;
    BEGIN
        INSERT INTO sepriva.wa_lecturas(mensaje_id,usuario_id,aviso) VALUES(mensaje,usuario,true);
        RAISE EXCEPTION 'Se duplicó la notificación para un usuario';
    EXCEPTION WHEN unique_violation THEN NULL;
    END;
    BEGIN
        UPDATE sepriva.wa_mensajes SET estado='enviado' WHERE id=mensaje;
        RAISE EXCEPTION 'Se permitió un envío sin usuario ni solicitud';
    EXCEPTION WHEN check_violation THEN NULL;
    END;
    BEGIN
        INSERT INTO sepriva.wa_archivos(mensaje_id,media_id,nombre,tipo) VALUES(-1,'101','prueba','text/plain');
        RAISE EXCEPTION 'Se aceptó un adjunto sin mensaje';
    EXCEPTION WHEN foreign_key_violation THEN NULL;
    END;
    RAISE NOTICE 'Pruebas de integridad completadas';
END;
$$;
ROLLBACK;
