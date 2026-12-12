# Network Simulator for Linux

Build from this checkout with the .NET 10 SDK and GTK 3 installed.
The engine and GTK editor sources required to build are included.

Run from an Ubuntu X11 session:

```bash
GDK_BACKEND=x11 dotnet run --project "Network Simulator-eto.forms.csproj"
```

The app opens directly to a blank topology editor. Use **File → Import Topology** to open a .cetopology file, a supported Packet Tracer .pkt file, or decoded Packet Tracer XML. The Packet Tracer preview shows imported device and cable counts, warnings, and skipped commands. You can export the report before accepting the import. The repository
contains no labs.
