"""Build Cinematic Combat Effects with local RimWorld 1.7 references. No downloads."""

import argparse
import hashlib
import json
import os
from pathlib import Path
import shutil
import subprocess
import tempfile
import zipfile

ROOT = Path(__file__).resolve().parent
INFO = json.loads((ROOT / "build-info.json").read_text(encoding="utf-8"))
BACKENDS = ("Vanilla", "CE")
DLL = "FieldEffects.dll"
METADATA = ("About/About.xml", "LoadFolders.xml", "Common/Defs/Cleaning.xml")
NOTICES = ("LICENSE", "LICENSES/Super-Destroyer.txt", "LICENSES/SEAF-Vehicles.txt", "THIRD_PARTY_NOTICES.md")


def require(condition, message):
    if not condition:
        raise SystemExit(message)


def digest(path):
    with path.open("rb") as source:
        return hashlib.file_digest(source, "sha256").hexdigest().upper()


def check(path, expected):
    value = digest(path)
    require(value == expected, f"SHA-256 mismatch for {path.name}. Expected {expected}, got {value}.")


def local_file(setting, label, relative=""):
    require(setting, f"Set {label} as described in README.md.")
    path = Path(setting).expanduser().resolve() / relative
    require(path.is_file(), f"Missing {label} input: {path}")
    return path


def find_compiler(requested):
    require(shutil.which("dotnet"), "Install the .NET SDK and put dotnet on PATH.")
    lines = subprocess.check_output(["dotnet", "--list-sdks"], text=True).splitlines()
    found = {}
    for line in lines:
        version, sep, folder = line.partition(" [")
        if not sep or not version.split(".")[0].isdigit() or int(version.split(".")[0]) < 6:
            continue
        file = Path(folder.rstrip("]")) / version / "Roslyn" / "bincore" / "csc.dll"
        if file.is_file():
            found[version] = file
    require(found, "A .NET SDK with C# 10 support is required.")
    preferred = INFO["sdk"]
    version = requested or (preferred if preferred in found else next(reversed(found)))
    require(version in found, f"SDK {version} was not found. Check dotnet --list-sdks.")
    print(f"Using .NET SDK {version}")
    return found[version]


def inputs(args, variants):
    version_file = local_file(args.game, "RIMWORLD17", "Version.txt")
    game_version = version_file.read_text(encoding="utf-8-sig").strip()
    require(game_version.startswith("1.7."), "RIMWORLD17 must point to a RimWorld 1.7 installation.")
    game = version_file.parent
    # These names preserve the compiler reference order of the playtest.
    libraries = [game / name for name in INFO["gameReferences"]]
    missing = [file.name for file in libraries if not file.is_file()]
    require(not missing, "Missing game references: " + ", ".join(missing))
    harmony = local_file(args.harmony, "HARMONY17")
    ce = local_file(args.ce, "CE17", "Assemblies/CombatExtended.dll") if "CE" in variants else None
    compiler = find_compiler(args.sdk)
    sources = [ROOT / "Source" / name for name in INFO["sources"]]
    require(set(sources) == set((ROOT / "Source").rglob("*.cs")),
            "Production sources and build-info.json disagree. Check the source list.")
    if args.verify:
        require(game_version == INFO["gameVersion"], f"Expected {INFO['gameVersion']}, got {game_version}.")
        for path in sources:
            check(path, INFO["sources"][path.name])
        for rel in (*METADATA, *NOTICES):
            source = ROOT / "Mod" / rel if rel in METADATA else ROOT / rel
            check(source, INFO["payload"][rel])
        for name, expected in INFO["compiler"].items():
            check(compiler.with_name(name), expected)
        for name, path in [("Assembly-CSharp.dll", game / "Assembly-CSharp.dll"),
                           ("0Harmony.dll", harmony), ("CombatExtended.dll", ce)]:
            if path is not None:
                check(path, INFO["dependencies"][name])
        listing = "".join(f"{path.name} {digest(path)}\n" for path in libraries)
        require(hashlib.sha256(listing.encode()).hexdigest().upper() == INFO["gameReferencesSha256"],
                "The game reference set differs from the verified build.")
        print(f"Checked {len(libraries)} game references, compiler, dependencies, sources and XML.")
    return compiler, sources, libraries + [harmony], ce


