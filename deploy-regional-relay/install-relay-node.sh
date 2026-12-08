#!/usr/bin/env bash
set -euo pipefail

# ==============================================================================
# B-Connect Regional Relay Node — 1-Command Installer (Ubuntu 22.04 / 24.04)
# Usage:
#   sudo bash install-relay-node.sh <domain> [region_id] [region_name]
# Example (Istanbul):
#   sudo bash install-relay-node.sh tr.bigus.com.tr tr Istanbul
# Example (Frankfurt):
#   sudo bash install-relay-node.sh eu.bigus.com.tr eu Frankfurt
# Example (US East):
#   sudo bash install-relay-node.sh us.bigus.com.tr us "US East"
# ==============================================================================

DOMAIN="${1:-}"
REGION_ID="${2:-edge}"
REGION_NAME="${3:-Regional Edge}"

if [[ -z "$DOMAIN" ]]; then
  echo "Kullanim: sudo bash install-relay-node.sh <domain> [region_id] [region_name]"
  echo "Ornek   : sudo bash install-relay-node.sh tr.bigus.com.tr tr Istanbul"
  exit 1
fi

echo "============================================================"
echo " B-Connect Bolgesel Relay Kurulumu"
echo " Domain : $DOMAIN"
echo " Bolge  : $REGION_ID ($REGION_NAME)"
echo "============================================================"

# 1. Install Docker & Docker Compose plugin if missing
if ! command -v docker >/dev/null 2>&1; then
  echo "[1/4] Docker kuruluyor..."
  apt-get update -y
  apt-get install -y ca-certificates curl gnupg
  curl -fsSL https://get.docker.com | sh
  systemctl enable --now docker
else
  echo "[1/4] Docker zaten kurulu."
fi

# 2. Configure UFW firewall if active
if command -v ufw >/dev/null 2>&1 && ufw status | grep -q "Status: active"; then
  echo "[2/4] UFW guvenlik duvari 80/443 aciliyor..."
  ufw allow 80/tcp || true
  ufw allow 443/tcp || true
  ufw allow 443/udp || true
else
  echo "[2/4] UFW kapali veya kurulu degil, atlandi."
fi

# 3. Write .env and start containers
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
cd "$SCRIPT_DIR"

echo "RELAY_DOMAIN=${DOMAIN}" > .env

echo "[3/4] B-Connect Relay + Caddy SSL (Let's Encrypt) derlenip baslatiliyor..."
docker compose up -d --build

# 4. Health check
echo "[4/4] SSL sertifikasi ve /api/relay/ping kontrol ediliyor (10 sn)..."
sleep 10

PING_RESULT="$(curl -sk --max-time 8 "https://${DOMAIN}/api/relay/ping" || true)"
echo "Ping yaniti: ${PING_RESULT:-'(henuz hazir degil — DNS yayilmasini kontrol edin)'}"

echo ""
echo "============================================================"
echo " KURULUM TAMAMLANDI!"
echo "============================================================"
echo " Railway Variables -> RELAY_NODES degiskenine su parcayi ekleyin:"
echo ""
echo "   ${REGION_ID}|${REGION_NAME}|${DOMAIN}:443"
echo ""
echo " Ornek 3 bolgeli tam RELAY_NODES degeri:"
echo "   tr|Istanbul|tr.alanadiniz.com:443;eu|Frankfurt|eu.alanadiniz.com:443;us|US East|us.alanadiniz.com:443"
echo ""
echo " Canli loglar icin: docker compose logs -f"
echo "============================================================"
