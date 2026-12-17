#!/bin/bash
# ============================================================================
# 30-uninstall-app.sh -- CMDocumentRepository removal from the server
#
# Stops and removes the systemd service, removes the nginx site (if any)
# and deletes the application directory. By default the database and the
# uploaded files are kept; use --purge-db to drop the database and the role,
# use --purge-uploads to delete user uploads as well.
#
# Usage (as root):
#   sudo bash deploy/30-uninstall-app.sh                # keep DB and uploads
#   sudo bash deploy/30-uninstall-app.sh --purge-uploads
#   sudo bash deploy/30-uninstall-app.sh --purge-db
#   sudo bash deploy/30-uninstall-app.sh --yes          # non-interactive
# ============================================================================
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
CONFIG_FILE="${SCRIPT_DIR}/deploy.conf"

if [ ! -f "$CONFIG_FILE" ]; then
    echo "ERROR: config not found: $CONFIG_FILE"
    exit 1
fi
# shellcheck source=deploy.conf
source "$CONFIG_FILE"

PURGE_DB="no"
PURGE_UPLOADS="no"
ASSUME_YES="no"
for arg in "$@"; do
    case "$arg" in
        --purge-db)      PURGE_DB="yes" ;;
        --purge-uploads) PURGE_UPLOADS="yes" ;;
        --yes)           ASSUME_YES="yes" ;;
        *) echo "ERROR: unknown option: $arg"; exit 1 ;;
    esac
done

if [ "$(id -u)" -ne 0 ]; then
    echo "ERROR: run this script as root (sudo bash 30-uninstall-app.sh)"
    exit 1
fi

echo "============================================================"
echo "  CMDocumentRepository removal"
echo "  App dir  : ${APP_DIR}"
echo "  Service  : ${SERVICE_NAME}"
echo "  Drop DB  : ${PURGE_DB}"
echo "  Uploads  : $([ "$PURGE_UPLOADS" = "yes" ] && echo 'delete' || echo 'keep')"
echo "============================================================"

if [ "$ASSUME_YES" != "yes" ]; then
    read -r -p "Continue? [y/N] " ANSWER
    case "$ANSWER" in
        y|Y|yes|YES) ;;
        *) echo "Aborted."; exit 0 ;;
    esac
fi

echo "==> [1/4] Stopping and removing systemd service..."
systemctl stop "$SERVICE_NAME" 2>/dev/null || true
systemctl disable "$SERVICE_NAME" 2>/dev/null || true
rm -f "/etc/systemd/system/${SERVICE_FILE}"
systemctl daemon-reload
systemctl reset-failed 2>/dev/null || true

echo "==> [2/4] Removing nginx site..."
if [ "${ENABLE_NGINX:-no}" = "yes" ] && command -v nginx >/dev/null 2>&1; then
    rm -f "/etc/nginx/sites-enabled/${APP_NAME}" "/etc/nginx/sites-available/${APP_NAME}"
    nginx -t >/dev/null 2>&1 && systemctl reload nginx || true
fi

echo "==> [3/4] Removing application files..."
if [ "$PURGE_UPLOADS" = "yes" ]; then
    rm -rf "$APP_DIR"
else
    # Keep uploaded documents for a possible reinstall
    if [ -d "${APP_DIR}/uploads" ]; then
        KEEP_DIR="/var/backups/${APP_NAME}-uploads"
        mkdir -p "$KEEP_DIR"
        cp -a "${APP_DIR}/uploads/." "$KEEP_DIR/"
        echo "    uploads saved to: ${KEEP_DIR}"
    fi
    rm -rf "$APP_DIR"
fi

echo "==> [4/4] Database..."
if [ "$PURGE_DB" = "yes" ]; then
    if [ "$DB_HOST" = "localhost" ] || [ "$DB_HOST" = "127.0.0.1" ]; then
        if command -v psql >/dev/null 2>&1; then
            sudo -u postgres psql -c "DROP DATABASE IF EXISTS \"${DB_NAME}\";"
            sudo -u postgres psql -c "DROP ROLE IF EXISTS \"${DB_USER}\";"
            echo "    database ${DB_NAME} and role ${DB_USER} dropped"
        fi
    else
        echo "    remote DB host (${DB_HOST}) - drop the database manually"
    fi
else
    echo "    database kept (use --purge-db to drop it)"
fi

echo ""
echo "============================================================"
echo "  REMOVAL COMPLETE"
echo "============================================================"
