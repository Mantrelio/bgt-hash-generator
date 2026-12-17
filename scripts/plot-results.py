"""Plot recorded CSVs: python scripts/plot-results.py (requires matplotlib)."""

import csv
from pathlib import Path

import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt


def rows(path):
    with path.open(encoding="utf-8") as source:
        return list(csv.DictReader(source))


def plot(versions, output, filename, histogram=False):
    figure, axis = plt.subplots(figsize=(8, 4.5), layout="constrained")
    for version in versions:
        directory = Path("experiments/comparison") / version
        data = rows(directory / ("avalanche-histogram.csv" if histogram else "effectiveness.csv"))
        x = [int(row["differing_bits" if histogram else "bytes"]) for row in data]
        y = [float(row["pairs" if histogram else "mean_us"]) for row in data]
        if histogram:
            axis.plot(x, y, label=version)
        else:
            low = [float(row["mean_us"]) - float(row["min_us"]) for row in data]
            high = [float(row["max_us"]) - float(row["mean_us"]) for row in data]
            axis.errorbar(x, y, yerr=[low, high], marker="o", capsize=3, label=version)
    axis.set_xlabel("Differing output bits (of 256)" if histogram else "Input bytes")
    axis.set_ylabel("Pairs" if histogram else "Mean time per hash (microseconds)")
    if histogram:
        axis.set_yscale("symlog", linthresh=1)
    else:
        axis.set_yscale("log")
        axis.set_xscale("log")
    axis.grid(alpha=0.25)
    axis.legend()
    figure.savefig(output / filename, dpi=160)
    plt.close(figure)


if __name__ == "__main__":
    versions = sorted(path.name for path in Path("experiments/comparison").iterdir() if path.is_dir())
    plot(versions, Path("experiments/comparison"), "effectiveness.png")
    plot(versions, Path("experiments/comparison"), "avalanche-histogram.png", histogram=True)
    current = versions[-1]
    plot([current], Path("experiments/effectiveness"), "effectiveness.png")
    plot([current], Path("experiments/avalanche"), "histogram.png", histogram=True)
