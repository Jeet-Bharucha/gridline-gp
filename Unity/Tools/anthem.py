"""Render the original Gridline podium cue. Requires NumPy."""
from pathlib import Path
import wave
import numpy as np
rng=np.random.default_rng(197)
sr=32000
audio=np.zeros((sr*12,2))
def add(at,waveform,pan=0):
    i=int(at*sr)
    n=min(len(waveform),len(audio)-i)
    if n>0: audio[i:i+n]+=waveform[:n,None]*np.sqrt([1-pan,1+pan])
def tone(at,note,dur,gain,pan=0):
    t=np.arange(int(sr*dur))/sr
    f=440*2**((note-69)/12)
    phase=np.pi*2*f*t+.065*np.sin(31*t)
    env=np.minimum(t/.028,1)*np.minimum((dur-t)/.14,1)*np.exp(-.85*t)
    add(at,env*gain*(np.sin(phase)+.46*np.sin(2*phase)+.23*np.sin(3*phase)+.18*np.sin(4*phase)+.08*np.sin(6*phase)),pan)
def noise(n,width):
    x=rng.normal(size=n)
    return np.convolve(x,np.ones(width)/np.sqrt(width),'same')
for i,chord in enumerate([(50,57,62,66),(46,53,58,62),(43,50,59,62),(45,52,61,64),(50,57,62,66)]):
    beat=i*1.6+.12
    for j,n in enumerate(chord):tone(beat+j*.024,n,1.94 if i<4 else 3.2,.082,j*.36-.5)
    for j in range(4 if i<4 else 1):
        t=np.arange(int(.46*sr))/sr
        add(beat+j*.4,.37*np.exp(-10*t)*np.sin(2*np.pi*(55*t+2*(1-np.exp(-42*t)))))
        if j%2:add(beat+j*.4,noise(len(t),3)*np.exp(-19*t)*.16)
for k,n in enumerate([69,74,78,81,77,74,70,72,71,74,79,83,81,76,73,76,78]):
    tone(.12+k*.4,n,.47 if k<16 else 2.8,.128)
for side in [-1,1]:
    t=np.arange(len(audio))/sr
    env=np.clip(t*2,0,1)*(.37+.63*np.exp(-((t-3.4)/2.2)**2))*np.clip((12-t)/4,0,1)
    add(0,env*(noise(len(t),21)-noise(len(t),70)*.32)*.057,side*.95)
    for j in range(470):
        at=rng.uniform(.12,11)
        s=np.arange(2200)/sr
        add(at,noise(len(s),3)*np.exp(-s*86)*rng.uniform(.025,.15)*env[int(at*sr)],side*.8)
    for j in range(32):
        t=np.arange(sr)/sr
        f=rng.uniform(410,1080)
        add(rng.uniform(.3,8),np.sin(2*np.pi*f*(t+.04*np.sin(5*t)))*np.sin(t*np.pi)**3*.01,side*.8)
dry=audio.copy()
for j in range(1,9):
    k=int(.079*sr*j)
    audio[k:]+=dry[:-k,::-1]*.19*.77**j
audio[-sr:]*=np.linspace(1,0,sr)[:,None]
with wave.open(str(Path(__file__).resolve().parents[1]/'Assets/Resources/Podium.wav'),'wb') as out:
    out.setparams((2,2,sr,0,'NONE','NONE'))
    out.writeframes((np.tanh(audio*1.6)*30000).astype('<i2').tobytes())
