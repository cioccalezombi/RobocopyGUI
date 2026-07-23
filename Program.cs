namespace RobocopyGUI;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (s, e) =>
            MessageBox.Show($"Ocurrió un error inesperado:\n\n{e.Exception}", "RoboCopy GUI",
                MessageBoxButtons.OK, MessageBoxIcon.Error);

        AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            MessageBox.Show($"Ocurrió un error inesperado:\n\n{e.ExceptionObject}", "RoboCopy GUI",
                MessageBoxButtons.OK, MessageBoxIcon.Error);

        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}
