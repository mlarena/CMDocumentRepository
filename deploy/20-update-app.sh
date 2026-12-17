#!/bin/bash
# ============================================================================
# 20-update-app.sh -- CMDocumentRepository update on Debian 12
#
# Stops the service, backs up the configuration and uploaded files,
# unpacks the new app.zip over the existing installation, restores the
# configuration and starts the service again. Database migrations are
# applied automatically on startup.
#
# Usage (as root, from the directory that contains app.zip and deploy/):
#   sudo bash deploy/20-update-app.sh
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
    echo "ERROR: run this script as root (sudo bash 20-update-app.sh)"
    exit 1
fi

APP_ZIP="$(dirname "$SCRIPT_DIR")/app.zip"
if [ ! -f "$APP_ZIP" ]; then
    echo "ERROR: app.zip not found: $APP_ZIP"
    exit 1
fi

BACKUP_ROOT="/var/backups/${APP_NAME}"
BACKUP_DIR="${BACKUP_ROOT}/$(date +%Y%m%d-%H%M%S)"

echo "==> [1/5] Stopping service ${SERVICE_NAME}..."
systemctl stop "$SERVICE_NAME"

echo "==> [2/5] Backup to ${BACKUP_DIR}..."
mkdir -p "$BACKUP_DIR"
# Configuration (contains the connection string) and user uploads
[ -f "${APP_DIR}/appsettings.json" ] && cp -a "${APP_DIR}/appsettings.json" "$BACKUP_DIR/"
[ -d "${APP_DIR}/uploads" ] && cp -a "${APP_DIR}/uploads" "$BACKUP_DIR/uploads"
echo "    backup created"

echo "==> [3/5] Unpacking new version..."
unzip -o -q "$APP_ZIP" -d "$APP_DIR"
# Restore configuration and uploads (never overwritten by app.zip,
# but restored just in case)
[ -f "$BACKUP_DIR/appsettings.json" ] && cp -a "$BACKUP_DIR/appsettings.json" "${APP_DIR}/appsettings.json"
[ -d "$BACKUP_DIR/uploads" ] && cp -a "$BACKUP_DIR/uploads/." "${APP_DIR}/uploads/"

# Zip does not carry unix permissions - make the binary executable again
APP_EXE="$(find "$APP_DIR" -maxdepth 1 -type f ! -name '*.json' ! -name '*.bak' ! -name '*.log' | head -n 1)"
if [ -n "$APP_EXE" ]; then
    chmod +x "$APP_EXE"
fi

# Keep the connection string from deploy.conf in sync
APPSETTINGS="${APP_DIR}/appsettings.json"
if [ -f "$APPSETTINGS" ]; then
    CONN="Host=${DB_HOST};Port=${DB_PORT};Database=${DB_NAME};Username=${DB_USER};Password=${DB_PASSWORD}"
    sed -i.bak -E "s#(\"DefaultConnection\"[[:space:]]*:[[:space:]]*\")[^\"]*(\")#\1${CONN}\2#" "$APPSETTINGS"
fi
mkdir -p "$APP_DIR/logs"
chown -R "$APP_USER:$APP_GROUP" "$APP_DIR"

echo "==> [4/5] Starting service..."
systemctl start "$SERVICE_NAME"
sleep 3

echo "==> [5/5] Health check..."
if curl -fsS "http://localhost:${APP_PORT}/" -o /dev/null; then
    STATUS="application is responding on http://localhost:${APP_PORT}"
else
    STATUS="WARNING: no response yet - check: journalctl -u ${SERVICE_NAME}"
fi

echo ""
echo "============================================================"
echo "  UPDATE COMPLETE"
echo "  Backup  : ${BACKUP_DIR}"
echo "  Service : ${SERVICE_NAME}"
echo "  Status  : ${STATUS}"
echo "  Rollback: unpack the backup from ${BACKUP_DIR} and restart"
echo "============================================================"
