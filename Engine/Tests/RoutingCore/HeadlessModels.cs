// Headless copies of the UI-owned data containers and journals only.
// No routing, adjacency, CLI, or forwarding behavior is stubbed.
// Keep these containers aligned with NetworkTopologyEditor.cs and
// VirtualEigrpPacketAnalyzer.cs when their contracts change.
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Security.Cryptography;
namespace CertExamStudio_V2._0
{
    public sealed class PbqGradingRule
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public string Description { get; set; } = "";
        public string DeviceId { get; set; } = "";
        public string Interface { get; set; } = "";
        public string Property { get; set; } = "Address";
        public string Expected { get; set; } = "";
        public int Points { get; set; } = 5;
    }
    public sealed class TopologyDevice
    {
        [JsonIgnore] public bool PoweredOn { get; set; } = true;
        [JsonIgnore] public int PowerGeneration { get; set; }
        // R76d: stable hardware identity derives from Id, never from hostname.
        [JsonIgnore] public string SerialNumber => "CES-" + (Kind == "Router" ? "R" : "D") + "-" + Id.Replace("-", "").ToUpperInvariant();
        public bool UseDisplayName { get; set; }
        [JsonIgnore] public string DisplayLabel => Name;
        [JsonIgnore] public string DisplayHostname =>
            !string.IsNullOrWhiteSpace(Cli?.Hostname) ? Cli.Hostname : Name;
        [JsonIgnore] public string BaseMacAddress => MacAddressFor("base");
        public string MacAddressFor(string port)
        {
            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(Id + ":" + port.ToUpperInvariant()));
            // 02 = locally administered, unicast. Derivation is repeatable across reloads.
            return $"02:{bytes[0]:X2}:{bytes[1]:X2}:{bytes[2]:X2}:{bytes[3]:X2}:{bytes[4]:X2}";
        }
        public override string ToString() => DisplayHostname;

        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public string Name { get; set; } = "Router1";
        public string Kind { get; set; } = "Router";
        public string ComponentModel { get; set; } = "";
        public Dictionary<int,string> SerialCards { get; set; } = new();
        public double X { get; set; } = 100;
        public double Y { get; set; } = 100;
        public List<string> Interfaces { get; set; } = new();
        // CERTEXAM_PHASE3A_CLI_20261022
        public TopologyCliState Cli { get; set; } = new();
        public double NameOffsetX { get; set; }
        public double NameOffsetY { get; set; }
    }

    public sealed class TopologyLink
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public string FromId { get; set; } = "";
        public string ToId { get; set; } = "";
        public string Label { get; set; } = "Ethernet";
        public string FromInterface { get; set; } = "";
        public string ToInterface { get; set; } = "";
        // Null preserves implicit clocking for older topologies.
        public bool? SerialDceAtFrom { get; set; }
        public double LabelOffsetX { get; set; }
        public double LabelOffsetY { get; set; }
        public double FromOffsetX { get; set; }
        public double FromOffsetY { get; set; }
        public double ToOffsetX { get; set; }
        public double ToOffsetY { get; set; }
    }

    public sealed class TopologyCanvasLabel
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public string Text { get; set; } = "New label";
        public double X { get; set; }
        public double Y { get; set; }
        public double FontSize { get; set; } = 16;
    }
    public sealed class NetworkTopologyData
    {
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public TopologySimletSetup? Simlet { get; set; }
        public List<PbqGradingRule> GradingRules { get; set; } = new();
        public List<TopologyCanvasLabel> CanvasLabels { get; set; } = new();
        public List<TopologyDrawingShape> DrawingShapes { get; set; } = new();
        public List<TopologyDevice> Devices { get; set; } = new();
        public List<TopologyLink> Links { get; set; } = new();
        public NetworkTopologyData Clone() => JsonSerializer.Deserialize<NetworkTopologyData>(JsonSerializer.Serialize(this))!;
    }

}
