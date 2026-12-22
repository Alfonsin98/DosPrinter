# DosPrinter para Clipper / Harbour (Windows 11 64-bit)

Utilidad nativa de Windows escrita en C# (WinForms) en un único archivo fuente (`DosPrinter.cs`) que captura las impresiones enviadas a `LPT1` desde sistemas Clipper/Harbour y pregunta siempre a qué impresora enviar el trabajo.

## Funciones principales

1. **Auto-configuración de LPT1**: Al abrir `DosPrinter.exe` por primera vez en una PC, crea automáticamente la impresora virtual `DosPrinterLPT1` (`C:\DosPrinter\Spool\dos_spool.prn`) y mapea `LPT1` en la sesión del usuario para evitar el error `DOS Error 67`.
2. **Dos modos de impresión**:
   - **RAW directo (Okidata / Matricial / Térmica)**: Envía los bytes crudos sin alterar códigos `ESC/P`, `ESC/POS` ni el formato exacto de cheques.
   - **Texto Windows (Red / Láser / PDF)**: Decodifica texto DOS (`CP850` con tildes y eñe), limpia códigos `ESC/P`, respeta saltos de página sin hojas en blanco extra y ajusta el tamaño de letra y orientación (Automática, Vertical u Horizontal).
3. **Detección automática de Class Driver (Windows 11)**: Si eliges una impresora matricial o térmica con Class Driver en modo RAW, ofrece crear automáticamente su cola `"(RAW)"` con el driver `Generic / Text Only` en el mismo puerto y oculta el duplicado.
4. **Preselección inteligente**: Recuerda por separado la última impresora RAW usada (cheques/tickets) y la última impresora Texto Windows usada (cartolas/listados).
5. **Herramientas extra**:
   - Buscador rápido de impresoras y botón Actualizar (`F5`).
   - Ventana redimensionable con vista previa del documento.
   - Selector de copias (`1` a `99`).
   - Botones **Guardar .TXT** y **Guardar .PDF**.
   - Historial reciente en el menú de la bandeja del sistema (hasta 10 trabajos / límite automático de 10 MB en RAM) para reimprimir con un clic.
   - Opción **Iniciar automáticamente con Windows** en Configuración.

## Archivos del proyecto

- `DosPrinter.cs` — Código fuente completo (C# / WinForms, sin dependencias externas).
- `DosPrinter.ico` — Ícono de la aplicación.
- `Desinstalar_DosPrinter.bat` — Desinstalador completo (detiene el proceso, quita inicio automático, elimina mapeo `LPT1`, impresora virtual `DosPrinterLPT1`, colas `(RAW)` opcionales y `%APPDATA%\DosPrinter`).
- `LEEME.txt` — Guía rápida en texto plano.

## Compilación

En Windows, con el compilador de .NET Framework (`csc.exe`):

```bat
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /target:winexe /optimize+ /win32icon:DosPrinter.ico /out:DosPrinter.exe DosPrinter.cs
```

## Uso

1. Copia `DosPrinter.exe` en la PC y ábrelo (quedará en segundo plano junto al reloj con el ícono `DOS`).
2. La primera vez, acepta la configuración inicial de `LPT1` cuando Windows pida permiso de Administrador.
3. En el menú del ícono `DOS` > **Configuración**, puedes activar **Iniciar automáticamente con Windows**.
4. Imprime desde Clipper/Harbour hacia `LPT1` y elige la impresora de destino.

## Desinstalación

Ejecuta `Desinstalar_DosPrinter.bat` y confirma los pasos.

## Soporte / Registro de errores

DosPrinter guarda un registro de errores en:

```text
%APPDATA%\DosPrinter\dosprinter.log
```

Si `LPT1` aparece como "Inactivo" en el menú del ícono `DOS`, usa **Configuración > Re-verificar LPT1**.
