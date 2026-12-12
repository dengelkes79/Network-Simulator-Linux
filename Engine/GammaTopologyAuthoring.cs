using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace CertExamStudio_V2._0;

/// <summary>Platform-neutral authoring operations used by Gamma's Network Topology editor.</summary>
public static class GammaTopologyAuthoring
{
    public static void Export(string path, string topology) =>
        TopologyFile.Export(path, Read(JsonNode.Parse(topology)!.AsObject()));

    public static (string Topology, string Report) ImportPacketTracer(string path)
    {
        var imported = Path.GetExtension(path).Equals(".pkt", StringComparison.OrdinalIgnoreCase)
            ? PacketTracerImport.ImportPkt(path)
            : PacketTracerImport.ImportXml(path);
        TopologyFile.Validate(imported.Topology);
        return (JsonSerializer.Serialize(imported.Topology), imported.FormatReport());
    }

    public static string Import(string path, bool useSavedConfiguration)
    {
        using var input = File.OpenRead(path);
        var file = JsonNode.Parse(input)?.AsObject() ?? throw new InvalidDataException("The topology file is empty.");
        if ((string?)file["Format"] != "CertExamStudio.Topology" || (int?)file["Version"] != 1)
            throw new InvalidDataException("Select a supported CertExam Studio topology file.");
        var document = file["Topology"] as JsonObject
            ?? throw new InvalidDataException("The file has no topology.");
        var topology = Read(document);
        if (topology.Devices.Count == 0) throw new InvalidDataException("The topology has no devices.");

        foreach (var device in document["Devices"]!.AsArray().OfType<JsonObject>())
        {
            if ((string?)device["Kind"] == "Cloud" && device["Cli"]?["Cloud"] is JsonObject cloud &&
                (string?)cloud["Mode"] != "Simulated")
            {
                cloud["Enabled"] = false;
                cloud["PhysicalAdapter"] = "";
            }
        }

        if (useSavedConfiguration && topology.Simlet == null)
        {
            topology = Read(document);
            foreach (var device in topology.Devices.Where(TopologyDevicePower.Supported))
            {
                var console = new TopologyCliEngine(device);
                console.Execute("enable");
                console.Execute("write memory");
            }
            document["Simlet"] = JsonSerializer.SerializeToNode(TopologySimlet.FromStarter(topology, topology, ""));
        }
        return document.ToJsonString();
    }

    public static string AddDevice(string json, string kind, string name)
    {
        var document = Parse(json);
        var topology = Read(document);
        name = name.Trim();
        if (name.Length == 0 || topology.Devices.Any(device => device.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidDataException("Enter a unique device name.");
        if (!DeviceTemplateRegistry.Palette.Any(component => component.Kind == kind))
            throw new InvalidDataException("Choose a supported device type.");
        int count = topology.Devices.Count;
        var device = DeviceTemplateRegistry.Create(kind, name, 80 + count % 7 * 145, 100 + count / 7 * 120);
        document["Devices"]!.AsArray().Add(JsonSerializer.SerializeToNode(device));
        return document.ToJsonString();
    }

    public static string AddCable(string json, string fromId, string fromPort, string toId, string toPort)
    {
        var document = Parse(json);
        var topology = Read(document);
        if (TopologyConnectionRules.Validate(topology, fromId, fromPort, toId, toPort) is { } error)
            throw new InvalidDataException(error);
        var link = new TopologyLink
        {
            FromId = fromId, FromInterface = fromPort, ToId = toId, ToInterface = toPort,
            Label = TopologyConnectionRules.IsSerial(fromPort) ? "Serial" : "Ethernet"
        };
        document["Links"]!.AsArray().Add(JsonSerializer.SerializeToNode(link));
        return document.ToJsonString();
    }

    public static string CaptureStarter(string json)
    {
        var document = Parse(json);
        var topology = Read(document);
        document["Simlet"] = JsonSerializer.SerializeToNode(
            TopologySimlet.FromStarter(topology, topology, topology.Simlet?.GuidedTasks ?? ""));
        return document.ToJsonString();
    }

    public static string ComponentCatalog() => JsonSerializer.Serialize(DeviceTemplateRegistry.Palette.Select(item => new
    {
        item.Kind, item.Label, item.Group, item.Description,
        Prefix = DeviceTemplateRegistry.Prefix(item.Kind)
    }));

    public static byte[]? ComponentArtwork(string kind)
    {
        if (TopologyDefaultArtwork.Defaults.TryGetValue(kind, out var encoded))
            return Convert.FromBase64String(encoded);
        using var stream = typeof(GammaTopologyAuthoring).Assembly.GetManifestResourceStream($"TopologyArt.{kind}.png");
        if (stream == null) return null;
        using var output = new MemoryStream();
        stream.CopyTo(output);
        return output.ToArray();
    }

    public static string SerialHardware(string json, string deviceId)
    {
        var device = Read(Parse(json)).Devices.FirstOrDefault(d => d.Id == deviceId)
            ?? throw new InvalidDataException("Select a router.");
        if (!TopologyConnectionRules.ModularRouter(device.ComponentModel)) return "[]";
        return JsonSerializer.Serialize(Enumerable.Range(0, 5).Select(slot => new
        {
            Slot = slot,
            Cards = TopologyConnectionRules.SerialCards(device.ComponentModel, slot),
            Installed = device.SerialCards.GetValueOrDefault(slot, "")
        }).Where(item => item.Cards.Length > 0));
    }

    public static string ConfigureSerialCard(string json, string deviceId, int slot, string card)
    {
        var document = Parse(json);
        var topology = Read(document);
        var device = topology.Devices.FirstOrDefault(d => d.Id == deviceId)
            ?? throw new InvalidDataException("Select a router.");
        device.PoweredOn = false;
        if (TopologyConnectionRules.SetSerialCard(topology, device, slot, card) is { } error)
            throw new InvalidDataException(error);
        var original = document["Devices"]!.AsArray().OfType<JsonObject>().Single(d => (string?)d["Id"] == deviceId);
        original["Interfaces"] = JsonSerializer.SerializeToNode(device.Interfaces);
        original["SerialCards"] = JsonSerializer.SerializeToNode(device.SerialCards);
        original["Cli"] = JsonSerializer.SerializeToNode(device.Cli);
        if (document["Simlet"]?["DeviceConfigurations"]?[deviceId] is JsonObject starter)
        {
            foreach (string section in new[] { "Running", "Startup" })
            {
                if (starter[section] is not JsonObject config) continue;
                foreach (string port in config.Select(pair => pair.Key)
                    .Where(port => TopologyConnectionRules.IsSerial(port) &&
                        !device.Interfaces.Contains(port, StringComparer.OrdinalIgnoreCase)).ToArray())
                    config.Remove(port);
            }
        }
        return document.ToJsonString();
    }

    public static void Validate(string json)
    {
        if (Read(Parse(json)).Devices.Count == 0)
            throw new InvalidDataException("Add a device or import a topology before applying.");
    }

    private static JsonObject Parse(string json) => JsonNode.Parse(json)!.AsObject();

    private static NetworkTopologyData Read(JsonObject document)
    {
        var topology = document.Deserialize<NetworkTopologyData>()!;
        TopologyFile.Validate(topology);
        return topology;
    }
}

