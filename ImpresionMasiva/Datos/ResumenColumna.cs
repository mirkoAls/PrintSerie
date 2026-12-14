using System.Collections.Generic;

namespace ImpresionMasiva.Datos;

public sealed class ResumenColumna
{
    public int Indice { get; }
    public string Posicion => $"{Indice + 1} · {LectorExcel.LetraColumna(Indice + 1)}";
    public string Titulo { get; set; }
    public string Ejemplos { get; }
    public int ConDatos { get; }
    public bool EnUso { get; }
    public bool Editable => !EnUso;
    public bool Elegida { get; set; } = true;
    public string Estado => EnUso ? "En el certificado" : ConDatos == 0 ? "Vacía" : ConDatos.ToString();

    public ResumenColumna(LecturaExcel lista, int indice, string titulo, bool enUso)
    {
        Indice = indice;
        Titulo = titulo;
        EnUso = enUso;
        var ejemplos = new List<string>();
        foreach (var fila in lista.Filas)
        {
            string valor = LimpiezaTexto.Limpiar(fila.Valor(indice + 1));
            if (valor.Length == 0) continue;
            ConDatos++;
            if (ejemplos.Count < 2 && !ejemplos.Contains(valor)) ejemplos.Add(valor);
        }
        Ejemplos = string.Join("   ·   ", ejemplos);
    }
}
