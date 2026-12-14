using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using ImpresionMasiva.Controles;
using ImpresionMasiva.Datos;

namespace ImpresionMasiva;

public partial class VentanaPrincipal
{
    private sealed class CambioLista
    {
        public LecturaExcel Antes, Despues;
        public int InsertarEn;
        public bool Reemplaza;
        public int[] Orden;
        public int ColumnaOrdenada = -1;
        public ListSortDirection? Direccion;
        public int Extra => Despues.CantidadColumnas - Antes.CantidadColumnas;
    }

    private readonly Stack<CambioLista> anteriores = new(), siguientes = new();
    private DataGridCell origenCelda;
    private Point pulsacion;
    private const string instruccion = "Arrastra datos dentro de una fila o mueve columnas desde sus títulos. Pulsa un título para ordenar.";
    private int ColumnaActiva => Math.Max(0, Tabla.Columns.IndexOf(Tabla.CurrentCell.Column) - 1);

    private void IniciarLista(LecturaExcel datos)
    {
        LimpiarHistorialHoja();
        anteriores.Clear();
        siguientes.Clear();
        MostrarTabla(datos, 0, 0);
    }

    private void MostrarTabla(LecturaExcel datos, int fila, int columna)
    {
        var titulos = EdicionLista.Titulos(datos);
        bool reconstruir = Tabla.Columns.Count != titulos.Length + 1 ||
            Tabla.Columns.Where((c, i) => c.DisplayIndex != i).Any() ||
            !titulos.SequenceEqual(Tabla.Columns.Skip(1).Select(c => c.Header as string));
        if (reconstruir)
        {
            Tabla.ItemsSource = null;
            Tabla.Columns.Clear();
            Tabla.Columns.Add(new DataGridTextColumn { Header = "Fila", CanUserReorder = false, Binding = new Binding("Etiqueta"), MinWidth = 66 });
            for (int i = 0; i < titulos.Length; i++)
                Tabla.Columns.Add(new DataGridTextColumn
                {
                    Header = titulos[i], Binding = new Binding($"Valores[{i}]"),
                    MinWidth = 150, Width = new DataGridLength(1, DataGridLengthUnitType.Star)
                });
        }
        foreach (var c in Tabla.Columns) c.SortDirection = null;
        Columnas.ItemsSource = titulos;
        Tabla.ItemsSource = datos.Filas;
        DeshacerLista.IsEnabled = anteriores.Count != 0;
        AyudaLista.Text = titulos.Length == 1 ? "Usa «Separar columna…» si tienes varios datos en una misma celda." : instruccion;
        AyudaLista.Text += " Doble clic o F2 para editar sin cambiar el Excel.";
        int dudas = datos.Filas.Count(f => f.Revisar);
        if (dudas > 0) AyudaLista.Text = $"⚠ Filas para revisar antes de imprimir: {dudas}. " + AyudaLista.Text;
        if (datos.Filas.Count > 0 && titulos.Length > 0)
        {
            var item = datos.Filas[Math.Max(0, Math.Min(fila, datos.Filas.Count - 1))];
            var col = Tabla.Columns[Math.Max(0, Math.Min(columna, titulos.Length - 1)) + 1];
            Tabla.SelectedCells.Clear();
            Tabla.CurrentCell = new DataGridCellInfo(item, col);
            Tabla.SelectedCells.Add(Tabla.CurrentCell);
            if (Tabla.IsVisible) Tabla.ScrollIntoView(item, col);
        }
    }

