#!/usr/bin/env bash
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
RUNTIME="linux-x64"
CONFIGURATION="Release"
SKIP_TESTS=0
PACKAGE=0

usage() {
    cat <<'EOF'
Usage: ./Build.sh [--runtime linux-x64|win-x64|osx-arm64|osx-x64]
                  [--configuration Debug|Release]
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
    linux-x64|win-x64|osx-arm64|osx-x64) ;;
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
VERSION="$(dotnet msbuild "$GUI_PROJECT" -nologo -verbosity:quiet -getProperty:Version)"
SELF_CONTAINED=false
if [[ "$RUNTIME" == linux-* || "$RUNTIME" == osx-* ]]; then
    # Downloaded Linux/macOS applications must run without a separately discoverable
    # .NET installation. Windows remains framework-dependent to avoid Defender's
    # extract-all single-file behavior heuristic.
    SELF_CONTAINED=true
fi

if ((SKIP_TESTS == 0)); then
    echo "Running MOMI - GML Edition tests on $(uname -s)..."
    dotnet restore "$SOLUTION" --configfile "$NUGET_CONFIG"
    dotnet test "$SOLUTION" -c "$CONFIGURATION" --no-restore
fi

rm -rf "$OUTPUT"
mkdir -p "$OUTPUT/gui" "$OUTPUT/cli"

echo "Publishing GUI for $RUNTIME..."
dotnet restore "$GUI_PROJECT" -r "$RUNTIME" --configfile "$NUGET_CONFIG"
dotnet publish "$GUI_PROJECT" -c "$CONFIGURATION" -r "$RUNTIME" \
    --self-contained "$SELF_CONTAINED" --no-restore -o "$OUTPUT/gui"

echo "Publishing CLI for $RUNTIME..."
dotnet restore "$CLI_PROJECT" -r "$RUNTIME" --configfile "$NUGET_CONFIG"
dotnet publish "$CLI_PROJECT" -c "$CONFIGURATION" -r "$RUNTIME" \
    --self-contained "$SELF_CONTAINED" --no-restore -o "$OUTPUT/cli"

if [[ "$RUNTIME" == osx-* ]]; then
    APP_NAME="MOMI - GML Edition.app"
    APP_ROOT="$OUTPUT/$APP_NAME"
    mkdir -p "$APP_ROOT/Contents/MacOS" "$APP_ROOT/Contents/Resources"
    cp -a "$OUTPUT/gui/." "$APP_ROOT/Contents/MacOS/"
    cp "$ROOT/upstream/ModsOfMistriaGUI/Assets/icon.png" \
        "$APP_ROOT/Contents/Resources/MOMI-GML-Edition.png"
    sed -e "s/@VERSION@/$VERSION/g" \
        "$ROOT/packaging/macos/Info.plist" > "$APP_ROOT/Contents/Info.plist"
    chmod +x "$APP_ROOT/Contents/MacOS/MOMI-GML-Edition"
    echo "Created $APP_ROOT"
fi

if ((PACKAGE == 1)); then
    mkdir -p "$ROOT/release"
    if [[ "$RUNTIME" == "win-x64" ]]; then
        SOURCE="$OUTPUT/gui/MOMI-GML-Edition.exe"
        ASSET="$ROOT/release/MOMI-GML-Edition-$VERSION-$RUNTIME.exe"
    elif [[ "$RUNTIME" == "linux-x64" ]]; then
        SOURCE="$OUTPUT/gui/MOMI-GML-Edition-linux"
        ASSET="$ROOT/release/MOMI-GML-Edition-$VERSION-$RUNTIME"
    else
        ASSET="$ROOT/release/MOMI-GML-Edition-$VERSION-$RUNTIME.zip"
        rm -f "$ASSET"
        (
            cd "$OUTPUT"
            zip -qry "$ASSET" "MOMI - GML Edition.app"
        )
        echo "Created $ASSET"
        echo "Build complete: $OUTPUT"
        exit 0
    fi
    cp "$SOURCE" "$ASSET"
    chmod +x "$ASSET"
    echo "Created $ASSET"
fi

echo "Build complete: $OUTPUT"
