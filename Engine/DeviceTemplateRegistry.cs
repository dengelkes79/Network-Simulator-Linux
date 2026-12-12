using System;
using System.Collections.Generic;
using System.Linq;

namespace CertExamStudio_V2._0;

    internal static class DeviceTemplateRegistry
    {
        private static readonly Dictionary<string, (string Prefix, string Group, string[] Ports)> Items = new()
        {
            ["IPPhone"] = ("PHONE", "EndDevices", new[] { "Ethernet0" }),
            ["CallManager"] = ("CM", "Infrastructure", new[] { "Ethernet0" }),
            ["WirelessAP"] = ("AP", "Network", new[] { "Ethernet0", "Radio0" }),
            ["SDWANAppliance"] = ("SDW", "Network", new[] { "WAN0", "WAN1", "Ethernet0", "Ethernet1" }),
            ["WirelessLANController"] = ("WLC", "Network", new[] { "Ethernet0", "Ethernet1", "Management0" }),
            ["NetworkAccessControl"] = ("NAC", "Security", new[] { "Ethernet0", "Management0" }),
            ["BastionHost"] = ("BST", "Security", new[] { "Ethernet0", "Management0" }),
            ["CertificateAuthority"] = ("CA", "Security", new[] { "Ethernet0", "Management0" }),
            ["SecretsVault"] = ("VLT", "Security", new[] { "Ethernet0", "Management0" }),
            ["UPS"] = ("UPS", "Infrastructure", new[] { "Management0" }),
            ["SANStorageArray"] = ("SAN", "Infrastructure", new[] { "Ethernet0", "Ethernet1", "Management0" }),
            ["SyslogCollector"] = ("LOG", "Infrastructure", new[] { "Ethernet0", "Management0" }),
            ["ThinClient"] = ("TC", "EndDevices", new[] { "Ethernet0" }),
            ["Cisco2811"] = ("R", "Network", new[] { "FastEthernet0/0", "FastEthernet0/1" }),
            ["Cisco2911"] = ("R", "Network", new[] { "GigabitEthernet0/0", "GigabitEthernet0/1", "GigabitEthernet0/2" }),
            ["Catalyst3650"] = ("SW", "Network", Enumerable.Range(1, 24).Select(i => "GigabitEthernet1/0/" + i)
                .Concat(Enumerable.Range(1, 4).Select(i => "GigabitEthernet1/1/" + i)).ToArray()),
            ["Catalyst2960"] = ("SW", "Network", Enumerable.Range(1, 24).Select(i => "FastEthernet0/" + i)
                .Concat(new[] { "GigabitEthernet0/1", "GigabitEthernet0/2" }).ToArray()),
            ["NexusSwitch"] = ("NXS", "Network", new[] { "Ethernet1/1", "Ethernet1/2", "Ethernet1/3", "Ethernet1/4", "Ethernet1/5", "Ethernet1/6", "Ethernet1/7", "Ethernet1/8" }),
            ["Layer3Switch"] = ("L3SW", "Network", new[] { "GigabitEthernet0/1", "GigabitEthernet0/2", "GigabitEthernet0/3", "GigabitEthernet0/4", "GigabitEthernet0/5", "GigabitEthernet0/6", "GigabitEthernet0/7", "GigabitEthernet0/8" }),
            ["InternetWAN"] = ("WAN", "Network", new[] { "WAN0", "Ethernet0" }),
            ["EthernetHub"] = ("HUB", "Network", new[] { "Ethernet1", "Ethernet2", "Ethernet3", "Ethernet4" }),
            ["Laptop"] = ("LAP", "EndDevices", new[] { "Ethernet0", "WiFi0" }),
            ["Printer"] = ("PRN", "EndDevices", new[] { "Ethernet0" }),
            ["MobileDevice"] = ("MOB", "EndDevices", new[] { "WiFi0" }),
            ["IoTDevice"] = ("IOT", "EndDevices", new[] { "WiFi0" }),
            ["IDSSensor"] = ("IDS", "Security", new[] { "Management0", "Monitor0" }),
            ["IPSSensor"] = ("IPS", "Security", new[] { "Ethernet0", "Ethernet1", "Management0" }),
            ["VPNGateway"] = ("VPN", "Security", new[] { "Ethernet0", "Ethernet1" }),
            ["WAFProxy"] = ("WAF", "Security", new[] { "Ethernet0", "Ethernet1" }),
            ["NetworkTap"] = ("TAP", "Security", new[] { "Ethernet0", "Ethernet1", "Monitor0" }),
            ["LoadBalancer"] = ("LB", "Infrastructure", new[] { "Ethernet0", "Ethernet1" }),
            ["DNSServer"] = ("DNS", "Infrastructure", new[] { "Ethernet0", "Ethernet1" }),
            ["DHCPServer"] = ("DHCP", "Infrastructure", new[] { "Ethernet0", "Ethernet1" }),
            ["WebServer"] = ("WEB", "Infrastructure", new[] { "Ethernet0", "Ethernet1" }),
            ["VirtualizationHost"] = ("HV", "Infrastructure", new[] { "Ethernet0", "Ethernet1", "Ethernet2", "Ethernet3" }),
            ["NASStorage"] = ("NAS", "Infrastructure", new[] { "Ethernet0", "Ethernet1" }),
            ["MailServer"] = ("MAIL", "Infrastructure", new[] { "Ethernet0", "Ethernet1" })
        };
        internal static bool IsExpanded(string kind) => Items.ContainsKey(kind);
        internal static string Prefix(string kind) => Items.TryGetValue(kind, out var entry) ? entry.Prefix : kind switch
        { "Router" => "R", "Switch" => "SW", "Workstation" => "PC", "Firewall" => "ASA",
          "Server" => "SRV", "Database" => "DB", "Monitoring" => "NMS", "Cloud" => "CLD", "Backup" => "BKP", _ => "DEV" };
        internal static string Category(string kind) => Items.TryGetValue(kind, out var entry) ? entry.Group : "Network";
        internal static List<string> Ports(string kind) => Items.TryGetValue(kind, out var entry)
            ? entry.Ports.ToList() : kind switch
            { "Router" => new() { "GigabitEthernet0/0", "GigabitEthernet0/1", "GigabitEthernet0/2" },
              "Switch" => Enumerable.Range(1,8).Select(n => "GigabitEthernet0/" + n).ToList(),
              "Firewall" => new() { "GigabitEthernet0/0", "GigabitEthernet0/1", "GigabitEthernet0/2" },
              "Server" or "Database" or "Monitoring" or "Cloud" or "Backup" => new() { "Ethernet0", "Ethernet1" },
              _ => new() { "Ethernet0" }
            };
        internal sealed record Entry(string Kind, string Glyph, string Label, string Description, string Group);

    internal static readonly Entry[] Palette =
    [
        new("Router", "◉", "Router", "Layer 3 device", "Network Devices"),
        new("Switch", "▦", "Switch", "Ethernet switching", "Network Devices"),
        new("Firewall", "", "Cisco ASA", "ASA routed firewall (Stage 1)", "Network Devices"),
        new("Workstation", "▣", "PC", "Workstation / host", "End Devices"),
        new("IPPhone", "☎", "IP Phone", "Dial and receive calls", "End Devices"),
        new("CallManager", "☎", "Call Manager", "Assign extensions and route calls", "End Devices"),
        new("Server", "", "Server", "Application / file host", "Infrastructure & Security"),
        new("Database", "", "Database", "Data storage", "Infrastructure & Security"),
        new("Monitoring", "", "Monitoring", "Network monitoring / SIEM", "Infrastructure & Security"),
        new("Cloud", "", "Cloud", "Layer 2 Ethernet bridge to a physical adapter", "Infrastructure & Security"),
        new("Backup", "", "Backup", "Data protection", "Infrastructure & Security"),
        new("WirelessAP", "", "Wireless Access Point", "Connectivity", "Infrastructure & Security"),
        new("Layer3Switch", "", "Layer 3 Switch", "Connectivity", "Infrastructure & Security"),
        new("Cisco2811", "", "Cisco 2811", "Connectivity", "Infrastructure & Security"),
        new("Cisco2911", "", "Cisco 2911/K9", "Connectivity", "Infrastructure & Security"),
        new("Catalyst3650", "", "Cisco Catalyst 3650-24PS", "Connectivity", "Infrastructure & Security"),
        new("Catalyst2960", "", "Cisco Catalyst 2960-24TT", "Connectivity", "Infrastructure & Security"),
        new("NexusSwitch", "", "Cisco Nexus Switch", "Connectivity", "Infrastructure & Security"),
        new("InternetWAN", "", "Internet / WAN", "Connectivity", "Infrastructure & Security"),
        new("EthernetHub", "", "Ethernet Hub", "Connectivity", "Infrastructure & Security"),
        new("Laptop", "", "Laptop", "Client device", "Infrastructure & Security"),
        new("Printer", "", "Printer", "Client device", "Infrastructure & Security"),
        new("MobileDevice", "", "Mobile Device", "Client device", "Infrastructure & Security"),
        new("IoTDevice", "", "IoT Device", "Client device", "Infrastructure & Security"),
        new("IDSSensor", "", "IDS Sensor", "Security appliance", "Infrastructure & Security"),
        new("IPSSensor", "", "IPS Sensor", "Security appliance", "Infrastructure & Security"),
        new("VPNGateway", "", "VPN Gateway", "Security appliance", "Infrastructure & Security"),
        new("WAFProxy", "", "WAF / Reverse Proxy", "Security appliance", "Infrastructure & Security"),
        new("NetworkTap", "", "Network TAP", "Security appliance", "Infrastructure & Security"),
        new("LoadBalancer", "", "Load Balancer", "Infrastructure service", "Infrastructure & Security"),
        new("DNSServer", "", "DNS Server", "Infrastructure service", "Infrastructure & Security"),
        new("DHCPServer", "", "DHCP Server", "Infrastructure service", "Infrastructure & Security"),
        new("WebServer", "", "Web Server", "Infrastructure service", "Infrastructure & Security"),
        new("VirtualizationHost", "", "Virtualization Host", "Infrastructure service", "Infrastructure & Security"),
        new("NASStorage", "", "NAS / SAN Storage", "Infrastructure service", "Infrastructure & Security"),
        new("MailServer", "", "Mail Server", "Infrastructure service", "Infrastructure & Security"),
        new("SDWANAppliance", "", "SD-WAN Appliance", "WAN routing", "Infrastructure & Security"),
        new("WirelessLANController", "", "Wireless LAN Controller", "Wireless management", "Infrastructure & Security"),
        new("NetworkAccessControl", "", "Network Access Control", "Security appliance", "Infrastructure & Security"),
        new("BastionHost", "", "Bastion Host", "Secure administration", "Infrastructure & Security"),
        new("CertificateAuthority", "", "Certificate Authority", "Security service", "Infrastructure & Security"),
        new("SecretsVault", "", "Secrets Vault", "Security service", "Infrastructure & Security"),
        new("UPS", "", "UPS", "Power infrastructure", "Infrastructure & Security"),
        new("SANStorageArray", "", "SAN Storage Array", "Storage infrastructure", "Infrastructure & Security"),
        new("SyslogCollector", "", "Syslog Collector", "Logging infrastructure", "Infrastructure & Security"),
        new("ThinClient", "", "Thin Client", "Client device", "Infrastructure & Security"),
    ];

    internal static TopologyDevice Create(string kind, string name, double x, double y)
    {
        string model = kind switch
        {
            "NexusSwitch" => "CiscoNexus",
            "Catalyst3650" => "Cisco3650",
            "Catalyst2960" => "Cisco2960",
            _ => TopologyConnectionRules.ModularRouter(kind) ? kind : ""
        };
        string deviceKind = kind switch
        {
            "NexusSwitch" or "Catalyst3650" => "Layer3Switch",
            "Catalyst2960" => "Switch",
            _ => TopologyConnectionRules.ModularRouter(kind) ? "Router" : kind
        };
        return new TopologyDevice
        {
            Name = name, Kind = deviceKind, ComponentModel = model, Interfaces = Ports(kind),
            Cli = new TopologyCliState
            {
                Hostname = kind == "Router" ? "Router" :
                    deviceKind is "Layer3Switch" or "Switch" ? "Switch" : name
            },
            X = x, Y = y
        };
    }

    internal static string ArtworkKind(string kind, string model) => (kind, model) switch
    {
        ("Layer3Switch", "CiscoNexus") => "NexusSwitch",
        ("Layer3Switch", "Cisco3650") => "Catalyst3650",
        ("Switch", "Cisco2960") => "Catalyst2960",
        ("Router", _) when TopologyConnectionRules.ModularRouter(model) => model,
        _ => kind
    };
}