    private void AplicarVersion(CambioLista cambio, bool volver, int fila, int columna)
    {
        if (cambio.Extra != 0) LimpiarHistorialHoja();
        var previa = Trabajo.Lista;
        var datos = volver ? cambio.Antes : cambio.Despues;
        // El índice visible cambia al ordenar. Cada marca pertenece a su fila original.
        var marcas = previa.Filas.Select((f, i) => (f.NumeroFila, elegida: seleccion[i]))
            .ToDictionary(p => p.NumeroFila, p => p.elegida);
        int persona = previa.Filas[actual].NumeroFila;
        seleccion = datos.Filas.Select(f => marcas[f.NumeroFila]).ToArray();
        actual = datos.Filas.Select(f => f.NumeroFila).ToList().IndexOf(persona);
        var nombres = EdicionLista.Titulos(datos);
        if (cambio.Orden != null || cambio.Extra != 0)
            ActualizarColumnas(cambio, volver, nombres);
        Trabajo.UsarLista(datos);
        Campos.Items.Refresh();
        MostrarTabla(datos, fila, columna);
        if (anteriores.Count > 0 && anteriores.Peek().Direccion.HasValue)
        {
            var activo = anteriores.Peek();
            Tabla.Columns[activo.ColumnaOrdenada + 1].SortDirection = activo.Direccion;
        }
    }

    private void ActualizarColumnas(CambioLista cambio, bool volver, string[] nombres)
    {
        // Mover una columna cambia su índice también en cada versión guardada del diseño.
        var historial = deshacerHoja.Concat(rehacerHoja).SelectMany(estado => estado.Datos);
        foreach (var campo in certificado.Campos.Concat(historial).Where(c => c.Columnas.Count > 0))
        {
            for (int i = 0; i < campo.Columnas.Count; i++)
            {
                int indice = campo.Columnas[i] - 1;
                if (cambio.Orden != null)
                    campo.Columnas[i] = 1 + (volver ? cambio.Orden[indice] : Array.IndexOf(cambio.Orden, indice));
                if (indice >= cambio.InsertarEn && cambio.Extra > 0)
                    campo.Columnas[i] += volver ? -cambio.Extra : cambio.Extra;
            }
            campo.Nombre = string.Join(" + ", campo.Columnas.Select(i => nombres[i - 1]));
        }
    }

    private void Registrar(LecturaExcel nueva, int fila, int columna, int insertarEn = -1, bool reemplaza = false, int[] orden = null)
    {
        var cambio = new CambioLista { Antes = Trabajo.Lista, Despues = nueva, InsertarEn = insertarEn, Reemplaza = reemplaza, Orden = orden };
        anteriores.Push(cambio);
        siguientes.Clear();
        AplicarVersion(cambio, false, fila, columna);
    }

    private void Deshacer(object sender, RoutedEventArgs e)
    {
        if (anteriores.Count == 0) return;
        var c = anteriores.Peek();
        if (c.Extra > 0 && certificado.Campos.SelectMany(campo => campo.Columnas)
            .Any(i => i > c.InsertarEn && i <= c.InsertarEn + c.Extra + (c.Reemplaza ? 1 : 0)))
        {
            AyudaLista.Text = "El certificado usa columnas que desaparecerían. Quita esos datos de la hoja antes de deshacer la separación.";
            return;
        }
        siguientes.Push(anteriores.Pop());
        AplicarVersion(c, true, FilaActiva(), ColumnaActiva);
    }

    private void Rehacer(object sender, RoutedEventArgs e)
    {
        if (siguientes.Count == 0) return;
        var c = siguientes.Peek();
        if (c.Orden != null && certificado.Campos.SelectMany(campo => campo.Columnas).Any(i => !c.Orden.Contains(i - 1)))
        {
            AyudaLista.Text = "El certificado ahora usa una columna que se quitaría. Revisa «Columnas y orden».";
            return;
        }
        if (c.Reemplaza && certificado.Campos.Any(campo => campo.Columnas.Contains(c.InsertarEn + 1)))
        {
            AyudaLista.Text = "El certificado ahora usa la columna original. Vuelve a separarla conservando el original.";
            return;
        }
        siguientes.Pop();
        anteriores.Push(c);
        AplicarVersion(c, false, FilaActiva(), ColumnaActiva);
    }

