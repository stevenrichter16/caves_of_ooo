"""Run the actual trade network in private C# worlds, keeping every row.

python3 -B Tools/TradeRouteStudy/network.py [--seeds 64,10] [--soak]
python3 -B Tools/TradeRouteStudy/network.py --benchmark --jobs 6
python3 -B Tools/TradeRouteStudy/network.py --worksite-tests
"""
import argparse
from concurrent.futures import ThreadPoolExecutor, as_completed
import csv
from pathlib import Path
import os
import shutil
import subprocess
import sys
import tempfile
from xml.etree import ElementTree

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
RUNNER = ROOT / "Tools/EditModeRunner"


def benchmark(work, env, seeds, jobs):
    # Isolate game statics and let a failed seed report without losing its peers.
    def simulate(seed):
        folder = work / str(seed)
        folder.mkdir()
        binary = "CavesOfOoo" if env["STUDY_EXPORT_SESSION"] == "1" else "EditModeRunner"
        runner = work / f"bin/Release/net8.0/{binary}.dll"
        with (folder / "run.log").open("w") as log:
            subprocess.run(["dotnet", str(runner), "--workers=1", "--result=result.xml",
                            "--where", "method == BenchmarkEndurance"], cwd=folder, check=True,
                           env=dict(env, STUDY_SEEDS=str(seed)), stdout=log, stderr=subprocess.STDOUT)
        result = ElementTree.parse(folder / "result.xml").getroot()
        if result.get("passed") != "1" or result.get("total") != "1":
            raise RuntimeError("Expected a single completed test")

    errors = []
    with ThreadPoolExecutor(max_workers=jobs) as pool:
        futures = {pool.submit(simulate, seed): seed for seed in seeds}
        for task in as_completed(futures):
            seed = futures[task]
            if task.exception():
                errors.append(seed)
                print(f"Failed seed {seed}, see {work / str(seed) / 'run.log'}", flush=True)
            else:
                print(f"Finished seed {seed}", flush=True)
    journals = ["worlds", "routes", "accounts", "stocks", "curing", "saltworks", "intake"]
    if env["STUDY_TEST_RECOVERY"] == "1":
        journals.append("recovery")
    for name in journals:
        with (work / (name + ".csv")).open("w") as combined:
            header = None
            for seed in seeds:
                source = work / str(seed) / (name + ".csv")
                if not source.is_file():
                    continue
                with source.open() as data:
                    fields = data.readline()
                    if header is None:
                        combined.write(fields)
                        header = fields
                    assert fields == header
                    shutil.copyfileobj(data, combined)
    if errors:
        raise RuntimeError(f"Failed seeds {errors}")


