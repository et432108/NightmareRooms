#!/usr/bin/env python3
"""Render original deterministic music and effects locally. Requires NumPy only.
Assets are committed: this is an optional authoring tool, not a build dependency.
"""
from pathlib import Path
import wave
import numpy as np

ROOT=Path(__file__).resolve().parent.parent
OUT=ROOT/'game/Assets/Audio'
RATE=32000
rng=np.random.default_rng(1979)
TAU=2*np.pi

def tone(t, hz): return np.sin(TAU*hz*t)
def noise(n, cutoff=1800):
    # Band-limited noise, with no DC, synthesized in the frequency domain.
    f=np.fft.rfftfreq(n,1/RATE)
    spectrum=np.fft.rfft(rng.normal(size=n)) / (1+(f/cutoff)**4)
    spectrum[0]=0
    x=np.fft.irfft(spectrum,n=n)
    return x / max(1e-9,np.std(x))
def timeline(seconds): return np.arange(round(seconds*RATE))/RATE
def write(name,x,loop=False,peak=.65):
    if not loop:
        ramp=min(int(.006*RATE),len(x)//3)
        x[:ramp]*=np.linspace(0,1,ramp)
        tail=min(int(.045*RATE),len(x)//3)
        x[-tail:]*=np.linspace(1,0,tail)
    x=x*(peak/max(1e-9,np.max(np.abs(x))))
    assert np.isfinite(x).all()
    if loop: assert np.max(np.abs(x[0]-x[-1]))<.04, name+' loop discontinuity'
    pcm=np.round(x*32767).astype('<i2')
    with wave.open(str(OUT/(name+'.wav')),'wb') as w:
        w.setnchannels(1 if x.ndim==1 else x.shape[1]);w.setsampwidth(2);w.setframerate(RATE);w.writeframes(pcm.tobytes())
    print(f'{name}: {len(x)/RATE:.2f}s, peak {20*np.log10(peak):.1f}dBFS, RMS {20*np.log10(np.sqrt(np.mean(x*x))):.1f}dBFS')

OUT.mkdir(parents=True,exist_ok=True)
# 48-second original cue: bowed dissonant chord swells and sparse glass/piano notes.
# Periodic oscillators, periodic envelopes and wrapped note tails make a continuous loop.
D=48;t=timeline(D);score=np.zeros((len(t),2))
for i,hz in enumerate((55,110,130.81,155.56,207.65,220.7)):
    hz=round(hz*D)/D
    phase=TAU*hz*t+.15*np.sin(TAU*t/D*(i+1))
    env=.26+.74*(.5+.5*np.cos(TAU*t/D+i*.9))**2
    bowed=(np.sin(phase)+.24*np.sin(phase*2)+.1*np.sin(phase*3))*env*.12
    pan=.2+.6*(i%3)/2
    score[:,0]+=bowed*np.sqrt(1-pan);score[:,1]+=bowed*np.sqrt(pan)
notes=[(1,523.25),(5.5,493.88),(11,622.25),(17.5,392),(24,523.25),(29,554.37),(35.5,415.3),(42,493.88)]
for i,(onset,hz) in enumerate(notes):
    age=(t-onset)%D
    env=(1-np.exp(-age*35))*np.exp(-age/.95)
    note=(tone(age,hz)+.35*tone(age,hz*2.006)+.15*tone(age,hz*3.97))*env*.32
    for echo,level in ((0,1),(.37,.32),(.91,.18),(1.67,.09)):
        a=np.roll(note,round(echo*RATE))*level
        pan=.25 if i%2==0 else .75
        score[:,0]+=a*np.sqrt(1-pan);score[:,1]+=a*np.sqrt(pan)
write('the-house-remembers',score,loop=True,peak=.58)

# Room tone is independent of the musical score, and remains spatially neutral.
t=timeline(12);air=noise(len(t),450)*.13+tone(t,83)*.1+tone(t,166)*.035
write('room-tone',air,loop=True,peak=.35)
for i in range(3):
    t=timeline(.30+i*.025)
    x=(tone(t,115+i*21)*.7+noise(len(t),2300)*.4)*np.exp(-t*24)
    x+=noise(len(t),800)*.13*np.exp(-((t-.07)/.026)**2)
    write(f'footstep-{i+1}',x)
t=timeline(1.25)
creak=(tone(t,145+18*np.sin(t*9))*.17+tone(t,287+10*np.sin(t*7))*.08+noise(len(t),2000)*.1)*np.sin(np.pi*t/1.25)**.7
write('door-open',creak)
t=timeline(.6)
write('door-close',(tone(t,85)*.8+noise(len(t),1500)*.4)*np.exp(-t*18)+noise(len(t),3500)*.25*np.exp(-((t-.13)/.018)**2))
t=timeline(.13)
write('flashlight-click',(noise(len(t),5000)+tone(t,1800)*.3)*(np.exp(-t*180)+.5*np.exp(-((t-.048)/.007)**2)),peak=.48)
t=timeline(.8)
write('crawler-scrape',noise(len(t),2800)*(.3+.7*np.sin(t*37)**2)*np.sin(np.pi*t/.8)**2+tone(t,71)*.25*np.exp(-t*7))
t=timeline(1.6)
write('crawler-breath',noise(len(t),1250)*np.sin(np.pi*t/1.6)**1.5*(.65+.35*np.sin(t*81))+.18*tone(t,97)*np.sin(np.pi*t/1.6)**2)
t=timeline(2.4)
write('encounter',(tone(t,137)+tone(t,143)+.4*tone(t,291))*.22*np.exp(-t*1.5)+noise(len(t),1900)*.2*np.exp(-t*2))
t=timeline(1.2);knock=np.zeros(len(t))
for start,level in ((0,1),(.31,.7),(.79,.4)):
    age=np.maximum(0,t-start)
    knock+=(tone(age,96)*.7+noise(len(t),650)*.3)*np.exp(-age*30)*(t>=start)*level
write('house-knock',knock,peak=.55)
