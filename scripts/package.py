"""Make the three GitHub release ZIPs, using an explicit list of input files."""
import argparse
from hashlib import sha256
import json
from pathlib import Path
import re
import struct
from zipfile import ZipFile, ZipInfo, ZIP_DEFLATED

ROOT = Path(__file__).resolve().parents[1]
TS = ROOT / "thunderstore"
LOADER_SHA = "789c9cb21801edd7cecb3768f8563216397bff175661fe80f6696ccf584eda7d"
DEPENDENCY = "BepInEx-BepInExPack_ROUNDS-5.4.1901"
NOTICES = ("BepInEx", "Cecil", "Harmony", "HarmonyX", "Mono", "MonoMod", "UnityDoorstop")


def require(condition, reason):
    if not condition:
        raise ValueError(reason)


def write_zip(path, files):
    with ZipFile(path, "w") as archive:
        for name, data in sorted(files.items()):
            require(not name.startswith("/") and ".." not in name and "\\" not in name, name)
            require(not name.lower().endswith((".exe", ".log", ".bak", ".pdb")), name)
            info = ZipInfo(name, (2026, 1, 1, 0, 0, 0))
            info.external_attr = 0o100644 << 16
            archive.writestr(info, data, compress_type=ZIP_DEFLATED, compresslevel=9)
    with ZipFile(path) as archive:
        require(archive.testzip() is None, "CRC mismatch")
        require(sorted(archive.namelist()) == sorted(files), "Unexpected ZIP layout")
        for name, data in files.items():
            require(archive.read(name) == data, "Unexpected contents: " + name)
    print(sha256(path.read_bytes()).hexdigest(), path.name)


def validate_metadata():
    meta = json.loads((TS / "manifest.json").read_text(encoding="utf-8"))
    version = meta["version_number"]
    require(meta["name"] == "Pick_Any_Card" and re.fullmatch(r"\d+\.\d+\.\d+", version), "Invalid name/version")
    require(meta["dependencies"] == [DEPENDENCY], "Incorrect loader dependency")
    require(0 < len(meta["description"]) <= 250, "Invalid description length")
    require(meta["website_url"].startswith("https://github.com/"), "Invalid project URL")
    source = (ROOT / "src/PickAnyCard.cs").read_text(encoding="utf-8-sig")
    asm_version = version + ".0"
    require('[BepInPlugin(Id, "Pick Any Card", "' + version + '")]' in source, "Source version mismatch")
    require('[assembly: AssemblyVersion("' + asm_version + '")]' in source, "Source AssemblyVersion mismatch")
    require('[assembly: AssemblyFileVersion("' + asm_version + '")]' in source, "Source AssemblyFileVersion mismatch")
    icon = (TS / "icon.png").read_bytes()
    require(icon.startswith(b"\x89PNG\r\n\x1a\n") and struct.unpack(">II", icon[16:24]) == (256, 256), "Invalid icon")
    license_bytes = (ROOT / "LICENSE").read_bytes()
    require(len(license_bytes) > 0, "Missing LICENSE")
    changelog_bytes = (ROOT / "CHANGELOG.md").read_bytes()
    require(len(changelog_bytes) > 0 and version in changelog_bytes.decode("utf-8"), "CHANGELOG.md missing version")
    for lib in NOTICES:
        require((ROOT / "third-party" / (lib + ".txt")).is_file(), "Missing notice: " + lib)
    require((ROOT / "third-party/SOURCES.md").is_file(), "Missing third-party/SOURCES.md")
    require((ROOT / "docs/Full.txt").is_file() and (ROOT / "docs/Plugin.txt").is_file(), "Missing release docs")
    return version, license_bytes, changelog_bytes


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--dll", type=Path, default=ROOT / "build" / "PickAnyCard.dll")
    parser.add_argument("--loader", type=Path, help="BepInExPack_ROUNDS 5.4.1901 ZIP")
    parser.add_argument("--out", type=Path, default=ROOT / "dist")
    parser.add_argument("--check", action="store_true", help="Validate repository metadata and exit without building ZIPs")
    args = parser.parse_args()
    version, license_bytes, changelog_bytes = validate_metadata()
    if args.check:
        print("OK metadata v" + version)
        return
    if args.loader is None:
        parser.error("--loader is required unless --check is passed")
    dll = args.dll.read_bytes()
    require(dll.startswith(b"MZ") and b"mao.rounds.firstto" in dll and b"Pick Any Card" in dll and version.encode() in dll, "Wrong DLL")
    require(sha256(args.loader.read_bytes()).hexdigest() == LOADER_SHA, "Unexpected BepInEx archive")
    args.out.mkdir(exist_ok=True, parents=True)
    base = "PickAnyCard-v" + version + "-"
    full = {
        "BepInEx/plugins/PickAnyCard.dll": dll,
        "LICENSE": license_bytes,
        "README.txt": (ROOT / "docs/Full.txt").read_bytes(),
    }
    prefix = "BepInExPack_ROUNDS/"
    with ZipFile(args.loader) as loader:
        for name in loader.namelist():
            if name.startswith(prefix) and not name.endswith("/"):
                full[name[len(prefix):]] = loader.read(name)
        for name in ["README.md", "manifest.json"]:
            full["ThirdParty/BepInExPack_ROUNDS/" + name] = loader.read(name)
    for lib in NOTICES:
        full["ThirdParty/" + lib + ".txt"] = (ROOT / "third-party" / (lib + ".txt")).read_bytes()
    full["ThirdParty/SOURCES.md"] = (ROOT / "third-party/SOURCES.md").read_bytes()
    require({"BepInEx/core/BepInEx.dll", "doorstop_config.ini", "winhttp.dll", "corlibs/mscorlib.dll"} <= set(full), "Incomplete loader")
    plugin = {
        "PickAnyCard.dll": dll,
        "LICENSE": license_bytes,
        "README.txt": (ROOT / "docs/Plugin.txt").read_bytes(),
    }
    ts = {name: (TS / name).read_bytes() for name in ("manifest.json", "README.md", "icon.png")}
    ts["LICENSE"] = license_bytes
    ts["CHANGELOG.md"] = changelog_bytes
    ts["plugins/PickAnyCard.dll"] = dll
    for flavor, files in [("Full", full), ("Plugin", plugin), ("Thunderstore", ts)]:
        write_zip(args.out / (base + flavor + ".zip"), files)


if __name__ == "__main__":
    main()
