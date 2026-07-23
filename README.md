# RoboCopy GUI

Interfaz gráfica en C# (WinForms / .NET 8) para [robocopy](https://learn.microsoft.com/es-es/windows-server/administration/windows-commands/robocopy), la herramienta de copiado robusto de Windows.

Elegís una carpeta origen y un disco o carpeta destino, y la app arma automáticamente la subcarpeta destino con el mismo nombre que el origen — por ejemplo, si copiás `D:\Musica\rancid` hacia `E:\`, el resultado va a ser `E:\rancid\` con todo el contenido adentro, nunca los archivos sueltos.

## Características

- **Copiar** o **Cortar (mover)** una carpeta completa, con confirmación antes de mover.
- Arma automáticamente la subcarpeta destino con el nombre de la carpeta origen (se puede desactivar).
- **Drag & drop**: arrastrá la carpeta directamente sobre los campos de origen o destino.
- **Bandeja del sistema**: al minimizar, la app se oculta de la barra de tareas y sigue corriendo en el tray.
- **Notificaciones**: aviso emergente al terminar la copia o el movimiento (éxito o error).
- **Historial**: recuerda las últimas carpetas de origen y destino usadas, entre sesiones.
- Log en vivo de la salida de robocopy y botón de cancelar la operación en curso.
- Ícono propio embebido en el `.exe`, compartido entre la barra de tareas y la bandeja.

## Requisitos

- Windows (robocopy es una herramienta nativa de Windows, ya viene instalada).
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) — solo para compilar. El `.exe` final no necesita nada instalado.

## Compilación

1. Cloná o descargá este repositorio.
2. Abrí una terminal (cmd o PowerShell) parado en la carpeta del proyecto.
3. Ejecutá:

   ```
   dotnet publish -c Release
   ```

4. El ejecutable final queda en:

   ```
   bin\Release\net8.0-windows\win-x64\publish\RobocopyGUI.exe
   ```

   Es un único `.exe` autocontenido (no necesita tener .NET instalado en la PC donde se use), con el ícono embebido y funcional a doble clic. Se puede mover a cualquier carpeta y crear un acceso directo donde quieras (escritorio, barra de tareas, etc.).

## Uso

1. Elegí la carpeta origen (botón **Examinar...** o arrastrándola sobre el campo).
2. Elegí la carpeta destino base (por ejemplo, la raíz de un disco).
3. Con "Crear subcarpeta automáticamente" tildado (por defecto), el destino final se arma solo — se puede ver en la vista previa antes de ejecutar.
4. **Copiar** deja el original intacto. **Cortar (mover)** mueve el contenido y borra la carpeta origen automáticamente si todo terminó bien (usa `robocopy /MOVE`).
5. Minimizá la ventana para mandarla a la bandeja del sistema; un ícono en el tray va a avisar cuando termine la operación.

## Notas técnicas

- Flags de robocopy usados: `/E /R:2 /W:2 /MT:8 /NP` (copia subcarpetas incluidas las vacías, 2 reintentos cortos, 8 hilos, sin spam de porcentaje), más `/MOVE` cuando se corta.
- Códigos de salida de robocopy: 0–7 se consideran éxito (son un bitmask de distintos estados posibles), 8 en adelante es error.
- El historial se guarda en `%AppData%\RobocopyGUI\history.json`.

## Licencia

Uso personal / libre para modificar y compartir.
