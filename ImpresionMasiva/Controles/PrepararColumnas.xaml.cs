using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Threading;
using ImpresionMasiva.Datos;

namespace ImpresionMasiva.Controles;

public partial class PrepararColumnas : Window
{
    private readonly LecturaExcel original;
    private readonly HashSet<int> usadas;
    private readonly string[] signos = { null, ",", ";", "|", "\t", "\n", " ", "/", "-" };
    private readonly string[] etiquetas = { "Automático", "Coma (,)", "Punto y coma (;)", "Barra vertical (|)",
        "Tabulación", "Salto de línea", "Espacio", "Barra (/)", "Guion (-)", "Otro…" };
    private readonly Dictionary<int, Dictionary<int, string>> ediciones = new();
    private readonly Dictionary<int, List<TextBox>> encabezados = new();
    private readonly DispatcherTimer espera = new() { Interval = TimeSpan.FromMilliseconds(260) };
    private bool sincronizando, conservarManual;
    private Separacion analisis;
    private int Columna => Origen.SelectedIndex;
    private Dictionary<int, string> Correcciones => ediciones[Columna];
    private List<TextBox> Titulos => encabezados[Columna];
    public LecturaExcel Resultado { get; private set; }
    public int Insercion => Columna + (Conservar.IsChecked == true ? 1 : 0);
    public bool Reemplaza => Conservar.IsChecked != true;

    public PrepararColumnas(LecturaExcel lista, int columna, IEnumerable<int> columnasUsadas)
    {
        InitializeComponent();
        original = lista;
        usadas = new HashSet<int>(columnasUsadas);
        Origen.ItemsSource = EdicionLista.Titulos(lista).Select((t, i) => $"{LectorExcel.LetraColumna(i + 1)} · {t}").ToArray();
        Origen.SelectedIndex = columna;
        Tipo.ItemsSource = etiquetas;
        Tipo.SelectedIndex = 0;
        Origen.SelectionChanged += (_, _) => ElegirOrigen();
        Tipo.SelectionChanged += (_, _) => { if (!sincronizando) Actualizar(); };
        Otro.TextChanged += (_, _) => Programar();
        espera.Tick += (_, _) => Actualizar();
        Closed += (_, _) => espera.Stop();
        ElegirOrigen();
    }

    private void ElegirOrigen()
    {
        sincronizando = true;
        espera.Stop();
        if (!ediciones.ContainsKey(Columna))
        {
            ediciones[Columna] = new Dictionary<int, string>();
            encabezados[Columna] = new List<TextBox>();
        }
        conservarManual = false;
        SoloDudas.IsChecked = false;
        Muestra.ItemsSource = null;
        Muestra.Columns.Clear();
        Tipo.SelectedIndex = 0;
        sincronizando = false;
        Actualizar();
    }

    private void Programar()
    {
        if (sincronizando) return;
        espera.Stop();
        Aplicar.IsEnabled = false;
        espera.Start();
    }

    private void ConservarCambio(object sender, RoutedEventArgs e) => conservarManual = Conservar.IsChecked == true;

    private void Actualizar()
    {
        espera.Stop();
        int? actual = (Muestra.SelectedItem as FilaSeparada)?.Numero;
        bool personalizado = Tipo.SelectedIndex == signos.Length;
        Otro.Visibility = personalizado ? Visibility.Visible : Visibility.Collapsed;
        string signo = personalizado ? Otro.Text : signos[Tipo.SelectedIndex];
        Aplicar.IsEnabled = false;
        analisis = null;
        try
        {
            analisis = Separacion.Analizar(original, Columna, signo, Correcciones);
            int indice = Array.IndexOf(signos, analisis.Separador);
            string usado = indice < 0 ? analisis.Separador : etiquetas[indice];
            Nota.Text = (signo == null ? $"Detectado · {usado}. " : "") +
                (signo == " " ? "El espacio también separa nombres compuestos. " : "") +
                "Puedes editar los títulos. Para mantener un separador dentro de un dato, usa comillas dobles.";
            Resumen.Text = $"{analisis.Filas.Length} filas   ·   {analisis.Cantidad} columnas nuevas   ·   {analisis.Dudas} para revisar";
            Estado.Text = analisis.Dudas == 0 ? "El Excel original queda intacto." :
                "Las filas resaltadas quedarán marcadas para revisar. El Excel no se modifica.";
            SoloDudas.IsEnabled = analisis.Dudas > 0;
            if (analisis.Dudas == 0) SoloDudas.IsChecked = false;
            bool usada = usadas.Contains(Columna + 1);
            bool proteger = usada || analisis.Dudas > 0;
            Conservar.IsChecked = proteger || conservarManual;
            Conservar.IsEnabled = !proteger;
            Motivo.Text = usada ? "El certificado ya utiliza esta columna." :
                proteger ? "Se conserva porque hay filas para revisar." : "";
            PrepararTabla(analisis.Cantidad);
            MostrarFilas(actual);
            Aplicar.IsEnabled = true;
        }
        catch (ArgumentException ex)
        {
            Resumen.Text = "Revisa la separación";
            Nota.Text = ex.Message;
            Estado.Text = "No se aplicará ningún cambio hasta que haya datos separados.";
            SoloDudas.IsChecked = false;
            SoloDudas.IsEnabled = false;
            Conservar.IsEnabled = false;
            Conservar.IsChecked = true;
            Motivo.Text = "";
            PrepararTabla(0);
            MostrarFilas(actual);
        }
    }

