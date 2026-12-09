# Impresión masiva con plantillas visuales

> **Estado:** congelado el 2026-12-09. Los próximos cambios salen de los resultados de la fase 0, no de más revisiones en papel.

## Objetivo

El programa coloca datos, texto e imágenes en posiciones precisas de una hoja y repite la impresión con distintos registros. El caso de origen surgió en eventos médicos: a veces llegaban 100 certificados ya impresos y faltaba añadir el cargo, el nombre y el apellido. El mismo editor sirve para formularios, cartas y otros documentos, y para repetir una firma en varias hojas.

### Por qué no alcanza con Word

La combinación de correspondencia de Word, con cuadros de texto ubicados en cm, ya imprime datos de Excel en posiciones fijas y permite imprimir del registro X al Y. Este programa se justifica por lo que Word no resuelve bien, y eso define la fase 1:

- Calibración por impresora y bandeja, separada del diseño, para acertar sobre papel preimpreso.
- Lotes guardados que se retoman desde la hoja N en el orden confirmado, aunque después cambien el Excel o la plantilla.
- Validación de cada fila antes de imprimir: textos que no entran, campos obligatorios vacíos, elementos fuera del área imprimible.
- Escaneo del original como guía del editor, sin imprimirlo.
- Firma u otro elemento fijo repetido N veces sin Excel.

## Fases

| Fase | Contenido | Condición para empezar |
| --- | --- | --- |
| **0 · Pruebas técnicas** | Inventario, texto en pantalla frente a papel, lectura de Excel, impresoras y papel preimpreso (T0, T2, T3, T4). | — |
| **1A · Mínimo usable** | El recorrido principal para un escenario concreto: **una estación, una impresora, un .xlsx y 100 certificados preimpresos**. Excel con identidad, plantilla reutilizable, campos y bloques, firma, calibración, lotes, reanudación e intentos. | Fase 0 cerrada. |
| **1B · Completar la fase 1** | Escaneo como guía, .xls, celdas combinadas, formato de fechas, emparejamiento con sugerencias al recargar, trabajo en varias estaciones (bloqueo y detección de copias), recordatorio de respaldo, correcciones en la vista previa, orden visual de los elementos, deshacer. | 1A validada en papel. |
| **2 · Ampliación** | Documento completo con fondo, separación de celdas, plantillas por grupo, conflictos de valores al recargar, superposiciones, copias corregidas. | Fase 1 usada en un evento real y prueba T1 (PDF) cerrada. |
| **Quizás** | Corrección de perspectiva, carga directa de Word, varias hojas por registro, doble cara, varios registros por hoja. | Solo si un uso real lo pide. |

- Lo que no indica fase pertenece a la 1A.
- La 1A incluye solo lo que necesita su escenario. Si T0 muestra que los organizadores mandan .xls, que los certificados llevan fecha o que se usan varias estaciones, esa parte sube de la 1B a la 1A.
- La 1A se estima al cerrar la fase 0, contra la fecha del próximo evento. Si no entra, se recorta la 1A, no las pruebas.

## Recorrido principal

Es el camino de punta a punta del caso de origen. Las pantallas se diseñan en este orden.

**Preparación** (una vez por diseño y por impresora):

1. Crear la plantilla: tamaño de hoja, campos y bloques sobre la hoja en blanco, firma. Guardarla como archivo reutilizable.
2. Crear y calibrar el perfil de impresión: impresora, bandeja, papel y cómo se carga.

**En cada evento:**

3. Crear un trabajo, cargar la plantilla y elegir el perfil activo.
4. Importar el Excel: pestaña, fila de encabezados e identidad. Revisar la vista previa.
5. Revisar los pendientes: corregirlos en el Excel y recargarlo, o excluirlos.
6. Seleccionar las filas.
7. Revisar el resumen: tramo, perfil, cómo cargar el papel y avisos.
8. Cargar el papel como indica el resumen, confirmar el lote e imprimir. Si la impresora es compartida, usar la bandeja manual, avisar a quienes la usan y retirar el papel preimpreso al terminar.
9. Cuando termina de salir el papel, verificar el intento.
10. Reponer las hojas dañadas o seguir desde la última buena.

Si quien imprime en el evento no es quien conoce el programa, la preparación (pasos 1 y 2) la hace otra persona antes, y el operador sigue los pasos 3 a 10. Quién opera es una decisión abierta.

## Fase 0 · Pruebas técnicas

Cada prueba termina en una decisión o en un dato que el plan necesita. Se hacen en la estación más vieja prevista y con las impresoras reales.

- **T0 · Inventario.** Por estación: versión de Windows, impresoras, drivers, y las bandejas que se usan con papel preimpreso con el nombre que tienen en el driver. Confirma que todas cumplen el requisito mínimo. Recoger también qué formato de Excel mandan los organizadores, si los certificados llevan fecha y cuántas estaciones se usan en un evento.
- **T2 · Pantalla frente a papel.**
  - Componer `María José De la Cruz` en Arial 14 con un ancho máximo, con el lienzo en `TextFormattingMode.Ideal`. Anotar el ancho que calcula el programa e imprimirlo en dos impresoras. Imprimir también una línea de 100 mm. La diferencia de ancho debe ser ≤ 0,3 mm y la línea debe medir 100 ± 0,5 mm.
  - Generar un XPS con las fuentes que se van a usar y comprobar que se incrustan (algunas fuentes lo prohíben por licencia) y que el XPS se ve igual en una estación que no tiene esas fuentes.
  - Confirma que lo que mide WPF coincide con el papel y que los lotes se pueden guardar en XPS.
- **T3 · Excel.** Leer un .xlsx y un .xls con título en las primeras filas y encabezados en la fila 4, una columna intermedia vacía, un identificador guardado como número 125 con formato `00000`, una fecha con el formato de fecha estándar de Excel (el que cambia según la configuración regional), una fecha guardada como texto, una celda combinada en vertical, una fórmula, una fila oculta, filas vacías, una fila de totales al final, espacios de más y un salto de línea dentro de una celda. Repetir con el archivo abierto en Excel y con cambios sin guardar. Hacerlo en una estación con la configuración regional real. Decide la librería y confirma cómo llegan las fechas.
- **T4 · Impresora y papel.**
  - **Origen:** imprimir marcas en posiciones conocidas y medir desde el borde físico dónde cae el 0,0 de cada impresora. No se asume nada del driver.
  - **Bandeja:** elegir cada bandeja que se usa (incluida la manual) por su nombre, leyendo las opciones del driver con `GetPrintCapabilitiesAsXml`, y comprobar que el papel sale por esa bandeja.
  - **Tamaño personalizado:** comprobar si cada driver lo acepta.
  - **Variación de la impresora:** 10 hojas seguidas de la misma bandeja; cuánto varía la posición de una hoja a otra.
  - **Variación del papel preimpreso:** en 10 hojas del paquete real, medir dónde cae la línea preimpresa respecto del borde.
  - Con estos datos se completa el presupuesto de tolerancia (ver Precisión).

