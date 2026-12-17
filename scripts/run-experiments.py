"""Run from the repository root: python scripts/run-experiments.py VERSION."""

import csv
from collections import Counter
from pathlib import Path
import shutil
import subprocess
import sys
import xml.etree.ElementTree as ET
import zipfile


def run(*arguments):
    subprocess.run(arguments, check=True)


def write_csv(path, header, rows):
    with path.open("w", encoding="utf-8", newline="") as output:
        writer = csv.writer(output)
        writer.writerow(header)
        writer.writerows(rows)


def cli_hash(application, mode, value):
    result = subprocess.run(
        ["dotnet", str(application), mode, str(value)],
        check=True, capture_output=True, encoding="utf-8",
    )
    for line in result.stdout.splitlines():
        if line.startswith("Hash: "):
            return line.removeprefix("Hash: ")
    raise RuntimeError("The CLI did not print a hash")


def main():
    if len(sys.argv) != 2 or sys.argv[1] not in ("v0.1", "v0.1.1", "v0.2"):
        sys.exit("Usage: python scripts/run-experiments.py v0.1|v0.1.1|v0.2")

    version = sys.argv[1]
    project = "src/HashGenerator.csproj" if Path("src").is_dir() else "HashGenerator.csproj"
    output = Path("experiments/comparison") / version
    output.mkdir(parents=True, exist_ok=True)
    run("dotnet", "build", project, "-c", "Release")
    checks = Path("artifacts/experiment-checks").resolve()
    checks.mkdir(parents=True, exist_ok=True)
    run("dotnet", "test", "tests/HashGenerator.Tests.csproj", "-c", "Release",
        "--logger", "trx;LogFileName=checks.trx", "--results-directory", str(checks))

    namespace = {"t": "http://microsoft.com/schemas/VisualStudio/TeamTest/2010"}
    results = ET.parse(checks / "checks.trx")
    counts = Counter()
    for result in results.findall(".//t:UnitTestResult", namespace):
        if result.attrib["outcome"] != "Passed":
            raise RuntimeError("A correctness test did not pass")
        counts[result.attrib["testName"].split("(")[0]] += 1
    if sum(counts.values()) != 136:
        raise RuntimeError("Expected 136 correctness tests")
    write_csv(output / "correctness.csv", ["test", "passed"], sorted(counts.items()))

    fixtures = checks / "fixtures"
    with zipfile.ZipFile("tests/fixtures/fixtures.zip") as archive:
        archive.extractall(fixtures)
    application = Path("artifacts/bin/HashGenerator/release/HashGenerator.dll").resolve()
    rows = []
    for path in sorted(fixtures.glob("*.txt")):
        data = path.read_bytes()
        text = data.decode("utf-8")
        file_hash = cli_hash(application, "--file", path)
        text_hash = ""
        status = "skipped_windows_argument_limit"
        if len(data) < 30_000:
            text_hash = cli_hash(application, "--text", text)
            if file_hash != text_hash:
                raise RuntimeError(f"Text and file hashes differ: {path.name}")
            status = "match"
        rows.append([path.name, len(text), len(data), file_hash, text_hash, status])
    if len(rows) != 27:
        raise RuntimeError("Expected 27 fixture files")
    write_csv(output / "input-modes.csv",
              ["fixture", "characters", "bytes", "file_hash", "text_hash", "text_file_check"], rows)

    for experiment in ("effectiveness", "collisions", "avalanche", "guessing"):
        run("dotnet", str(application), "--experiment", experiment)
        shutil.copyfile(f"experiments/{experiment}/results.csv", output / f"{experiment}.csv")
    shutil.copyfile("experiments/avalanche/histogram.csv", output / "avalanche-histogram.csv")
    shutil.copyfile("experiments/collisions/examples.csv", output / "collision-examples.csv")


if __name__ == "__main__":
    main()
