-- Actualización automática de la fecha técnica de modificación.
CREATE FUNCTION sepriva.tocar_actualizado_en()
RETURNS trigger LANGUAGE plpgsql SET search_path = pg_catalog, sepriva AS $$
BEGIN
    NEW.actualizado_en := CURRENT_TIMESTAMP;
    RETURN NEW;
END;
$$;

CREATE TRIGGER tr_empleados_actualizado
BEFORE UPDATE ON sepriva.empleados
FOR EACH ROW EXECUTE FUNCTION sepriva.tocar_actualizado_en();

CREATE TRIGGER tr_usuarios_actualizado
BEFORE UPDATE ON sepriva.usuarios
FOR EACH ROW EXECUTE FUNCTION sepriva.tocar_actualizado_en();

-- Impide registrar asistencias fuera del periodo laboral que les corresponde.
CREATE FUNCTION sepriva.validar_asistencia()
RETURNS trigger LANGUAGE plpgsql SET search_path = pg_catalog, sepriva AS $$
DECLARE
    dia date;
    ingreso date;
    baja date;
BEGIN
    SELECT fecha INTO STRICT dia
    FROM sepriva.registros_asistencia
    WHERE id = NEW.registro_asistencia_id FOR SHARE;

    SELECT fecha_ingreso, fecha_baja INTO STRICT ingreso, baja
    FROM sepriva.periodos_laborales
    WHERE id = NEW.periodo_laboral_id FOR SHARE;

    IF dia < ingreso OR (baja IS NOT NULL AND dia > baja) THEN
        RAISE EXCEPTION 'La fecha de asistencia no pertenece al periodo laboral'
            USING ERRCODE = '23514';
    END IF;

    RETURN NEW;
END;
$$;

CREATE TRIGGER tr_asistencias_periodo
BEFORE INSERT OR UPDATE OF registro_asistencia_id, periodo_laboral_id
ON sepriva.asistencias
FOR EACH ROW EXECUTE FUNCTION sepriva.validar_asistencia();

-- Conserva la integridad histórica cuando se corrige un periodo.
CREATE FUNCTION sepriva.validar_cambio_periodo()
RETURNS trigger LANGUAGE plpgsql SET search_path = pg_catalog, sepriva AS $$
BEGIN
    IF NEW.empleado_id <> OLD.empleado_id THEN
        RAISE EXCEPTION 'No se puede transferir un periodo a otro empleado'
            USING ERRCODE = '23514';
    END IF;

    IF EXISTS (
        SELECT 1
        FROM sepriva.asistencias a
        JOIN sepriva.registros_asistencia r ON r.id = a.registro_asistencia_id
        WHERE a.periodo_laboral_id = OLD.id
          AND (r.fecha < NEW.fecha_ingreso
               OR (NEW.fecha_baja IS NOT NULL AND r.fecha > NEW.fecha_baja))
    ) THEN
        RAISE EXCEPTION 'El cambio de periodo dejaría asistencias fuera de sus fechas'
            USING ERRCODE = '23514';
    END IF;

    RETURN NEW;
END;
$$;

CREATE TRIGGER tr_periodos_validar_cambio
BEFORE UPDATE OF empleado_id, fecha_ingreso, fecha_baja
ON sepriva.periodos_laborales
FOR EACH ROW EXECUTE FUNCTION sepriva.validar_cambio_periodo();

-- Evita que una modificación de la fecha invalide asistencias ya registradas.
CREATE FUNCTION sepriva.validar_cambio_fecha_registro()
RETURNS trigger LANGUAGE plpgsql SET search_path = pg_catalog, sepriva AS $$
BEGIN
    IF NEW.fecha IS DISTINCT FROM OLD.fecha THEN
        IF EXISTS (
            SELECT 1 FROM sepriva.asistencias
            WHERE registro_asistencia_id = OLD.id
        ) THEN
            RAISE EXCEPTION 'No se puede cambiar la fecha de un registro que contiene asistencias'
                USING ERRCODE = '23514';
        END IF;
    END IF;

    RETURN NEW;
END;
$$;

CREATE TRIGGER tr_registros_validar_fecha
BEFORE UPDATE OF fecha ON sepriva.registros_asistencia
FOR EACH ROW EXECUTE FUNCTION sepriva.validar_cambio_fecha_registro();

-- Los eventos de auditoría existentes no se editan ni eliminan por la aplicación.
CREATE FUNCTION sepriva.proteger_auditoria()
RETURNS trigger LANGUAGE plpgsql SET search_path = pg_catalog, sepriva AS $$
BEGIN
    RAISE EXCEPTION 'Los eventos de auditoría son de solo inserción'
        USING ERRCODE = '23514';
    RETURN NULL;
END;
$$;

CREATE TRIGGER tr_auditoria_inmutable
BEFORE UPDATE OR DELETE OR TRUNCATE ON sepriva.auditoria
FOR EACH STATEMENT EXECUTE FUNCTION sepriva.proteger_auditoria();
