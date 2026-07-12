#!/usr/bin/env bash
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
RUNTIME="linux-x64"
CONFIGURATION="Release"
SKIP_TESTS=0
PACKAGE=0

usage() {
    cat <<'EOF'
Usage: ./Build.sh [--runtime linux-x64|win-x64] [--configuration Debug|Release]
                  [--skip-tests] [--package]
EOF
}

while (($#)); do
    case "$1" in
        --runtime)
            RUNTIME="$2"
            shift 2
            ;;
        --configuration)
            CONFIGURATION="$2"
            shift 2
            ;;
        --skip-tests)
            SKIP_TESTS=1
            shift
            ;;
        --package)
            PACKAGE=1
            shift
            ;;
        --help|-h)
            usage
            exit 0
            ;;
        *)
            echo "Unknown argument: $1" >&2
            usage >&2
            exit 2
            ;;
    esac
done

case "$RUNTIME" in
    linux-x64|win-x64) ;;
    *) echo "Unsupported runtime: $RUNTIME" >&2; exit 2 ;;
esac

case "$CONFIGURATION" in
    Debug|Release) ;;
    *) echo "Unsupported configuration: $CONFIGURATION" >&2; exit 2 ;;
esac

export DOTNET_ROOT="${DOTNET_ROOT:-$HOME/.dotnet}"
if [[ -x "$DOTNET_ROOT/dotnet" ]]; then
    export PATH="$DOTNET_ROOT:$PATH"
fi

SOLUTION="$ROOT/upstream/ModsOfMistriaInstaller.sln"
NUGET_CONFIG="$ROOT/NuGet.Config"
GUI_PROJECT="$ROOT/upstream/ModsOfMistriaGUI/ModsOfMistriaGUI.csproj"
CLI_PROJECT="$ROOT/upstream/ModsOfMistriaCommandLine/ModsOfMistriaCommandLine.csproj"
OUTPUT="$ROOT/dist/$RUNTIME"

if ((SKIP_TESTS == 0)); then
    echo "Running MOMI GML Fork tests on $(uname -s)..."
    dotnet restore "$SOLUTION" --configfile "$NUGET_CONFIG"
    dotnet test "$SOLUTION" -c "$CONFIGURATION" --no-restore
fi

rm -rf "$OUTPUT"
mkdir -p "$OUTPUT/gui" "$OUTPUT/cli"

echo "Publishing GUI for $RUNTIME..."
dotnet restore "$GUI_PROJECT" -r "$RUNTIME" --configfile "$NUGET_CONFIG"
dotnet publish "$GUI_PROJECT" -c "$CONFIGURATION" -r "$RUNTIME" \
    --self-contained false --no-restore -o "$OUTPUT/gui"

echo "Publishing CLI for $RUNTIME..."
dotnet restore "$CLI_PROJECT" -r "$RUNTIME" --configfile "$NUGET_CONFIG"
dotnet publish "$CLI_PROJECT" -c "$CONFIGURATION" -r "$RUNTIME" \
    --self-contained false --no-restore -o "$OUTPUT/cli"

if ((PACKAGE == 1)); then
    mkdir -p "$ROOT/release"
    VERSION="$(dotnet msbuild "$GUI_PROJECT" -nologo -verbosity:quiet -getProperty:Version)"
    if [[ "$RUNTIME" == "win-x64" ]]; then
        SOURCE="$OUTPUT/gui/MOMI-GML-Fork.exe"
        ASSET="$ROOT/release/MOMI-GML-Fork-$VERSION-$RUNTIME.exe"
    else
        SOURCE="$OUTPUT/gui/MOMI-GML-Fork-linux"
        ASSET="$ROOT/release/MOMI-GML-Fork-$VERSION-$RUNTIME"
    fi
    cp "$SOURCE" "$ASSET"
    chmod +x "$ASSET"
    echo "Created $ASSET"
fi

echo "Build complete: $OUTPUT"
