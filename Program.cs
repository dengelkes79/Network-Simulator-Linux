using System;
using Eto.Forms;

namespace Network_Simulator_eto.forms;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        var app = new Application(Eto.Platforms.Gtk);
        app.Run(new MainForm(args.Length == 1 ? args[0] : null));
    }
}
