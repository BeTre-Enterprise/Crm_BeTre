#!/usr/bin/env bash
set -euo pipefail

# Padrão BeTre (JiuWay/AtendTre): um clone, Compose -p, Postgres nativo, Nginx só na VPS.
TARGET="${1:-hml}"

DEPLOY_DIR="$(cd "$(dirname "$0")" && pwd)"
ROOT_DIR="$(cd "$DEPLOY_DIR/.." && pwd)"
COMPOSE_FILE="$ROOT_DIR/docker-compose.yml"

deploy_env() {
  local env_name="$1"
  local project="$2"
  local env_file="$ROOT_DIR/.env.${env_name}"

  if [[ ! -f "$env_file" ]]; then
    echo "Arquivo não encontrado: $env_file"
    echo "Crie .env.${env_name} na raiz (veja deploy/ENV.md), preencha secrets e scp para a VPS."
    exit 1
  fi

  if [[ ! -f "$COMPOSE_FILE" ]]; then
    echo "Arquivo não encontrado: $COMPOSE_FILE"
    exit 1
  fi

  for key in APP_WEB_BASE_URL API_PUBLIC_URL ALLOWED_ORIGINS_0 \
             POSTGRES_DB POSTGRES_USER POSTGRES_PASSWORD \
             AUTH_JWT_SIGNINGKEY AUTH_JWT_ISSUER AUTH_JWT_AUDIENCE; do
    if ! grep -q "^${key}=" "$env_file" \
      || grep -qE "^${key}=(|TROCAR_.*)$" "$env_file"; then
      echo "Preencha $key em $env_file (valor real, sem TROCAR_*)."
      exit 1
    fi
  done

  echo ">>> Subindo CRM BeTre ${env_name^^} (projeto Compose: $project)..."
  docker compose -p "$project" -f "$COMPOSE_FILE" --env-file "$env_file" up -d --build
}

cd "$ROOT_DIR"

case "$TARGET" in
  hml)
    deploy_env hml crm-betre-hml
    echo ""
    echo "API HML:  http://127.0.0.1:5085/health/live"
    echo "Web HML:  http://127.0.0.1:3085"
    echo "Health:   curl -fsS http://127.0.0.1:5085/health/ready"
    ;;
  prod)
    deploy_env prod crm-betre-prod
    echo ""
    echo "API prod: http://127.0.0.1:5086/health/live"
    echo "Web prod: http://127.0.0.1:3086"
    echo "Health:   curl -fsS http://127.0.0.1:5086/health/ready"
    ;;
  *)
    echo "Uso: $0 [hml|prod]"
    exit 1
    ;;
esac

echo ""
echo "CRM BeTre na VPS (somente localhost — Nginx da VPS faz o proxy)."
echo "Postgres: nativo (user/DB + CRM000 antes do up)."
echo "Nginx+Certbot no host (não versionados neste repo)."
