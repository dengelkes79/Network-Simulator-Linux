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
        JsonObject? topology = null;
        string title = "Network Simulator";
        string? openError = null;
        if (args is [var path])
        {
            try
            {
                topology = JsonNode.Parse(GammaTopologyAuthoring.Import(path, true))!.AsObject();
                title = Path.GetFileNameWithoutExtension(path) + " — Network Simulator";
            }
            catch (Exception error)
            {
                openError = error.GetBaseException().Message;
            }
        }

        var designer = new NetworkTopologyDesigner(typeof(GammaTopologyAuthoring), topology, SaveTopology)
        {
            Title = title
        };
        if (openError != null)
            designer.Shown += (_, _) => MessageBox.Show(designer, openError, "Could not open topology");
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
