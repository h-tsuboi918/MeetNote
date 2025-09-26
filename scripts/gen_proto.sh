#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "$0")/.." && pwd)"
PROTO_DIR="$ROOT_DIR/proto"
OUT_GO="$ROOT_DIR/proto/gen/go"
OUT_CS="$ROOT_DIR/proto/gen/csharp"

export BUF_CACHE_DIR="$ROOT_DIR/.cache/buf"
mkdir -p "$BUF_CACHE_DIR"

mkdir -p "$OUT_GO" "$OUT_CS"

pushd "$PROTO_DIR" >/dev/null
if command -v buf >/dev/null 2>&1; then
  buf generate
elif command -v npx >/dev/null 2>&1; then
  npx --yes buf generate
else
  echo "Error: buf CLI が見つかりません (buf or npx)" >&2
  popd >/dev/null
  exit 1
fi
popd >/dev/null

cat <<'EOF' > "$OUT_GO/go.mod"
module github.com/meetnote/meetnote/proto/gen/go

go 1.22
EOF

echo "Proto code generated under proto/gen" >&2
