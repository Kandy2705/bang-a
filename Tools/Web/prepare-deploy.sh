#!/bin/bash
# Ghi các file chỉ có lúc đưa lên mạng: địa chỉ server, số bản, và luật cache.
# Dùng: prepare-deploy.sh <thư mục web> <wss://server/ws> <số bản>
set -euo pipefail
dir=$1; server=$2; build=$3
printf 'window.BANGA_CONFIG = { server: "%s", build: "%s" };\n' "$server" "$build" > "$dir/config.js"
printf '{ "build": "%s" }\n' "$build" > "$dir/version.json"
# File trong Build/ có tên theo nội dung nên giữ mãi được; còn lại luôn hỏi lại server để có bản mới ngay.
cat > "$dir/_headers" <<'H'
/*
  Cache-Control: no-cache
/Build/*
  ! Cache-Control
  Cache-Control: public, max-age=31536000, immutable
H
# Cloudflare Pages không nhận file trên 25 MiB: báo sớm cho dễ hiểu.
big=$(find "$dir" -type f -size +25600k)
if [ -n "$big" ]; then echo "::error::File quá 25 MiB, Cloudflare Pages không nhận: $big"; exit 1; fi
