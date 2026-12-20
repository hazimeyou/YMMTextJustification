"""Aggregate paired WARP measurements. Run after copying the 8 CSVs next to this file."""
from collections import defaultdict
from csv import DictReader
from pathlib import Path
from statistics import median
from sys import argv

folder = Path(argv[1]) if len(argv)>1 else Path(__file__).resolve().parent
groups = defaultdict(list)
for version in ["v0.3.0", "v0.2.0"]:
    for n in range(1,5):
        with (folder / f"run-{version}-{n}.csv").open(encoding="utf-8-sig") as fh:
            data = list(DictReader(fh))
        assert len(data)==24 and all(int(row["frames"])==101 for row in data)
        for row in data:
            key = row["case"] + ("4k" if row["width"]=="3840" else "")
            groups[key,version,row["enabled"]].append(row)
def metric(case,col="median_ms",switch="1",version="v0.3.0"):
    entries = groups[case,version,switch]
    assert len(entries)==4
    return median([float(r[col]) for r in entries])
print("|条件|未適用中央値|初回|平均|中央値|P95|更新平均|換算fps|CPU %|KiB/回|Gen2/101回|旧版中央値|")
print("|---|"+"---:|"*11)
for case in dict.fromkeys(key[0] for key in groups):
    x = [metric(case,switch="0")]
    x += [metric(case,col) for col in ("first_ms","mean_ms","median_ms","p95_ms","update_mean_ms","fps_equiv","cpu_machine_pct","allocated_kib_per_frame","gen2")]
    x.append(metric(case,version="v0.2.0"))
    print("|"+case+"|"+"|".join(f"{n:.2f}" for n in x)+"|")
