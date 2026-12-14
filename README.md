# PrintSerie

Programa de escritorio para **colocar datos, texto e imágenes en posiciones exactas de una hoja e imprimir la misma plantilla sobre muchos registros**, leyendo la lista desde un Excel.

Nació para eventos: a veces llegan 100 certificados ya impresos y falta añadir el cargo, el nombre y el apellido en el lugar justo. El mismo editor sirve para formularios, cartas y cualquier documento donde haya que repetir una impresión sobre papel preimpreso, o estampar una firma fija en varias hojas.

> **Estado:** en desarrollo. Esta es una versión temprana centrada en el recorrido principal (lista → plantilla → ubicar los datos → imprimir). Úsala con cuidado y revisa siempre una prueba en papel antes de un lote grande.

## Así se ve

El recorrido guía en cuatro pasos: **Tu lista → El certificado → Ubicar los datos → Imprimir**.

### 1. Tu lista
Importa las personas desde un Excel (una fila por persona, una columna por dato).

![Paso 1 — Tu lista](docs/capturas/paso1-lista.png)

### 2. El certificado
Carga el diseño en PDF, Word o imagen (o trabaja solo sobre las hojas ya impresas) y elige el tamaño de hoja.

![Paso 2 — El certificado](docs/capturas/paso2-certificado.png)

### 3. Ubicar los datos
Arrastra cada columna a su lugar sobre el certificado y ajusta fuente, tamaño y posición en milímetros.

![Paso 3 — Ubicar los datos](docs/capturas/paso3-ubicar.png)

### 4. Imprimir
Elige la impresora, marca a quiénes imprimir y confirma el lote, con prueba en papel y ajuste fino de posición.

![Paso 4 — Imprimir](docs/capturas/paso4-imprimir.png)

> Las capturas usan un certificado y datos de ejemplo (nombres ficticios).

## Qué resuelve que Word no hace cómodo

- **Calibración por impresora y bandeja**, separada del diseño, para acertar sobre papel preimpreso.
- **Lotes guardados** que se retoman desde la hoja N en el orden confirmado, aunque después cambie el Excel o la plantilla.
- **Validación de cada fila** antes de imprimir: textos que no entran, campos obligatorios vacíos, elementos fuera del área imprimible.
- **Firma u otro elemento fijo** repetido N veces sin necesidad de Excel.

## Requisitos

- **Windows 10 versión 1903 o posterior, o Windows 11.**
- **No necesita instalar nada más.** Usa .NET Framework 4.8, que ya viene con esas versiones de Windows.

## Descargar y usar

1. Ve a la página de **[Releases](https://github.com/mirkoAls/PrintSerie/releases/latest)**.
2. Descarga el `.zip` del programa.
3. Descomprímelo en una carpeta.
4. Abre **`ImpresionMasiva.exe`**. No hay instalador: es una carpeta que puedes copiar donde quieras.

> Windows puede mostrar un aviso de SmartScreen por ser un programa sin firmar: **Más información → Ejecutar de todos modos**.

## Cómo funciona (en corto)

1. **Crea una plantilla**: tamaño de hoja y los campos/bloques sobre la hoja, con su posición en milímetros.
2. **Calibra el perfil de impresión** (impresora, bandeja, papel) con una hoja de prueba, para acertar sobre el papel preimpreso.
3. **Importa el Excel**: eliges la pestaña y la fila de encabezados, y revisas la vista previa.
4. **Seleccionas las filas** y revisas el resumen (tramo, perfil, cómo cargar el papel, avisos).
5. **Confirmas el lote e imprimes.** El lote queda guardado y puedes reanudarlo desde cualquier hoja si algo falla.

## Privacidad de los datos

El programa **no envía nada a internet**. Los trabajos y sus datos (que pueden incluir datos de participantes) se guardan solo en la carpeta que elijas en tu equipo.

## Compilar desde el código (para desarrolladores)

Proyecto WPF en **C# / .NET Framework 4.8**. Única dependencia NuGet: [NPOI](https://github.com/nissl-lab/npoi) 2.7.6 (lectura de Excel).

Con Visual Studio 2022 (carga de trabajo *.NET desktop development*):

```powershell
git clone https://github.com/mirkoAls/PrintSerie.git
```

Abre `ImpresionMasiva.sln` y compila en **Release**, o desde línea de comandos con MSBuild:

```powershell
msbuild ImpresionMasiva.sln -t:Restore,Build -p:Configuration=Release
```

El ejecutable queda en `ImpresionMasiva/bin/Release/net48/`.

## Licencia

[MIT](LICENSE) — puedes usar, copiar y modificar el código, incluso con fines comerciales, manteniendo el aviso de copyright.
