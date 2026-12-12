#!/usr/bin/env python3
"""Build and install the Android ARM64 V8 plugin from the pinned V8 checkout.

Mirrors build_linux() in build_v8_in_unity.py: the same pinned V8 revision
(7.1.0.0) is generated with GN for target_os="android" / target_cpu="arm64",
the wrapper is compiled with the NDK clang++, and libv8_in_unity.so is only
installed into Assets/Plugins/Android/libs/arm64-v8a after its ELF architecture
and exported C ABI symbols have been verified. The ARM64 binary cannot run
on the x86_64 build host, so (unlike the Linux build) the native regression
harness is not executed here; run it under an ARM64 device/emulator.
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

sys.path.insert(0, str(Path(__file__).resolve().parent))
import build_v8_in_unity as base

run = base.run
capture = base.capture
require_tool = base.require_tool
verify_v8_checkout = base.verify_v8_checkout

DEFAULT_API_LEVEL = 26


def ndk_clang(ndk_root: Path) -> Path:
    host_tag = "linux-x86_64" if sys.platform.startswith("linux") else "windows-x86_64"
    clang = (
        ndk_root
        / "toolchains"
        / "llvm"
        / "prebuilt"
        / host_tag
        / "bin"
        / ("clang++.exe" if os.name == "nt" else "clang++")
    )
    if not clang.is_file():
        raise RuntimeError(f"Missing NDK clang++: {clang}")
    return clang


def build_android(
    repo_root: Path, v8_root: Path, v8_out: Path, ndk_root: Path, api_level: int
) -> None:
    if sys.platform.startswith("linux") and platform.machine().lower() not in {
        "x86_64",
        "amd64",
    }:
        raise RuntimeError("The Android V8 plugin build supports x86_64 hosts only")

    python2 = shutil.which("python2.7") or shutil.which("python2")
    if python2 is None:
        raise RuntimeError("Python 2.7 is required by the pinned V8 build scripts")

    python_shim_dir = v8_out / "maintenance-bin"
    python_shim_dir.mkdir(parents=True, exist_ok=True)
    python_shim = python_shim_dir / "python"
    python2_path = Path(python2).resolve()
    if python_shim.is_symlink():
        if python_shim.resolve() != python2_path:
            raise RuntimeError(f"Unexpected Python shim already exists: {python_shim}")
    elif python_shim.exists():
        raise RuntimeError(f"Refusing to replace existing file: {python_shim}")
    else:
        python_shim.symlink_to(python2_path)

    env = os.environ.copy()
    env["PATH"] = str(python_shim_dir) + os.pathsep + env.get("PATH", "")

    gn = v8_root / "buildtools" / "linux64" / "gn"
    if not gn.is_file():
        gn = Path(require_tool("gn"))
    ninja = require_tool("ninja")

    sysroot = v8_root / "build" / "linux" / "debian_sid_amd64-sysroot"
    if sys.platform.startswith("linux") and not sysroot.is_dir():
        raise RuntimeError(
            f"Missing V8 Linux host sysroot: {sysroot}; "
            "run install-sysroot.py --arch=x64 (needed for host tools such as torque)"
        )

    gn_args = (
        'is_debug=false target_os="android" target_cpu="arm64" current_cpu="arm64" '
        "is_component_build=false is_clang=true v8_monolithic=true "
        "v8_use_external_startup_data=false "
        "treat_warnings_as_errors=false "
        # Pinned clang treats __has_trivial_copy (src/base/macros.h) as an
        # error on current sysroot headers; warnings must not fail this build.
        f'android_ndk_root="{ndk_root}" android64_ndk_api_level={api_level}'
    )
    run([str(gn), "gen", str(v8_out), f"--args={gn_args}"], cwd=v8_root, env=env)
    run([ninja, "-C", str(v8_out), "v8_monolith"], cwd=v8_root, env=env)

    monolith = v8_out / "obj" / "libv8_monolith.a"
    if not monolith.is_file():
        raise RuntimeError(f"V8 build did not produce {monolith}")

    clang = ndk_clang(ndk_root)
    host_tag = "linux-x86_64" if sys.platform.startswith("linux") else "windows-x86_64"
    target_flags = [
        f"--target=aarch64-linux-android{api_level}",
        f"--sysroot={ndk_root / 'toolchains' / 'llvm' / 'prebuilt' / host_tag / 'sysroot'}",
    ]
    # The wrapper is compiled against the public V8 headers only, with the
    # unified NDK sysroot. GN's own Android cflags target the legacy NDK
    # sysroot layout (sources/cxx-stl headers plus a per-api include dir)
    # and do not compose with the unified clang++ headers, unlike on Linux
    # where build_linux reuses the GN host flags verbatim.
    compile_flags = [
        "-std=c++14",
        "-fPIC",
        "-Wno-error",
        f"-I{v8_root / 'include'}",
        f"-I{v8_root}",
    ]
    sysroot_lib = (
        ndk_root
        / "toolchains"
        / "llvm"
        / "prebuilt"
        / host_tag
        / "sysroot"
        / "usr"
        / "lib"
        / "aarch64-linux-android"
    )
    # Android GN builds against the NDK libc++ (its libs list c++_static,
    # c++abi, android_support), so link the NDK static C++ runtime archives
    # explicitly and suppress the default shared libc++ dependency.
    cxx_archives = [sysroot_lib / "libc++_static.a", sysroot_lib / "libc++abi.a"]
    unwind_archive = sysroot_lib / "libunwind.a"
    if unwind_archive.is_file():
        cxx_archives.append(unwind_archive)
    for archive in cxx_archives:
        if not archive.is_file():
            raise RuntimeError(f"Missing NDK static C++ archive: {archive}")
    android_support = next(v8_out.rglob("libandroid_support.a"), None)

    output_dir = v8_out / "obj" / "v8_in_unity_android"
    output_dir.mkdir(parents=True, exist_ok=True)
    wrapper_object = output_dir / "v8_in_unity.o"
    plugin = output_dir / "libv8_in_unity.so"
    wrapper_source = repo_root / "v8_in_unity" / "v8_in_unity" / "v8_in_unity.cpp"

    run(
        [str(clang), *target_flags, *compile_flags, "-c", str(wrapper_source), "-o", str(wrapper_object)],
        cwd=v8_out,
        env=env,
    )
    run(
        [
            str(clang),
            *target_flags,
            "-shared",
            "-nostdlib++",
            f"-Wl,-soname,{plugin.name}",
            "-o",
            str(plugin),
            str(wrapper_object),
            "-Wl,--start-group",
            str(monolith),
            *(str(archive) for archive in cxx_archives),
            *([str(android_support)] if android_support else []),
            "-Wl,--end-group",
            "-llog",
            "-ldl",
            "-lm",
        ],
        cwd=v8_out,
        env=env,
    )

    # The ARM64 artifact cannot execute on this host: verify architecture and
    # the exported C ABI statically instead of running the native harness.
    readelf = ndk_clang(ndk_root).with_name(
        "llvm-readelf.exe" if os.name == "nt" else "llvm-readelf"
    )
    if not readelf.is_file():
        readelf = Path(require_tool("readelf"))
    machine = capture([str(readelf), "-h", str(plugin)], cwd=output_dir, env=env)
    if not any("AArch64" in line for line in machine):
        raise RuntimeError(f"Plugin is not aarch64: {machine}")
    symbols = capture([str(readelf), "--dyn-syms", "-W", str(plugin)], cwd=output_dir, env=env)
    # Every [DllImport("v8_in_unity")] extern in Assets/Scripts/Voos/V8InUnity/Native.cs.
    required_symbols = (
        "InitializeV8", "DeinitializeV8", "Evaluate", "ResetBrain", "SetModule",
        "UpdateAgentJson", "UpdateAgentJsonBytes", "TestSort", "SetLookupIntFunction",
        "SetDebugLogFunction", "SetErrorLogFunction", "SetCallServiceFunction",
        "SetActorBooleanGetter", "SetActorBooleanSetter", "SetActorFloatGetter",
        "SetActorFloatSetter", "SetActorVector3Getter", "SetActorVector3Setter",
        "SetActorQuaternionGetter", "SetActorQuaternionSetter", "SetActorStringGetter",
        "SetActorStringSetter",
    )
    for required in required_symbols:
        if not any(required in line for line in symbols):
            raise RuntimeError(f"Plugin does not export {required}")

    installed = (
        repo_root / "Assets" / "Plugins" / "Android" / "libs" / "arm64-v8a" / "libv8_in_unity.so"
    )
    metadata = installed.with_name(installed.name + ".meta")
    if not metadata.is_file():
        raise RuntimeError(f"Missing Unity plugin importer metadata: {metadata}")
    installed.parent.mkdir(parents=True, exist_ok=True)
    shutil.copy2(plugin, installed)
    digest = hashlib.sha256(installed.read_bytes()).hexdigest()
    print(f"Installed {installed}")
    print(f"SHA-256: {digest}")
    print(f"Verified V8 {base.V8_VERSION} at {base.V8_REVISION} (android/arm64, API {api_level})")


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument(
        "--v8-root",
        default=os.environ.get("V8_ROOT"),
        help="V8 checkout at the pinned revision (defaults to V8_ROOT)",
    )
    parser.add_argument(
        "--ndk-root",
        default=os.environ.get("ANDROID_NDK_ROOT"),
        help="Android NDK root (defaults to ANDROID_NDK_ROOT)",
    )
    parser.add_argument("--api-level", type=int, default=DEFAULT_API_LEVEL)
    args = parser.parse_args()

    if not args.v8_root:
        parser.error("Pass --v8-root or set V8_ROOT")
    if not args.ndk_root:
        parser.error("Pass --ndk-root or set ANDROID_NDK_ROOT")

    repo_root = Path(__file__).resolve().parents[2]
    v8_root = Path(args.v8_root).resolve()
    ndk_root = Path(args.ndk_root).resolve()
    v8_out = v8_root / "out.gn" / "android.arm64.release"
    verify_v8_checkout(v8_root)
    build_android(repo_root, v8_root, v8_out, ndk_root, args.api_level)
    return 0


if __name__ == "__main__":
    try:
        raise SystemExit(main())
    except (OSError, RuntimeError, subprocess.CalledProcessError) as error:
        print(f"Android V8 build failed: {error}", file=sys.stderr)
        raise SystemExit(1)
