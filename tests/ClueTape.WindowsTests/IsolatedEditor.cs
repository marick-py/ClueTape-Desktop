using System.Runtime.InteropServices;
using System.Text;

internal static partial class Program
{
    [DllImport("user32", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern nint CreateDesktop(string name, nint device, nint options, uint flags, uint access, nint security);
    [DllImport("user32", SetLastError = true)] private static extern bool SetThreadDesktop(nint desktop);
    [DllImport("user32", SetLastError = true)] private static extern nint GetThreadDesktop(uint thread);
    [DllImport("kernel32")] private static extern uint GetCurrentThreadId();
    [DllImport("user32", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool GetUserObjectInformation(nint handle, int index, StringBuilder value, uint size, out uint used);
    [DllImport("user32")] private static extern bool CloseDesktop(nint desktop);

    // Keep the synthetic editor test off the interactive desktop. No desktop switch,
    // input hooks, capture or physical audio. Never fall back to the current desktop.
    private static int IsolatedEditor(string scenario)
    {
        Console.OutputEncoding = new UTF8Encoding(false);
        System.Diagnostics.Process.GetCurrentProcess().PriorityClass = System.Diagnostics.ProcessPriorityClass.BelowNormal;
        int result = 1;
        nint desktop = 0;
        var worker = new Thread(() =>
        {
            try
            {
                string name = "ClueTapeTest-" + Guid.NewGuid().ToString("N");
                desktop = CreateDesktop(name, 0, 0, 0, 0xC7, 0);
                if (desktop == 0 || !SetThreadDesktop(desktop))
                    throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
                var id = new StringBuilder(128);
                if (!GetUserObjectInformation(GetThreadDesktop(GetCurrentThreadId()), 2, id, 256, out _) ||
                    id.ToString() != name) throw new InvalidOperationException("Isolated desktop unavailable.");
                Console.WriteLine("Editor running on a separate, inactive Windows desktop.");
                System.Windows.Media.RenderOptions.ProcessRenderMode = System.Windows.Interop.RenderMode.SoftwareOnly;
                result = Main([scenario]);
            }
            catch (Exception ex) { Console.Error.WriteLine(ex); }
        });
        worker.SetApartmentState(ApartmentState.STA);
        worker.Start();
        worker.Join();
        if (desktop != 0) CloseDesktop(desktop);
        return result;
    }
}
