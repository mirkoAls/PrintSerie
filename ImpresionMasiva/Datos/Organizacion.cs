using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace ImpresionMasiva.Datos;

public static class Organizacion
{
    private enum Tipo { Otro, Nombre, Apellido, Cargo, Completo }
    private static readonly HashSet<string> nombres = new((
        "ana andrea angel angeles antonio andres adriana alberto alejandra alejandro alicia alonso alvaro beatriz blanca " +
        "camila carla carlos carolina catalina cecilia cesar claudia cristian daniel daniela david diego domingo eduardo " +
        "elena elisa elizabeth emilia emilio enrique erika esteban fernanda fernando francisco gabriel gabriela gloria " +
        "guillermo hector hugo ines iris isabel ivan jaime javier jesus joaquin jorge jose juan julia julio karen laura " +
        "leonardo liliana lorena lucia luis luz manuel marcos maria mariana mario martin mateo miguel monica natalia " +
        "nicolas oscar pablo patricia paula pedro raul ricardo roberto rosa sara sebastian sofia susana teresa valentina " +
        "veronica victor victoria").Split(' '));
    private static readonly HashSet<string> cargos = new((
        "abogado abogada administrador administradora arquitecto arquitecta asistente auxiliar contador contadora " +
        "coordinador coordinadora cirujano cirujana dentista director directora disenador disenadora docente doctor doctora " +
        "enfermero enfermera estudiante farmaceutico farmaceutica fisioterapeuta gerente ingeniero ingeniera invitado invitada " +
        "investigador investigadora licenciado licenciada medico medica odontologo odontologa organizador organizadora " +
        "participante ponente presidente presidenta profesor profesora psicologo psicologa secretario secretaria " +
        "supervisor supervisora tecnico tecnica veterinario veterinaria expositor expositora").Split(' '));

    private static string Normalizar(string valor) => new string(LimpiezaTexto.Limpiar(valor)
        .Normalize(NormalizationForm.FormD).Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
        .ToArray()).ToLowerInvariant();

    private static Tipo Identificar(string titulo) => Normalizar(titulo) switch
    {
        "nombre" or "nombres" or "primer nombre" or "nombre de pila" => Tipo.Nombre,
        "apellido" or "apellidos" or "primer apellido" or "apellido paterno" or "apellido materno" or "segundo apellido" => Tipo.Apellido,
        "nombre completo" or "nombres y apellidos" or "nombre y apellido" or "apellidos y nombres" => Tipo.Completo,
        "cargo" or "profesion" or "puesto" or "rol" or "ocupacion" => Tipo.Cargo,
        _ => Tipo.Otro
    };

    public static bool Sugerida(string titulo) => Identificar(titulo) != Tipo.Otro;

    private static int Unico(Tipo[] tipos, Tipo tipo) =>
        tipos.Count(t => t == tipo) == 1 ? Array.IndexOf(tipos, tipo) : -1;

    private static FilaExcel Acomodar(FilaExcel fila, int nombre, int apellido, int cargo)
    {
        var indices = cargo < 0 ? new[] { nombre, apellido } : new[] { nombre, apellido, cargo };
        string Clave(int i) => Normalizar(fila.Valor(i + 1)).Split(' ')[0];
        FilaExcel Duda() => new(fila.NumeroFila, fila.Oculta, fila.Valores, true);
        if (indices.Any(i => Clave(i).Length == 0 || fila.Valor(i + 1).Any(char.IsDigit))) return Duda();
        var puestos = indices.Where(i => cargos.Contains(Clave(i))).ToArray();
        if (puestos.Length != (cargo < 0 ? 0 : 1)) return Duda();
        var personas = indices.Except(puestos).ToArray();
        var conocidos = personas.Where(i => nombres.Contains(Clave(i))).ToArray();
        if (conocidos.Length != 1) return Duda();
        int otro = personas.Single(i => i != conocidos[0]);
        var valores = fila.Valores.ToArray();
        valores[nombre] = fila.Valores[conocidos[0]];
        valores[apellido] = fila.Valores[otro];
        if (cargo >= 0) valores[cargo] = fila.Valores[puestos[0]];
        return new FilaExcel(fila.NumeroFila, fila.Oculta, valores);
    }

    public static LecturaExcel Proponer(LecturaExcel original, int[] orden, string[] titulos,
        bool acomodar, bool ordenar)
    {
        var lista = EdicionLista.Renombrar(EdicionLista.Conservar(original, orden), titulos);
        var tipos = lista.Encabezados.Select(Identificar).ToArray();
        int nombre = Unico(tipos, Tipo.Nombre), apellido = Unico(tipos, Tipo.Apellido), cargo = Unico(tipos, Tipo.Cargo);
        if (acomodar)
        {
            if (nombre < 0 || apellido < 0 || tipos.Count(t => t == Tipo.Cargo) > 1)
                throw new ArgumentException("Indica un título «Nombre» y uno «Apellido». Puedes añadir un único «Cargo».");
            lista.Filas = lista.Filas.Select(f => Acomodar(f, nombre, apellido, cargo)).ToArray();
        }
        if (ordenar)
        {
            var claves = new[] { Tipo.Apellido, Tipo.Nombre }.SelectMany(tipo =>
                Enumerable.Range(0, tipos.Length).Where(i => tipos[i] == tipo)).ToArray();
            if (claves.Length == 0)
                throw new ArgumentException("Para ordenar por apellido o nombre, usa esos títulos en columnas separadas.");
            foreach (int i in claves.Reverse()) lista = EdicionLista.Ordenar(lista, i, false);
        }
        return lista;
    }
}
