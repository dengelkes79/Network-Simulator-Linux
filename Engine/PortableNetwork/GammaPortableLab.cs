using System.Diagnostics;
using System.Text.Json;

namespace CertExamStudio_V2._0;

public sealed partial class GammaPortableLab
{
    private readonly NetworkTopologyData reference;
    private System.Windows.Application simulation = new();
    private NetworkTopologyData attempt = null!;
    private readonly Dictionary<string, TopologyCliEngine> routers = new();
    private readonly Dictionary<string, TopologyHostShell> hosts = new();
    private readonly Dictionary<string, double> pendingBoots = new();
    private HashSet<string> attachedConsoles = new(StringComparer.Ordinal);

    private readonly bool authoring;

    public GammaPortableLab(string topology) : this(topology, false) { }

    public GammaPortableLab(string topology, bool authoring)
    {
        this.authoring = authoring;
        reference = JsonSerializer.Deserialize<NetworkTopologyData>(topology)
            ?? throw new InvalidDataException("The lab topology is empty.");
        if (reference.Devices.Count == 0) throw new InvalidDataException("The lab has no devices.");
        Reset();
    }

    public string Tasks => reference.Simlet?.GuidedTasks ?? "";

    public string Describe() => JsonSerializer.Serialize(new
    {
        devices = attempt.Devices.Select(d => new
        {
            id = d.Id, name = d.Name, kind = DeviceTemplateRegistry.ArtworkKind(d.Kind, d.ComponentModel), x = d.X, y = d.Y,
            state = !d.PoweredOn ? "Off" : d.Cli.IsBooting ? "Starting" : "On",
            power = TopologyDevicePower.Supported(d)
        }),
        links = attempt.Links.Select(l => new
        {
            id = l.Id, from = l.FromId, to = l.ToId, left = l.FromInterface, right = l.ToInterface,
            up = attempt.Devices.FirstOrDefault(d => d.Id == l.FromId) is { } from
                && attempt.Devices.FirstOrDefault(d => d.Id == l.ToId) is { } to
                && TopologyLinkRuntime.IsCableOperational(l, from, l.FromInterface, to, l.ToInterface)
        })
    });

    public void Reset()
    {
        if (attempt != null) DisconnectAdapters();
        simulation = new System.Windows.Application();
        attempt = authoring ? reference.Clone() : TopologySimlet.CreateAttempt(reference);
        routers.Clear();
        hosts.Clear();
        pendingBoots.Clear();
        Tick();
    }

    public void SetPower(string id, bool on)
    {
        var device = Device(id);
        if (!TopologyDevicePower.Supported(device) || device.PoweredOn == on) return;
        var router = Router(device);
        if (on)
        {
            router.BeginPowerOn();
            pendingBoots[id] = Now + 3;
        }
        else
        {
            router.PowerOff();
            pendingBoots.Remove(id);
        }
        Tick();
    }

    public void StartAll()
    {
        foreach (var device in attempt.Devices) SetPower(device.Id, true);
    }

