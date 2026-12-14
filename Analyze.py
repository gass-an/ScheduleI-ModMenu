"""Offline diagnostic summary. Does not connect to or change the game."""
import csv
import sys
from collections import Counter
from statistics import median

MASK = 0xffffffff

def step(s):
    x, y, z, w = s
    t = (x ^ (x << 11)) & MASK
    return y, z, w, (w ^ (w >> 19) ^ t ^ (t >> 8)) & MASK

def distance(a, b, limit=100_000):
    if a is None or b is None:
        return None
    for i in range(limit + 1):
        if a == b:
            return i
        a = step(a)
    return None

def state(row):
    try:
        return tuple(int(row[f'rng_s{i}'], 16) for i in range(4))
    except (ValueError, KeyError):
        return None

def summary(path):
    with open(path, encoding='utf-8-sig', newline='') as f:
        rows = list(csv.DictReader(f))
    warnings = [r for r in rows if r['phase'] == 'warning']
    rows = sorted((r for r in rows if r['phase'] in ('enter', 'exit')), key=lambda r: int(r['seq']))
    print(f'Events: {len(rows)}; diagnostic warnings: {len(warnings)}')
    print('Calls observed:')
    for method, count in Counter(r['method'] for r in rows if r['phase'] == 'enter').items():
        print(f'  {method}: {count}')
    enters = {r['call_id']: r for r in rows if r['phase'] == 'enter'}
    pairs = [(enters[r['call_id']], r) for r in rows if r['phase'] == 'exit' and r['call_id'] in enters]
    print(f'Paired calls: {len(pairs)}/{len(enters)}')
    print('\nDurations and RNG advances within observed method calls (including nested calls):')
    for method in dict.fromkeys(a['method'] for a, b in pairs):
        selected = [(a,b) for a,b in pairs if a['method'] == method]
        times = [int(b['time_us']) - int(a['time_us']) for a,b in selected]
        moves = [distance(state(a), state(b)) for a,b in selected]
        valid = [n for n in moves if n is not None]
        print(f'  {method}: n={len(selected)}, median={median(times)/1000:.3f} ms, '
              f'same_frame={sum(a["frame"] == b["frame"] and int(a["frame"]) >= 0 for a,b in selected)}, '
              f'RNG median={median(valid) if valid else "unknown"}, unresolved={len(moves)-len(valid)}')
    print('\nChronology of each local interaction:')
    starts = [i for i,r in enumerate(rows) if r['method']=='HandleInteracted' and r['phase']=='enter']
    for k, i in enumerate(starts):
        base = rows[i]
        end = starts[k+1] if k+1 < len(starts) else len(rows)
        print(f'  Interaction {k+1}, frame {base["frame"]}, t={int(base["time_us"])/1e6:.6f}s')
        for r in rows[i:end]:
            if r['method'] in ('GetRandomSymbol','EvaluateOutcome','GetWinAmount','DisplayOutcome','RpcLogic___SendStartSpin_2681120339','RpcLogic___StartSpin_2659526290'):
                print(f'    +{(int(r["time_us"])-int(base["time_us"]))/1000:10.3f} ms frame={r["frame"]} {r["method"]} {r["phase"]} {r["detail"]}')
    print('\nNote: grouping by local interaction is approximate if other players spin concurrently.')
    print('Unresolved states may reflect resets, concurrent changes, or missing snapshots. Missing hooks may be inlined.')

if __name__ == '__main__':
    if len(sys.argv) != 2:
        raise SystemExit('Usage: python Analyze.py casino-YYYYMMDD-HHMMSS-fff.csv')
    summary(sys.argv[1])
