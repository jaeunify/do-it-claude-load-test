#!/usr/bin/env bash
# 하늘보리 봇을 linux-x64 단독 실행 파일로 내보내 SVN 작업 사본 skybarley/bot 에 넣습니다.
# 로그 수집 키는 서버 로그 설정(Host/appsettings.log.load.json 의 Vector apiKey)에서 읽어 appsettings.secret.json 으로만 넣습니다.
# 키 값은 화면에 찍지 않고, 이 git 저장소에도 올리지 않습니다(.gitignore). 커밋은 따로 svn commit 으로 합니다.
set -euo pipefail
here="$(cd "$(dirname "$0")" && pwd)"
svn_bot="$here/../../svn/skybarley/bot"
server_log_cfg="${SERVER_LOG_CFG:-/c/Workspaces/load-test/loadgen/LoadGenTestServer/Host/appsettings.log.load.json}"
sha="$(git -C "$here" rev-parse --short HEAD 2>/dev/null || echo nogit)"

rm -rf "$here/publish"
dotnet publish "$here/SkybarleyBot.csproj" -c Release -r linux-x64 --self-contained true \
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none \
  -p:InformationalVersion="skybarley-bot+$sha.$(date -u +%Y%m%dT%H%M%SZ)" -o "$here/publish" >/dev/null

node - "$server_log_cfg" "$here/publish/appsettings.secret.json" <<'JS'
const fs = require("fs");
const [src, dst] = process.argv.slice(2);
const text = fs.readFileSync(src, "utf8").replace(/^\uFEFF/, "").replace(/^\s*\/\/.*$/gm, "");
const cfg = JSON.parse(text);
const key = cfg.Serilog.WriteTo.find(w => (w.Args.serverUrl || "").includes("8686")).Args.apiKey;
fs.writeFileSync(dst, JSON.stringify({ Telemetry: { LogApiKey: key } }));
console.log("secret: written (value hidden)");
JS

mkdir -p "$svn_bot"
find "$svn_bot" -mindepth 1 -not -path '*/.svn*' -delete 2>/dev/null || true
cp -r "$here/publish/." "$svn_bot/"
ls -la "$svn_bot"