### Antes de la fase 2

- **T1 · PDF.** Renderizar un PDF A4 a 300 dpi con cada candidata (ver Tecnología): tiempo por página, memoria, tamaño en disco de un lote de 100 hojas con ese fondo, e impresión en papel. Decide la librería y si el modo completo es viable en las estaciones.

## Tecnología

- **Requisito mínimo:** Windows 10 versión 1903 o posterior, o Windows 11.
- **Lenguaje y runtime:** C# con **.NET Framework 4.8**, que esas versiones de Windows ya traen instalado, así que el programa no necesita instalar ningún runtime. Se descarta 4.5: no aporta compatibilidad con Windows 10 y limitaría las librerías a versiones viejas. Con Windows 10 como mínimo también sería viable .NET 10, pero exige instalar su runtime o distribuirlo con el programa; 4.8 ya viene con Windows. [Microsoft — Versiones y dependencias de .NET Framework](https://learn.microsoft.com/es-es/dotnet/framework/install/versions-and-dependencies)
- **Interfaz:** WPF. Trabaja en unidades independientes del dispositivo (1 mm = 96 / 25,4 unidades) y mide el texto igual en pantalla y en la impresora, que es lo que necesita la validación de desbordes. El lienzo de la hoja usa siempre `TextFormattingMode.Ideal`; el modo `Display`, que da texto más nítido en pantalla, ajusta los anchos a píxeles y rompe la coincidencia con el papel.
- **Impresión:** con WPF (XPS).
  - La bandeja se elige por su nombre a partir de las opciones que publica cada driver (`GetPrintCapabilitiesAsXml`), porque `PrintTicket.InputBin` solo ofrece valores genéricos (AutoSelect, Manual, Cassette…).
  - El tamaño de papel personalizado depende de cada driver; si no lo acepta, se avisa al crear el perfil.
  - Los lotes se generan página por página, con un paginador que crea cada página al pedirla y la libera, para no tener 1.000 páginas en memoria.
- **Excel:** con una librería, sin Interop, para no depender de que Office esté instalado. Candidatas con licencia libre: NPOI (Apache 2.0; lee .xls y .xlsx y entrega el texto tal como lo muestra Excel) y ExcelDataReader (MIT). Se elige con T3.
- **PDF de fondo (fase 2):** .NET Framework no renderiza PDF. Candidatas:
  - `Windows.Data.Pdf`, incluido en Windows 10 y 11, usable desde .NET Framework 4.8 con el paquete `Microsoft.Windows.SDK.Contracts`. No agrega licencias ni DLL nativas.
  - PDFium (licencia BSD/Apache) mediante un envoltorio mantenido.
  - Se evitan MuPDF y Ghostscript (AGPL) salvo que se acepte esa licencia. PDFsharp no sirve porque no renderiza.
  - En WPF el fondo PDF se imprime siempre como imagen de 300 dpi, no como vectorial. T1 mide lo que eso cuesta en tiempo, memoria y disco.

## Archivos

Un trabajo es una **carpeta**, no un zip, porque su estado cambia en cada impresión y no conviene reescribir escaneos y fondos cada vez.

| Parte | Contenido |
| --- | --- |
| `trabajo.json` | Borrador: datos importados, identidad de los registros, selección, pendientes, plantillas copiadas y la carpeta donde se guardó por última vez. Se escribe a un temporal en la misma carpeta y se reemplaza con `File.Replace` (en .NET Framework 4.8, `File.Move` no reemplaza un archivo existente). La primera vez, cuando `trabajo.json` todavía no existe, se usa `File.Move`, porque `File.Replace` falla sin un archivo de destino. |
| `recursos/` | Escaneos, fondos y firmas. Cada archivo se nombra según su contenido y nunca se sobrescribe: reemplazar una firma agrega un archivo nuevo, y los lotes anteriores siguen apuntando al suyo. |
| `lotes/0001/` | `lote.json` (datos confirmados, orden, numeración, plantilla usada, tamaño de papel y orientación) y `paginas.xps` (las páginas compuestas, **sin** ajuste de calibración). |
| `intentos/` | Un archivo pequeño por intento, escrito a un temporal y renombrado, para no reescribir nada grande al imprimir. |
| `trabajo.lock` | (1B) Estación que tiene el trabajo abierto para escribir. |

- **Confirmar un lote de una sola vez.** El lote se escribe completo en una carpeta temporal dentro de `lotes/` y se renombra al terminar. Solo cuentan las carpetas completas; una temporal que quedó de un corte se descarta al abrir el trabajo. La carpeta `lotes/` es lo único que dice qué lotes existen: `trabajo.json` no los lista, y el historial de cada registro se obtiene de los lotes.
- **Mover, no copiar.** Un trabajo se mueve a otra carpeta o estación; no se copia. Dos copias en uso tienen historiales separados, y el aviso de repetidos de una no ve los lotes de la otra.
- **(1B) Detección de copias.** Si un trabajo se abre desde una carpeta distinta de la última donde se guardó, el programa pregunta si se movió o si es una copia; si es una copia, la abre en solo lectura.
- **Respaldo.** Exportar el trabajo como un zip a otro disco o a la red. Un respaldo se restaura solo si el original se perdió. (1B) Si hay lotes confirmados desde el último respaldo, el programa lo recuerda al cerrar el trabajo.
- **(1B) Varias estaciones.** Una sola estación escribe. Si otra abre el trabajo mientras está bloqueado, lo abre en solo lectura: ve los lotes, pero no imprime ni modifica. Si el bloqueo quedó de un cierre inesperado, ofrecer tomarlo después de confirmar que nadie más lo está usando. Una misma estación puede mandar tramos a dos impresoras.
- **Plantilla reutilizable.** Un archivo aparte (zip con JSON y recursos), que se escribe pocas veces. Al usarla en un trabajo se **copia** dentro del trabajo, así que editar después el archivo de plantilla no cambia trabajos existentes. Para usar la versión nueva, se vuelve a cargar la plantilla en ese trabajo. Para el evento siguiente se parte de la plantilla, no de una copia del trabajo anterior.
- **Lotes:** no cambian. Reimprimir usa `paginas.xps`, que lleva las fuentes incrustadas, así que no depende de las fuentes instaladas ni de la versión del programa. `lote.json` y los recursos sirven para corregir una copia (fase 2).

