"""Stream and check hourly spot bars, marking each candle at its close boundary."""
import csv
from concurrent.futures import ThreadPoolExecutor
from datetime import datetime, timezone
from decimal import Decimal
from hashlib import sha256
import io
from pathlib import Path
from urllib.request import urlopen
import zipfile

ARCHIVE = "https://data.binance.vision/data/spot/monthly/klines/BTCUSDT/1h/"
MONTHS = [f"{year}-{month:02}" for year in (2024, 2025, 2026)
          for month in range(1, 12 if year == 2026 else 13)]
HOUR = 3_600_000
OUT = Path("flow-gap-data")


def fetch(month):
    name = f"BTCUSDT-1h-{month}"
    url = f"{ARCHIVE}{name}.zip"
    with urlopen(url, timeout=30) as response:
        content = response.read()
    with urlopen(url + ".CHECKSUM", timeout=30) as response:
        expected = response.read().decode("ascii").split()[0]
    if sha256(content).hexdigest() != expected:
        raise ValueError(f"Archive differs from publisher checksum: {name}")
    with zipfile.ZipFile(io.BytesIO(content)) as z:
        return z.read(name + ".csv").decode("ascii")


def boundary(year, month):
    return int(datetime(year, month, 1, tzinfo=timezone.utc).timestamp()) * 1000


def build():
    OUT.mkdir(exist_ok=True)
    bars = io.StringIO()
    writer = csv.writer(bars, lineterminator="\n")
    writer.writerow(["timestamp", "open", "high", "low", "close", "volume"])
    expected = boundary(2024, 1)
    count = 0
    with ThreadPoolExecutor(max_workers=4) as pool:
        for text in pool.map(fetch, MONTHS):
            for row in csv.reader(io.StringIO(text)):
                # Binance switched the spot archives from ms to µs in January 2025.
                unit = 1000 if len(row[0]) == 16 else 1
                if int(row[0]) != expected * unit or int(row[6]) + 1 != (expected + HOUR) * unit:
                    raise ValueError(f"Gap, overlap, or malformed bar at {expected}")
                o, h, low, c, v = map(Decimal, row[1:6])
                if not (0 < low <= min(o, c) <= max(o, c) <= h and v >= 0):
                    raise ValueError(f"Invalid OHLCV at {expected}")
                expected += HOUR
                writer.writerow([expected, *row[1:6]])
                count += 1
    if expected != boundary(2026, 12):
        raise ValueError("Incomplete archive")
    payload = bars.getvalue().encode("ascii")
    digest = sha256(payload).hexdigest()
    pin = Path(__file__).with_name("bars.sha256")
    if digest != pin.read_text().split()[0]:
        raise ValueError(f"Data drift: normalized bars now hash to {digest}")
    (OUT / "bars.csv").write_bytes(payload)
    print(f"{count} hourly bars; SHA256 {digest}")


if __name__ == "__main__":
    build()
