#!/bin/bash
# ============================================================================
# 01-install-app.sh -- CMDocumentRepository installation on Debian 12
#
# Installs prerequisites (libicu, PostgreSQL), creates the database and the
# application user, unpacks app.zip, configures the connection string,
# installs the systemd service (and optional nginx reverse proxy) and starts
# the application. Database schema is created automatically on first start
# (EF Core migrations run at startup).
#
# Usage (as root, from the directory that contains app.zip and deploy/):
#   sudo bash deploy/01-install-app.sh
# ============================================================================
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
CONFIG_FILE="${SCRIPT_DIR}/deploy.conf"

if [ ! -f "$CONFIG_FILE" ]; then
    echo "ERROR: config not found: $CONFIG_FILE"
    echo "       copy deploy.conf.example to deploy.conf and edit it first"
    exit 1
fi
# shellcheck source=deploy.conf
source "$CONFIG_FILE"

if [ "$(id -u)" -ne 0 ]; then
    echo "ERROR: run this script as root (sudo bash 01-install-app.sh)"
    exit 1
fi

# app.zip is expected one level above the deploy/ directory
APP_ZIP="$(dirname "$SCRIPT_DIR")/app.zip"
if [ ! -f "$APP_ZIP" ]; then
    echo "ERROR: app.zip not found: $APP_ZIP"
    exit 1
fi

echo "==> [1/7] Installing prerequisites..."
apt-get update -y
apt-get install -y curl unzip

# ICU is required for .NET globalization (cultures, ru sorting/formatting).
# The package name embeds the ICU version and differs between releases
# (libicu72 on Debian 12, libicu76 on Debian 13, ...), so detect it.
if ! ldconfig -p 2>/dev/null | grep -q 'libicuuc\.so'; then
    ICU_PKG="$(apt-cache search --names-only '^libicu[0-9]+$' | awk '{print $1}' | sort -V | tail -n 1)"
    if [ -n "$ICU_PKG" ]; then
        apt-get install -y "$ICU_PKG"
        echo "    installed: ${ICU_PKG}"
    else
        echo "    WARNING: no libicu package found in apt repositories - install it manually"
    fi
else
    echo "    ICU is already present"
fi

echo "==> [2/7] Preparing PostgreSQL..."
if [ "$DB_HOST" = "localhost" ] || [ "$DB_HOST" = "127.0.0.1" ]; then
    if ! command -v psql >/dev/null 2>&1; then
        apt-get install -y postgresql
        systemctl enable --now postgresql
    fi
    # Role
    if ! sudo -u postgres psql -tAc "SELECT 1 FROM pg_roles WHERE rolname='${DB_USER}'" | grep -q 1; then
        sudo -u postgres psql -c "CREATE USER \"${DB_USER}\" WITH PASSWORD '${DB_PASSWORD}';"
        echo "    created PostgreSQL role: ${DB_USER}"
    else
        # Sync the password with deploy.conf: a freshly installed PostgreSQL
        # creates the postgres role WITHOUT a password, so TCP login fails
        # with 28P01 "password authentication failed" (local peer auth works,
        # but the application connects over TCP).
        sudo -u postgres psql -c "ALTER USER \"${DB_USER}\" WITH PASSWORD '${DB_PASSWORD}';"
        echo "    password of PostgreSQL role ${DB_USER} synced with deploy.conf"
    fi
    # Database
    if ! sudo -u postgres psql -tAc "SELECT 1 FROM pg_database WHERE datname='${DB_NAME}'" | grep -q 1; then
        sudo -u postgres psql -c "CREATE DATABASE \"${DB_NAME}\" OWNER \"${DB_USER}\";"
        echo "    created database: ${DB_NAME}"
    fi
    # Fail fast: check the TCP connection with the configured password
    if PGPASSWORD="${DB_PASSWORD}" psql -h 127.0.0.1 -p "${DB_PORT}" -U "${DB_USER}" -d "${DB_NAME}" -c "SELECT 1" >/dev/null 2>&1; then
        echo "    DB connection OK (tcp://${DB_USER}@127.0.0.1:${DB_PORT}/${DB_NAME})"
    else
        echo "ERROR: cannot connect to PostgreSQL with the settings from deploy.conf"
        echo "       check DB_USER/DB_PASSWORD and pg_hba.conf authentication method"
        exit 1
    fi
else
    echo "    remote DB host (${DB_HOST}) - make sure the database exists"
fi

echo "==> [3/7] Creating application user..."
if ! id "$APP_USER" >/dev/null 2>&1; then
    useradd --system --home "$APP_DIR" --shell /usr/sbin/nologin "$APP_USER"
    echo "    created system user: ${APP_USER}"
fi

echo "==> [4/7] Unpacking application to ${APP_DIR}..."
mkdir -p "$APP_DIR"
unzip -o -q "$APP_ZIP" -d "$APP_DIR"
mkdir -p "$APP_DIR/uploads" "$APP_DIR/logs"

# Detect the application binary (the only file without extension in APP_DIR;
# the assembly name may differ from the project name) and make it executable.
# Zip archives do not carry unix permissions, so +x is set explicitly.
APP_EXE="$(find "$APP_DIR" -maxdepth 1 -type f ! -name '*.json' ! -name '*.bak' ! -name '*.log' | head -n 1)"
if [ -z "$APP_EXE" ]; then
    echo "ERROR: application binary not found in ${APP_DIR}"
    exit 1
fi
chmod +x "$APP_EXE"
echo "    binary: ${APP_EXE}"