## Glosario

- **Trabajo:** carpeta que reúne todo lo de un encargo: datos importados, plantillas, selección, lotes e intentos. Su parte editable es el **borrador**.
- **Plantilla:** tamaño y orientación de la hoja, guía o fondo, y elementos con su posición y formato. Dentro de un trabajo, cada plantilla es una copia.
- **Elemento:** campo (una columna), bloque (varias columnas en una línea), texto fijo o imagen.
- **Registro:** una fila del Excel, o una copia cuando se trabaja sin Excel. En esta versión, un registro ocupa una hoja.
- **Identidad de un registro:** lo que permite reconocerlo después de recargar el Excel: el valor de la columna identificador, si se eligió una, o el de las columnas de identidad.
- **Lote:** conjunto confirmado de hojas numeradas de 1 a N, con sus páginas guardadas en XPS, la copia de los datos y la plantilla, y su tamaño de papel y orientación. No cambia después de confirmarlo. Imprimir una sola fila también crea un lote, de una hoja; una impresión de prueba no.
- **Tramo:** las hojas de un lote que se mandan a imprimir: todas, desde la hoja N, un rango o una sola.
- **Intento:** cada vez que se manda un tramo a la impresora.
- **Perfil de impresión:** impresora + bandeja + tamaño de papel + orientación, con su área imprimible, su ajuste de calibración en X e Y, la indicación de cómo se carga el papel y si la impresora es compartida. El trabajo tiene un **perfil activo**, que es el que usa la validación.

No se usa la palabra "envío": un grupo que necesita otro papel es un lote propio, y cada vez que se manda algo a la impresora es un intento.

### Estados

- **Registro:** Listo · Pendiente (con su motivo) · Sin identificar (después de recargar el Excel, no se sabe con certeza a qué registro anterior corresponde). Además, la lista muestra en qué lotes está incluido cada registro.
- **Lote:** una vez confirmado no cambia. Las correcciones posteriores van al borrador o a un lote nuevo.
- **Intento:** se guarda antes de mandarlo a la impresora y queda **sin verificar** hasta que el usuario indica cómo salió: Completo, Parcial (última hoja buena: N) o Fallido. En cualquiera de los tres se pueden indicar además las hojas dañadas. Se puede verificar más tarde, pero antes de mandar otro tramo del mismo lote hay que verificar los anteriores.

## Avisos y confirmaciones

Para que los avisos sigan protegiendo, se reducen al mínimo:

- Lo que afecta a un registro lo deja **pendiente** con su motivo, o **sin identificar** si es un problema de identidad al recargar el Excel; no abre un diálogo.
- Antes de imprimir hay una sola pantalla de **resumen**: primera y última hoja del tramo, registros asociados, total de hojas, perfil de impresión, cómo cargar el papel y la lista de avisos.
- **Bloquean hasta resolverse:**
  - una fuente que falta, al componer un lote nuevo;
  - intentos anteriores del mismo lote sin verificar;
  - un perfil cuyo tamaño de papel u orientación no coincide con el del lote;
  - elementos que quedan fuera del área imprimible física del perfil elegido (ver Precisión).
- **Piden marcar una casilla en el resumen:** registros que ya están en otro lote, y cambios en la estructura del Excel (encabezados o cantidad de columnas) que afectan a la plantilla.
- **Solo informan:** filas ocultas, celdas combinadas en vertical (1B), Excel leído en su última versión guardada, saltos de línea reemplazados por espacios, e impresora compartida (cargar el papel preimpreso justo antes de imprimir y retirarlo al terminar).
- Si algo cambia con el resumen abierto (datos, selección, orden, plantilla, modo o perfil), el resumen se recalcula y las casillas se desmarcan.

## Precisión

- Las posiciones se miden desde el borde físico del papel (esquina superior izquierda), no desde el área imprimible.
- No se asume dónde pone el driver el 0,0. T4 lo mide, y cualquier corrimiento del driver queda absorbido por el ajuste de calibración.
- **Área imprimible.** `PageImageableArea` da la zona que puede imprimir cada perfil, medida sobre la hoja física. Como después de calibrar cada elemento sale donde dice el diseño, se compara la posición del diseño con esa zona, **sin sumar el ajuste**: el ajuste también corrige el 0,0 del driver, y sumarlo mezclaría dos sistemas de coordenadas.
- El programa nunca escala la salida. Si la línea de 100 mm de la hoja de calibración no mide 100 mm, el driver está escalando y se corrige en la configuración del driver.
- **Tolerancia necesaria:** lo que admite el certificado sin que se note, medido respecto a la línea o zona preimpresa donde va el dato, no respecto al borde. Es una decisión (propuesta: **±1 mm**) y no se ajusta según lo que logre el equipo.
- **Tolerancia lograda:** lo que consiguen la impresora, el papel y la calibración. Sale del presupuesto de tolerancia:

  | Fuente | De dónde sale |
  | --- | --- |
  | Ubicación de la línea preimpresa en el diseño | Medición en 3 hojas del paquete (ver Hoja y guía). |
  | Variación del papel preimpreso | T4. |
  | Variación de la impresora | T4. |
  | Error del ajuste de calibración | Medición con regla (alrededor de ±0,5 mm por medida), reducida al promediar 3 hojas. |

  Las fuentes son independientes, así que se combinan con la raíz cuadrada de la suma de sus cuadrados, no sumándolas en el peor caso: cuatro fuentes de ±0,5 mm dan ±1 mm, no ±2 mm. Se calcula al cerrar T4. Si la tolerancia lograda supera la necesaria, no se baja la exigencia: se prueba otra bandeja u otro papel, y si aun así no alcanza, se decide antes del evento con ese dato a la vista.
