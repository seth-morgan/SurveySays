#!/usr/bin/env bash
set -euo pipefail

export DEBIAN_FRONTEND=noninteractive

sudo apt-get update
sudo apt-get install -y --no-install-recommends \
    ca-certificates \
    curl \
    postgresql \
    postgresql-contrib

need_dotnet_10=1
if command -v dotnet >/dev/null 2>&1 && dotnet --list-sdks | grep -q '^10\.'; then
    need_dotnet_10=0
fi

if [[ "$need_dotnet_10" -eq 1 ]]; then
    curl -fsSL https://dot.net/v1/dotnet-install.sh -o /tmp/dotnet-install.sh
    sudo bash /tmp/dotnet-install.sh --channel 10.0 --install-dir /usr/share/dotnet
    sudo ln -sfn /usr/share/dotnet/dotnet /usr/local/bin/dotnet
fi

dotnet --list-sdks