def run():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--seeds")
    parser.add_argument("--benchmark", action="store_true",
                        help="Run renewable compact history for each seed with the ordinary 50 rounds and watches")
    parser.add_argument("--jobs", type=int, default=1, help="Concurrent private benchmark processes")
    parser.add_argument("--test-recovery", action="store_true",
                        help="After the benchmark, close and reopen each operating line in turn")
    parser.add_argument("--unity-continuation", action="store_true",
                        help="Save a private session ten days before the cutoff for native EditMode replay")
    parser.add_argument("--soak", action="store_true")
    parser.add_argument("--renewal", action="store_true", help="Survey the renewable composition")
    parser.add_argument("--history", choices=("compact", "full", "continuous"), default="compact")
    parser.add_argument("--days", type=int, default=1095, help="Last day for --benchmark or RenewalEndurance")
    parser.add_argument("--rounds", default=50, type=int)
    parser.add_argument("--unity-addresses", type=Path,
                        help="Replay a captured Unity surface zone seed table in this private runner")
    parser.add_argument("--release", action="store_true", help="Use the optimized runner for a study or individual test")
    focused = parser.add_mutually_exclusive_group()
    focused.add_argument("--worksite-tests", action="store_true", help="Check physical harvesting, trade and save/load in private worlds")
    focused.add_argument("--method", help="Run just this NUnit method in the private build")
    args = parser.parse_args()
    if args.benchmark and (args.method or args.worksite_tests or args.soak or args.rounds != 50 or args.history == "full" or args.jobs < 1):
        parser.error("--benchmark uses 50 rounds, compact or continuous history and a positive job count")
    if args.days < 1 or args.days > 178956:
        parser.error("--days exceeds the world clock")
    if args.unity_continuation and (not args.benchmark or args.days < 140 or args.days % 2):
        parser.error("--unity-continuation requires an even benchmark cutoff of at least 140 days")
    if args.test_recovery and (not args.benchmark or args.days % 2 or not 130 <= args.days <= 178476):
        parser.error("--test-recovery requires an even benchmark cutoff between days 130 and 178476")
    with (ROOT / "Docs/Verification/TradeRouteStudy/dispatch.csv").open() as handle:
        seeds = args.seeds or ",".join(dict.fromkeys(r["seed"] for r in csv.DictReader(handle)))
    if args.benchmark:
        try:
            ids = [int(s) for s in seeds.split(",")]
        except ValueError:
            parser.error("Expected comma-separated integer seeds")
        if len(set(ids)) != len(ids):
            parser.error("Benchmark seeds must be unique")
        args.renewal = True
    if args.benchmark or args.worksite_tests or args.method in ("BenchmarkApproaches", "BenchmarkLocalFuel"):
        if args.unity_addresses is None:
            args.unity_addresses = ROOT / "Docs/Verification/AutonomousTrade/34/editor-addresses.csv"
    work = Path(tempfile.mkdtemp(prefix="trade-network-"))
    print(work, flush=True)
    for name in ("Program.cs", "patch.py", "EditModeRunner.csproj"):
        shutil.copy(RUNNER / name, work)
    shutil.copytree(RUNNER / "Stubs", work / "Stubs")
    if args.unity_addresses:
        # Use the 400 real surface seed inputs. All other mappings stay
        # with the normal runner. This does not replace a native game test.
        with args.unity_addresses.open() as handle:
            table = {k: int(v) for k, v in csv.reader(handle)}
        if set(table) != {f"Overworld.{x}.{y}.0" for x in range(20) for y in range(20)}:
            raise ValueError("Expected one 20 by 20 surface")
        cases = "".join(f'case "{k}":return {v};' for k, v in sorted(table.items()))
        file = work / "Stubs/StableHash.cs"
        hook = "if (s == null) return 0;"
        assert hook in file.read_text()
        file.write_text(file.read_text().replace(hook, hook+" switch(s){"+cases+"}"))
    studies = ["TradeNetworkStudy.cs", "TradeEndurance.cs", "TradeRenewalStudy.cs",
               "TradeBenchmark.cs", "TradeApproaches.cs"]
    for name in studies:
        shutil.copy(HERE / name, work)
    tests = "$(RepoRoot)/Assets/Tests/EditMode/Gameplay/"
    sources = studies + [tests + "World/DensityLootCensusTests.cs"]
    sources.extend(tests + f"Economy/TradeFoundingTests{suffix}.cs"
                   for suffix in ("", ".Network", ".South", ".Requests", ".Renewal"))
    if args.worksite_tests:
        sources.extend(tests + f"Economy/TradeFoundingTests.{name}.cs" for name in ("Pen", "Curing", "SaltPan", "Intake", "CounterBid"))
    (work / "tests.props").write_text('<Project><ItemGroup><Compile Include="' + ";".join(sources)
                                    + '"/></ItemGroup></Project>')
    env = dict(os.environ, COO_REPO=str(ROOT), COO_QUIET="1", STUDY_SEEDS=seeds,
               STUDY_TEST_RECOVERY=str(int(args.test_recovery)),
               STUDY_EXPORT_SESSION=str(int(args.unity_continuation)),
               STUDY_ROUNDS=str(args.rounds), STUDY_RENEWAL=str(int(args.renewal)),
               STUDY_HISTORY=args.history, STUDY_DAYS=str(args.days))
    config = "Release" if args.benchmark or args.worksite_tests or args.release else "Debug"
    build = ["dotnet", "build", "-c", config, "-nologo", "-v", "q"]
    if args.unity_continuation:
        # SaveWriter persists assembly-qualified type names. Match the
        # game's asmdef at build time without rewriting any save bytes.
        build.extend(["-p:AssemblyName=CavesOfOoo", "-p:AssemblyVersion=0.0.0.0"])
    with (work / "build.log").open("w") as log:
        for cmd in ([sys.executable, "patch.py"], build):
            subprocess.run(cmd, check=True, env=env, cwd=work, stdout=log, stderr=subprocess.STDOUT)
    if args.benchmark:
        benchmark(work, env, ids, args.jobs)
        return
    if args.method or args.worksite_tests:
        name = args.method or "worksites"
        select = ("method =~ '^(IntakePen|IntakeBid|SupplyRequest|SaltPan|ReedfrogPen|Curing|HarvestRequires|RetailSalt|OneRealSwap|BilateralWork|OneLocalCrop)'"
                  if args.worksite_tests else f"method == {args.method}")
        subprocess.run(["dotnet", f"bin/{config}/net8.0/EditModeRunner.dll", "--workers=1",
                        "--result=" + name + ".xml", "--where", select], check=True, env=env, cwd=work)
        if args.worksite_tests:
            cases = ElementTree.parse(work / "worksites.xml").iter("test-case")
            passed = {case.get("methodname") for case in cases if case.get("result") == "Passed"}
            for group in ("SaltPan", "ReedfrogPen", "Curing", "IntakePen", "IntakeBid"):
                if not any(key and key.startswith(group) for key in passed):
                    raise RuntimeError(f"No passing tests for {group}")
        return
    names = ["absent", "watches"] + (["long"] if args.soak else [])
    for name in names:
        env.update(STUDY_NETWORK=name+".csv", STUDY_WATCHES=str(int(name == "watches")))
        method = "Endurance" if name == "long" else "NetworkCensus"
        subprocess.run(["dotnet", f"bin/{config}/net8.0/EditModeRunner.dll", "--workers=1",
                        "--result="+name+".xml", "--where", f"method == {method}"],
                       check=True, env=env, cwd=work)
        if name == "long":
            continue
        with (work / (name+".csv")).open() as handle:
            rows = list(csv.DictReader(handle))
        assert len(rows) == len(seeds.split(",")) * 6
        assert len({(r["seed"],r["service"]) for r in rows}) == len(rows)
        print(name, sum(int(r["delivered"])>0 for r in rows), "of", len(rows),
              "lines delivered.", sum(int(r["homes"]) for r in rows), "returns.", flush=True)
    if args.soak:
        with (work/"compact.csv").open() as small, (work/"full.csv").open() as all_rows:
            def facts(rows):
                return [{k: v for k, v in r.items() if k not in ("ms","bytes","liveOrders","reduced")}
                        for r in csv.DictReader(rows)]
            assert facts(small) == facts(all_rows)


if __name__ == "__main__":
    run()