- El ajuste de calibración solo corrige el desplazamiento en X e Y. La escala depende del driver y la inclinación depende del arrastre del papel; ninguna de las dos se corrige con el ajuste.

## Modos de impresión

| Modo | Fase | En el editor | En el papel |
| --- | --- | --- | --- |
| **Añadir datos a hojas preimpresas** | 1A | Hoja en blanco con reglas en mm; desde la 1B, también el escaneo del original como guía. | Solo los elementos añadidos. |
| **Imprimir el documento completo** | 2 | El diseño cargado como fondo y los elementos encima. | El fondo y los elementos juntos, sobre papel en blanco. |

Ambos modos usan el mismo editor y la misma función de composición. La vista **Lo que saldrá impreso** usa esa misma composición.

### Impresión rápida sin Excel

Para estampar una firma u otro elemento fijo: elegir el papel y el modo, colocar el elemento, indicar la cantidad de copias, hacer una prueba con **Imprimir prueba** y confirmar. Cada copia es una hoja numerada del lote. Los controles de importación y revisión de registros aparecen solo cuando se carga una lista.

## Hoja y guía

- Elegir tamaño y orientación: A4, Carta o un ancho y alto personalizados. Si se cambian con elementos ya colocados, se conservan sus coordenadas en mm desde la esquina superior izquierda. Los elementos que quedan fuera del área imprimible del perfil activo dejan pendientes las filas hasta ajustarlos.
- Sin escaneo: hoja en blanco a las medidas elegidas. Se mide el original con una regla y se coloca un campo, por ejemplo, a 30 mm del borde izquierdo y 95 mm del borde superior. Si el dato va sobre una línea preimpresa, medir esa línea en 3 hojas del paquete y usar el promedio, porque las hojas no son todas iguales.
- **1B:** con escaneo, el tamaño real sale de la resolución (dpi) que el escáner guarda en el archivo. Si el archivo no la trae o trae un valor genérico (72 o 96 dpi), se recorta la imagen a los bordes del papel y se escala al tamaño de hoja elegido. En este modo el escaneo es solo guía y no se imprime.
- **Fase 2:** enderezar el escaneo unos pocos grados.
- **Fase 2:** en el modo completo, cargar el fondo como imagen o PDF. El tamaño de página del PDF sugiere las medidas. Una imagen toma su tamaño físico de su resolución; avisar si al tamaño de impresión queda por debajo de 150 dpi.
- **Quizás:** corrección de perspectiva con las cuatro esquinas, para fotos tomadas con el celular.
- **Quizás:** carga directa de Word. Mientras tanto, se exporta a PDF desde Word y se revisa antes de colocar los campos.

## Excel y datos

### Fase 1A

- Leer .xlsx. Si el archivo está abierto en Excel, se lee su última versión guardada y se avisa de que los cambios sin guardar no entran. Si no se puede leer, pedir que se cierre Excel.
- Elegir la pestaña y la **fila de encabezados**, que no siempre es la 1: los organizadores suelen poner títulos o logos arriba. También se puede indicar que no hay encabezados. Los datos empiezan en la fila siguiente.
- Las filas completamente vacías se ignoran. La vista previa muestra las primeras y las últimas filas, para excluir a mano títulos sobrantes o filas de totales.
- Las columnas se identifican por su posición original. **Columna 1** es A, **Columna 2** es B y **Columna 3** sigue siendo C aunque B esté vacía. Los encabezados son solo referencia visual.
- **Identidad.**
  - Al importar se elige, si existe, una columna identificador (DNI, código de inscripción); se recomienda siempre. Una fila con el identificador vacío queda pendiente.
  - Sin identificador, se eligen las **columnas de identidad**; por defecto, las que usa la plantilla (por ejemplo, nombre y apellido). Los cambios en otras columnas, como "pagó" u "observaciones", no afectan a la identidad.
  - Dos filas con la misma identidad en una importación quedan pendientes por duplicado hasta excluir una o corregir el Excel.
- Leer el texto tal como lo muestra Excel (valor más formato de celda). Un 125 con formato `00000` se imprime `00125`. Si el valor perdió información en la fuente (por ejemplo, se guardó 125 sin formato), se corrige en el Excel.
- **Limpieza.** Se quitan los espacios al principio y al final y los espacios dobles. En los campos de una línea, un salto de línea dentro de la celda (Alt+Enter) se reemplaza por un espacio, y se ve en la vista previa.
- **Fechas.** Una fecha guardada como texto se imprime siempre tal cual, porque no se puede saber si es día/mes o mes/día. Elegir el formato de las fechas es de la 1B; sube a la 1A si los certificados del evento llevan fecha, porque el formato de fecha estándar de Excel depende de la configuración regional y no se lee de forma confiable.
- Fórmulas: se usa el último valor calculado.
- Filas ocultas: se importan, se marcan y quedan **sin seleccionar** por defecto, porque los organizadores suelen ocultar a quienes cancelaron.
- Formato de cada campo de texto: tal cual o en MAYÚSCULAS.
- **Recargar el Excel.** Los registros se reconocen por su identidad, no por su posición; el historial de lotes y los pendientes siguen a la identidad.
  - Una identidad que no coincide con ninguna anterior es un registro nuevo.
  - Si además desapareció un registro anterior que ya estaba en un lote, se muestra la lista de los desaparecidos, y los registros nuevos quedan pendientes hasta que el usuario confirme que de verdad son nuevos.
  - Si una identidad coincide con varios registros anteriores, quedan **sin identificar** y no se pueden imprimir hasta resolverlo.
  - Si cambiaron los encabezados o la cantidad de columnas, se muestra qué valor toma cada campo y se pide la casilla en el resumen. Lo mismo al usar una plantilla con un Excel nuevo.

### Fase 1B

