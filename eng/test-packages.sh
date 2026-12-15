#!/usr/bin/env bash
# Run from the repository root with both supported SDKs installed.
set -euo pipefail
feed=$(cd "${1:?Pass the directory containing the packed NuGet packages}" && pwd)
export CandidateVersion
CandidateVersion=$(dotnet msbuild src/Iodine.Validation/Iodine.Validation.csproj -getProperty:Version)
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT

# Keep the consumer outside Directory.Build.props and out of the developer's package cache.
cp eng/package-consumer/{Consumer.csproj,Program.cs} "$work/"
cd "$work"
export NUGET_PACKAGES="$work/packages"
cat > NuGet.Config <<EOF_CONFIG
<configuration>
  <packageSources>
    <clear />
    <add key="candidate" value="$feed" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
  <packageSourceMapping>
    <packageSource key="candidate"><package pattern="Iodine.Validation*" /></packageSource>
    <packageSource key="nuget.org"><package pattern="*" /></packageSource>
  </packageSourceMapping>
</configuration>
EOF_CONFIG
export SdkMajor
for SdkMajor in 10 11; do
    echo "{\"sdk\":{\"version\":\"$SdkMajor.0.100\",\"rollForward\":\"latestFeature\"}}" > global.json
    dotnet --version
    dotnet run -c Release
done
