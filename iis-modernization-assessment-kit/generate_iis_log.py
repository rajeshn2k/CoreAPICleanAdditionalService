"""
Generate a realistic synthetic IIS W3C log file for 2026-11-24.
Fixed seed = 42 for reproducibility.
"""

import random
import math
import datetime

SEED = 42
rng = random.Random(SEED)

OUTPUT_PATH = (
    r"d:\RepoDownload\Git\CoreAPICleanAdditionalService"
    r"\iis-modernization-assessment-kit\mock-data\iis-w3c\u_ex261124.log"
)

HEADER = """\
#Software: Microsoft Internet Information Services 10.0
#Version: 1.0
#Date: 2026-11-24 00:00:00
#Fields: date time s-ip cs-method cs-uri-stem cs-uri-query s-port cs-username c-ip cs(User-Agent) cs(Referer) sc-status sc-substatus sc-win32-status time-taken sc-bytes cs-bytes"""

SERVER_IP = "10.10.2.15"
PORT = "443"
DATE_STR = "2026-11-24"

# ---------------------------------------------------------------------------
# Endpoints: (method, stem, query, weight)
# ---------------------------------------------------------------------------
ENDPOINTS = [
    ("GET",  "/api/products",   "-",                       20),
    ("GET",  "/api/orders",     "-",                       11),
    ("POST", "/api/orders",     "-",                       11),
    ("GET",  "/api/customers",  "-",                       18),
    ("GET",  "/reports/daily",  "range=day&region=north",  22),
    ("POST", "/Account/Login",  "-",                       18),
]
EP_WEIGHTS = [e[3] for e in ENDPOINTS]

# ---------------------------------------------------------------------------
# Client IPs: 60 distinct IPs from 192.0.2.1–192.0.2.254, Zipf-like weights
# ---------------------------------------------------------------------------
NUM_CLIENTS = 60
CLIENT_IPS = [f"192.0.2.{i}" for i in rng.sample(range(1, 255), NUM_CLIENTS)]
# Zipf-like weights: first few IPs are much more frequent
CLIENT_WEIGHTS = [1.0 / (i + 1) ** 0.8 for i in range(NUM_CLIENTS)]

# ---------------------------------------------------------------------------
# User-Agents
# ---------------------------------------------------------------------------
USER_AGENTS = [
    "Mozilla/5.0+(Windows+NT+10.0;+Win64;+x64)+AppleWebKit/537.36+(KHTML,+like+Gecko)+Chrome/120.0.0.0+Safari/537.36",
    "Mozilla/5.0+(Windows+NT+10.0;+Win64;+x64)+AppleWebKit/537.36+(KHTML,+like+Gecko)+Chrome/119.0.0.0+Safari/537.36+Edg/119.0.0.0",
    "Mozilla/5.0+(Windows+NT+10.0;+Win64;+x64;+rv:109.0)+Gecko/20100101+Firefox/121.0",
    "Mozilla/5.0+(compatible;+LoadTestAgent/2.1;+http://loadtest.internal)",
]
UA_WEIGHTS = [4, 3, 2, 1]

# ---------------------------------------------------------------------------
# Diurnal schedule: list of (start_hour_float, end_hour_float, rate_req_per_min)
# ---------------------------------------------------------------------------
SCHEDULE = [
    (8.0,   9.0,   14.0),   # ramp-up average ~14 req/min
    (9.0,  10.0,   20.0),   # steady
    (10.0, 10.3,    8.0),   # incident / stress window (10:00–10:18)
    (10.3, 10.5,   18.0),   # recovery ramp (10:18–10:30)
    (10.5, 12.5,   22.0),   # peak midday
    (12.5, 13.5,   14.0),   # lunch
    (13.5, 16.0,   20.0),   # afternoon
    (16.0, 17.0,   10.0),   # ramp down
]

def hours_to_seconds(h: float) -> float:
    return h * 3600.0

