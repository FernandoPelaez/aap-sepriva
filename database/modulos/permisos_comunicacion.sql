GRANT SELECT, INSERT ON sepriva.wa_contactos, sepriva.wa_conversaciones,
    sepriva.wa_mensajes, sepriva.wa_eventos, sepriva.wa_archivos, sepriva.wa_lecturas TO :"aplicacion";
GRANT UPDATE (nombre) ON sepriva.wa_contactos TO :"aplicacion";
GRANT UPDATE (ultima_entrada, actividad) ON sepriva.wa_conversaciones TO :"aplicacion";
GRANT UPDATE (externo, estado, actualizado_en) ON sepriva.wa_mensajes TO :"aplicacion";
GRANT UPDATE (tipo, clave, bytes, intentos, proximo) ON sepriva.wa_archivos TO :"aplicacion";
GRANT UPDATE (mensaje_leido, aviso_leido) ON sepriva.wa_lecturas TO :"aplicacion";
GRANT USAGE ON SEQUENCE sepriva.wa_contactos_id_seq, sepriva.wa_conversaciones_id_seq,
    sepriva.wa_mensajes_id_seq, sepriva.wa_eventos_id_seq, sepriva.wa_archivos_id_seq,
    sepriva.wa_lecturas_id_seq TO :"aplicacion";