echo "==> [5/7] Writing connection string..."
APPSETTINGS="${APP_DIR}/appsettings.json"
if [ -f "$APPSETTINGS" ]; then
    CONN="Host=${DB_HOST};Port=${DB_PORT};Database=${DB_NAME};Username=${DB_USER};Password=${DB_PASSWORD}"
    sed -i.bak -E "s#(\"DefaultConnection\"[[:space:]]*:[[:space:]]*\")[^\"]*(\")#\1${CONN}\2#" "$APPSETTINGS"
    echo "    updated ${APPSETTINGS}"
else
    echo "    WARNING: appsettings.json not found in ${APP_DIR}"
fi
chown -R "$APP_USER:$APP_GROUP" "$APP_DIR"

echo "==> [6/7] Installing systemd service..."
UNIT_SRC="${SCRIPT_DIR}/${SERVICE_FILE}"
UNIT_DST="/etc/systemd/system/${SERVICE_FILE}"
if [ ! -f "$UNIT_SRC" ]; then
    echo "ERROR: service file not found: $UNIT_SRC"
    exit 1
fi
cp "$UNIT_SRC" "$UNIT_DST"
# Rewrite paths and user inside the unit to match deploy.conf
sed -i "s#/opt/cm-document-repository#${APP_DIR}#g" "$UNIT_DST"
sed -i "s#^User=cmapp#User=${APP_USER}#; s#^Group=cmapp#Group=${APP_GROUP}#; s#^ExecStart=${APP_DIR}/#ExecStart=${APP_DIR}/#" "$UNIT_DST"
# Port for ASPNETCORE_URLS is taken from deploy.conf (APP_PORT)
sed -i "s#__APP_PORT__#${APP_PORT}#g" "$UNIT_DST"
# Real application binary path (detected above)
sed -i "s#__APP_EXE__#${APP_EXE}#g" "$UNIT_DST"
systemctl daemon-reload
systemctl enable "$SERVICE_NAME"

echo "==> [7/7] Starting service..."
systemctl restart "$SERVICE_NAME"
sleep 3

# Optional nginx reverse proxy
if [ "${ENABLE_NGINX:-no}" = "yes" ]; then
    # NGINX_PORT is the PUBLIC port nginx listens on (from deploy.conf).
    # It may be any custom port, but it must differ from the internal
    # application port APP_PORT.
    : "${NGINX_PORT:=80}"
    if [ "$NGINX_PORT" = "$APP_PORT" ]; then
        echo "ERROR: NGINX_PORT (${NGINX_PORT}) must differ from APP_PORT (${APP_PORT})"
        exit 1
    fi
    echo "==> Configuring nginx reverse proxy (public port ${NGINX_PORT})..."
    if ! command -v nginx >/dev/null 2>&1; then
        echo "ERROR: nginx is not installed - install it first or set ENABLE_NGINX=no"
        exit 1
    fi
    NGINX_CONF="/etc/nginx/sites-available/${APP_NAME}"
    # The site is generated from a template file: nginx variables ($http_host
    # etc.) stay untouched there, only __PLACEHOLDER__ tokens are substituted
    NGINX_TEMPLATE="${SCRIPT_DIR}/cm-document-repository.nginx"
    if [ ! -f "$NGINX_TEMPLATE" ]; then
        echo "ERROR: nginx site template not found: ${NGINX_TEMPLATE}"
        exit 1
    fi
    sed -e "s|__NGINX_PORT__|${NGINX_PORT}|g" \
        -e "s|__APP_PORT__|${APP_PORT}|g" \
        -e "s|__NGINX_SERVER_NAME__|${NGINX_SERVER_NAME}|g" \
        "$NGINX_TEMPLATE" > "$NGINX_CONF"
    ln -sf "$NGINX_CONF" "/etc/nginx/sites-enabled/${APP_NAME}"
    if ! nginx -t; then
        rm -f "/etc/nginx/sites-enabled/${APP_NAME}"
        echo "ERROR: nginx configuration test failed - site removed, nginx not reloaded"
        exit 1
    fi
    if systemctl is-active --quiet nginx; then
        systemctl reload nginx
    else
        systemctl start nginx
    fi
    # Custom ports are often closed by the firewall - open the port if ufw is active
    if command -v ufw >/dev/null 2>&1 && ufw status 2>/dev/null | grep -q "Status: active"; then
        ufw allow "${NGINX_PORT}/tcp" >/dev/null 2>&1 || true
        echo "    ufw: allowed ${NGINX_PORT}/tcp"
    fi
    echo "    nginx site: ${NGINX_CONF}"
    echo "    nginx listens on port ${NGINX_PORT}, proxies to 127.0.0.1:${APP_PORT}"
    # Verify that nginx actually accepts connections on the public port
    if curl -fsS "http://localhost:${NGINX_PORT}/" -o /dev/null; then
        echo "    OK: nginx responds on port ${NGINX_PORT}"
    else
        echo "    WARNING: nginx does not respond on port ${NGINX_PORT} yet"
        echo "      listening sockets: ss -tlnp | grep nginx"
        echo "      firewall check   : ufw status / iptables -L -n"
    fi
fi

echo ""
echo "==> Health check..."
if curl -fsS "http://localhost:${APP_PORT}/" -o /dev/null; then
    echo "    application is responding on http://localhost:${APP_PORT}"
else
    echo "    WARNING: no response yet - check: journalctl -u ${SERVICE_NAME}"
fi

echo ""
echo "============================================================"
echo "  INSTALLATION COMPLETE"
echo "  App dir : ${APP_DIR}"
echo "  Service : ${SERVICE_NAME} (systemctl status ${SERVICE_NAME})"
echo "  Logs    : journalctl -u ${SERVICE_NAME} -f"
echo "  Login   : su / 1234567890 (change it after first login)"
echo "============================================================"
