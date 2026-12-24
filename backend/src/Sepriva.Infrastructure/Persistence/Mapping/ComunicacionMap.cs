using System.Text.Json;

namespace Sepriva.Infrastructure.Persistence.Mapping;

internal static class ComunicacionMap
{
    public static void Configurar(ModelBuilder builder)
    {
        Tabla<ContactoWa>("wa_contactos");
        Tabla<ConversacionWa>("wa_conversaciones");
        Tabla<MensajeWa>("wa_mensajes");
        Tabla<EventoWa>("wa_eventos");
        Tabla<LecturaWa>("wa_lecturas");
        Tabla<ArchivoWa>("wa_archivos");

        void Tabla<T>(string nombre) where T : class
        {
            var entidad = builder.Entity<T>().ToTable(nombre, "sepriva");
            entidad.HasKey("Id");
            entidad.Property<long>("Id").UseIdentityAlwaysColumn();
            foreach (var p in entidad.Metadata.GetProperties())
                p.SetColumnName(JsonNamingPolicy.SnakeCaseLower.ConvertName(p.Name));
        }
    }
}
