"""Negative control for all three matrix tables. Run after compiling the mod."""
from pathlib import Path
import shutil
import subprocess
import tempfile


def main():
    here = Path(__file__).resolve().parent
    root = here.parents[1]
    source = (here / "Program.cs").read_text(encoding="utf-8-sig")
    for table, expected in (("Case(1,", "MountainSeal"), ("Case2(82,", "StarShower"), ("CaseQ(68,", "StarCore")):
        line, = (row for row in source.splitlines() if row.startswith(table))
        end = f"RiteKind.{expected});"
        if not line.endswith(end):
            raise RuntimeError(f"Update negative control fixture {table}")
        source = source.replace(line, line[:-len(end)] + "RiteKind.CallMeteor);")

    # Keep the relative assembly references and the RiteMatrix friend assembly name.
    scratch = root / "obj"
    scratch.mkdir(exist_ok=True)
    with tempfile.TemporaryDirectory(prefix="matrix-check-", dir=scratch) as temp:
        work = Path(temp)
        for name in ("RiteMatrix.csproj", "M6Regression.cs", "CrystalRegression.cs"):
            shutil.copyfile(here / name, work / name)
        (work / "Program.cs").write_text(source, encoding="utf-8")
        run = subprocess.run(
            ["dotnet", "run", "--project", str(work), "-p:NuGetAudit=false", "-p:UseSharedCompilation=false"],
            cwd=root, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, encoding="utf-8", errors="replace"
        )
        if (run.returncode != 1 or "3 项未通过" not in run.stdout or run.stdout.count("✗") != 3
                or "全部通过" in run.stdout):
            print(run.stdout[-4000:])
            raise SystemExit(f"Unexpected negative control result (exit {run.returncode})")
        print("Case / Case2 / CaseQ: three incorrect expectations reported, matrix exit 1.")


if __name__ == "__main__":
    main()
