#!/usr/bin/env bash
set -euo pipefail

# baseInstall may be skipped on some environments; keep install able to finish alone.
bash .cursor/cloud-base-install.sh

export PATH="/usr/local/bin:/usr/share/dotnet:${PATH}"

dotnet restore SurveySays.slnx
dotnet build SurveySays.slnx --no-restore --nologo
dotnet test SurveySays.slnx --no-build --nologo
