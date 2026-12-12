using System;
using System.IO;
using System.Text.Json.Nodes;
using CertExamStudio_V2._0;
using Eto.Forms;
using ExamCreator_Eto.Forms;

namespace Network_Simulator_eto.forms;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        var app = new Application(Eto.Platforms.Gtk);
        var designer = new NetworkTopologyDesigner(typeof(GammaTopologyAuthoring), null, SaveTopology)
        {
            Title = "Network Simulator"
        };
        if (args is [var path])
            designer.Shown += (_, _) => designer.ImportTopology(path, true);
        app.Run(designer);
    }

    private static bool SaveTopology(Form owner, JsonObject topology)
    {
        using var picker = new SaveFileDialog { Title = "Save Network Topology" };
        picker.Filters.Add(new FileFilter("Network Topology", ".cetopology"));
        if (picker.ShowDialog(owner) != DialogResult.Ok) return false;
        var path = picker.FileName;
        if (!path.EndsWith(".cetopology", StringComparison.OrdinalIgnoreCase)) path += ".cetopology";
        GammaTopologyAuthoring.Export(path, topology.ToJsonString());
        owner.Title = Path.GetFileNameWithoutExtension(path) + " — Network Simulator";
        return true;
    }
}
