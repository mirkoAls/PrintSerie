using System;
using System.Collections.Generic;
using System.Linq;
using ImpresionMasiva.Modelo;

namespace ImpresionMasiva;

public partial class VentanaPrincipal
{
    private sealed class EstadoHoja
    {
        public Campo[] Datos;
        public int Seleccion;
    }

    private readonly List<EstadoHoja> deshacerHoja = new(), rehacerHoja = new();
    private EstadoHoja antesDeMover;
    private object controlAnterior;
    private DateTime ultimaEdicion;
    private bool restaurando;

    private EstadoHoja CapturarHoja() => new()
    {
        Datos = certificado.Campos.Select(c => c.Copiar()).ToArray(),
        Seleccion = Campos.SelectedIndex
    };

    private void LimpiarHistorialHoja()
    {
        deshacerHoja.Clear();
        rehacerHoja.Clear();
        controlAnterior = null;
        antesDeMover = null;
    }

    private void RecordarHoja(EstadoHoja estado = null, object agrupar = null)
    {
        if (restaurando || cargando || paso != 3) return;
        var ahora = DateTime.UtcNow;
        if (agrupar == null || agrupar != controlAnterior || (ahora - ultimaEdicion).TotalMilliseconds > 750)
        {
            deshacerHoja.Add(estado ?? CapturarHoja());
            if (deshacerHoja.Count > 60) deshacerHoja.RemoveAt(0);
        }
        controlAnterior = agrupar;
        ultimaEdicion = ahora;
        rehacerHoja.Clear();
    }

    private void RecuperarHoja(bool deshacer)
    {
        var origenHistorial = deshacer ? deshacerHoja : rehacerHoja;
        if (origenHistorial.Count == 0) return;
        (deshacer ? rehacerHoja : deshacerHoja).Add(CapturarHoja());
        var estado = origenHistorial.Last();
        origenHistorial.RemoveAt(origenHistorial.Count - 1);
        restaurando = true;
        controlAnterior = null;
        try
        {
            Campos.SelectedIndex = -1;
            certificado.Campos.Clear();
            certificado.Campos.AddRange(estado.Datos);
            Campos.Items.Refresh();
            Campos.SelectedIndex = estado.Seleccion;
            Vista.Focus();
            Refrescar();
        }
        finally { restaurando = false; }
    }

    private void ExplicarVista()
    {
        int cantidad = seleccion.Count(s => s);
        bool variable = certificado.Campos.Any(c => c.Columnas.Count > 0);
        string total = cantidad == 1 ? "1 certificado" : $"{cantidad} certificados";
        if (paso == 2)
            ExplicacionVista.Text = "Esta hoja sirve de guía. En el siguiente paso podrás colocar nombres, logos y firmas.";
        else if (paso == 3)
            ExplicacionVista.Text = (certificado.Campos.Count == 0
                ? "Coloca los datos una sola vez para toda la lista."
                : variable ? "Ves un ejemplo. Usa ‹ y › para ver cómo cambian los datos."
                           : "Solo hay elementos fijos. Todas las copias se verán iguales.") +
                $" Se imprimirá un certificado por cada persona marcada ({cantidad} de {seleccion.Length}). Puedes cambiar la selección en «Imprimir».";
        else
            ExplicacionVista.Text = $"Imprimir enviará {total}, uno por cada fila marcada. La prueba solo imprime la vista actual." +
                (variable ? "" : " Todas las copias son iguales.");
    }
}
