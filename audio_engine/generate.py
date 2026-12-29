"""Deterministic exploratory stimuli, not an exact replication of Shepard Steps."""
import argparse, json, hashlib, wave
from pathlib import Path
import numpy as np
from scipy.signal import butter, sosfiltfilt

RATE = 48000
DURATION = 12
CADENCE = 100
INTERVAL = 60 / CADENCE
SPECTRA = ('neutral', 'bright', 'dark')
DIRECTIONS = ('flat', 'up', 'down')

def rms(x): return float(np.sqrt(np.mean(x*x)))
def step_noise(seed):
    rng = np.random.default_rng(seed)
    t = np.arange(int(.28*RATE))/RATE
    n = rng.normal(size=t.size)
    low = sosfiltfilt(butter(2, [45, 240], fs=RATE, btype='bandpass', output='sos'), n)
    mid = sosfiltfilt(butter(2, [280, 3500], fs=RATE, btype='bandpass', output='sos'), n)
    env = (1-np.exp(-t/.004))*np.exp(-t/.065)
    return (low*2.2+mid*.6)*env + .18*np.sin(2*np.pi*85*t)*env

def tilt(x, spectrum):
    if spectrum == 'neutral': return x.copy()
    low = sosfiltfilt(butter(2, 500, fs=RATE, btype='lowpass', output='sos'), x)
    high = x-low
    g = 10**(6/20)
    return low/g+high*g if spectrum=='bright' else low*g+high/g

def shepard_step(index, direction, size):
    # Cyclic chroma across steps; octave weights have a fixed spectral envelope.
    t = np.arange(size)/RATE
    sign = {'flat':0,'up':1,'down':-1}[direction]
    chroma = (sign * index / 12) % 1
    y = np.zeros(size)
    for k in range(-3, 5):
        f = 440 * 2**(k+chroma)
        if f >= RATE/2: continue
        weight = np.exp(-.5*(np.log2(f/440)/1.05)**2)
        y += weight*np.sin(2*np.pi*f*t)
    env = (1-np.exp(-t/.012))*np.exp(-t/.075)
    y *= env
    return y/max(rms(y),1e-12)

def render(spectrum, direction):
    result = np.zeros(RATE*DURATION)
    for i in range(round(DURATION/INTERVAL)):
        # Keep random seed and timing identical across experimental conditions.
        step = tilt(step_noise(2026+i), spectrum)
        # Equal-energy tonal layer in all conditions, including static-pitch control.
        step = step/max(rms(step),1e-12) + .18*shepard_step(i,direction,len(step))
        step *= np.minimum(1,np.arange(len(step))/240)*np.minimum(1,np.arange(len(step))[::-1]/480)
        start = round((i*INTERVAL+.12)*RATE)
        result[start:start+len(step)] += step
    return result * (.035/max(rms(result),1e-12))

def build(output):
    output = Path(output); output.mkdir(parents=True, exist_ok=True)
    stimuli = {f'{s}_{d}':render(s,d) for s in SPECTRA for d in DIRECTIONS}
    stimuli['silent'] = np.zeros(RATE*DURATION)
    # Shared peak cap preserves between-condition RMS equality; no individual normalization.
    scale = min(1,.8/max(np.max(np.abs(x)) for x in stimuli.values()))
    records=[]
    for name, x in stimuli.items():
        file = output/(name+'.wav'); x=x*scale
        with wave.open(str(file),'wb') as w:
            w.setnchannels(1); w.setsampwidth(2); w.setframerate(RATE)
            w.writeframes(np.rint(x*32767).astype('<i2').tobytes())
        records.append(dict(id=name, rms=rms(x), peak=float(np.max(np.abs(x))), sha256=hashlib.sha256(file.read_bytes()).hexdigest()))
    (output/'stimulus_manifest.json').write_text(json.dumps(dict(sample_rate=RATE,duration=DURATION,cadence=CADENCE,first_step_seconds=.12,synthetic=True,conditions=records),indent=2)+'\n')
    return records

if __name__=='__main__':
    p=argparse.ArgumentParser(); p.add_argument('--output',type=Path,default=Path(__file__).resolve().parents[1]/'unity/Assets/PhantomWalk/Resources/PhantomWalk'); a=p.parse_args()
    for row in build(a.output): print(f"{row['id']:16} RMS={row['rms']:.5f} peak={row['peak']:.3f}")
