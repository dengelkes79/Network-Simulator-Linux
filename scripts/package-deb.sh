#!/usr/bin/env bash
set -euo pipefail

version=${1:?Usage: package-deb.sh VERSION OUTPUT_DIRECTORY}
output=${2:?Usage: package-deb.sh VERSION OUTPUT_DIRECTORY}
if [[ ! $version =~ ^[0-9]+\.[0-9]+\.[0-9]+$ ]]; then
    echo "Version must be in MAJOR.MINOR.PATCH form." >&2
    exit 2
fi
dotnet=${DOTNET:-dotnet}
root=$(cd "$(dirname "$0")/.." && pwd)
mkdir -p "$output"
output=$(cd "$output" && pwd)
stage=$(mktemp -d)
trap 'rm -rf -- "$stage"' EXIT
app="$stage/opt/network-simulator"
docs="$stage/usr/share/doc/network-simulator"
mkdir -p "$app" "$docs" "$stage/DEBIAN" "$stage/usr/bin" "$stage/usr/share/applications"

"$dotnet" publish "$root/Network Simulator-eto.forms.csproj" -c Release -r linux-x64 --self-contained true -o "$app"
find "$app" -type f -name '*.pdb' -delete
for entry in 'Network Simulator-eto.forms' PortableNetwork.dll libcoreclr.so \
    ThirdPartyNotices/PacketTracerFormat.txt ThirdPartyNotices/PacketTracerFormat.GPL-3.0.txt; do
    test -f "$app/$entry"
done
if find "$app" -type f \( -iname '*.pkt' -o -iname '*.pka' -o -iname '*.cetopology' -o -iname '*.cesx' -o -iname '*.pcap' -o -iname '*.pcapng' \) | grep -q .; then
    echo "Unexpected lab, exam, or capture in the package." >&2
    exit 1
fi
install -m 644 "$root/THIRD-PARTY-NOTICES-LINUX.TXT" "$root/Engine/ThirdParty/FxSsh/LICENSE.txt" "$docs/"
mv "$docs/LICENSE.txt" "$docs/FxSsh-LICENSE.txt"
packages=$("$dotnet" nuget locals global-packages --list | sed 's/^global-packages: //')
for runtime in "$packages"/microsoft.netcore.app.runtime.linux-x64/*; do
    if cmp -s "$runtime/runtimes/linux-x64/native/libcoreclr.so" "$app/libcoreclr.so"; then
        install -m 644 "$runtime/LICENSE.TXT" "$docs/DOTNET-LICENSE.txt"
        install -m 644 "$runtime/THIRD-PARTY-NOTICES.TXT" "$docs/DOTNET-THIRD-PARTY-NOTICES.txt"
        break
    fi
done
test -f "$docs/DOTNET-LICENSE.txt"
cat > "$stage/usr/bin/network-simulator" <<'LAUNCHER'
#!/bin/sh
export GDK_BACKEND="${GDK_BACKEND:-x11}"
exec "/opt/network-simulator/Network Simulator-eto.forms" "$@"
LAUNCHER
chmod 755 "$stage/usr/bin/network-simulator"
cat > "$stage/usr/share/applications/network-simulator.desktop" <<'DESKTOP'
[Desktop Entry]
Type=Application
Name=Network Simulator
Comment=Design and simulate network topologies
Exec=network-simulator
TryExec=network-simulator
Terminal=false
Categories=Education;Network;
DESKTOP
cat > "$stage/DEBIAN/control" <<CONTROL
Package: network-simulator
Version: $version
Architecture: amd64
Section: education
Priority: optional
Maintainer: Daniel Engelkes <dengelkes79@users.noreply.github.com>
Depends: libc6, libgcc-s1, libstdc++6, libgtk-3-0t64 | libgtk-3-0, libicu78 | libicu76 | libicu74, libssl3t64 | libssl3, libgssapi-krb5-2, zlib1g
Recommends: libnotify4
Description: Standalone network topology simulator
 GTK desktop application for authoring and running network simulations.
CONTROL

name="network-simulator_${version}_amd64.deb"
dpkg-deb --root-owner-group --build "$stage" "$output/$name"
(cd "$output" && sha256sum "$name" > "$name.sha256")