- Leer .xls, si no subió a la 1A.
- Celdas combinadas: el valor queda en la primera celda y las demás quedan vacías. Si la combinación es vertical (abarca varias filas), avisar con la lista de filas afectadas. En la 1A no hay aviso específico: esas celdas se tratan como cualquier campo vacío.
- Elegir el formato de cada campo de fecha, por ejemplo `08/12/2026` o `8 de diciembre de 2026`, sin depender de cómo la guardó Excel.
- **Emparejamiento al recargar.** Si desaparecieron registros que ya estaban en un lote y aparecieron otros, el programa sugiere para cada desaparecido el registro nuevo más parecido (el que tiene más columnas iguales). El usuario confirma cada par o lo marca como distinto.
- Corregir una fila desde la vista previa. La corrección vale para este trabajo, se guarda junto con el valor original y el Excel no se modifica.
- Al recargar el Excel, una corrección se conserva si su registro se reconoce por identidad y el valor original de esa celda no cambió. Las demás se muestran en una lista para revisarlas.

### Fase 2

- Leer CSV.
- Elegir el formato de los números en cada campo.
- **Separar valores de una celda.** Revisar varias filas, proponer un separador cuando haya un patrón y pedir confirmación; si el patrón es ambiguo, pedir el signo. Mostrar el texto original junto al resultado antes de aplicarlo. Conservar los campos vacíos en su posición: `María José||Dra.` deja vacío el segundo campo. Marcar las filas que generan una cantidad inesperada de campos y permitir corregirlas desde la vista previa. No separar nombres y apellidos compuestos cuando los espacios son la única pista. Las partes se muestran como **Columna 2 · Parte 1** y **Columna 2 · Parte 2**, y C sigue siendo **Columna 3**. Mientras esto no exista, la separación se hace en Excel con "Texto en columnas".
- La regla de separación se guarda con la plantilla. Si se cambia al preparar un trabajo, mostrar con ejemplos qué valor tomaba cada campo y cuál tomaría con la nueva regla, y pedir que se confirmen los campos afectados.
- **Conflictos de valores al recargar.** Si un valor cambió en el Excel y también tiene una corrección, y ambos difieren del original, mostrar los dos y pedir que se elija uno. Si el nuevo valor ya coincide con la corrección, usarlo.

## Colocación de elementos

### Fase 1A

Se puede arrastrar una columna como campo independiente, repetirla en varias partes de la hoja o combinarla con otras en un bloque. La plantilla controla el orden de impresión y el Excel conserva el suyo.

| Columna 1 | Columna 2 | Columna 3 |
| --- | --- | --- |
| María José | De la Cruz | Dra. |

El bloque **Columna 3 → Columna 1 → Columna 2** imprime **Dra. María José De la Cruz**.

- **Coordenadas.** En los textos, `X` es el punto de anclaje (izquierda, centro o derecha) e `Y` es la **línea base**, donde se apoyan las letras. Así, al reducir la letra, el texto sigue apoyado sobre la línea preimpresa. En las imágenes, `X` e `Y` son la esquina superior izquierda.
- En cada bloque se pueden ajustar el espacio entre valores, la fuente, el tamaño, el anclaje y el ancho máximo. Las reglas muestran las coordenadas mientras se arrastra, y `X` e `Y` se pueden editar en mm. Las posiciones se guardan respecto a la hoja y se conservan al cambiar el zoom.
- Anclado por el centro, `Ana Paz` y `María José De la Cruz` quedan centrados en el mismo punto.
- Los espacios y signos se asocian al campo opcional que acompañan. En `Cargo, Nombre Apellido`, si el cargo es opcional y está vacío, se imprime `Nombre Apellido` sin la coma. Si el cargo es obligatorio y está vacío, la fila queda pendiente.
- Añadir texto fijo e imágenes, incluida una firma, con su tamaño y posición.
- **Validación de cada fila.** Componer la fila y medir sus elementos. Si un texto no entra en su ancho máximo, reducir la letra hasta el tamaño mínimo configurado; si aún no entra, la fila queda pendiente. Los elementos fuera del área imprimible del perfil activo y los campos obligatorios vacíos también dejan la fila pendiente. Validar otra vez después de cada corrección y al cambiar el perfil activo.
- **Fuentes.** Al abrir un trabajo o una plantilla, comprobar que sus fuentes estén instaladas. Si falta una, no se pueden confirmar lotes nuevos hasta elegir un reemplazo. Los lotes ya confirmados no se ven afectados, porque guardan sus páginas.
- Una plantilla por lote. Para imprimir un grupo con otro diseño, filtrarlo, seleccionarlo y confirmar un lote aparte con esa plantilla.
- Guardar la plantilla dentro del trabajo y como archivo reutilizable (ver Archivos), con el tamaño de hoja, la orientación, la guía o el fondo, los elementos, sus posiciones y su formato.

### Fase 1B

- Guardar el orden visual de los elementos. Permitir moverlos hacia delante o hacia atrás y seleccionarlos en la hoja o en una lista, para editar un texto aunque lo tape la firma.
- Deshacer y rehacer en el editor.

### Fase 2

- Salto de línea dentro de un bloque. La `Y` sigue siendo la línea base de la primera línea.
- **Superposiciones.** Señalar los elementos que se superponen. Una superposición intencional, como la firma sobre su línea, se acepta una vez en la plantilla, para ese par de elementos, y no vuelve a avisar en cada fila. Por cada fila solo se avisan las superposiciones nuevas causadas por los datos, como un nombre largo que invade la firma.
- **Plantillas por grupo.** Asignar una plantilla a varias filas seleccionadas o a todas las filas con un valor en una columna (por ejemplo, `Presentador` en la columna 3). Cada registro tiene una sola plantilla efectiva. Si dos asignaciones por grupo chocan en un registro, mostrar ambas y dejarlo pendiente hasta que se elija una. Mostrar cuántas hojas corresponden a cada plantilla. Si los grupos usan papeles preimpresos distintos, cada grupo se confirma como un lote propio, para cambiar el papel entre lotes.

## Guardar y reabrir el trabajo

El trabajo se guarda en su carpeta (ver Archivos). Como los recursos están copiados dentro, al reabrirlo se recupera todo aunque se hayan movido o borrado los archivos originales. Si se sustituye un recurso en el editor, se actualiza la vista previa. Confirmar un lote no cierra el trabajo: sigue disponible para preparar otro lote o corregir los pendientes.

## Calibración

