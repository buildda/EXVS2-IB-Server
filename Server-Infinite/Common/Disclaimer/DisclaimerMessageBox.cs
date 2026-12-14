namespace ServerInfinite.Common;

/// <summary>
/// Shows a bilingual disclaimer on Windows at startup; auto-closes after a short delay.
/// Runs on a background STA thread and does not block application startup.
/// </summary>
internal static class DisclaimerMessageBox
{
    public static void Start()
    {
        if (!OperatingSystem.IsWindows())
            return;

        var thread = new Thread(ShowDialog)
        {
            IsBackground = true,
        };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
    }

    private static void ShowDialog()
    {
        try
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            using var form = new DisclaimerDialogForm();
            form.ShowDialog();
        }
        catch (Exception exception)
        {
            // The disclaimer is cosmetic; never let it take the server down.
            Serilog.Log.Warning(exception, "Disclaimer dialog failed to show; continuing without it");
        }
    }
}
