"""Verify sample output and malformed inputs with an already built project."""
import json
from pathlib import Path
import subprocess
from tempfile import TemporaryDirectory

ROOT = Path(__file__).resolve().parent
COMMAND = ["dotnet", str(ROOT / "bin/Release/net8.0/App.dll")]


def run(path, expected_code=0):
    result = subprocess.run([*COMMAND, str(path)], cwd=ROOT, text=True, capture_output=True)
    assert result.returncode == expected_code, (result.returncode, result.stdout, result.stderr)
    return json.loads(result.stdout) if expected_code == 0 else result.stderr.strip()


def variant(data, expected_code=0, files=None):
    with TemporaryDirectory() as directory:
        path = Path(directory) / "input.json"
        path.write_text(json.dumps(data), encoding="utf-8")
        for name, contents in (files or {}).items():
            (path.parent / name).write_text(contents, encoding="utf-8")
        return run(path, expected_code)


sample = json.loads((ROOT / "sample.json").read_text(encoding="utf-8"))
report = run(ROOT / "sample.json")
assert variant({}, 2), "Expected a clear error for missing input fields"

assert report["connectionCount"] == 4 and report["catalogAdapterCount"] == 4
assert report["directCount"] == report["matchedAdapterCount"] == report["reviewCount"] == report["missingCount"] == 1
assert [row["status"] for row in report["connections"]] == [
    "direct", "adapter-found", "multiple-candidates", "missing-adapter"]
assert report["connections"][2]["candidateAdapters"] == ["adapter-b", "adapter-c"]
assert report["connections"][3]["reverseDirectionOnly"] == ["adapter-d"]
mount = sample["connections"][1]
wrong_family = {**sample["adapters"][0], "kind": "axle"}
result = variant({"adapters": [wrong_family], "connections": [mount]})
assert result["connections"][0]["status"] == "missing-adapter"
link = {"id": "long-chain", "kind": "mount", "fromFrameTag": "part-P2", "toPartTag": "part-P3"}
chain = variant({"adapters": [sample["adapters"][0], link], "connections": [{**mount, "partTag": "part-P3"}]})
assert chain["connections"][0]["status"] == "missing-adapter"
assert "unique adapter IDs" in variant({**sample, "adapters": [sample["adapters"][0]] * 2}, 2)
print("Sample, edge case and invalid input checks passed.")

root = Path(__file__).resolve().parent
with TemporaryDirectory() as directory:
    path = Path(directory) / "case.json"
    data = json.loads((root / "sample.json").read_text(encoding="utf-8"))
    data.update({})
    path.write_text(json.dumps(data), encoding="utf-8")
    args = ['dotnet', 'bin/Release/net8.0/App.dll'] + [str(path)]
    actual = json.loads(subprocess.check_output(args, cwd=root, timeout=30))
    assert actual["reverseOnlyConnections"] == ['Drive shell'], actual
    path.write_text("{" + json.dumps(next(iter(data))) + ":-1," + json.dumps(data)[1:], encoding="utf-8")
    duplicate = subprocess.run(args, cwd=root, capture_output=True, timeout=30)
    assert duplicate.returncode == 2 and b"Duplicate field" in duplicate.stderr, duplicate

    data.update({'connections': None})
    path.write_text(json.dumps(data), encoding="utf-8")
    bad = subprocess.run(args, cwd=root, capture_output=True, timeout=30)
    assert bad.returncode == 2 and bad.stderr and not bad.stdout, bad
print("reverseOnlyConnections and input validation passed.")
