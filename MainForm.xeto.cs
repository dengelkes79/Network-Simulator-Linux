using System;
using System.IO;
using System.Text.Json.Nodes;
using CertExamStudio_V2._0;
using Eto.Forms;
using Eto.Serialization.Xaml;
using ExamCreator_Eto.Forms;

namespace Network_Simulator_eto.forms;

public sealed class MainForm : Form
{
    public MainForm() : this(null) { }

    internal MainForm(string? path)
    {
        XamlReader.Load(this);
        if (path != null) Shown += (_, _) => OpenDesigner(path);
    }

    private void OpenTopology(object? sender, EventArgs args)
    {
        using var picker = new OpenFileDialog { Title = "Open Network Topology" };
        picker.Filters.Add(new FileFilter("Network Topology", ".cetopology"));
        if (picker.ShowDialog(this) == DialogResult.Ok) OpenDesigner(picker.FileName);
    }

    private void NewTopology(object? sender, EventArgs args) => OpenDesigner(null);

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

    private void OpenDesigner(string? path)
    {
        try
        {
            var initial = path == null ? null : JsonNode.Parse(GammaTopologyAuthoring.Import(path, true))!.AsObject();
            var designer = new NetworkTopologyDesigner(typeof(GammaTopologyAuthoring), initial, SaveTopology)
            {
                Owner = this,
                Title = path == null ? "Network Simulator" : Path.GetFileNameWithoutExtension(path) + " — Network Simulator"
            };
            designer.Show();
        }
        catch (Exception error)
        {
            MessageBox.Show(this, error.GetBaseException().Message, "Could not open topology");
        }
    }
}
