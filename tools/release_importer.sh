#!/bin/zsh
# tools/release_importer.sh [--ispc <libispc_texcomp.dylib>] [--ispc-win <ispc_texcomp.dll>] -> dist/RefluxImporter-<version>.zip
# One portable build for macOS and Windows: needs the .NET 10 runtime, runs with `dotnet RefluxImporter.dll`.
# Intel's ISPC Texture Compressor (MIT) is only put in when you give its library files.
set -e
R="$(cd "$(dirname "$0")/.." && pwd)"; I="$R/Importer"
V=$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' "$I/Importer.csproj"); O="$R/dist/RefluxImporter-$V"
rm -rf "$O" "$O.zip"; mkdir -p "$O"
dotnet publish "$I/Importer.csproj" -c Release -o "$O" -p:UseAppHost=false -p:DebugType=none > "$R/dist/publish.log" || { tail "$R/dist/publish.log"; exit 1; }
while (( $# )); do case $1 in --ispc) cp "$2" "$O/libispc_texcomp.dylib"; shift 2;; --ispc-win) cp "$2" "$O/ispc_texcomp.dll"; shift 2;; *) echo "unknown $1"; exit 1;; esac; done
cp "$R/README.md" "$R/THIRD_PARTY_NOTICES.md" "$O/"
printf '#!/bin/sh\ncd "$(dirname "$0")" && exec dotnet RefluxImporter.dll "$@"\n' > "$O/RefluxImporter.command"; chmod +x "$O/RefluxImporter.command"
printf '@echo off\r\ncd /d "%%~dp0"\r\ndotnet RefluxImporter.dll %%*\r\npause\r\n' > "$O/RefluxImporter.bat"
(cd "$R/dist" && zip -qr "RefluxImporter-$V.zip" "RefluxImporter-$V"); rm -rf "$O" "$R/dist/publish.log"
echo "$R/dist/RefluxImporter-$V.zip ($(du -h "$R/dist/RefluxImporter-$V.zip" | cut -f1))"