def is_stress(ts: float) -> bool:
    """ts is seconds since midnight."""
    return hours_to_seconds(10.0) <= ts < hours_to_seconds(10.0 + 18/60)

def is_recovery(ts: float) -> bool:
    return hours_to_seconds(10.0 + 18/60) <= ts < hours_to_seconds(10.5)

# ---------------------------------------------------------------------------
# Timestamp generation using Poisson inter-arrivals
# ---------------------------------------------------------------------------
def generate_timestamps() -> list:
    timestamps = []
    for (start_h, end_h, rate) in SCHEDULE:
        t = hours_to_seconds(start_h)
        end_t = hours_to_seconds(end_h)
        lam = rate / 60.0  # rate per second
        while t < end_t:
            inter = rng.expovariate(lam)
            t += inter
            if t < end_t:
                timestamps.append(t)
    return timestamps

# ---------------------------------------------------------------------------
# Status-code selection
# ---------------------------------------------------------------------------
def pick_status(method: str, stem: str, stress: bool) -> tuple:
    """Returns (status, substatus, win32status)."""
    key = f"{method} {stem}"

    if stress:
        table = {
            "POST /api/orders":   [(503,0,0,40),(502,0,0,20),(200,0,0,40)],
            "GET /api/orders":    [(502,0,0,30),(503,0,0,20),(200,0,0,50)],
            "GET /reports/daily": [(503,0,0,20),(200,0,0,80)],
            "POST /Account/Login":[(503,0,0,15),(200,0,0,85)],
            "GET /api/customers": [(200,0,0,90),(502,0,0,10)],
            "GET /api/products":  [(200,0,0,95),(404,0,0,5)],
        }
    else:
        table = {
            "GET /api/products":  [(200,0,0,97),(404,0,0,2),(304,0,0,1)],
            "GET /api/orders":    [(200,0,0,96),(404,0,0,3),(401,2,5,1)],
            "POST /api/orders":   [(200,0,0,97),(400,0,0,2),(500,100,0,1)],
            "GET /api/customers": [(200,0,0,96),(404,0,0,3),(401,2,5,1)],
            "GET /reports/daily": [(200,0,0,95),(403,0,0,3),(404,0,0,2)],
            "POST /Account/Login":[(200,0,0,90),(401,2,5,8),(429,0,0,2)],
        }

    choices = table.get(key, [(200,0,0,100)])
    items  = [(c[0],c[1],c[2]) for c in choices]
    wts    = [c[3] for c in choices]
    return rng.choices(items, weights=wts, k=1)[0]

# ---------------------------------------------------------------------------
# Lognormal helper: draw from lognormal with given mean (ms) and sigma,
# clamped to [lo, hi].
# ---------------------------------------------------------------------------
def lognormal_ms(mean_ms: float, sigma: float, lo: float, hi: float) -> int:
    mu = math.log(mean_ms) - 0.5 * sigma ** 2
    val = rng.lognormvariate(mu, sigma)
    return int(max(lo, min(hi, val)))

# ---------------------------------------------------------------------------
# time-taken selection
# ---------------------------------------------------------------------------
def pick_time_taken(method: str, stem: str, status: int,
                    stress: bool, recovery: bool) -> int:
    key = f"{method} {stem}"

    if status in (304,):
        return rng.randint(2, 15)
    if status in (401, 403, 404):
        return rng.randint(5, 80)

    if stress and key != "GET /api/products":
        if status in (502, 503):
            return rng.randint(100, 500)
        else:  # 200 during stress
            return rng.randint(2000, 8000)

    # Normal latency table
    normal = {
        "GET /api/products":   (120, 0.5, 20,  800),
        "GET /api/orders":     (150, 0.5, 30,  900),
        "POST /api/orders":    (180, 0.5, 50, 1200),
        "GET /api/customers":  (140, 0.5, 25,  800),
        "GET /reports/daily":  (280, 0.6, 80, 2000),
        "POST /Account/Login": (130, 0.5, 20,  900),
    }
    params = normal.get(key, (150, 0.5, 20, 1000))
    val = lognormal_ms(*params)

    if recovery:
        # Warm-up factor: 1.3x for entire recovery window (simple approach)
        val = int(val * 1.3)

    return val

