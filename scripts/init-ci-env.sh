set -euo pipefail
cp .env.example .env
sed -i '/^MYSQL_PASSWORD=/d; /^MYSQL_ROOT_PASSWORD=/d; /^JWT_SIGNING_KEY=/d' .env
printf 'MYSQL_PASSWORD=%s\nMYSQL_ROOT_PASSWORD=%s\nJWT_SIGNING_KEY=%s\n' "$(openssl rand -hex 24)" "$(openssl rand -hex 24)" "$(openssl rand -base64 32)" >> .env
docker compose config --quiet
