import unittest, tempfile, wave, json
from pathlib import Path
import numpy as np
from audio_engine.generate import build, render, RATE, DURATION, SPECTRA, DIRECTIONS

class AudioTests(unittest.TestCase):
    def test_all_stimuli(self):
        with tempfile.TemporaryDirectory() as p:
            rows=build(p); self.assertEqual(len(rows),10)
            audible=[r for r in rows if r['id']!='silent']
            self.assertLess(max(r['rms'] for r in audible)-min(r['rms'] for r in audible),1e-8)
            for r in rows:
                with wave.open(str(Path(p)/(r['id']+'.wav'))) as w:
                    self.assertEqual((w.getframerate(),w.getnchannels(),w.getsampwidth(),w.getnframes()),(RATE,1,2,RATE*DURATION))
                    a=np.frombuffer(w.readframes(w.getnframes()),dtype='<i2')
                    self.assertLessEqual(np.abs(a.astype(int)).max(),26215)
                    if r['id']=='silent': self.assertFalse(a.any())
            self.assertEqual(len({r['sha256'] for r in rows}),10)
    def test_spectral_direction(self):
        def centroid(x):
            a=np.abs(np.fft.rfft(x))**2; f=np.fft.rfftfreq(len(x),1/RATE); return (a*f).sum()/a.sum()
        self.assertGreater(centroid(render('bright','flat')),centroid(render('dark','flat')))
    def test_deterministic(self):
        np.testing.assert_array_equal(render('neutral','up'),render('neutral','up'))
if __name__=='__main__': unittest.main()