# ---------------------------------------------------------------------------
# sc-bytes and cs-bytes
# ---------------------------------------------------------------------------
def pick_sc_bytes(method: str, stem: str, status: int) -> int:
    if status >= 400:
        return rng.randint(200, 800)
    table = {
        "GET /api/products":   (500,  8000),
        "GET /api/orders":     (1000,12000),
        "POST /api/orders":    (200,  2000),
        "GET /api/customers":  (800, 10000),
        "GET /reports/daily":  (5000,50000),
        "POST /Account/Login": (100,   500),
    }
    lo, hi = table.get(f"{method} {stem}", (200, 2000))
    return rng.randint(lo, hi)

def pick_cs_bytes(method: str, stem: str) -> int:
    if method == "GET":
        return rng.randint(100, 500)
    if stem == "/api/orders":
        return rng.randint(500, 2000)
    if stem == "/Account/Login":
        return rng.randint(200, 600)
    return rng.randint(100, 500)

# ---------------------------------------------------------------------------
# cs-username
# ---------------------------------------------------------------------------
def pick_username(method: str, stem: str, status: int) -> str:
    if method == "POST" and stem == "/Account/Login" and status == 200:
        return "CORP\\svc-orders" if rng.random() < 0.10 else "-"
    return "-"

# ---------------------------------------------------------------------------
# Main generation
# ---------------------------------------------------------------------------
def seconds_to_hms(s: float) -> str:
    total = int(s)
    hh = total // 3600
    mm = (total % 3600) // 60
    ss = total % 60
    return f"{hh:02d}:{mm:02d}:{ss:02d}"

def generate():
    timestamps = generate_timestamps()
    print(f"Generated {len(timestamps)} timestamps.")

    lines = [HEADER]

    for ts in timestamps:
        stress   = is_stress(ts)
        recovery = is_recovery(ts)

        # Pick endpoint
        ep = rng.choices(ENDPOINTS, weights=EP_WEIGHTS, k=1)[0]
        method, stem, query, _ = ep

        status, substatus, win32 = pick_status(method, stem, stress)
        time_taken = pick_time_taken(method, stem, status, stress, recovery)
        sc_bytes   = pick_sc_bytes(method, stem, status)
        cs_bytes   = pick_cs_bytes(method, stem)
        username   = pick_username(method, stem, status)
        client_ip  = rng.choices(CLIENT_IPS, weights=CLIENT_WEIGHTS, k=1)[0]
        ua         = rng.choices(USER_AGENTS, weights=UA_WEIGHTS, k=1)[0]
        time_str   = seconds_to_hms(ts)

        line = (
            f"{DATE_STR} {time_str} {SERVER_IP} {method} {stem} {query} "
            f"{PORT} {username} {client_ip} {ua} - "
            f"{status} {substatus} {win32} {time_taken} {sc_bytes} {cs_bytes}"
        )
        lines.append(line)

    return lines

# ---------------------------------------------------------------------------
# Write output
# ---------------------------------------------------------------------------
lines = generate()
with open(OUTPUT_PATH, "w", encoding="utf-8") as fh:
    fh.write("\n".join(lines) + "\n")

total_lines = len(lines)
data_lines  = total_lines - 4  # subtract 4 header lines

print(f"\nFile written: {OUTPUT_PATH}")
print(f"Total lines  : {total_lines}")
print(f"Header lines : 4")
print(f"Data lines   : {data_lines}")
print("\nFirst 10 data lines:")
for line in lines[4:14]:
    print(line)