    private void AtajosLista(object sender, KeyEventArgs e)
    {
        if (Keyboard.Modifiers != ModifierKeys.Control || (e.Key != Key.Z && e.Key != Key.Y)) return;
        if (paso == 3)
        {
            if (Literal.IsKeyboardFocused && (e.Key == Key.Z ? Literal.CanUndo : Literal.CanRedo)) return;
            if (arrastre == null) RecuperarHoja(e.Key == Key.Z);
            e.Handled = true;
            return;
        }
        if (paso != 1 || Keyboard.FocusedElement is TextBox) return;
        if (e.Key == Key.Z) Deshacer(sender, e);
        else if (e.Key == Key.Y) Rehacer(sender, e);
        else return;
        e.Handled = true;
    }

    private int FilaActiva() => Math.Max(0, Tabla.Items.IndexOf(Tabla.CurrentCell.Item));
    private void Organizar(object sender, RoutedEventArgs e)
    {
        var dialogo = new OrganizarLista(Trabajo.Lista, certificado.Campos.SelectMany(c => c.Columnas)) { Owner = this };
        if (dialogo.ShowDialog() != true) return;
        int destino = Math.Max(0, Array.IndexOf(dialogo.Orden, ColumnaActiva));
        Registrar(dialogo.Resultado, 0, destino, orden: dialogo.Orden);
    }

    private void SepararColumna(object sender, RoutedEventArgs e)
    {
        var dialogo = new PrepararColumnas(Trabajo.Lista, Math.Max(0, ColumnaActiva),
            certificado.Campos.SelectMany(c => c.Columnas)) { Owner = this };
        if (dialogo.ShowDialog() != true) return;
        Registrar(dialogo.Resultado, FilaActiva(), dialogo.Insercion, dialogo.Insercion, dialogo.Reemplaza);
    }

    private void ColumnaMovida(object sender, DataGridColumnEventArgs e)
    {
        var orden = Tabla.Columns.Skip(1).OrderBy(c => c.DisplayIndex).Select(c => Tabla.Columns.IndexOf(c) - 1).ToArray();
        if (orden.SequenceEqual(Enumerable.Range(0, orden.Length))) return;
        var lista = Trabajo.Lista;
        int destino = e.Column.DisplayIndex - 1;
        // WPF aún está terminando el arrastre del encabezado. Reconstruir las columnas después de soltarlo.
        Dispatcher.BeginInvoke(new Action(() =>
        {
            if (Trabajo.Lista == lista)
                Registrar(EdicionLista.Reordenar(lista, orden), FilaActiva(), destino, orden: orden);
        }));
    }

    private void OrdenarTabla(object sender, DataGridSortingEventArgs e)
    {
        e.Handled = true;
        int columna = Tabla.Columns.IndexOf(e.Column) - 1;
        if (e.Column.SortDirection == ListSortDirection.Descending) columna = -1;
        bool desc = columna >= 0 && e.Column.SortDirection == ListSortDirection.Ascending;
        Registrar(EdicionLista.Ordenar(Trabajo.Lista, columna, desc), 0, columna);
        if (columna >= 0)
        {
            var cambio = anteriores.Peek();
            cambio.ColumnaOrdenada = columna;
            cambio.Direccion = desc ? ListSortDirection.Descending : ListSortDirection.Ascending;
            e.Column.SortDirection = cambio.Direccion;
        }
    }

    private void CambiarCeldas(int fila, int desde, int hasta)
    {
        if (fila < 0 || desde < 0 || hasta < 0 || desde == hasta || hasta >= Trabajo.Lista.CantidadColumnas) return;
        Registrar(EdicionLista.Intercambiar(Trabajo.Lista, fila, desde, hasta), fila, hasta);
    }


    private static DataGridCell Celda(object origen)
    {
        var nodo = origen as DependencyObject;
        while (nodo != null && !(nodo is DataGridCell))
            nodo = nodo is System.Windows.Media.Visual ? System.Windows.Media.VisualTreeHelper.GetParent(nodo)
                : LogicalTreeHelper.GetParent(nodo);
        return nodo as DataGridCell;
    }

    private FilaExcel filaEnMovimiento;
    private int columnaEnMovimiento;

