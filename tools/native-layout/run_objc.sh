#!/bin/bash
set -euo pipefail
source /Volumes/SSD/BuildCache/env.sh
root="$(cd "$(dirname "$0")/../.." && pwd)"
out="${NATIVE_LAYOUT_OUT:-/Volumes/SSD/BuildCache/native/native-layout-golden}"
mkdir -p "$out"
native="$root/AdMob.Native/Runtime/Platforms/iOS/Bridge/Native"
xcrun clang -fobjc-arc -fblocks -framework Foundation -I "$native" \
    "$native/RANNativeLayout.m" "$root/tools/native-layout/FixedNativeTextMeasure.m" \
    "$root/tools/native-layout/NativeLayoutGoldenTest.m" -o "$out/golden"
"$out/golden" "$root/Core/Tests/NativeLayout"
