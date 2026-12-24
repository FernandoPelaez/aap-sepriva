using PdfSharp.Drawing;
using Sepriva.Application.Asistencias;
using static Sepriva.Infrastructure.Documentos.HojaCarta;

namespace Sepriva.Infrastructure.Documentos;

internal sealed class ListasPdf : IListasPdf
{
    private static readonly string[] Columnas = ["Núm.", "Empleado", "Fecha", "Turno", "Supervisor"];
    private static readonly int[] Anchos = [60, 164, 72, 66, 178];

    public byte[] Generar(FiltroLista filtro, IReadOnlyList<AsistenciaDetalle> filas, DateOnly hoy, Stream? logo)
    {
        var faltas = filtro.Estado == EstadoAsistencia.Falta;
        var turno = filtro.Jornada == JornadaAsistencia.Diurna ? "diurno" : "nocturno";
        var titulo = faltas ? "REPORTE DE FALTAS" : $"LISTA DE ASISTENCIA {filtro.Jornada.ToString()!.ToUpperInvariant()}";
        var descripcion = faltas
            ? "Registro de inasistencias del personal de seguridad durante el periodo consultado, identificando el servicio y turno correspondiente."
            : $"Registro de asistencia del personal de seguridad correspondiente al turno {turno}, organizado por los servicios asignados durante la fecha indicada.";
        using var emblema = typeof(ListasPdf).Assembly.GetManifestResourceStream("Sepriva.Infrastructure.Documentos.emblema.png");
        using var imagen = XImage.FromStream(logo ?? emblema!);
        using var hoja = new HojaCarta(titulo, hoy, imagen);
        var periodo = filtro.Desde == filtro.Hasta ? $"Fecha  {filtro.Desde:dd/MM/yyyy}" :
            $"Periodo  {filtro.Desde:dd/MM/yyyy} a {filtro.Hasta:dd/MM/yyyy}";
        var supervisor = filas.Select(x => x.SupervisorId).Distinct().Count() == 1
            ? filas[0].Supervisor : "Varios supervisores";
        var jornada = filtro.Jornada == null ? "Ambos turnos" : turno;
        var grupos = filas.GroupBy(a => a.ServicioId).ToList();
        void Encabezado()
        {
            Lineas(hoja, descripcion, hoja.Normal);
            hoja.Y += 6;
            Lineas(hoja, $"{periodo}     /     Turno  {jornada}", hoja.Subtitulo);
            Lineas(hoja, "Supervisor en turno  " + supervisor, hoja.Normal);
            hoja.Y += 8;
        }
        Encabezado();
        foreach (var grupo in grupos)
        {
            var s = grupo.First();
            var servicio = hoja.Envolver($"{s.ClaveServicio}   /   {s.Servicio}    ·    {grupo.Count()} {(grupo.Count() == 1 ? "registro" : "registros")}", hoja.Subtitulo, Ancho - 18);
            var cabecera = true;
            foreach (var fila in grupo)
            {
                string[] campos = [fila.NumeroEmpleado, fila.Empleado, $"{fila.Fecha:dd/MM/yyyy}",
                    fila.Jornada.ToString(), fila.Supervisor];
                var lineas = campos.Select((c, i) => hoja.Envolver(c, hoja.Normal, Anchos[i] - 12)).ToArray();
                var alto = lineas.Max(c => c.Count) * 13 + 9;
                if (!hoja.Cabe(alto + (cabecera ? servicio.Count * 15 + 35 : 0)))
                {
                    hoja.NuevaPagina();
                    Encabezado();
                    cabecera = true;
                }
                if (cabecera) Titulos(hoja, servicio);
                cabecera = false;
                var x = Margen + 6;
                for (var i = 0; i < campos.Length; i++)
                {
                    var y = hoja.Y + 4;
                    foreach (var linea in lineas[i])
                    {
                        hoja.Texto(linea, hoja.Normal, Marino, x, y);
                        y += 13;
                    }
                    x += Anchos[i];
                }
                hoja.Y += alto;
                hoja.Regla();
            }
            hoja.Y += 12;
        }
        if (!hoja.Cabe(26)) { hoja.NuevaPagina(); Encabezado(); }
        var concepto = faltas ? "Faltas" : "Asistencias";
        hoja.Franja($"Servicios   {grupos.Count}       /       {concepto}   {filas.Count}");
        return hoja.Finalizar();
    }

    private static void Lineas(HojaCarta hoja, string valor, XFont fuente)
    {
        foreach (var linea in hoja.Envolver(valor, fuente, Ancho))
        {
            hoja.Texto(linea, fuente, Marino, Margen, hoja.Y);
            hoja.Y += 16;
        }
    }

    private static void Titulos(HojaCarta hoja, List<string> servicio)
    {
        var alto = 10 + servicio.Count * 15;
        hoja.Sombrear(alto);
        var y = hoja.Y + 5;
        foreach (var linea in servicio)
        {
            hoja.Texto(linea, hoja.Subtitulo, Azul, Margen + 6, y);
            y += 15;
        }
        hoja.Y += alto;
        var x = Margen + 6;
        for (var i = 0; i < Columnas.Length; i++)
        {
            hoja.Texto(Columnas[i], hoja.Etiqueta, Gris, x, hoja.Y + 6);
            x += Anchos[i];
        }
        hoja.Y += 22;
        hoja.Regla();
    }
}