    private void IniciarCelda(object sender, MouseButtonEventArgs e)
    {
        origenCelda = Celda(e.OriginalSource);
        pulsacion = e.GetPosition(Tabla);
        if (e.ClickCount == 2 && origenCelda != null)
            e.Handled = AbrirCelda(origenCelda);
    }

    private LecturaExcel listaEnEdicion;
    private int filaEditada, columnaEditada;

    private void TeclaTabla(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.F2 || !Tabla.CurrentCell.IsValid) return;
        var actualCelda = Tabla.CurrentCell;
        Tabla.ScrollIntoView(actualCelda.Item, actualCelda.Column);
        Tabla.UpdateLayout();
        var celda = Celda(actualCelda.Column.GetCellContent(actualCelda.Item));
        if (celda != null) e.Handled = AbrirCelda(celda);
    }

    private bool AbrirCelda(DataGridCell celda)
    {
        int columna = Tabla.Columns.IndexOf(celda.Column) - 1;
        if (columna < 0 || !(celda.DataContext is FilaExcel fila)) return false;
        origenCelda = null;
        listaEnEdicion = Trabajo.Lista;
        filaEditada = Tabla.Items.IndexOf(fila);
        columnaEditada = columna;
        TextoCelda.Text = fila.Valor(columna + 1);
        EdicionCelda.PlacementTarget = celda;
        EdicionCelda.Width = Math.Max(256, Math.Min(celda.ActualWidth, 620));
        EdicionCelda.IsOpen = true;
        return true;
    }

    private void EnfocarCelda(object sender, EventArgs e)
    {
        TextoCelda.Focus();
        TextoCelda.SelectAll();
    }

    private void TeclaEdicion(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter && e.Key != Key.Escape) return;
        e.Handled = true;
        FinalizarCelda(e.Key == Key.Enter);
    }

    private void FinalizarCelda(bool confirmar)
    {
        EdicionCelda.IsOpen = false;
        if (confirmar && Trabajo.Lista == listaEnEdicion)
        {
            var nueva = EdicionLista.EditarCelda(listaEnEdicion, filaEditada, columnaEditada, TextoCelda.Text);
            if (nueva != listaEnEdicion) Registrar(nueva, filaEditada, columnaEditada);
        }
        Tabla.Focus();
    }

    private void ArrastrarCelda(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed || origenCelda?.Column == null || origenCelda.Column.DisplayIndex == 0) return;
        var d = e.GetPosition(Tabla) - pulsacion;
        if (Math.Abs(d.X) < SystemParameters.MinimumHorizontalDragDistance &&
            Math.Abs(d.Y) < SystemParameters.MinimumVerticalDragDistance) return;
        filaEnMovimiento = origenCelda.DataContext as FilaExcel;
        columnaEnMovimiento = Tabla.Columns.IndexOf(origenCelda.Column) - 1;
        origenCelda = null;
        Mouse.Capture(null);
        try { DragDrop.DoDragDrop(Tabla, new DataObject("DatoDeLista", "celda"), DragDropEffects.Move); }
        finally { filaEnMovimiento = null; }
    }

    private int Destino(DragEventArgs e)
    {
        var destino = Celda(e.OriginalSource);
        if (filaEnMovimiento == null || destino?.Column == null || destino.DataContext != filaEnMovimiento) return -1;
        int indice = Tabla.Columns.IndexOf(destino.Column) - 1;
        return indice == columnaEnMovimiento ? -1 : indice;
    }

    private void SobreCelda(object sender, DragEventArgs e)
    {
        e.Effects = Destino(e) >= 0 ? DragDropEffects.Move : DragDropEffects.None;
        e.Handled = true;
    }

    private void SoltarCelda(object sender, DragEventArgs e)
    {
        int destino = Destino(e);
        if (destino >= 0) CambiarCeldas(Tabla.Items.IndexOf(filaEnMovimiento), columnaEnMovimiento, destino);
        e.Handled = true;
    }
}