    public string Execute(string id, string command)
    {
        var device = Device(id);
        if (!device.PoweredOn) return "Device is powered off.";
        if (device.Cli.IsBooting) return "Device is starting.";
        if (TopologyDevicePower.Supported(device))
        {
            var router = Router(device);
            string response = "";
            simulation.Run(() => response = router.Execute(command));
            if (router.BootInProgress) pendingBoots[id] = Now + 3;
            return response;
        }
        if (!TopologyEndDevice.Supported(device)) return "This device has no command console.";
        if (TopologyVoice.Supported(device) && (command.Trim().Equals("voice", StringComparison.OrdinalIgnoreCase) ||
            command.TrimStart().StartsWith("voice ", StringComparison.OrdinalIgnoreCase)))
            return ExecuteVoice(device, command.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        return Host(device).Execute(command).Output;
    }

    private string ExecuteVoice(TopologyDevice device, string[] words)
    {
        var settings = device.Cli.Voice;
        if (device.Kind == "IPPhone")
        {
            if (words.Length == 2 && words[1] == "status")
            {
                string status = TopologyVoice.Status(attempt, device, TopologyVoice.Register(attempt, device));
                return TopologyVoice.Current(attempt, device) is { } call
                    ? status + Environment.NewLine + (call.Connected ? "Call connected" : call.Callee == device.Id ? "Incoming call" : "Ringing")
                    : status;
            }
            if (words.Length == 3 && words[1] == "manager" && TopologyGre.Address(words[2], out _))
            {
                settings.ManagerAddress = words[2];
                return "Call manager address set.";
            }
            if (words.Length == 3 && words[1] == "poe" && words[2] is "on" or "off")
            {
                settings.UsePoe = words[2] == "on";
                return "Phone power input updated.";
            }
            if (words.Length == 3 && words[1] == "dial") return TopologyVoice.Dial(attempt, device, words[2]) ?? "Ringing";
            if (words.Length == 2 && words[1] == "answer") return TopologyVoice.Answer(attempt, device) ?? "Call connected";
            if (words.Length == 2 && words[1] == "hangup")
            {
                TopologyVoice.HangUp(attempt, device);
                return "Call ended.";
            }
            return "voice status | manager <IPv4> | poe on/off | dial <extension> | answer | hangup";
        }

        if (words.Length == 2 && words[1] == "status")
        {
            var assignments = settings.Extensions.Select(entry =>
                (attempt.Devices.FirstOrDefault(phone => phone.Id == entry.Key)?.Name ?? entry.Key) + " " + entry.Value);
            return "Call service " + (settings.ServiceEnabled ? "enabled" : "disabled")
                + Environment.NewLine + string.Join(Environment.NewLine, assignments);
        }
        if (words.Length == 3 && words[1] == "service" && words[2] is "on" or "off")
        {
            settings.ServiceEnabled = words[2] == "on";
            return settings.ServiceEnabled ? "Call service enabled." : "Call service disabled.";
        }
        if (words.Length == 4 && words[1] == "assign" && TopologyVoice.ValidExtension(words[3]))
        {
            var phone = attempt.Devices.FirstOrDefault(item => item.Kind == "IPPhone" &&
                item.Name.Equals(words[2], StringComparison.OrdinalIgnoreCase));
            if (phone == null) return "Choose an IP phone by name.";
            if (settings.Extensions.Any(entry => entry.Key != phone.Id && entry.Value == words[3]))
                return "That extension is already assigned.";
            settings.Extensions[phone.Id] = words[3];
            return "Extension assigned.";
        }
        return "voice status | service on/off | assign <phone-name> <extension>";
    }

    public string Prompt(string id)
    {
        var device = Device(id);
        if (!device.PoweredOn) return "Powered off";
        if (device.Cli.IsBooting) return "Starting…";
        return TopologyDevicePower.Supported(device) ? Router(device).Prompt :
            TopologyEndDevice.Supported(device) ? Host(device).Prompt.TrimEnd() : ">";
    }

    public string? CommandHelp(string id, string prefix)
    {
        var device = Device(id);
        if (!TopologyDevicePower.Supported(device) || !device.PoweredOn || device.Cli.IsBooting) return null;
        var cli = Router(device);
        return cli.AwaitingPassword || cli.AwaitingMotdBanner || cli.AwaitingConfirmation
            ? null : cli.Help(prefix, contextOnly: true);
    }

    public string CompleteCommand(string id, string input)
    {
        var device = Device(id);
        if (!TopologyDevicePower.Supported(device) || !device.PoweredOn || device.Cli.IsBooting) return input;
        var cli = Router(device);
        return cli.AwaitingPassword || cli.AwaitingMotdBanner || cli.AwaitingConfirmation
            ? input : cli.Complete(input, contextOnly: true);
    }

    public string DrainConsoleSyslog(string id)
    {
        var device = Device(id);
        if (!TopologyDevicePower.Supported(device) || !device.PoweredOn || device.Cli.IsBooting) return "";
        var router = Router(device);
        if (router.BootInProgress) return "";
        string output = "";
        simulation.Run(() => output = router.DrainSyslog());
        return output;
    }

    public string Configuration(string id) => JsonSerializer.Serialize(Device(id).Cli);

    public string RoutingTable(string id, bool ipv6)
    {
        var device = Device(id);
        if (!TopologyDevicePower.Supported(device) || !device.PoweredOn || device.Cli.IsBooting) return "";
        var observer = new TopologyCliEngine(device, attempt);
        observer.Execute("enable");
        return observer.Execute(ipv6 ? "show ipv6 route" : "show ip route");
    }

    private TopologyHostShell Host(TopologyDevice device)
    {
        if (!hosts.TryGetValue(device.Id, out var shell))
            hosts[device.Id] = shell = new TopologyHostShell(attempt, device, bash: !TopologyDnsServer.Supported(device));
        return shell;
    }

    public void Tick() => Advance(device => attachedConsoles.Contains(device.Id));

    public void TickWithConsoles(string[] deviceIds)
    {
        attachedConsoles = deviceIds.ToHashSet(StringComparer.Ordinal);
        Tick();
    }

    private void Advance(Func<TopologyDevice, bool>? consoleAttached) => simulation.Run(() =>
    {
        double now = Now;
        foreach (var entry in pendingBoots.Where(entry => entry.Value <= now).ToArray())
        {
            var router = Router(Device(entry.Key));
            router.FinishBoot();
            router.AcknowledgeBootReturn();
            pendingBoots.Remove(entry.Key);
        }
        TopologySimulationRuntime.Advance(attempt, now, consoleAttached);
        simulation.Dispatcher.Tick();
    });

    private TopologyDevice Device(string id) => attempt.Devices.Single(d => d.Id == id);
    private TopologyCliEngine Router(TopologyDevice device)
    {
        if (!routers.TryGetValue(device.Id, out var engine))
            routers[device.Id] = engine = new TopologyCliEngine(device, attempt);
        return engine;
    }

    private static double Now => Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency;
}
