using System.Diagnostics;
using System.Text;

namespace RobocopyGUI;

public class MainForm : Form
{
    private ComboBox cboOrigen = null!;
    private ComboBox cboDestino = null!;
    private CheckBox chkSubcarpeta = null!;
    private Label lblDestinoFinal = null!;
    private Button btnExaminarOrigen = null!;
    private Button btnExaminarDestino = null!;
    private Button btnCopiar = null!;
    private Button btnCortar = null!;
    private Button btnCancelar = null!;
    private TextBox txtLog = null!;
    private ProgressBar progressBar = null!;
    private Label lblEstado = null!;
    private NotifyIcon trayIcon = null!;

    private Process? procesoActual;
    private HistoryData historial = new();
    private bool cerrandoDeVerdad = false;

    public MainForm()
    {
        Text = "RoboCopy GUI";
        Width = 900;
        Height = 650;
        MinimumSize = new Size(700, 500);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9.5f);

        var icono = ObtenerIconoApp();
        Icon = icono;

        ConstruirUI();
        ConfigurarTray(icono);
        ConfigurarDragAndDrop();

        historial = HistoryManager.Load();
        cboOrigen.Items.AddRange(historial.Origenes.ToArray());
        cboDestino.Items.AddRange(historial.Destinos.ToArray());

