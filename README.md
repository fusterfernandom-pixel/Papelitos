# Papelitos

Papelitos permite escribir notas de colores en el escritorio de Windows. Siguen visibles al pulsar **Win + D**, detrás de las aplicaciones abiertas. Cada nota guarda su formato, posición, tamaño y estado de bloqueo.

| Edición | Solo lectura |
| --- | --- |
| ![Nota con herramientas de formato](docs/Papelitos.png) | ![La misma nota bloqueada](docs/Papelitos-bloqueada.png) |

## Instalación

La versión 1.3.0 usa .NET Framework 4.8 y el escritorio del Explorador de Windows. Se probó en Windows 10 22H2 con dos pantallas.

1. Si tenés abierta la versión portátil, elegí **Guardar y salir de Papelitos**. Si habías activado **Iniciar con Windows**, desactivalo antes de cambiar de ubicación y volvé a activarlo desde la aplicación instalada.
2. Abrí **Papelitos-1.3.0.msi** y completá el asistente. El paquete instala la aplicación en `%LOCALAPPDATA%\Papelitos` para tu usuario y crea accesos directos en el escritorio y en Inicio.
3. Abrí Papelitos desde uno de los accesos directos. Si ya tenías notas guardadas con la versión portátil, se cargarán desde la misma carpeta de datos.

Podés desinstalar Papelitos desde Aplicaciones en la Configuración de Windows. Las notas se guardan fuera de la carpeta del programa.

## Uso

Abrí Papelitos.exe y presioná Win + D. Hacé clic en el papel para escribir. Podés elegir el formato antes de escribir o seleccionar un fragmento y aplicárselo.

| Acción | Botón o atajo |
| --- | --- |
| Crear una pegatina | + o Ctrl + N |
| Fuente y tamaño | Aa o Ctrl + T |
| Negrita | N o Ctrl + B |
| Cursiva | C o Ctrl + I |
| Subrayado | S o Ctrl + U |
| Viñetas | Botón de lista o Ctrl + Mayús + L |
| Alinear a la izquierda | Ctrl + 1 |
| Centrar | Ctrl + 2 |
| Alinear a la derecha | Ctrl + 3 |
| Color del texto | A o Ctrl + Mayús + C |
| Color del papel | Paleta de pintor |
| Bloquear o desbloquear | Candado, clic derecho sobre el texto o Ctrl + L |
| Guardar en el momento | Ctrl + S |

Con **Aa** podés elegir una fuente instalada y un tamaño en puntos. Hay una vista previa antes de aplicar los cambios. Seleccioná un fragmento para cambiarlo o elegí la fuente y el tamaño antes de escribir. Para cambiar toda la nota, usá Ctrl + A y después Ctrl + T. Si la selección mezcla estilos, dejá «Varios» en el campo que querés conservar.

Para alinear el texto, usá el **botón de líneas** entre las viñetas y el color del texto. También podés hacer clic derecho y elegir **Alineación del texto**. La opción se aplica al párrafo en el que está el cursor o a los párrafos seleccionados. Usá Ctrl + A si querés alinear toda la pegatina. Si está bloqueada, primero hacé clic en el candado.

Arrastrá la franja superior para mover la nota y la esquina inferior derecha para cambiar su tamaño. En el menú de tres puntos podés bloquear la pegatina, eliminarla o guardar y salir de la aplicación.

Pasá el mouse sobre cualquier parte de la pegatina para que aparezca el **candado** arriba a la derecha. Si está abierto, hacé clic para bloquear. Si está cerrado, hacé clic para desbloquear y volver a editar. Al retirar el mouse, el candado se oculta. También podés usar el menú de clic derecho o pulsar Ctrl + L con el foco en el texto.

Al bloquear la pegatina, el texto y su formato quedan en modo de solo lectura. Podés seleccionar y copiar el contenido. Las dos barras desaparecen y quedan fijos el tamaño y la posición de la pegatina. Cada pegatina conserva su propio estado al volver a abrir Papelitos.

El ícono de Papelitos aparece junto al reloj, a veces dentro de los íconos ocultos. Hacé doble clic para crear otra nota o clic derecho para acceder al menú. Si dos notas se superponen, elegí la que querés ver en **Mis pegatinas**.

La opción **Iniciar con Windows** viene desactivada. Si la activás, Windows guardará la ruta actual del ejecutable para tu usuario. Si vas a mover el archivo, desactivala antes y volvé a activarla desde la nueva ubicación.

## Datos y recuperación

Las notas se guardan automáticamente en la carpeta local %LOCALAPPDATA%\PapelitosEscritorio, sin sincronización en la nube. El archivo pegatinas.xml incluye textos, formatos, colores, posiciones y tamaños. La copia pegatinas.xml.bak conserva la versión anterior y puede contener texto eliminado. Los archivos son locales y no están cifrados.

Para hacer una copia, elegí **Guardar y salir de Papelitos** y copiá la carpeta completa. Para restaurar una copia, guardá primero una copia de seguridad de la carpeta actual y reemplazá los datos con Papelitos cerrado.

Si reiniciás el Explorador de Windows, la aplicación intenta volver a anclar las notas. La integración depende de la vista de escritorio de Explorer. Un escritorio alternativo o un cambio en Windows puede modificar ese comportamiento.

## Compilación

Usá una consola de PowerShell en esta carpeta, con el SDK de .NET 6 o superior y .NET Framework 4.8 en Windows. La compilación emplea Roslyn y las bibliotecas locales. No requiere instalar paquetes NuGet.

- Desde la raíz del repositorio, ejecutá `.\src\compilar.ps1` para generar `src\bin\Papelitos.exe`.
- Con la opción `-Pruebas` también se genera `src\bin\Pruebas.exe`. Sin argumentos, el ejecutable de pruebas utiliza una ventana temporal y crea una carpeta de resultados nueva en bin.
- Los argumentos --escritorio y --programa ejecutan pruebas separadas sobre el escritorio real. Pueden mostrar brevemente el escritorio, restaurar las ventanas y crear pegatinas temporales. La segunda prueba también desplaza el puntero sobre el candado, comprueba su dibujo y devuelve el puntero a la posición inicial.

### Generar el instalador

Ejecutá `.\instalador\crear.ps1` desde la raíz. El script compila el programa y genera `dist\Papelitos-1.3.0.msi`. Descarga [WiX 3.14.1](https://www.nuget.org/packages/wix/3.14.1) desde NuGet, comprueba su SHA-256 y lo extrae en una carpeta de trabajo. Si ya contás con WiX, usá el parámetro `-WiX` con la carpeta que contiene candle.exe y light.exe.

El MSI se genera sin firma digital. El código de producto de esta versión figura en `instalador\Papelitos.wxs`. Para una nueva versión, actualizá el número y el código de producto y conservá el UpgradeCode.

## Referencias técnicas

- [Microsoft Learn sobre la compatibilidad de DPI entre ventanas](https://learn.microsoft.com/en-us/windows/win32/hidpi/high-dpi-desktop-application-development-on-windows)
- [Microsoft Learn sobre SetWindowPos](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-setwindowpos)
- [Discusión sobre la vista del escritorio y Mostrar escritorio](https://stackoverflow.com/questions/35045060/how-to-keep-window-visible-at-all-times-but-not-force-it-to-be-on-top)
