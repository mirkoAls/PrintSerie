using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace ImpresionMasiva.Datos;

public sealed class FilaSeparada
{
    public int Numero { get; set; }
    public string Original { get; set; }
    public string Texto { get; set; }
    public string[] Partes { get; set; }
    public string this[int i] => i < Partes.Length ? Partes[i] : "";
    public string Aviso { get; set; } = "";
    public bool Revisar => Aviso.Length > 0;
    public string Estado => Revisar ? Aviso : Texto != Original ? "Corregida" : "Lista";
}

public sealed class Separacion
{
    private static readonly string[] candidatos = { ",", ";", "|", "\t", "\n" };
    public FilaSeparada[] Filas { get; private set; }
    public string Separador { get; private set; }
    public int Cantidad { get; private set; }
    public int Dudas { get; private set; }
    public int Habitual { get; private set; }

    private static string Saltos(string s) => (s ?? "").Replace("\r\n", "\n").Replace('\r', '\n');

    // Las comillas solo abren al principio de un campo. Dos comillas interiores representan una.
    private static string[] Leer(string texto, string signo, out string error, bool comprobarMezcla = false)
    {
        error = "";
        var partes = new List<string>();
        var campo = new StringBuilder();
        bool dentro = false, cerrada = false, blanco = true;
        bool espacio = signo == " ";
        for (int i = 0; i < texto.Length; i++)
        {
            char c = texto[i];
            if (dentro)
            {
                if (c != '"') campo.Append(c);
                else if (i + 1 < texto.Length && texto[i + 1] == '"') { campo.Append('"'); i++; }
                else { dentro = false; cerrada = true; }
                continue;
            }
            if (espacio ? char.IsWhiteSpace(c) : i + signo.Length <= texto.Length &&
                string.CompareOrdinal(texto, i, signo, 0, signo.Length) == 0)
            {
                if (!espacio || !blanco || cerrada) partes.Add(campo.ToString().Trim());
                campo.Clear();
                blanco = true;
                cerrada = false;
                i += signo.Length - 1;
                continue;
            }
            if (c == '"' && blanco && !cerrada)
            {
                campo.Clear();
                dentro = true;
                continue;
            }
            if (comprobarMezcla && (c == ',' || c == ';' || c == '|' || c == '\t' || c == '\n'))
                error = "Separadores distintos";
            if (cerrada && !char.IsWhiteSpace(c)) error = "Revisa las comillas";
            if (!char.IsWhiteSpace(c)) blanco = false;
            campo.Append(c);
        }
        if (dentro) error = "Falta cerrar comillas";
        if (error.Contains("comillas")) return new[] { texto };
        if (!espacio || !blanco || cerrada || partes.Count == 0) partes.Add(campo.ToString().Trim());
        return partes.ToArray();
    }

    private static string Detectar(string[] textos)
    {
        // Primero la cobertura, después la regularidad. No inferir cortes en nombres o fechas.
        var opciones = candidatos.Select(signo =>
        {
            var anchos = textos.Where(t => t.Contains(signo)).Select(t => Leer(t, signo, out _).Length)
                .Where(n => n > 1).ToArray();
            return new { Signo = signo, Cobertura = anchos.Length,
                Frecuencia = anchos.GroupBy(n => n).Select(g => g.Count()).DefaultIfEmpty().Max() };
        }).OrderByDescending(o => o.Cobertura).ThenByDescending(o => o.Frecuencia).ToArray();
        if (opciones[0].Cobertura == 0)
            throw new ArgumentException("No encontré una separación clara. Elige otra columna o indica el separador.");
        if (opciones[0].Cobertura == opciones[1].Cobertura && opciones[0].Frecuencia == opciones[1].Frecuencia)
            throw new ArgumentException("Hay varios separadores posibles. Elige uno para ver cómo quedan los datos.");
        return opciones[0].Signo;
    }

    public static Separacion Analizar(LecturaExcel lista, int columna, string separador,
        IReadOnlyDictionary<int, string> correcciones = null)
    {
        if (columna < 0 || columna >= lista.CantidadColumnas || lista.Filas.Count == 0)
            throw new ArgumentException("Elige una columna con datos.");
        var textos = lista.Filas.Select(f => Saltos(correcciones != null && correcciones.TryGetValue(f.NumeroFila, out var t)
            ? t : f.Valor(columna + 1))).ToArray();
        string signo = separador == null ? Detectar(textos) : Saltos(separador);
        if (signo.Length == 0) throw new ArgumentException("Escribe el separador.");
        if (signo.Contains("\"")) throw new ArgumentException("Las comillas se usan para proteger texto. Elige otro separador.");
        var filas = new FilaSeparada[textos.Length];
        for (int i = 0; i < textos.Length; i++)
        {
            var f = lista.Filas[i];
            var partes = Leer(textos[i], signo, out string aviso, separador == null);
            if (aviso.Length == 0 && partes.Length == 1)
                aviso = string.IsNullOrWhiteSpace(textos[i]) ? "Celda vacía" : "Sin separador";
            filas[i] = new FilaSeparada { Numero = f.NumeroFila, Original = Saltos(f.Valor(columna + 1)),
                Texto = textos[i], Partes = partes, Aviso = aviso };
        }
        var grupos = filas.Where(f => f.Partes.Length > 1).GroupBy(f => f.Partes.Length)
            .OrderByDescending(g => g.Count()).ThenBy(g => g.Key).ToArray();
        if (grupos.Length == 0)
            throw new ArgumentException(filas.Any(f => f.Aviso.Contains("comillas"))
                ? "Revisa las comillas. Deben abrir y cerrar cada dato." : "No encontré ese separador. Prueba otro o cambia de columna.");
        int ancho = grupos[0].Key;
        bool empate = grupos.Length > 1 && grupos[0].Count() == grupos[1].Count();
        foreach (var f in filas)
        {
            if (f.Revisar) continue;
            if (f.Partes.Any(string.IsNullOrWhiteSpace)) f.Aviso = "Dato vacío";
            else if (empate) f.Aviso = $"{f.Partes.Length} partes";
            else if (f.Partes.Length != ancho) f.Aviso = $"{f.Partes.Length} en vez de {ancho}";
        }
        int cantidad = filas.Max(f => f.Partes.Length);
        if (cantidad > 16384)
            throw new ArgumentException("Hay más partes de las que caben en Excel. Revisa el separador.");
        return new Separacion { Filas = filas, Separador = signo, Habitual = ancho,
            Cantidad = cantidad, Dudas = filas.Count(f => f.Revisar) };
    }
}
