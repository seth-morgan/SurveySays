#!/usr/bin/env bash
set -euo pipefail

export PATH="/usr/local/bin:/usr/share/dotnet:${PATH}"
export ASPNETCORE_ENVIRONMENT="${ASPNETCORE_ENVIRONMENT:-Development}"
export ASPNETCORE_URLS="${ASPNETCORE_URLS:-https://localhost:7070}"

# Placeholders let the host start when dashboard secrets are not set.
# Real Google login and Groq calls still need the Cloud Agents secrets.
export ConnectionStrings__DefaultConnection="${ConnectionStrings__DefaultConnection:-Host=127.0.0.1;Port=5432;Database=surveysays;Username=surveysays;Password=surveysays-cloud}"
export Authentication__Google__ClientId="${Authentication__Google__ClientId:-cloud-agent-placeholder}"
export Authentication__Google__ClientSecret="${Authentication__Google__ClientSecret:-cloud-agent-placeholder}"

dotnet run --project SurveySays/SurveySays.csproj --no-launch-profile