1. Elegir el perfil de impresión: impresora, bandeja (por su nombre en el driver), tamaño de papel y orientación. Mostrar qué parte de la hoja puede imprimir esa configuración. Indicar si la impresora es compartida; en ese caso, preferir la bandeja manual para el papel preimpreso, para que los documentos de otras personas no salgan sobre los certificados.
2. Imprimir la hoja de calibración en **3 hojas** de papel común: dos cruces en posiciones conocidas y alejadas entre sí, reglas en mm junto a los bordes y una línea de 100 mm.
3. En las 3 hojas, medir la distancia de la cruz 1 a los bordes izquierdo y superior; en una de ellas, medir también la cruz 2 y la línea. El usuario ingresa las medidas y **el programa calcula el ajuste** con el promedio de las 3 hojas y muestra cuánto variaron; el usuario no tiene que razonar el signo. Si la cruz 2 da un ajuste distinto del de la cruz 1 por más que la tolerancia necesaria, o la línea no mide 100 mm, el problema es de escala o de arrastre y no se corrige con el ajuste (ver Precisión).
4. Repetir la prueba con el ajuste aplicado hasta que la cruz 1 caiga en su posición.
5. Guardar en el perfil **cómo se carga el papel**: cara hacia arriba o hacia abajo y qué borde entra primero, con un dibujo. Se muestra en el resumen antes de cada tramo, porque cargar mal el papel arruina un lote entero.
6. El ajuste se guarda en el perfil, separado de las coordenadas de diseño, y se aplica una sola vez **al mandar cada tramo a la impresora**, como un desplazamiento de toda la página, según el perfil que se use en ese momento. Nunca se guarda dentro del lote. Ejemplo: diseño a 30 mm y ajuste de −2 mm producen una salida a 28 mm.
7. Probar una fila real, o una copia sin Excel, con **Imprimir prueba**, en papel común superpuesto a 3 hojas del paquete real y con el mismo perfil que se usará. Las pruebas no cuentan como hojas del lote.

## Impresión

### Fase 1A

- **Imprimir una fila.** Elegir un registro y sacar una sola hoja, para impresiones individuales. Crea un lote de una hoja, con el mismo aviso de repetidos y el mismo registro de intentos. Las reposiciones de hojas de un lote no van por aquí, sino por **Reimprimir original**, que conserva su número.
- **Imprimir prueba.** Saca una hoja de la fila elegida, o una copia sin Excel, con el perfil activo y su ajuste, para probar en papel común. No crea lote ni intento y no cuenta para el aviso de repetidos.
- **Elegir qué filas se imprimen.** Filtrar la lista conserva la selección. Mostrar cuántas filas están seleccionadas y cuántas de ellas están visibles u ocultas, por ejemplo, **100 seleccionadas · 10 visibles · 90 ocultas**. **Imprimir selección** toma todas las seleccionadas, incluidas las ocultas. **Imprimir filas visibles** toma las que muestra el filtro.
- **Registros ya incluidos en otro lote.** La lista muestra en qué lotes está cada registro. Si un lote nuevo incluye registros que ya están en otro, también cuando su intento quedó sin verificar, el resumen los lista y pide la casilla.
- **Pendientes.** Mostrar el estado de la selección, por ejemplo, **98 listas · 2 pendientes**. Para confirmar el lote, corregir las pendientes o excluirlas explícitamente. Las hojas se numeran después de decidir qué registros entran.
- **Confirmar un lote.** Se escribe la carpeta del lote (`lote.json` y `paginas.xps`, sin ajuste de calibración), página por página y de una sola vez (ver Archivos). Se puede imprimir recién cuando el lote está guardado, así que en lotes grandes la primera hoja tarda en salir. Si falla el guardado, no se manda nada a la impresora, se explica el error y el borrador queda intacto para reintentar.
- **Resumen antes de imprimir.** Ver Avisos y confirmaciones. Para ubicar una hoja, mostrar su número en el lote, una vista previa y la fila de origen: la tercera fila que se ve después de filtrar puede ser la **hoja 37** del lote.
- **Contar copias.** La cantidad de copias del programa se convierte en hojas numeradas del lote. Cada intento se manda al driver con una sola copia. Un lote de 40 copias tiene 40 hojas, y el tramo 13 a 40 tiene 28.
- **Imprimir desde un punto.** Abrir el lote y elegir **Imprimir desde aquí** o indicar el número de hoja; también un rango o una hoja suelta. Se respeta el orden guardado aunque la lista se haya ordenado o filtrado. Si un lote de 40 firmas se interrumpe después de la copia 12, **Imprimir desde la copia 13** manda las 28 restantes.
- **Reimprimir original.** Se imprime la página guardada en `paginas.xps` con el ajuste del perfil elegido en ese momento. Sirve para reponer en otra impresora, bandeja o estación, y no depende de las fuentes instaladas ni de la versión del programa. El resumen comprueba que el papel y la orientación del perfil coincidan con los del lote y que ningún elemento quede fuera del área imprimible de ese perfil.
- **Intentos.**
  - El intento se guarda antes de mandarlo, y el botón de imprimir queda bloqueado mientras se tramita.
  - El programa no pregunta cómo salió en el momento, porque la cola recibe el trabajo minutos antes de que salga la última hoja. El intento queda sin verificar y se verifica desde el lote cuando el papel terminó de salir: Completo, Parcial (última hoja buena: N) o Fallido.
  - En cualquiera de los tres casos se pueden indicar las hojas dañadas, por ejemplo la 20 y la 45. El programa ofrece reimprimirlas con **Reimprimir original**.
  - Con Parcial hasta la 36, ofrece **Imprimir desde la hoja 37**.
  - Si la cola de impresión informa un error o falta de papel, se muestra como pista; no reemplaza la verificación.
  - Al reabrir el programa se listan los intentos sin verificar. Antes de mandar otro tramo del mismo lote hay que verificar los anteriores.

Si de un lote de 100 salieron bien las primeras 36 hojas, se abre el lote y se elige **Imprimir desde la hoja 37** para mandar de la 37 a la 100. Antes de reenviar después de un atasco o de quedarse sin papel, revisar las hojas físicas y la cola de impresión: muchas impresoras siguen solas al reponer el papel, y reenviar repetiría páginas.

### Fase 2

