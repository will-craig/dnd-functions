#!/usr/bin/env bash

set -euo pipefail

script_dir="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
project_root="$(cd -- "$script_dir/.." && pwd)"
solution="$project_root/exploration-calculator.slnx"
project="$project_root/ExplorationCalculator/ExplorationCalculator.csproj"
publish_dir="$project_root/ExplorationCalculator/bin/Release/net10.0/osx-arm64/publish"
install_dir="${HOME:?HOME must be set}/.local/share/exploration-calculator"
bin_dir="$HOME/.local/bin"

printf '%s\n' 'Running tests...'
dotnet test "$solution"

printf '%s\n' 'Publishing ExplorationCalculator (Release, osx-arm64, self-contained, single-file)...'
dotnet publish "$project" \
    --configuration Release \
    --runtime osx-arm64 \
    --self-contained true \
    -p:PublishSingleFile=true \
    --output "$publish_dir"

printf 'Installing to %s...\n' "$install_dir"
mkdir -p "$install_dir" "$bin_dir"
rsync -a "$publish_dir/" "$install_dir/"

printf 'Refreshing %s...\n' "$bin_dir/exploration"
ln -sfn "$install_dir/ExplorationCalculator" "$bin_dir/exploration"

printf '%s\n' 'Verifying installed command...'
"$bin_dir/exploration" --help

case ":${PATH:-}:" in
    *":$bin_dir:"*) ;;
    *) printf 'Warning: %s is not on PATH.\n' "$bin_dir" >&2 ;;
esac

printf '%s\n' 'Installation complete.'
