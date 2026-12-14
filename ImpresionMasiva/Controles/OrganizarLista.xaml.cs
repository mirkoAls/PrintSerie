using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using ImpresionMasiva.Datos;

namespace ImpresionMasiva.Controles;

public partial class OrganizarLista : Window
{
    private readonly LecturaExcel original;
    private readonly ResumenColumna[] opciones;
    private bool refrescando;
    public LecturaExcel Resultado { get; private set; }
    public int[] Orden { get; private set; }

    public OrganizarLista(LecturaExcel lista, IEnumerable<int> columnasUsadas)
    {
        InitializeComponent();
        original = lista;
        var usadas = new HashSet<int>(columnasUsadas);
        opciones = EdicionLista.Titulos(lista).Select((t, i) =>
            new ResumenColumna(lista, i, t, usadas.Contains(i + 1))).ToArray();
        Opciones.ItemsSource = opciones;
        Actualizar();
    }

    private void MarcarTodas(object sender, RoutedEventArgs e)
    {
        foreach (var opcion in opciones) opcion.Elegida = opcion.EnUso || Todas.IsChecked == true;
        Opciones.Items.Refresh();
        Actualizar();
    }

    private void Sugerir(object sender, RoutedEventArgs e)
    {
        if (!opciones.Any(o => Organizacion.Sugerida(o.Titulo) && o.ConDatos > 0))
        {
            Nota.Text = "No reconocí títulos. Marca las columnas que necesitas y escribe sus nombres arriba.";
            return;
        }
        foreach (var opcion in opciones)
            opcion.Elegida = opcion.EnUso || (opcion.ConDatos > 0 && Organizacion.Sugerida(opcion.Titulo));
        Opciones.Items.Refresh();
        Actualizar();
    }

    private void Marcar(object sender, RoutedEventArgs e)
    {
        if (sender == Acomodar && Acomodar.IsChecked == true)
        {
            var elegidas = opciones.Where(o => o.Elegida).ToArray();
            if (elegidas.Length == 3 && elegidas.All(o => !Organizacion.Sugerida(o.Titulo) &&
                System.Text.RegularExpressions.Regex.IsMatch(o.Titulo, @"^(Dato|Datos de la persona|Columna) (\d+|[A-Z]+)$")))
            {
                elegidas[0].Titulo = "Nombre";
                elegidas[1].Titulo = "Apellido";
                elegidas[2].Titulo = "Cargo";
                Opciones.Items.Refresh();
            }
        }
        Actualizar();
    }

    private void TituloEditado(object sender, TextChangedEventArgs e)
    {
        if (sender is TextBox t && t.IsKeyboardFocused && t.DataContext is ResumenColumna opcion)
        {
            opcion.Titulo = t.Text;
            Actualizar();
        }
    }

    private void Actualizar()
    {
        if (refrescando) return;
        refrescando = true;
        try
        {
            Aplicar.IsEnabled = false;
            Resultado = null;
            Vista.ItemsSource = null;
            Vista.Columns.Clear();
            var elegidas = opciones.Where(o => o.Elegida).ToArray();
            Orden = elegidas.Select(o => o.Indice).ToArray();
            Todas.IsChecked = elegidas.Length == opciones.Length;
            int quitar = opciones.Length - elegidas.Length;
            Resumen.Text = $"Vista previa   ·   {elegidas.Length} de {opciones.Length} columnas";
            Estado.Text = quitar == 0 ? "El Excel original queda intacto." :
                $"Columnas que se quitarán del trabajo · {quitar}. El Excel queda intacto.";
            bool detectar = Acomodar.IsChecked == true;
            Nota.Text = detectar
                ? "Se usan nombres y cargos frecuentes. Comprueba las propuestas. Las filas dudosas conservan sus datos originales."
                : "Las columnas que ya usa el certificado se conservan.";
            if (elegidas.Length == 0) { Estado.Text = "Marca al menos una columna."; return; }
            Resultado = Organizacion.Proponer(original, Orden, elegidas.Select(o => o.Titulo).ToArray(),
                detectar, Ordenar.IsChecked == true);
            Vista.Columns.Add(new DataGridTextColumn { Header = "Fila", Binding = new Binding("Numero"), Width = 64 });
            if (detectar)
            {
                Vista.Columns.Add(new DataGridTextColumn { Header = "Estado", Binding = new Binding("Estado"), Width = 110 });
                var estilo = new Style(typeof(TextBlock));
                estilo.Setters.Add(new Setter(TextBlock.TextWrappingProperty, TextWrapping.Wrap));
                Vista.Columns.Add(new DataGridTextColumn { Header = "Antes", Binding = new Binding("Antes"), Width = 246, ElementStyle = estilo });
            }
            for (int i = 0; i < elegidas.Length; i++)
                Vista.Columns.Add(new DataGridTextColumn { Header = Resultado.Encabezados[i],
                    Binding = new Binding($"Valores[{i}]"), MinWidth = 130, Width = new DataGridLength(1, DataGridLengthUnitType.Star) });
            var anteriores = original.Filas.ToDictionary(f => f.NumeroFila);
            int cambios = 0, dudas = 0;
            Vista.ItemsSource = Resultado.Filas.Select(f =>
            {
                var antes = anteriores[f.NumeroFila];
                bool cambio = detectar && Orden.Where((c, i) => antes.Valor(c + 1) != f.Valor(i + 1)).Any();
                if (cambio) cambios++;
                if (f.Revisar) dudas++;
                return new
                {
                    Numero = f.Etiqueta, Estado = f.Revisar ? "Revisar" : cambio ? "Propuesta" : "Sin cambio",
                    Antes = detectar ? string.Join(" · ", Orden.Select(i => antes.Valor(i + 1))) : "",
                    f.Valores
                };
            }).ToArray();
            if (detectar) Resumen.Text += $"   ·   {cambios} cambios sugeridos   ·   {dudas} para revisar";
            Aplicar.IsEnabled = true;
        }
        catch (ArgumentException ex) { Estado.Text = ex.Message; }
        finally { refrescando = false; }
    }

    private void Confirmar(object sender, RoutedEventArgs e)
    {
        if (Resultado != null && Aplicar.IsEnabled) DialogResult = true;
    }
}