- **Abrir lote existente** directamente desde el aviso de registros repetidos.
- **Imprimir pendientes.** Los registros excluidos de un lote siguen visibles en el trabajo. Después de corregirlos y validarlos, **Imprimir pendientes** crea un lote nuevo con ellos. Como el historial sale de los lotes, desde ese momento aparecen en el historial de ese lote y dejan de estar disponibles en **Imprimir pendientes**. El lote anterior conserva sus hojas y su numeración.
- **Corregir e imprimir una copia.** Se recuperan los datos, la plantilla y los recursos del lote desde `lote.json`, se compone con el dato corregido y se aplica el ajuste del perfil actual. La copia se valida, se previsualiza y se guarda con referencia al lote y a la hoja de origen. El lote conserva la versión confirmada.

## Requisitos generales

- **Rendimiento (cifras propuestas):**
  - Componer y mostrar una hoja en menos de 1 s en la estación más vieja.
  - Lotes de hasta 1.000 hojas sin congelar la ventana, con barra de progreso y con la memoria acotada por el paginador.
  - En modo preimpreso, que la primera hoja de un lote de 1.000 salga en menos de 1 minuto, contando el guardado del lote.
  - Registrar también el tamaño del lote en disco.
- **Pantallas con escala** de 100 % a 150 %: las reglas y las coordenadas deben seguir siendo correctas.
- **Log:** un archivo de texto con los errores, los lotes confirmados y los intentos (fecha, estación, impresora, tramo y resultado).
- **Instalación:** instalador o carpeta copiable. No hace falta instalar runtime en las versiones de Windows del requisito mínimo.
- **Respaldo:** ver Archivos. La carpeta del trabajo es el registro de lo que se imprimió; sin respaldo, perder el disco es perder el historial.
- **Datos personales:** los trabajos y sus respaldos contienen datos de participantes. Se guardan en la carpeta que elige el usuario, el programa no envía nada a internet y borrar un trabajo borra sus copias.
- **Pruebas automáticas:** se prueban sin impresora la composición (posiciones, línea base, anclajes, reducción de letra, campos opcionales), la numeración y los tramos, la identidad al recargar el Excel, el cálculo del ajuste de calibración, los estados de los intentos y la escritura del lote de una sola vez. Las pruebas en papel quedan para lo que depende del hardware.

## Fuera de alcance de esta versión

- Varias hojas por registro.
- Impresión a doble cara.
- Varios registros en una misma hoja (credenciales, etiquetas).
- Carga directa de Word.
- Imprimir desde dos estaciones a la vez sobre el mismo trabajo.

## Decisiones abiertas

1. **Fecha del próximo evento:** define el alcance de la 1A y contra qué se estima al cerrar la fase 0.
2. **Estaciones y operadores:** cuántas estaciones e impresoras se usan en un evento y quién imprime (tú o personal del evento). Define si el bloqueo para varias estaciones sube a la 1A y cómo se diseñan la calibración y el resumen.
3. **Tolerancia necesaria:** ¿±1 mm respecto a la línea preimpresa? La fija lo que pide el certificado; el presupuesto de T4 solo dice si el equipo la logra.
4. **Correlativo impreso:** ¿hay que imprimir un número de certificado? Si sí, es un campo especial, tomado del número de hoja del lote o de una numeración propia.
5. **Cifras propuestas por confirmar:** diferencia de ancho ≤ 0,3 mm y línea de 100 ± 0,5 mm en T2; aviso de imagen por debajo de 150 dpi; 1 s por hoja; lotes de hasta 1.000 hojas; menos de 1 minuto hasta la primera hoja.
6. **Librerías:** Excel (T3) y PDF (T1, antes de la fase 2).

## Validación

Las pruebas automáticas cubren la lógica (ver Requisitos generales). Las siguientes son pruebas manuales. Cada una empieza con un trabajo nuevo y su propio Excel de prueba, para que una falla no bloquee las demás. Las pruebas en papel se hacen en las estaciones y con las impresoras reales.

### Fase 1A

- **V1 · Importación.** Importar un .xlsx con título en las filas 1 a 3 y encabezados en la 4, la columna B vacía, un identificador 125 con formato `00000`, una fila oculta, filas vacías, una fila de totales al final, espacios de más y un salto de línea dentro de una celda, con el archivo abierto en Excel y cambios sin guardar. Resultado esperado:
  - C sigue siendo **Columna 3** y el identificador se ve `00125`;
  - la fila oculta queda sin seleccionar y las filas vacías no aparecen;
  - la fila de totales se ve al final de la vista previa y se puede excluir;
  - los espacios sobrantes desaparecen y el salto de línea queda como un espacio;
  - se avisa de que se leyó la última versión guardada.
- **V2 · Identidad y recarga.**
  - Con columna identificador: incluir 10 registros en un lote, reordenar el Excel y recargarlo; los mismos 10 siguen figurando en el lote. Una fila sin identificador queda pendiente.
  - Sin identificador, con nombre y apellido como columnas de identidad: cambiar la columna "observaciones" no afecta a nada. Cambiar el apellido de un registro que ya está en un lote: aparece en la lista de desaparecidos y el registro nuevo queda pendiente hasta confirmar que es nuevo.
  - Dos filas iguales en la misma importación quedan pendientes por duplicado.
- **V3 · Pantalla frente a papel.** Colocar un nombre largo con ancho máximo y reducción de letra. Si la vista dice que entra, en papel entra, y el tamaño no baja del mínimo; si no entra, la fila queda pendiente.
- **V4 · Bloques y línea base.** `Dra. María José De la Cruz` sale en el orden de la plantilla. Un nombre corto y uno largo quedan centrados en el mismo punto, también al cambiar el zoom, y el largo, aunque se reduzca la letra, queda apoyado sobre la misma línea que el corto. Un cargo opcional vacío no deja la coma, y un campo obligatorio vacío deja la fila pendiente.
- **V5 · Calibración.** Ingresar las medidas de 3 hojas: el programa calcula el ajuste con el promedio y muestra cuánto variaron. Con una línea de 100 mm que mide 98 mm, avisa del problema de escala y no lo corrige con el ajuste.
- **V6 · Precisión.** Colocar un campo sobre la línea preimpresa, calibrar e imprimir 10 hojas sobre el paquete real (o en papel común superpuesto a él): todas dentro de la tolerancia necesaria.
- **V7 · Selección y resumen.** Seleccionar 100 filas y filtrar para ver 10. **Imprimir selección** presenta 100 y **Imprimir filas visibles** presenta 10. Cambiar el perfil con el resumen abierto lo recalcula y desmarca las casillas.
- **V8 · Lote y reanudación.** Preparar 100 registros con dos errores: corregir uno en el Excel y excluir el otro. El lote tiene 99 hojas. Cambiar la firma de la plantilla, reordenar y filtrar la lista, y elegir **Imprimir desde la hoja 37**: salen 63 hojas en el orden guardado y con la firma original.
- **V9 · Reponer con otro perfil.**
  - Con el perfil A (ajuste −2 mm), un campo a 30 mm sale a 28 mm. Reimprimir la hoja 12 con el perfil B (ajuste +1 mm): sale a 31 mm.
  - Intentar reimprimir un lote A4 con un perfil Carta: el resumen lo bloquea.
  - Reimprimir un lote con un elemento a 3 mm del borde usando un perfil cuya área imprimible empieza a 4 mm: el resumen lo bloquea, sea cual sea el ajuste.
