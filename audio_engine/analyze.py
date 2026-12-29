"""Exploratory paired contrasts; no fabricated data or confirmatory p-values."""
import argparse, csv, statistics
from collections import defaultdict
from pathlib import Path

def analyze(paths):
    sessions=defaultdict(dict)
    for p in paths:
        with open(p,newline='') as f:
            for row in csv.DictReader(f):
                if row['status']=='completed': sessions[row['session']][row['condition']]=row
    for key, pairs in [('heavy',[('dark_flat','bright_flat')]),('slope',[('neutral_up','neutral_down')]),('effort',[('dark_up','dark_flat'),('bright_up','bright_flat')]),('load',[('dark_up','neutral_flat')]),('shift',[('dark_up','neutral_flat')])]:
        values=[]
        for rows in sessions.values():
            if all(a in rows and b in rows for a,b in pairs):
                contrasts=[int(rows[a][key])-int(rows[b][key]) for a,b in pairs]
                values.append(contrasts[0]-contrasts[1] if len(contrasts)==2 else contrasts[0])
        print(f'{key}: n_sessions={len(values)}, mean paired contrast={statistics.mean(values):.3f}' if values else f'{key}: no complete paired observations')
    print('Exploratory only: sessions are not necessarily distinct participants. Inspect missingness, order and discomfort.')
if __name__=='__main__':
    p=argparse.ArgumentParser();p.add_argument('csv',nargs='+',type=Path);analyze(p.parse_args().csv)
