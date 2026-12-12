using System.Text.Json;
using System.Text.Json.Nodes;

namespace CertExamStudio_V2._0;

public sealed partial class GammaPortableLab
{
    public string ConfigurationAdapters() => JsonSerializer.Serialize(TopologyCloudNpcap.Adapters());

    public string DeviceSettings(string id)
    {
        var device = Device(id);
        return JsonSerializer.Serialize(new { device.Kind, device.Name, device.Interfaces, device.Cli });
    }

    public void DisconnectAdapters() => TopologyCloudHost.DisconnectAll(attempt);

    public string DeviceAction(string id, string operation, string json)
    {
        var device = Device(id);
        var values = JsonNode.Parse(json)!.AsObject();
        string Text(string key) => ((string?)values[key] ?? "").Trim();
        bool Flag(string key) => (bool?)values[key] == true;
        string port = Text("port");

        string? error;
        switch (operation)
        {
            case "ipv4":
                if (!TopologyEndDevice.Supported(device) && !TopologyCloud.Supported(device))
                    return "This device uses its own management configuration.";
                error = TopologyCloud.Supported(device) ?
                    TopologyCloud.ConfigureInterface(device, port, Text("address"), Text("mask"), Flag("enabled")) :
                    Flag("dhcp") ? TopologyDhcpServer.EnableClient(attempt, device, port, Flag("enabled")) :
                    TopologyEndDevice.Configure(device, port, Text("address"), Text("mask"), Text("gateway"), Text("dns"), Flag("enabled"), attempt);
                break;

            case "ipv6":
                if (!TopologyEndDevice.Supported(device)) return "Select an end device.";
                error = TopologyHostShell.SaveIpv6(attempt, device, port, Flag("auto"),
                    Flag("clear") ? null : Text("address"), Text("gateway"));
                break;

            case "dns":
                if (!TopologyDnsServer.Supported(device)) return "Select a DNS server.";
                error = Text("recordType") switch
                {
                    "MX" => TopologyDnsServer.SetMxRecord(device, Text("name"), Text("value"), Flag("remove")),
                    "PTR" => TopologyDnsServer.SetPtrRecord(device, Text("name"), Text("value"), Flag("remove")),
                    _ => TopologyDnsServer.SetRecord(device, Text("name"), Text("value"), Flag("remove"), Text("recordType") == "AAAA")
                };
                if (string.IsNullOrEmpty(error))
                {
                    device.Cli.DnsServer.Enabled = Flag("enabled");
                    device.Cli.DnsServer.LearnDhcpRecords = Flag("learn");
                }
                break;

            case "dns-service":
                if (!TopologyDnsServer.Supported(device)) return "Select a DNS server.";
                device.Cli.DnsServer.Enabled = Flag("enabled");
                device.Cli.DnsServer.LearnDhcpRecords = Flag("learn");
                error = null;
                break;

            case "dhcp-service":
                if (!TopologyDhcpServer.IsDedicatedServer(device)) return "Select a DHCP server.";
                TopologyDhcpServer.SetDedicatedService(device, Flag("enabled"));
                error = null;
                break;

            case "dhcp-scope":
                if (!TopologyDhcpServer.IsDedicatedServer(device)) return "Select a DHCP server.";
                if (Flag("remove"))
                {
                    TopologyDhcpServer.RemoveScope(device, Text("name"));
                    error = null;
                    break;
                }
                var previousScope = device.Cli.Dhcp.Pools.GetValueOrDefault(Text("name"));
                error = TopologyDhcpServer.SaveScope(device, Text("name"), new TopologyDhcpPool
                {
                    Active = Flag("active"), Network = Text("network"), Mask = Text("mask"),
                    RangeStart = Text("start"), RangeEnd = Text("end"),
                    DefaultRouters = Text("gateway").Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList(),
                    DnsServers = Text("dns").Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList(),
                    DomainName = Text("domain"), LeaseSeconds = previousScope?.LeaseSeconds ?? 86400,
                    Exclusions = previousScope?.Exclusions.ToList() ?? []
                });
                break;

            case "http":
                error = TopologyWebServer.Configure(attempt, device, Flag("enabled"), (string?)values["page"] ?? "");
                break;

            case "browse":
                var response = TopologyWebServer.Request(attempt, device, Text("destination"));
                return response.Status + Environment.NewLine + response.Page;

            case "wifi-scan":
                return JsonSerializer.Serialize(TopologyWireless.Scan(attempt)
                    .Select(ap => new { ap.Id, Name = TopologyWireless.Ssid(attempt, ap) + " · " + ap.Name }));

            case "wifi-join":
                var ap = attempt.Devices.FirstOrDefault(item => item.Id == Text("ap"));
                if (ap == null) return "Select an available access point.";
                error = TopologyWireless.Join(attempt, device, ap, (string?)values["passphrase"] ?? "", Text("username"));
                break;

            case "wifi-leave":
                TopologyWireless.Disconnect(attempt, device);
                error = null;
                break;

            case "aaa":
                if (!TopologyAaaServer.Supported(device)) return "Select a Server.";
                var aaa = device.Cli.AaaServer;
                if (!Enum.TryParse<TopologyAaaServerProfile>(Text("profile"), out var profile) || !Enum.IsDefined(profile))
                    return "Select an AAA profile.";
                aaa.Profile = profile;
                aaa.PolicyUsers = Text("policy").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .ToHashSet(StringComparer.Ordinal);
                error = null;
                break;

            case "aaa-client":
                if (!TopologyAaaServer.Supported(device)) return "Select a Server.";
                error = Flag("remove")
                    ? device.Cli.AaaServer.Clients.Remove(Text("address")) ? null : "Client not found."
                    : TopologyAaaServer.SetClient(device.Cli.AaaServer, Text("address"), (string?)values["secret"] ?? "");
                break;

            case "aaa-user":
                if (!TopologyAaaServer.Supported(device)) return "Select a Server.";
                error = Flag("remove")
                    ? device.Cli.AaaServer.Users.Remove(Text("username")) ? null : "User not found."
                    : TopologyAaaServer.SetUser(device.Cli.AaaServer, Text("username"), (string?)values["password"] ?? "",
                        (int?)values["privilege"] ?? 1);
                break;

            case "mail-server":
                error = TopologyMailServer.Configure(device, Text("domain"), Flag("smtp"), Flag("imap"),
                    Flag("authentication"), Flag("relay"), Text("outgoing"), Text("incoming"));
                break;

            case "mail-account":
                if (!TopologyMailServer.Supported(device)) return "Select a mail server.";
                error = TopologyMailServer.SaveAccount(device, Text("username"), (string?)values["password"] ?? "");
                break;

            case "mail-client":
                error = TopologyMailServer.ConfigureClient(device, Text("outgoing"), Text("incoming"), Text("username"));
                break;

            case "mail-send":
                return TopologyMailServer.Send(attempt, device, (string?)values["password"] ?? "", Text("recipient"),
                    Text("subject"), (string?)values["body"] ?? "").Status;

            case "mail-receive":
                var inbox = TopologyMailServer.Receive(attempt, device, (string?)values["password"] ?? "");
                return inbox.Status + Environment.NewLine + string.Join(Environment.NewLine + Environment.NewLine,
                    (inbox.Messages ?? []).Select(message => message.From + " — " + message.Subject + Environment.NewLine + message.Body));

            case "voice":
                if (!TopologyVoice.Supported(device)) return "Select an IP phone or Call Manager.";
                return ExecuteVoice(device, ("voice " + Text("command")).Split(' ', StringSplitOptions.RemoveEmptyEntries));

            case "ap":
                error = TopologyWireless.Configure(attempt, device, Flag("enabled"), Text("ssid"), (string?)values["passphrase"] ?? "");
                break;

            case "controller":
                if (!TopologyWirelessController.Supported(device)) return "Select a wireless LAN controller.";
                error = TopologyWirelessController.Configure(attempt, device, Text("address"), Text("mask"), (int?)values["vlan"] ?? 0,
                    Flag("enabled"), Text("ssid"), (string?)values["passphrase"] ?? "", Text("gateway"));
                break;

            case "cloud-config":
                if (!TopologyCloud.Supported(device) || !device.Interfaces.Contains(port))
                    return "Select a Cloud Ethernet interface.";
                string mode = Text("mode");
                if (mode is not ("Simulated" or "HostNat" or "EthernetBridge" or "PhysicalDhcp"))
                    return "Choose a Cloud mode.";
                TopologyCloudHost.Disconnect(attempt, device);
                var cloud = device.Cli.Cloud;
                cloud.Mode = mode;
                cloud.HostPort = port;
                cloud.PhysicalAdapter = mode is "EthernetBridge" or "PhysicalDhcp" ? Text("adapter") : "";
                cloud.Enabled = Flag("enabled");
                TopologyCloud.PreparePhysicalDhcp(device);
                error = null;
                break;

            case "cloud-connect":
                if (!TopologyCloud.Supported(device)) return "Select a Cloud.";
                error = device.Cli.Cloud.Mode switch
                {
                    "EthernetBridge" => TopologyCloudBridge.Connect(attempt, device),
                    "PhysicalDhcp" => ConnectPhysicalDhcp(device),
                    "HostNat" => TopologyCloudHost.Connect(attempt, device),
                    _ => "Simulated mode does not connect to a host adapter."
                };
                return error ?? "Cloud connection active.";

            case "cloud-disconnect":
                TopologyCloudHost.Disconnect(attempt, device);
                return "Cloud disconnected.";

            case "cloud-status":
                return TopologyCloud.Diagnostics(attempt, device);

            case "printer":
                return string.Join(Environment.NewLine, TopologyPrinter.Output(attempt, device)
                    .Select(page => $"{page.Number}. {page.Source} → {page.Printer} ({page.Address})"));

            case "print":
                var page = TopologyPrinter.PrintTestPage(attempt, device, Text("address"), out var printError);
                return page == null ? printError : $"Printed test page {page.Number}.";

            default:
                return "Unsupported device configuration action.";
        }
        return string.IsNullOrEmpty(error) ? "Configuration applied." : error;
    }

    private string? ConnectPhysicalDhcp(TopologyDevice cloud)
    {
        try
        {
            // Open and close capture first so Connect reports missing drivers or permissions immediately.
            using var probe = TopologyCloudNpcap.OpenBridge(cloud.Cli.Cloud.PhysicalAdapter);
            return TopologyCloudPhysicalDhcp.Connect(attempt, cloud);
        }
        catch (Exception error) when (error is InvalidOperationException or DllNotFoundException or PlatformNotSupportedException)
        {
            return error.Message;
        }
    }

    public async Task<string> RenewDeviceDhcp(string id, string port, bool renew, CancellationToken token)
    {
        var device = Device(id);
        if (device.Cli.Running.GetValueOrDefault(port)?.DhcpEnabled != true) return "Enable DHCP on the selected interface first.";
        return await TopologyDhcpServer.ClientActionAsync(attempt, device, port, renew, token)
            ?? (renew ? "DHCP lease renewed." : "DHCP lease released.");
    }
}