        ActualizarDestinoFinal();
        ActualizarEstadoBotones(ejecutando: false);
    }

    // Usa el ícono que ya quedó embebido en el .exe al compilar (ApplicationIcon),
    // así la barra de tareas y la bandeja del sistema muestran siempre el mismo ícono.
    private static Icon ObtenerIconoApp()
    {
        try
        {
            var icono = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            if (icono != null) return icono;
        }
        catch { /* seguimos con el plan B */ }

        try { return new Icon("app.ico"); } catch { /* seguimos con el plan C */ }

        return SystemIcons.Application;
    }

    private void ConstruirUI()
    {
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 6,
            Padding = new Padding(12)
        };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        Controls.Add(layout);

        // --- Origen ---
        var grpOrigen = new GroupBox { Text = "Carpeta origen (podés arrastrarla acá)", Dock = DockStyle.Top, Height = 70, Padding = new Padding(8) };
        cboOrigen = new ComboBox { Left = 10, Top = 25, Width = 680, DropDownStyle = ComboBoxStyle.DropDown };
        btnExaminarOrigen = new Button { Text = "Examinar...", Left = 700, Top = 24, Width = 110, Height = 26 };
        btnExaminarOrigen.Click += (s, e) => ExaminarCarpeta(cboOrigen);
        cboOrigen.TextChanged += (s, e) => ActualizarDestinoFinal();
        grpOrigen.Controls.Add(cboOrigen);
        grpOrigen.Controls.Add(btnExaminarOrigen);
        layout.Controls.Add(grpOrigen, 0, 0);

        // --- Destino ---
        var grpDestino = new GroupBox { Text = "Carpeta destino (disco o carpeta base — también podés arrastrarla)", Dock = DockStyle.Top, Height = 100, Padding = new Padding(8) };
        cboDestino = new ComboBox { Left = 10, Top = 25, Width = 680, DropDownStyle = ComboBoxStyle.DropDown };
        btnExaminarDestino = new Button { Text = "Examinar...", Left = 700, Top = 24, Width = 110, Height = 26 };
        btnExaminarDestino.Click += (s, e) => ExaminarCarpeta(cboDestino);
        cboDestino.TextChanged += (s, e) => ActualizarDestinoFinal();

        chkSubcarpeta = new CheckBox
        {
            Text = "Crear subcarpeta automáticamente con el nombre de la carpeta origen",
            Left = 10,
            Top = 58,
            Width = 650,
            Checked = true
        };
        chkSubcarpeta.CheckedChanged += (s, e) => ActualizarDestinoFinal();

        grpDestino.Controls.Add(cboDestino);
        grpDestino.Controls.Add(btnExaminarDestino);
        grpDestino.Controls.Add(chkSubcarpeta);
        layout.Controls.Add(grpDestino, 0, 1);

        // --- Preview del destino final ---
        lblDestinoFinal = new Label
        {
            Dock = DockStyle.Top,
            Height = 30,
            Text = "Destino final: -",
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            ForeColor = Color.FromArgb(0, 90, 158)
        };
        layout.Controls.Add(lblDestinoFinal, 0, 2);

        // --- Botones de acción ---
        var panelBotones = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 45, FlowDirection = FlowDirection.LeftToRight };
        btnCopiar = new Button { Text = "Copiar", Width = 130, Height = 32, BackColor = Color.FromArgb(0, 122, 204), ForeColor = Color.White };
        btnCortar = new Button { Text = "Cortar (mover)", Width = 130, Height = 32, BackColor = Color.FromArgb(200, 90, 20), ForeColor = Color.White };
        btnCancelar = new Button { Text = "Cancelar", Width = 130, Height = 32 };
        btnCopiar.Click += (s, e) => _ = EjecutarRobocopy(mover: false);
        btnCortar.Click += (s, e) => _ = EjecutarRobocopy(mover: true);
        btnCancelar.Click += (s, e) => CancelarProceso();
        panelBotones.Controls.Add(btnCopiar);
        panelBotones.Controls.Add(btnCortar);
        panelBotones.Controls.Add(btnCancelar);
        layout.Controls.Add(panelBotones, 0, 3);

        // --- Log ---
        txtLog = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            Font = new Font("Consolas", 9f),
            BackColor = Color.Black,
            ForeColor = Color.FromArgb(0, 220, 0)
        };
        layout.Controls.Add(txtLog, 0, 4);

        // --- Progreso + estado ---
        var panelInferior = new TableLayoutPanel { Dock = DockStyle.Top, Height = 30, ColumnCount = 2 };
        panelInferior.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));
        panelInferior.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
        progressBar = new ProgressBar { Dock = DockStyle.Fill, Style = ProgressBarStyle.Marquee, MarqueeAnimationSpeed = 0 };
        lblEstado = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight, Text = "Listo." };
        panelInferior.Controls.Add(progressBar, 0, 0);
        panelInferior.Controls.Add(lblEstado, 1, 0);
        layout.Controls.Add(panelInferior, 0, 5);
    }

    private void ConfigurarTray(Icon icono)
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add("Abrir", null, (s, e) => RestaurarVentana());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Salir", null, (s, e) => { cerrandoDeVerdad = true; Close(); });

        trayIcon = new NotifyIcon
        {
            Icon = icono,
            Text = "RoboCopy GUI",
            Visible = true,
            ContextMenuStrip = menu
        };
        trayIcon.DoubleClick += (s, e) => RestaurarVentana();
    }

    private void RestaurarVentana()
    {
        Show();
        WindowState = FormWindowState.Normal;
        ShowInTaskbar = true;
        Activate();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (WindowState == FormWindowState.Minimized)
        {
            Hide();
            ShowInTaskbar = false;
            trayIcon.ShowBalloonTip(1500, "RoboCopy GUI", "Sigo corriendo acá en la bandeja.", ToolTipIcon.Info);
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!cerrandoDeVerdad && procesoActual != null && !procesoActual.HasExited)
        {
            var r = MessageBox.Show(this, "Hay una operación en curso. ¿Cancelarla y salir?", "RoboCopy GUI",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (r != DialogResult.Yes) { e.Cancel = true; return; }
            CancelarProceso();
        }

        trayIcon.Visible = false;
        base.OnFormClosing(e);
    }

    private void ConfigurarDragAndDrop()
    {
        HabilitarDrop(cboOrigen, cboOrigen);
        HabilitarDrop(cboDestino, cboDestino);
    }

    private void HabilitarDrop(Control control, ComboBox destinoTexto)
    {
        control.AllowDrop = true;
        control.DragEnter += (s, e) =>
        {
            e.Effect = e.Data != null && e.Data.GetDataPresent(DataFormats.FileDrop)
                ? DragDropEffects.Copy
                : DragDropEffects.None;
        };
        control.DragDrop += (s, e) =>
        {
            if (e.Data?.GetData(DataFormats.FileDrop) is not string[] rutas || rutas.Length == 0) return;

            var carpeta = rutas.FirstOrDefault(Directory.Exists);
            if (carpeta == null)
            {
                MessageBox.Show(this, "Soltá una carpeta, no un archivo suelto.", "RoboCopy GUI",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            destinoTexto.Text = carpeta;
        };
    }

    private void ExaminarCarpeta(ComboBox destino)
    {
        using var dialog = new FolderBrowserDialog { Description = "Elegí una carpeta" };
        if (!string.IsNullOrWhiteSpace(destino.Text) && Directory.Exists(destino.Text))
            dialog.SelectedPath = destino.Text;

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            destino.Text = dialog.SelectedPath;
        }
    }

    private string ObtenerDestinoFinal()
    {
        var origen = cboOrigen.Text.Trim();
        var destinoBase = cboDestino.Text.Trim();

        if (string.IsNullOrWhiteSpace(origen) || string.IsNullOrWhiteSpace(destinoBase))
            return string.Empty;

        if (!chkSubcarpeta.Checked)
            return destinoBase;

        var nombreCarpeta = new DirectoryInfo(origen.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)).Name;
        if (string.IsNullOrWhiteSpace(nombreCarpeta))
            return destinoBase;

        return Path.Combine(destinoBase, nombreCarpeta);
    }

    private void ActualizarDestinoFinal()
    {
        var destinoFinal = ObtenerDestinoFinal();
        lblDestinoFinal.Text = string.IsNullOrWhiteSpace(destinoFinal)
            ? "Destino final: -"
            : $"Destino final: {destinoFinal}";
    }

    private void ActualizarEstadoBotones(bool ejecutando)
    {
        btnCopiar.Enabled = !ejecutando;
        btnCortar.Enabled = !ejecutando;
        cboOrigen.Enabled = !ejecutando;
        cboDestino.Enabled = !ejecutando;
        btnExaminarOrigen.Enabled = !ejecutando;
        btnExaminarDestino.Enabled = !ejecutando;
        chkSubcarpeta.Enabled = !ejecutando;
        btnCancelar.Enabled = ejecutando;
        progressBar.MarqueeAnimationSpeed = ejecutando ? 30 : 0;
    }

    // Windows tiene un bug de parsing clásico: una ruta que termina en "\" pegada
    // a la comilla de cierre (ej. "D:\") hace que la comilla quede "escapada" y
    // el argumento se mezcle con el siguiente. El arreglo estándar es duplicar
    // esa barra final antes de cerrar comillas.
    private static string EntrecomillarRuta(string ruta)
    {
        if (ruta.EndsWith('\\'))
            ruta += '\\';
        return $"\"{ruta}\"";
    }

    private static string RutaRobocopy()
    {
        var ruta = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "Robocopy.exe");
        return File.Exists(ruta) ? ruta : "robocopy.exe";
    }

    private async Task EjecutarRobocopy(bool mover)
    {
        var origen = cboOrigen.Text.Trim();
        var destinoFinal = ObtenerDestinoFinal();

        if (string.IsNullOrWhiteSpace(origen) || !Directory.Exists(origen))
        {
            MessageBox.Show(this, "Elegí una carpeta origen válida.", "RoboCopy GUI", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (string.IsNullOrWhiteSpace(destinoFinal))
        {
            MessageBox.Show(this, "Elegí una carpeta destino válida.", "RoboCopy GUI", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (string.Equals(Path.GetFullPath(origen).TrimEnd('\\'), Path.GetFullPath(destinoFinal).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
        {
            MessageBox.Show(this, "El origen y el destino final son la misma carpeta.", "RoboCopy GUI", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (mover)
        {
            var confirmacion = MessageBox.Show(this,
                $"Esto va a MOVER el contenido de:\n{origen}\n\na:\n{destinoFinal}\n\ny borrar la carpeta original si todo sale bien. ¿Continuar?",
                "Confirmar cortar/mover", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (confirmacion != DialogResult.Yes) return;
        }

        txtLog.Clear();
        ActualizarEstadoBotones(ejecutando: true);
        lblEstado.Text = mover ? "Moviendo..." : "Copiando...";

        // /E copia subcarpetas (incluso vacías), /R:2 /W:2 reintentos cortos,
        // /MT:8 multihilo, /NP sin spam de porcentaje por archivo.
        var flags = "/E /R:2 /W:2 /MT:8 /NP";
        if (mover) flags += " /MOVE";

        var args = $"{EntrecomillarRuta(origen)} {EntrecomillarRuta(destinoFinal)} {flags}";

        var psi = new ProcessStartInfo
        {
            FileName = RutaRobocopy(),
            Arguments = args,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        // Robocopy escribe con la codepage de la consola (OEM), no UTF-8.
        // Si no está disponible esa codepage en tiempo de ejecución, seguimos
        // con la codificación por defecto en vez de romper la operación.
        try
        {
            psi.StandardOutputEncoding = Encoding.GetEncoding(850);
            psi.StandardErrorEncoding = Encoding.GetEncoding(850);
        }
        catch { /* usamos default */ }

        AppendLog($"> robocopy {args}{Environment.NewLine}");

        try
        {
            procesoActual = new Process { StartInfo = psi, EnableRaisingEvents = true };
            procesoActual.OutputDataReceived += (s, e) => { if (e.Data != null) AppendLog(e.Data); };
            procesoActual.ErrorDataReceived += (s, e) => { if (e.Data != null) AppendLog(e.Data); };

            procesoActual.Start();
            procesoActual.BeginOutputReadLine();
            procesoActual.BeginErrorReadLine();

            await Task.Run(() => procesoActual.WaitForExit());

            var exitCode = procesoActual.ExitCode;
            ManejarResultado(exitCode, mover, origen, destinoFinal);
        }
        catch (Exception ex)
        {
            AppendLog($"ERROR al ejecutar robocopy: {ex.Message}");
            lblEstado.Text = "Error.";
            MessageBox.Show(this, $"No se pudo ejecutar robocopy:\n{ex.Message}", "RoboCopy GUI", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            procesoActual?.Dispose();
            procesoActual = null;
            ActualizarEstadoBotones(ejecutando: false);
        }
    }

    private void ManejarResultado(int exitCode, bool mover, string origen, string destinoFinal)
    {
        // Códigos de robocopy: 0-7 son éxito (bitmask de distintos estados), 8+ es error.
        var exito = exitCode < 8;

        AppendLog(Environment.NewLine + $"Proceso terminado. Código de salida: {exitCode}");
        lblEstado.Text = exito ? "Listo." : "Terminó con errores.";

        var accion = mover ? "movida" : "copiada";
        var mensaje = exito
            ? $"Carpeta {accion} correctamente a:\n{destinoFinal}"
            : $"Terminó con errores (código {exitCode}). Revisá el log.";

        trayIcon.ShowBalloonTip(4000, "RoboCopy GUI", mensaje, exito ? ToolTipIcon.Info : ToolTipIcon.Error);

        if (exito)
        {
            HistoryManager.AddToList(historial.Origenes, origen);
            HistoryManager.AddToList(historial.Destinos, cboDestino.Text.Trim());
            HistoryManager.Save(historial);

            RefrescarComboHistorial(cboOrigen, historial.Origenes);
            RefrescarComboHistorial(cboDestino, historial.Destinos);
        }
        else
        {
            MessageBox.Show(this,
                $"Robocopy terminó con errores (código {exitCode}). Revisá el log para más detalle.",
                "RoboCopy GUI", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void RefrescarComboHistorial(ComboBox combo, List<string> valores)
    {
        var textoActual = combo.Text;
        combo.Items.Clear();
        combo.Items.AddRange(valores.ToArray());
        combo.Text = textoActual;
    }

    private void CancelarProceso()
    {
        if (procesoActual == null || procesoActual.HasExited) return;

        try
        {
            procesoActual.Kill(entireProcessTree: true);
            AppendLog(Environment.NewLine + "Proceso cancelado por el usuario.");
            lblEstado.Text = "Cancelado.";
        }
        catch (Exception ex)
        {
            AppendLog($"No se pudo cancelar el proceso: {ex.Message}");
        }
    }

    private void AppendLog(string linea)
    {
        if (InvokeRequired)
        {
            Invoke(new Action(() => AppendLog(linea)));
            return;
        }

        txtLog.AppendText(linea + Environment.NewLine);
    }
}
