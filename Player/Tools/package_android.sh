#!/bin/zsh
# Tools/package_android.sh [Shipping|Development] -> Build/AndroidApp/RefluxPlayer-<version>-android.apk (one file, its data inside)
set -e
P="$(cd "$(dirname "$0")/.." && pwd)"; C="${1:-Shipping}"; E="${UE:-/Users/Shared/Epic Games/UE_5.8}/Engine"; OUT="$P/Build/AndroidApp"; LOG="$P/Saved/package_android.log"; T="$P/Saved/ApkCheck"; rm -rf "$OUT" "$T"
export ANDROID_HOME="$HOME/Library/Android/sdk" ANDROID_SDK_ROOT="$HOME/Library/Android/sdk" NDKROOT="$HOME/Library/Android/sdk/ndk/27.2.12479018" NDK_ROOT="$HOME/Library/Android/sdk/ndk/27.2.12479018"
export JAVA_HOME="$(ls -d "$HOME"/Library/Android/jdk-21*/Contents/Home 2>/dev/null | tail -1)"; [[ -x "$JAVA_HOME/bin/java" ]] || { echo "Java 21 is missing in ~/Library/Android"; exit 1; }
python3 "$P/Tools/check_clean.py"; python3 "$P/Tools/set_version.py"
"$E/Build/BatchFiles/RunUAT.sh" BuildCookRun -project="$P/RefluxPlayer.uproject" -target=RefluxPlayer -platform=Android -cookflavor=ASTC -clientconfig=$C \
 -build -cook -pak -stage -package -archive -archivedirectory="$OUT" -unattended -nop4 -utf8output -nodebuginfo > "$LOG" 2>&1 || { grep -aE "rror:|ERROR" "$LOG" | sort -u | head; exit 1; }
# Every material must compile for Vulkan. For OpenGL (the experimental choice) the depth-of-field blur stops Unreal's shader compiler with an internal error: the app leaves it out there (DGScript.cpp)
F=$(grep -aoE "Failed to compile Material [^ ]+ for platform [A-Z0-9_]+" "$LOG" | grep -v "M_DG_Dof.M_DG_Dof for platform GLSL_ES3_1_ANDROID" | sort -u || true); [[ -z "$F" ]] || { echo "BROKEN MATERIALS: $F"; exit 1; }
APK=$(ls "$OUT"/RefluxPlayer-Android-*.apk | head -1); [[ -f "$APK" ]] || { echo "no app made"; exit 1; }
# the symbols of this build (never public): crash reports from players give addresses only, and the next build replaces them
# named with the build ID that crash reports show, so a test build never replaces a release's symbols (delete test builds' files by hand)
SY="$P/Binaries/Android/RefluxPlayer_Symbols_v1/RefluxPlayerarm64/libUnreal.so"; BID=$("$NDKROOT/toolchains/llvm/prebuilt/darwin-x86_64/bin/llvm-readelf" -n "$SY" | sed -n 's/.*Build ID: \([0-9a-f]\{12\}\).*/\1/p')
mkdir -p "$P/Build/Symbols"; gzip -c "$SY" > "$P/Build/Symbols/libUnreal-$(cat "$P/Tools/version.txt")-$BID-android.so.gz"
# look inside the finished app: its data file and the pak in it
mkdir -p "$T/pak"; (cd "$T" && unzip -q "$APK" 'assets/*' && unzip -q assets/main.obb.png -d obb); cp -Rc "$T/obb/RefluxPlayer/Content" "$T/all"; PAK=$(ls "$T"/all/Paks/*.pak | head -1)
"$E/Binaries/Mac/UnrealPak" "$PAK" -Extract "$T/pak" > "$T/extract.log" 2>&1; K=$(find "$T/pak" -type d -path "*RefluxPlayer/Content" | head -1); [[ -d "$K" ]] || K="$T/pak/Content"; cp -R "$K/." "$T/all/"; rm -rf "$T/all/Paks"
python3 "$P/Tools/check_clean.py" "$T/all"; echo "files in the app's content: $(find "$T/all" -type f | wc -l | tr -d ' ')"
N="$OUT/RefluxPlayer-$(cat "$P/Tools/version.txt")-android.apk"; mv "$APK" "$N"; rm -rf "$T" "$OUT"/*_Symbols_v*(N) "$OUT"/*.command(N) "$OUT"/*.sh(N) "$OUT"/*.bat(N); echo "Android app: $N ($(du -sh "$N" | cut -f1))"
