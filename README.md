# Network Simulator for Linux

## Install on Ubuntu amd64

Download the .deb and its checksum from the [Linux v0.1.0 release](https://github.com/dengelkes79/Network-Simulator-Linux/releases/tag/v0.1.0).
Install it with:

```bash
sudo apt install ./network-simulator_0.1.0_amd64.deb
```

Launch **Network Simulator** from Applications. The package includes the .NET runtime.
To uninstall, run `sudo apt remove network-simulator`.

## Build from source

Build from this checkout with the .NET 10 SDK and GTK 3 installed.
The engine and GTK editor sources required to build are included.

Run from an Ubuntu X11 session:

```bash
GDK_BACKEND=x11 dotnet run --project "Network Simulator-eto.forms.csproj"
```

The app opens directly to a blank topology editor. Use **File → Import Topology** to open a .cetopology file, a supported Packet Tracer .pkt file, or decoded Packet Tracer XML. The Packet Tracer preview shows imported device and cable counts, warnings, and skipped commands. You can export the report before accepting the import. The repository
contains no labs.
