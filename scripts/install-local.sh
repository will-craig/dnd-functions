#!/usr/bin/env bash

set -euo pipefail

script_dir="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
project_root="$(cd -- "$script_dir/.." && pwd)"
solution="$project_root/exploration-calculator.slnx"
project="$project_root/ExplorationCalculator/ExplorationCalculator.csproj"
install_dir="${HOME:?HOME must be set}/.local/share/exploration-calculator"
bin_dir="$HOME/.local/bin"
publish_dir="$(mktemp -d "${TMPDIR:-/tmp}/exploration-calculator-publish.XXXXXX")"
trap 'rm -rf -- "$publish_dir"' EXIT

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
rsync -a --delete "$publish_dir/" "$install_dir/"

printf 'Refreshing %s...\n' "$bin_dir/exploration"
ln -sfn "$install_dir/exploration" "$bin_dir/exploration"

printf '%s\n' 'Verifying installed command...'
"$bin_dir/exploration" --help

case ":${PATH:-}:" in
    *":$bin_dir:"*) ;;
    *) printf 'Warning: %s is not on PATH.\n' "$bin_dir" >&2 ;;
esac

printf '%s\n' 'Installation complete.'