def compile_variant(backend, work, compiler, sources, common, ce):
    directory = work / backend
    directory.mkdir()
    output = directory / DLL
    flags = [
        "-nologo", "-nostdlib+", "-target:library", "-langversion:10", "-parallel-",
        "-optimize+", "-deterministic+", "-warnaserror+",
        f'-out:"{output}"', f'-pathmap:"{ROOT}=/FieldEffects"',
        *(f'-r:"{file}"' for file in common),
    ]
    if backend == "CE":
        flags.extend(["-define:FIELD_CE", f'-r:"{ce}"'])
    flags.extend(f'"{file}"' for file in sources)
    response = work / (backend + ".rsp")
    response.write_text("\n".join(flags) + "\n", encoding="utf-8")
    env = os.environ.copy()
    env.setdefault("DOTNET_PROCESSOR_COUNT", "2")
    result = subprocess.run(["dotnet", str(compiler), "-noconfig", "@" + str(response)], cwd=ROOT, env=env)
    require(result.returncode == 0 and output.is_file(), f"Compilation failed for {backend}.")
    return output


def package(work, build, outputs):
    # Build a reproducible archive strictly from the manifest. Ignore stray files on disk.
    name = f"CinematicCombatEffects-{INFO['version']}-RW1.7.zip"
    archive = work / name
    expected = {"CinematicCombatEffects/" + key: value for key, value in INFO["payload"].items()}
    require(set(outputs) == set(expected), "The distribution and build record disagree.")
    with zipfile.ZipFile(archive, "x", compression=zipfile.ZIP_STORED) as z:
        for key in sorted(expected):
            source = build / key
            check(source, expected[key])
            entry = zipfile.ZipInfo(key, tuple(INFO["archiveDate"]) + (0, 0, 0))
            entry.create_system = 3
            entry.external_attr = 0o100644 << 16
            z.writestr(entry, source.read_bytes())
    check(archive, INFO["archiveSha256"])
    destination = build / name
    require(destination.resolve() == destination, "Invalid archive destination.")
    if destination.exists():
        check(destination, INFO["archiveSha256"])
    else:
        archive.rename(destination)
    print(f"{name}  {digest(destination)}")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--game", default=os.getenv("RIMWORLD17"), help="RimWorld 1.7 game directory")
    parser.add_argument("--harmony", default=os.getenv("HARMONY17"), help="Path to 0Harmony.dll")
    parser.add_argument("--ce", default=os.getenv("CE17"), help="Combat Extended mod directory")
    parser.add_argument("--sdk", help="Installed .NET SDK version (prefers the playtest SDK)")
    parser.add_argument("--backend", choices=(*BACKENDS, "both"), default="both")
    parser.add_argument("--verify", action="store_true", help="Require the recorded inputs and output hashes")
    parser.add_argument("--package", action="store_true", help="Verify both backends and reproduce the recorded ZIP")
    args = parser.parse_args()
    if args.package:
        require(args.backend == "both", "Packaging requires both backends.")
        args.verify = True
    combined = args.backend == "both"
    variants = BACKENDS if combined else (args.backend,)
    configuration = inputs(args, variants)
    build = ROOT / "Build"
    require(build.resolve() == build, "The Build directory must be inside the checkout.")
    build.mkdir(exist_ok=True)
    # Finish every compilation and comparison before replacing any generated file.
    with tempfile.TemporaryDirectory(dir=build) as temp:
        work = Path(temp)
        outputs = {}
        for backend in variants:
            file = compile_variant(backend, work, *configuration)
            rel = f"{backend}/Assemblies/{DLL}"
            if args.verify:
                check(file, INFO["payload"][rel])
            print(f"{backend}  {digest(file)}")
            outputs["CinematicCombatEffects/" + rel if combined else f"{backend}/{DLL}"] = file
        if combined:
            for name in (*METADATA, *NOTICES):
                source = ROOT / "Mod" / name if name in METADATA else ROOT / name
                outputs["CinematicCombatEffects/" + name] = source
        for name, source in outputs.items():
            file = build / name
            require(source.is_file() and file.resolve() == file, f"Unexpected input or destination for {name}")
        for name, source in outputs.items():
            file = build / name
            file.parent.mkdir(parents=True, exist_ok=True)
            staged = work / "next"
            shutil.copyfile(source, staged)
            staged.replace(file)
            check(file, digest(source))
        if args.package:
            package(work, build, outputs)
    print("Wrote Build/CinematicCombatEffects/" if combined else f"Wrote Build/{args.backend}/{DLL}")


if __name__ == "__main__":
    main()