- **V10 · Intentos.**
  - Un doble clic manda un solo intento.
  - Cerrar el programa durante un intento: al reabrirlo aparece sin verificar, y no se puede mandar otro tramo de ese lote hasta verificarlo.
  - Verificar como Parcial hasta la 36 ofrece imprimir desde la 37.
  - Verificar como Completo con las hojas 20 y 45 dañadas ofrece reimprimir esas dos con su número.
  - **Imprimir una fila** de un registro que ya está en un lote muestra el aviso de repetidos.
- **V11 · Sin papel.** Quitar el papel a mitad de un tramo de 30 hojas: la pista de la cola aparece en el lote. Reponer el papel, dejar que la impresora termine y verificar como Completo. Repetir cancelando el trabajo en la cola y verificar como Parcial: ofrece seguir desde la hoja siguiente a la última buena.
- **V12 · Bandeja y tamaño.** Con perfiles que usan la bandeja manual y otra bandeja, el papel sale por la indicada en cada impresora real. Un tamaño personalizado se imprime a su medida, o el perfil avisa de que el driver no lo acepta. Con un perfil marcado como compartido, el resumen muestra el aviso de impresora compartida.
- **V13 · Lote grande.** Confirmar e imprimir un lote de 1.000 hojas: la ventana no se congela, la memoria no crece con cada página y la primera hoja sale dentro del tiempo fijado. Registrar el tamaño del lote en disco.
- **V14 · Sin Excel.** Confirmar 40 copias de una firma: se mandan 40 hojas en un trabajo con una sola copia. Simular una interrupción después de la copia 12: **Imprimir desde la copia 13** manda 28 hojas.
- **V15 · Fallo al guardar.** Simular un fallo al guardar un lote confirmado: no se manda ninguna hoja, se ve el error, el trabajo queda intacto y se puede reintentar. Cerrar el programa a mitad de escribir un lote: al reabrir, ese lote no existe y no queda nada a medias.
- **V16 · Orientación.** Cambiar una plantilla de horizontal a vertical: se conservan las coordenadas y quedan pendientes las filas con elementos fuera del área imprimible.
- **V17 · Registros repetidos.** Confirmar un lote con registros que ya están en otro lote, incluido uno cuyo intento quedó sin verificar: el resumen los lista y no deja imprimir sin la casilla. **Imprimir prueba** de un registro que ya está en un lote no crea lote, no registra intento y no muestra el aviso.
- **V18 · Plantilla reutilizable.** Guardar la plantilla como archivo y usarla en un trabajo nuevo con un Excel de otra estructura: se muestra qué valor toma cada campo y el resumen pide la casilla. Editar después el archivo de plantilla: el trabajo no cambia. Abrir la plantilla en un equipo sin una de sus fuentes: no se puede confirmar un lote hasta elegir un reemplazo.
- **V19 · Respaldo.** Exportar el trabajo como zip y restaurarlo en otra carpeta: se recupera todo.

### Fase 1B

- Importar un .xls: se lee igual que el .xlsx de V1.
- Una celda combinada en vertical genera el aviso con la lista de filas afectadas.
- Una fecha con el formato de fecha estándar de Excel sale en el formato elegido para el campo.
- Recargar un Excel donde desaparecieron 3 registros que ya estaban en un lote y aparecieron 3 parecidos: el programa sugiere los pares y el usuario los confirma.
- Abrir el mismo trabajo en dos estaciones: la segunda lo abre en solo lectura. Con un bloqueo que quedó de un cierre inesperado, se puede tomar después de confirmar.
- Mover el trabajo a otra estación: pregunta una vez y sigue, con los recursos y los lotes completos. Abrir una copia indicando que es una copia: se abre en solo lectura. Si en esa estación falta una fuente, no se puede confirmar un lote nuevo, pero reimprimir una hoja de un lote anterior sale igual.
- Con un lote confirmado sin respaldar, al cerrar el trabajo el programa recuerda el respaldo.
- Escaneo con dpi en el archivo: se ve al tamaño real. Escaneo sin dpi: se recorta y se escala al tamaño de hoja.
- Corregir dos filas, reordenar el Excel y cambiar en él el valor original de una de ellas: la corrección de la otra se conserva por identidad y la primera aparece en la lista para revisar.
- Seleccionar desde la lista un texto tapado por la firma, cambiar su orden visual, deshacer y rehacer, y comprobar que el orden queda guardado.

### Fase 2

- Separar un valor de la columna B: las partes se pueden arrastrar, C sigue siendo **Columna 3** y se puede corregir una fila problemática. Cambiar la regla muestra ejemplos de las asignaciones afectadas y pide confirmarlas.
- Recargar un Excel con un apellido distinto para un registro que también tiene una corrección: se muestran los dos valores y se pide elegir.
- Provocar un conflicto de plantillas en una fila, resolverlo y comprobar los totales. Dos grupos con papeles distintos quedan como dos lotes.
- Aceptar una vez la firma sobre su línea: no vuelve a avisar en cada fila, pero sí avisa un nombre largo que invade la firma.
- Corregir una fila excluida e incluirla con **Imprimir pendientes**: queda vinculada al lote nuevo.
- Imprimir una fila y un lote en el modo completo, con fondo en imagen y en PDF: el fondo sale en el modo completo y no en el preimpreso.
- Cambiar la plantilla actual y corregir una hoja de un lote anterior: la copia usa la plantilla y los recursos del lote.
- Desde el aviso de registros repetidos, **Abrir lote existente** abre el lote correcto.