    private void PrepararTabla(int cantidad)
    {
        if (Muestra.Columns.Count == cantidad + 3) return;
        Muestra.Columns.Clear();
        Muestra.Columns.Add(new DataGridTextColumn { Header = "Fila", Binding = new Binding("Numero"), Width = 58 });
        Muestra.Columns.Add(new DataGridTextColumn { Header = "Estado", Binding = new Binding("Estado"), Width = 166 });
        var estilo = new Style(typeof(TextBlock));
        estilo.Setters.Add(new Setter(TextBlock.TextWrappingProperty, TextWrapping.Wrap));
        Muestra.Columns.Add(new DataGridTextColumn
        {
            Header = "Original", Binding = new Binding("Original"), ElementStyle = estilo, Width = 215
        });
        for (int i = 0; i < cantidad; i++)
        {
            if (Titulos.Count <= i)
                Titulos.Add(new TextBox { Text = $"Dato {i + 1}", MinWidth = 126, ToolTip = "Escribe el título de esta columna" });
            Muestra.Columns.Add(new DataGridTextColumn
            {
                Header = Titulos[i], Binding = new Binding($"[{i}]"), MinWidth = 150,
                ElementStyle = estilo, Width = new DataGridLength(1, DataGridLengthUnitType.Star)
            });
        }
    }

    private void Filtrar(object sender, RoutedEventArgs e) => MostrarFilas(null);

    private void MostrarFilas(int? numero)
    {
        sincronizando = true;
        var filas = analisis?.Filas ?? original.Filas.Select(f => new FilaSeparada
        {
            Numero = f.NumeroFila, Original = f.Valor(Columna + 1),
            Texto = Correcciones.TryGetValue(f.NumeroFila, out string t) ? t : f.Valor(Columna + 1),
            Aviso = "Sin separar"
        }).ToArray();
        // Al corregir una fila no cambiar de persona mientras se sigue escribiendo.
        if (SoloDudas.IsChecked == true) filas = filas.Where(f => f.Revisar || f.Numero == numero).ToArray();
        Muestra.ItemsSource = filas;
        Muestra.SelectedItem = filas.FirstOrDefault(f => f.Numero == numero) ?? filas.FirstOrDefault(f => f.Revisar) ?? filas.FirstOrDefault();
        sincronizando = false;
        if (Muestra.SelectedItem != null) Muestra.ScrollIntoView(Muestra.SelectedItem);
        CargarTexto();
    }

    private void ElegirFila(object sender, SelectionChangedEventArgs e)
    {
        if (!sincronizando) CargarTexto();
    }

    private void CargarTexto()
    {
        if (!(Muestra.SelectedItem is FilaSeparada f)) return;
        sincronizando = true;
        Etiqueta.Text = $"Corregir fila {f.Numero} · edita aquí y revisa el resultado arriba";
        string texto = Correcciones.TryGetValue(f.Numero, out var editado) ? editado : f.Texto;
        if (Correccion.Text.Replace("\r\n", "\n") != texto) Correccion.Text = texto;
        Restaurar.IsEnabled = Correcciones.ContainsKey(f.Numero);
        sincronizando = false;
    }

    private void EditarFila(object sender, TextChangedEventArgs e)
    {
        if (sincronizando || !(Muestra.SelectedItem is FilaSeparada f)) return;
        string texto = Correccion.Text.Replace("\r\n", "\n");
        if (texto == f.Original) Correcciones.Remove(f.Numero);
        else Correcciones[f.Numero] = texto;
        Restaurar.IsEnabled = Correcciones.ContainsKey(f.Numero);
        Programar();
    }

    private void Revertir(object sender, RoutedEventArgs e)
    {
        if (!(Muestra.SelectedItem is FilaSeparada f)) return;
        Correcciones.Remove(f.Numero);
        Actualizar();
    }

    private void Confirmar(object sender, RoutedEventArgs e)
    {
        if (analisis == null || espera.IsEnabled) return;
        var nombres = Titulos.Take(analisis.Cantidad).Select(t => t.Text.Trim()).ToArray();
        if (nombres.Any(string.IsNullOrWhiteSpace) || nombres.Distinct(StringComparer.CurrentCultureIgnoreCase).Count() != nombres.Length)
        {
            Estado.Text = "Cada columna nueva necesita un título distinto y sin dejarlo vacío.";
            return;
        }
        try
        {
            var nueva = EdicionLista.AplicarSeparacion(original, Columna, analisis, !Reemplaza);
            var todos = EdicionLista.Titulos(nueva);
            Array.Copy(nombres, 0, todos, Insercion, nombres.Length);
            Resultado = EdicionLista.Renombrar(nueva, todos);
            DialogResult = true;
        }
        catch (ArgumentException ex) { Estado.Text = ex.Message; }
    }
}
