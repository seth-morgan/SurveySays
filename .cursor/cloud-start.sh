#!/usr/bin/env bash
set -euo pipefail

export PATH="/usr/local/bin:/usr/share/dotnet:${PATH}"

if command -v pg_lsclusters >/dev/null 2>&1; then
    while read -r version cluster; do
        [[ -z "${version}" ]] && continue
        sudo pg_ctlcluster "${version}" "${cluster}" start || true
    done < <(pg_lsclusters -h | awk '{ print $1, $2 }')
fi

sudo service postgresql start || true

for _ in $(seq 1 30); do
    if sudo -u postgres pg_isready -q; then
        break
    fi
    sleep 1
done

sudo -u postgres pg_isready -q

# Isolated VM database. Dashboard secrets can replace this connection string.
db_user="surveysays"
db_password="surveysays-cloud"
db_name="surveysays"

role_exists="$(sudo -u postgres psql -tAc "SELECT 1 FROM pg_roles WHERE rolname='${db_user}'")"
if [[ "${role_exists}" != "1" ]]; then
    sudo -u postgres psql -v ON_ERROR_STOP=1 -c "CREATE ROLE ${db_user} LOGIN PASSWORD '${db_password}' CREATEDB;"
fi

db_exists="$(sudo -u postgres psql -tAc "SELECT 1 FROM pg_database WHERE datname='${db_name}'")"
if [[ "${db_exists}" != "1" ]]; then
    sudo -u postgres createdb -O "${db_user}" "${db_name}"
fi

dotnet dev-certs https >/dev/null
