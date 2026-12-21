"""Generate the project's original synthesized audio assets. No external samples."""
from pathlib import Path
import math, wave, struct, random
RATE=22050
OUT=Path(__file__).resolve().parents[1]/'Assets'/'Resources'/'Audio'
OUT.mkdir(parents=True,exist_ok=True)
def write(name, samples):
    peak=max(1.0,max(abs(x) for x in samples))
    data=bytearray()
    for x in samples:data.extend(struct.pack('<h',int(max(-1,min(1,x/peak))*30000)))
    with wave.open(str(OUT/(name+'.wav')),'wb') as f:
        f.setnchannels(1);f.setsampwidth(2);f.setframerate(RATE);f.writeframes(data)
def freq(m):return 440*2**((m-69)/12)
length=24
theme=[0.0]*(RATE*length)
def note(midi,start,duration,volume,kind=0):
    f=freq(midi);begin=int(start*RATE);count=int(duration*RATE)
    for j in range(count):
        t=j/RATE
        if kind==0:
            env=min(1,t/.018)*math.exp(-3.3*t)*min(1,(duration-t)/.09)
            signal=math.sin(2*math.pi*f*t)+.22*math.sin(4*math.pi*f*t)+.09*math.sin(6*math.pi*f*t)
        else:
            env=min(1,t/.35)*min(1,(duration-t)/.5)
            signal=.65*math.sin(2*math.pi*f*t)+.15*math.sin(2*math.pi*(f*1.003)*t)+.14*math.sin(4*math.pi*f*t)
        theme[(begin+j)%len(theme)]+=volume*env*signal
# Original 8-bar modal motif, not adapted from any existing work.
chords=[(50,57,62),(48,55,60),(46,53,58),(48,57,62),(50,57,65),(53,60,65),(48,55,62),(45,52,57)]
motifs=[(62,65,69,67,65),(60,64,67,69,67),(58,62,65,62,60),(57,60,62,64,62),(65,69,72,69,65),(65,67,69,72,69),(62,67,64,60,62),(57,60,64,60,57)]
for bar,chord in enumerate(chords):
    start=bar*3
    for m in chord:note(m,start,3.0,.055,1)
    for i,m in enumerate(motifs[bar]):note(m,start+i*.53,.82,.115,0)
    note(chord[0]-12,start,2.2,.045,1)
write('frontier_theme',theme)
def sfx(name,duration,tones,fall=5,noise=0.0):
    r=random.Random(47);samples=[]
    for i in range(int(RATE*duration)):
        t=i/RATE;env=min(1,t/.008)*math.exp(-fall*t)*max(0,1-t/duration)
        v=sum(a*math.sin(2*math.pi*(f*t+slide*t*t/2)) for f,a,slide in tones)
        samples.append(env*(v+noise*(r.random()*2-1)))
    write(name,samples)
sfx('tap',.12,[(670,.25,-480),(1030,.13,-900)],20)
sfx('confirm',.48,[(392,.22,150),(587,.18,130),(784,.12,95)],4)
sfx('march',.62,[(196,.25,70),(293,.16,45),(392,.14,55)],3,.015)
sfx('battle_round',.25,[(125,.16,-80),(230,.10,-130)],15,.10)
