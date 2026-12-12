#!/usr/bin/env python3
"""Build and install the Android ARM64 Assimp plugin from Assimp source.

Builds the v4.1.0 import-only shared library with the NDK CMake toolchain
(the same Assimp generation the bundled AssimpNet native libraries use:
SONAME libassimp.so plus the C API in aiImportFile and friends). Assimp
compiles its contrib unzip sources in when no system minizip is found, so
the cross build produces a single self-contained libassimp.so with no
libminizip dependency. The library is stripped with the NDK llvm-strip,
verified ELF AArch64 with the exported C API AssimpNet needs, and only
then installed to Assets/Plugins/Android/libs/arm64-v8a/libassimp.so
(PluginImporter enabled for Android ARM64 only).

The ARM64 binary cannot execute on an x86_64 build host; run the Unity
model-import smoke test in an ARM64 Android player after installing.
"""

from __future__ import annotations

import argparse
import hashlib
import os
import platform
import shutil
import subprocess
import sys
from pathlib import Path


def require_tool(name):
    resolved = shutil.which(name)
    if resolved is None:
        raise RuntimeError(f"Required tool not found on PATH: {name}")
    return resolved


def run(command, cwd, env):
    print("$ " + " ".join(str(part) for part in command), flush=True)
    subprocess.run([str(part) for part in command], cwd=cwd, env=env, check=True)


def capture(command, cwd, env):
    print("$ " + " ".join(str(part) for part in command), flush=True)
    done = subprocess.run(
        [str(part) for part in command], cwd=cwd, env=env, check=True,
        stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True,
    )
    return done.stdout.splitlines()


def ndk_tool(ndk_root, host_tag, name):
    exe = name + (".exe" if os.name == "nt" else "")
    return (
        ndk_root / "toolchains" / "llvm" / "prebuilt" / host_tag / "bin" / exe
    )


def build_android(repo_root, assimp_root, ndk_root, api_level):
    if not (assimp_root / "CMakeLists.txt").is_file():
        raise RuntimeError(f"Not an Assimp checkout: {assimp_root}")
    toolchain = ndk_root / "build" / "cmake" / "android.toolchain.cmake"
    if not toolchain.is_file():
        raise RuntimeError(f"Missing NDK CMake toolchain file: {toolchain}")

    cmake = require_tool("cmake")
    build_dir = assimp_root / "build-android-arm64"
    env = dict(os.environ)
    run(
        [
            cmake,
            "-S", str(assimp_root),
            "-B", str(build_dir),
            f"-DCMAKE_TOOLCHAIN_FILE={toolchain}",
            "-DANDROID_ABI=arm64-v8a",
            f"-DANDROID_PLATFORM=android-{api_level}",
            "-DCMAKE_BUILD_TYPE=Release",
            "-DBUILD_SHARED_LIBS=ON",
            "-DASSIMP_BUILD_ASSIMP_TOOLS=OFF",
            "-DASSIMP_BUILD_TESTS=OFF",
            "-DASSIMP_BUILD_SAMPLES=OFF",
            "-DASSIMP_NO_EXPORT=ON",
            "-DASSIMP_BUILD_ZLIB=OFF",
        ],
        cwd=assimp_root,
        env=env,
    )
    run([cmake, "--build", str(build_dir), "-j", str(os.cpu_count() or 4)], cwd=assimp_root, env=env)

    plugin = build_dir / "code" / "libassimp.so"
    if not plugin.is_file():
        raise RuntimeError(f"Assimp build did not produce {plugin}")

    host_tag = "linux-x86_64" if sys.platform.startswith("linux") else "windows-x86_64"
    strip = ndk_tool(ndk_root, host_tag, "llvm-strip")
    if not strip.is_file():
        raise RuntimeError(f"Missing NDK llvm-strip: {strip}")
    run([str(strip), str(plugin)], cwd=assimp_root, env=env)

    readelf = ndk_tool(ndk_root, host_tag, "llvm-readelf")
    if not readelf.is_file():
        readelf = Path(require_tool("readelf"))
    machine = capture([str(readelf), "-h", str(plugin)], cwd=assimp_root, env=env)
    if not any("AArch64" in line for line in machine):
        raise RuntimeError(f"Plugin is not aarch64: {machine}")
    symbols = capture(
        [str(readelf), "--dyn-syms", "-W", str(plugin)], cwd=assimp_root, env=env
    )
    for required in (
        "aiImportFile",
        "aiReleaseImport",
        "aiGetVersionMajor",
        "aiGetVersionMinor",
        "aiEnableVerboseLogging",
    ):
        if not any(required in line for line in symbols):
            raise RuntimeError(f"Plugin does not export {required}")

    installed = (
        repo_root / "Assets" / "Plugins" / "Android" / "libs" / "arm64-v8a" / "libassimp.so"
    )
    metadata = installed.with_name(installed.name + ".meta")
    if not metadata.is_file():
        raise RuntimeError(f"Missing Unity plugin importer metadata: {metadata}")
    installed.parent.mkdir(parents=True, exist_ok=True)
    shutil.copy2(plugin, installed)
    digest = hashlib.sha256(installed.read_bytes()).hexdigest()
    print(f"Installed {installed}")
    print(f"SHA-256: {digest}")
    print(f"Verified Assimp 4.1.0 import-only build (android/arm64, API {api_level})")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument(
        "--assimp-root",
        default=os.environ.get("ASSIMP_ROOT"),
        help="Assimp v4.1.0 checkout (defaults to ASSIMP_ROOT)",
    )
    parser.add_argument(
        "--ndk-root",
        default=os.environ.get("ANDROID_NDK_ROOT"),
        help="Android NDK root (defaults to ANDROID_NDK_ROOT)",
    )
    parser.add_argument("--api-level", type=int, default=26)
    args = parser.parse_args()

    if not args.assimp_root:
        parser.error("Pass --assimp-root or set ASSIMP_ROOT")
    if not args.ndk_root:
        parser.error("Pass --ndk-root or set ANDROID_NDK_ROOT")

    repo_root = Path(__file__).resolve().parents[2]
    assimp_root = Path(args.assimp_root).resolve()
    ndk_root = Path(args.ndk_root).resolve()
    if sys.platform.startswith("linux") and platform.machine().lower() not in {
        "x86_64",
        "amd64",
    }:
        raise SystemExit("The Android Assimp build requires an x86_64 host")
    try:
        build_android(repo_root, assimp_root, ndk_root, args.api_level)
    except (OSError, RuntimeError, subprocess.CalledProcessError) as error:
        print(f"Android Assimp build failed: {error}", file=sys.stderr)
        raise SystemExit(1)
    return 0


if __name__ == "__main__":
    sys.exit(main())
