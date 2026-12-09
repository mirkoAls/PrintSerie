# Pendientes de la revisión del plan

2026-12-08. Observaciones de la última revisión de [IDEAS-IMPRESION-MASIVA.md](IDEAS-IMPRESION-MASIVA.md) que no se aplicaron al congelarlo. Se retoman con los resultados de la fase 0 y, si es posible, con un prototipo en manos de quien vaya a usarlo.

## 1. La identidad por defecto incluye columnas que no son de identidad

- **Problema.** Sin columna identificador, la identidad por defecto son "las columnas que usa la plantilla", y eso incluye el cargo. Corregir "Dr." por "Dra." en el Excel rompe la identidad del registro. Además, dos personas reales con el mismo nombre (dos "Juan Pérez") se tratan como duplicados, y la única salida es excluir a una o editar el Excel.
- **Propuesta.** Por defecto, solo las columnas de nombre, elegidas por el usuario. Añadir la opción "son personas distintas", advirtiendo que al recargar el Excel no se podrán distinguir sin un identificador.
- **Revisar con:** Excel reales de organizadores (T0/T3), para ver si suelen traer DNI o código de inscripción.

## 2. La detección de copias por ruta va a dar falsas alarmas (1B)

- **Problema.** Un USB cambia de letra (E: un día, F: otro), y la misma carpeta de red se ve distinta según la estación (`Z:\` o `\\servidor\`). Cada vez aparece "¿se movió o es una copia?", el operador termina contestando "movido" sin pensar y el aviso deja de servir.
- **Propuesta.** Identificar la carpeta por el número de serie del disco más la ruta dentro de él, o quitar la detección y dejar solo la regla "mover, no copiar".
- **Revisar con:** cómo se guardan los trabajos en los eventos (disco local, USB o red), según T0.

## 3. Las impresiones sueltas en el mostrador quedaron pesadas

- **Problema.** En un evento, la gente suele acercarse a pedir su certificado. Hoy cada impresión suelta pasa por un lote de una hoja, la pantalla de resumen y un intento que hay que verificar después. Con 150 impresiones así quedan 150 intentos sin verificar.
- **Propuesta.** Un camino corto para lotes de una hoja: verificar en el momento con "¿Salió bien? Sí / No", sin dejar intentos pendientes.
- **Revisar con:** cómo se reparten los certificados en el evento (todos juntos o a pedido).

## 4. La reimpresión más común no está en el recorrido

- **Problema.** El motivo número uno para reimprimir un certificado es un nombre mal escrito. En la 1A el camino existe, pero no está escrito: corregir el Excel, recargarlo, confirmar el registro e imprimir una fila marcando la casilla de repetido.
- **Propuesta.** Agregarlo como paso del recorrido principal. "Corregir e imprimir una copia" (fase 2) solo añade el vínculo con la hoja original.
- **Revisar con:** el primer prototipo de la 1A.

## 5. Cifra de medición con regla sin respaldo

- **Problema.** El "±0,5 mm por medida" del presupuesto de tolerancia es una cifra inventada, y no figura entre las decisiones abiertas.
- **Propuesta.** Medirla en T4, con varias personas midiendo la misma hoja de calibración, y pasarla a las cifras por confirmar.
- **Revisar con:** T4.

## 6. La regla de registros desaparecidos en la 1A es muy gruesa

- **Problema.** Si al recargar el Excel desaparece un solo registro que ya estaba en un lote, todos los registros nuevos quedan pendientes hasta confirmar que son nuevos.
- **Propuesta.** Como mínimo, mostrar la lista de desaparecidos junto a la de nuevos, para que el usuario vea a simple vista el cambio de nombre. El emparejamiento con sugerencias sigue en la 1B.
- **Revisar con:** Excel reales recargados durante un evento (cuántas altas y correcciones llegan).

## 7. Funciones de la 1A sin prueba

2026-12-09. Están definidas en la 1A, pero ninguna prueba de la V1 a la V19 las comprueba.

- **Problema.** Quedan sin comprobar:
  - que el resumen muestre cómo se carga el papel;
  - que las filas se vuelvan a validar al cambiar el perfil activo;
  - el log;
  - las pantallas con escala de 100 % a 150 %;
  - que una fecha guardada como texto se imprima tal cual (T3 comprueba la lectura, pero no cómo se imprime).
- **Propuesta.** Sumarlas a pruebas que ya existen: la fecha en texto a V1, la escala de pantalla a V4, cómo se carga el papel a V5, la revalidación a V7 y el log a V10.
- **Revisar con:** el primer prototipo de la 1A, antes de cerrar su validación.
