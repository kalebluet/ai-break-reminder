#!/bin/zsh
set -euo pipefail
cd "$(dirname "$0")/.."
export CLANG_MODULE_CACHE_PATH="$PWD/.build/ModuleCache"
export SWIFTPM_MODULECACHE_OVERRIDE="$PWD/.build/ModuleCache"
swift build -c release --disable-sandbox --cache-path "$PWD/.build/cache"
APP="$PWD/dist/稍息.app"
mkdir -p "$APP/Contents/MacOS" "$APP/Contents/Resources"
cp .build/release/AIBreak "$APP/Contents/MacOS/AIBreak"
cp Info.plist "$APP/Contents/Info.plist"
mkdir -p .build/AppIcon.iconset
swift scripts/make-icon.swift "$PWD/.build/AppIcon.iconset"
python3 - "$APP/Contents/Resources/AppIcon.icns" <<'PY'
import pathlib, struct, sys
chunks = []
for tag, filename in [(b'icp4', 'icon_16x16.png'), (b'icp5', 'icon_32x32.png'), (b'icp6', 'icon_32x32@2x.png'), (b'ic07', 'icon_128x128.png'), (b'ic08', 'icon_256x256.png'), (b'ic09', 'icon_512x512.png'), (b'ic10', 'icon_512x512@2x.png')]:
    data = (pathlib.Path('.build/AppIcon.iconset') / filename).read_bytes()
    chunks.append(tag + struct.pack('>I', len(data) + 8) + data)
body = b''.join(chunks)
pathlib.Path(sys.argv[1]).write_bytes(b'icns' + struct.pack('>I', len(body) + 8) + body)
PY
codesign --force --deep --sign - "$APP"
echo "已生成：$APP"
