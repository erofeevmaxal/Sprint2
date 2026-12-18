"""Render the two original arena loops and process local SAPI takes."""
from pathlib import Path
import numpy as np
from scipy.io import wavfile
from scipy.signal import butter, sosfilt, resample_poly

source = Path(__file__).parent / "Artifacts"
clips = Path("CodeWars2/Assets/Game/Presentation/Audio/Clips")
sr = 32000
rng = np.random.default_rng(411)
tau = 2*np.pi

def time(seconds):
    return np.arange(round(seconds*sr))/sr

def band(a, lo, hi):
    return sosfilt(butter(2, (lo, hi), 'bandpass', fs=sr, output='sos'), a)

def write(name, a):
    a = a / np.max(np.abs(a))
    wavfile.write(clips / (name+'.wav'), sr, (a*31000).astype('<i2'))

for word in ("Coding time", "Three", "Two", "One", "Fight"):
    rate, x = wavfile.read(source / (word+'.wav'))
    x = x.astype(float)/32768
    cuts = np.flatnonzero(abs(x)>.008)
    x = x[max(0,cuts[0]-400):cuts[-1]+500]
    def layer(percent):
        return resample_poly(x, sr, round(rate*percent))
    low = layer(.63)
    y = np.pad(low, (0,int(sr*.6)))
    for speed, gain, delay in [(.69,.46,.015),(.79,.24,.028),(.55,.35,.038)]:
        l = layer(speed)
        n = round(sr*delay)
        y[n:n+len(l)] += l*gain
    y = np.tanh(band(y, 65, 7100)*6)
    y += .65*band(y,90,350)
    y += .38*band(y,1700,6000)
    for lag in (.078,.128,.203,.342):
        n = round(sr*lag)
        y[n:] += .16*y[:-n]
    write(word.replace(" ",""),y)

t=time(.32)
impact = np.sin(tau*(52*t-4*np.exp(-75*t)))*np.exp(-22*t)
impact += band(rng.normal(size=len(t)),800,11000)*np.exp(-45*t)
write("LetterImpact",np.tanh(2.6*impact))

def track(battle):
    beat=60/(150 if battle else 128)
    audio=np.zeros(round(sr*128*beat))
    def add(at, note, gain):
        k=round(sr*beat*at)%len(audio)
        stop=min(len(audio)-k,len(note))
        audio[k:k+stop]+=gain*note[:stop]
        audio[:len(note)-stop]+=gain*note[stop:]
    def synth(at, midi, duration, gain, voice):
        t=time(duration*beat)
        p=tau*t*440*2**((midi-69)/12)
        env=np.minimum(1,t*150)*np.minimum(1,(duration*beat-t)*35)
        if voice=='bell':
            wave=np.sin(p+2.6*np.sin(2*p)*np.exp(-14*t))+.22*np.sin(3.007*p)
            env*=np.exp(-6*t)
        elif voice=='pad':
            wave=(np.sin(p*.996)+np.sin(p*1.004)+np.sin(2*p)*.3)*.5
            env*=np.minimum(1,t*4)*np.minimum(1,(duration*beat-t)*5)
        elif voice=='lead':
            wave=np.tanh(1.7*np.sin(p+.32*np.sin(p*2))+.42*np.sin(2.01*p))
            env*=np.exp(-3*t)
        else:
            wave=np.sin(p)+.36*np.sin(2*p)
            if battle: wave=np.tanh(2*wave+.67*np.sin(3*p)+.24*np.sin(5.01*p))
        add(at, wave*env,gain)
        if voice in ('bell','lead'):
            add(at+.75,wave*env,gain*.24)
            add(at+1.5,wave*env,gain*.11)

    t=time(.4)
    kick=np.tanh(1.7*np.sin(tau*(50*t-2.6*np.exp(-41*t))))*np.exp(-13*t)
    snare=(.66*band(rng.normal(size=len(t)),1500,10000)+np.sin(1180*t)*np.exp(-15*t))*np.exp(-14*t)
    hat=band(rng.normal(size=len(t)),6500,14000)*np.exp(-48*t)
    for bar in range(32):
        at=bar*4
        root=[38,34,41,36,38,34,31,33][bar%8]
        third=3 if bar%8 in (0,4,6) else 4
        chord=[0,third,7,10 if third==3 else 11,12,14,19]
        for n in chord[:4]: synth(at,root+n+12,4.2,.087,'pad')
        section=bar//8
        for i in range(16):
            q=at+i/4
            if i in ([0,3,6,10,12,14] if battle else [0,6,11]):
                add(q,kick,.65 if battle else .41)
            if i in ([4,12] if battle else [8]): add(q,snare,.42 if battle else .28)
            if i%2==0 or battle and (section==2 or i>12):
                add(q,hat,.117 if i%4==2 else .045)
            if battle and i in (0,2,3,5,6,8,10,11,13,14,15):
                synth(q,root+(12 if i in (3,11,15) else 0),.21,.31,'bass')
            if not battle and i in (0,6,10):
                synth(q,root+(7 if i==10 else 0),1.2,.32,'bass')
            if i%2==0:
                pattern=[0,2,4,1,3,2,5,4] if bar%2==0 else [1,2,5,4,6,4,3,2]
                synth(q,root+24+chord[pattern[i//2]],.68,.112 if battle else .16,'bell')
        if section in (1,3) or battle and section==0:
            for j,off in enumerate([0,1.5,2.25,3]):
                n=([4,3,2,1],[2,4,5,6],[5,4,2,3],[2,1,0,2])[bar%4][j]
                synth(at+off,root+24+chord[n],1.2 if j==0 else .6,.16,'lead' if battle else 'bell')
        if bar%8==7:
            for k in range(4): add(at+3+k*.25,snare,.06+.06*k)
    write('BattleLoop' if battle else 'CodingLoop',np.tanh(audio*1.2))

track(False)
track(True)
