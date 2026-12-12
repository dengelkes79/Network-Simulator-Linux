using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CertExamStudio_V2._0;

public sealed class TopologySimletSetup
{
    public Dictionary<string, TopologyCliState> DeviceConfigurations { get; set; } = new();
    public string GuidedTasks { get; set; } = "";
}

internal static class TopologySimlet
{
    internal static TopologySimletSetup FromStarter(NetworkTopologyData reference, NetworkTopologyData starter, string tasks)
    {
        var source = starter.Devices.ToDictionary(d => d.Id);
        if (source.Count != reference.Devices.Count || reference.Devices.Any(d =>
            !source.TryGetValue(d.Id, out var match) || match.Kind != d.Kind || match.ComponentModel != d.ComponentModel ||
            !match.Interfaces.SequenceEqual(d.Interfaces, StringComparer.OrdinalIgnoreCase) ||
            !match.SerialCards.OrderBy(x => x.Key).SequenceEqual(d.SerialCards.OrderBy(x => x.Key))))
            throw new InvalidDataException("Start from a copy of the solution so device IDs, hardware and ports match.");
        var startLinks = starter.Links.ToDictionary(link => link.Id);
        if (startLinks.Count != reference.Links.Count || reference.Links.Any(link =>
            !startLinks.TryGetValue(link.Id, out var copy) || copy.FromId != link.FromId || copy.ToId != link.ToId ||
            copy.FromInterface != link.FromInterface || copy.ToInterface != link.ToInterface || copy.SerialDceAtFrom != link.SerialDceAtFrom))
            throw new InvalidDataException("The starter must use the same cables and port assignments as the solution.");
        return new()
        {
            DeviceConfigurations = source.ToDictionary(pair => pair.Key, pair => Copy(pair.Value.Cli)),
            GuidedTasks = tasks.Trim()
        };
    }

    internal static NetworkTopologyData CreateAttempt(NetworkTopologyData reference)
    {
        var student = reference.Clone();
        student.GradingRules.Clear();
        student.Simlet = null;
        ApplyStarter(reference, student);
        return student;
    }

    internal static void ApplyStarter(NetworkTopologyData authored, NetworkTopologyData student)
    {
        foreach (var device in student.Devices)
        {
            device.Cli = authored.Simlet?.DeviceConfigurations.TryGetValue(device.Id, out var baseline) == true
                ? Copy(baseline)
                : new TopologyCliState
                {
                    Hostname = device.Kind == "Firewall" ? "ciscoasa" :
                        TopologyEndDevice.Supported(device) || TopologyCloud.Supported(device) ? device.Name :
                        device.Kind is "Switch" or "Layer3Switch" ? "Switch" : "Router"
                };
            if (device.Kind == "Cloud" && device.Cli.Cloud.Mode != "Simulated")
            {
                device.Cli.Cloud.Enabled = false;
                device.Cli.Cloud.PhysicalAdapter = "";
            }
            device.PowerGeneration++;
            device.PoweredOn = true;
            device.Cli.IsBooting = false;
        }
    }

    private static TopologyCliState Copy(TopologyCliState state) =>
        JsonSerializer.Deserialize<TopologyCliState>(JsonSerializer.SerializeToUtf8Bytes(state))!;
}

