#!/bin/bash
# Build bản web bằng Unity có sẵn trên máy này (CI gọi). Kết quả: Build/Web
set -euo pipefail
cd "$(dirname "$0")/../.."
want=$(sed -n 's/^m_EditorVersion: //p' ProjectSettings/ProjectVersion.txt)
hub=/Applications/Unity/Hub/Editor
pick=""
# Ưu tiên đúng phiên bản của project; không có thì lấy bản vá mới nhất cùng dòng (6000.3.x) có module Web.
for v in "$want" $(ls "$hub" | grep "^${want%.*}\." | sort -t. -k3 -Vr); do
  if [ -d "$hub/$v/PlaybackEngines/WebGLSupport" ]; then pick=$v; break; fi
done
if [ -z "$pick" ]; then
  echo "::error::Máy này chưa có Unity ${want%.*}.x kèm module Web Build Support. Mở Unity Hub > Installs > bánh răng > Add modules."
  exit 1
fi
echo "Project cần $want, build bằng $pick"
rm -rf Build/Web
mkdir -p Logs
set +e
"$hub/$pick/Unity.app/Contents/MacOS/Unity" -batchmode -quit -nographics -projectPath "$PWD" \
  -buildTarget WebGL -executeMethod Game.Editor.WebBuild.Run -logFile Logs/web-build.log
code=$?
set -e
grep -E '\[WebBuild\]|error CS|BuildFailedException' Logs/web-build.log | sort -u | head -40 || true
if [ $code -ne 0 ] || [ ! -f Build/Web/index.html ]; then
  tail -60 Logs/web-build.log
  exit 1
fi
