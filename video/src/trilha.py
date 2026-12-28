"""Trilha original, sintetizada (sem amostras de terceiros). 120 bpm, mi maior.
uso: npm run music (ou python src/trilha.py saida.wav)
Os tempos dos efeitos são os da cena (src/cena.js)."""
import numpy as np, sys
from scipy.signal import lfilter, butter, sosfilt, fftconvolve
from scipy.io import wavfile
SR=48000; DUR=160.0; N=int(SR*DUR); rng=np.random.default_rng(7)
hz=lambda m:440*2**((m-69)/12)
def filt(x,f,k='low',o=2): return sosfilt(butter(o,f,k,fs=SR,output='sos'),x)
bus={k:np.zeros((N,2)) for k in('viol','pad','baixo','bat','sfx')}
def put(b,t,x,g=1,pan=0):
    i=int(t*SR)
    if i>=N: return
    x=x[:N-i]; bus[b][i:i+len(x),0]+=x*g*np.cos((pan+1)*np.pi/4)*1.414; bus[b][i:i+len(x),1]+=x*g*np.sin((pan+1)*np.pi/4)*1.414
def tec(m,d=1.6,v=1.):  # teclado macio: seno com brilho que some rápido
    t=np.arange(int(d*SR))/SR; f=hz(m); y=np.sin(2*np.pi*f*t+1.6*np.exp(-t*7)*np.sin(2*np.pi*f*t))+.22*np.sin(4*np.pi*f*t)*np.exp(-t*6)+.1*np.sin(2*np.pi*f*7*t)*np.exp(-t*30)
    return v*y*np.exp(-t*2.6)*np.minimum(1,t/.004)*np.minimum(1,(d-t)/.05)
def pad(ns,d):
    t=np.arange(int(d*SR))/SR; o=[]
    for ch in(0,1):
        y=sum(((t*hz(m)*2**((c+ch*2)/1200)+rng.random())%1*2-1) for m in ns for c in(-7,0,6)); o.append(filt(filt(y/len(ns)/3,900),180,'high'))
    return np.stack(o,1)*(np.minimum(1,t/.6)*np.minimum(1,(d-t)/.6))[:,None]
def baixo(m,d,v=1): t=np.arange(int(d*SR))/SR; f=hz(m); y=np.sin(2*np.pi*f*t)+.35*np.sin(4*np.pi*f*t)+.12*np.sin(6*np.pi*f*t); return np.tanh(y*1.2)*np.minimum(1,t/.006)*np.exp(-t*2)*np.minimum(1,(d-t)/.03)*v
def bumbo(v=1): t=np.arange(int(.3*SR))/SR; return v*(np.sin(2*np.pi*(46*t+72*(1-np.exp(-t*34))/34))*np.exp(-t*12)+.12*np.exp(-t*400))
def palma(v=1): t=np.arange(int(.22*SR))/SR; x=filt(rng.normal(size=len(t)),[1100,4000],'band'); return v*x*(np.exp(-t*30)*.8+sum(np.exp(-np.abs(t-q)*420) for q in(0,.011,.022)))*.5
def ganza(v=1): t=np.arange(int(.06*SR))/SR; return v*filt(rng.normal(size=len(t)),7500,'high')*np.sin(np.pi*t/.06)**2*.3
def sino(m,d=1.2,v=1): t=np.arange(int(d*SR))/SR; f=hz(m); return v*(np.sin(2*np.pi*f*t)*np.exp(-t*5)+.35*np.sin(2*np.pi*f*2.01*t)*np.exp(-t*8)+.12*np.sin(2*np.pi*f*3.9*t)*np.exp(-t*16))*np.minimum(1,t/.003)
def pop(f0=420,v=1): t=np.arange(int(.12*SR))/SR; return v*np.sin(2*np.pi*(f0*t+f0*3.6*t*t))*np.exp(-t*34)*np.minimum(1,t/.002)
def clique(v=1): t=np.arange(int(.05*SR))/SR; return v*(filt(rng.normal(size=len(t)),[1500,5000],'band')*np.exp(-t*220)+.5*np.sin(2*np.pi*210*t)*np.exp(-t*90))
def encaixe(v=1): t=np.arange(int(.14*SR))/SR; return v*(np.sin(2*np.pi*130*t)*np.exp(-t*45)+filt(rng.normal(size=len(t)),[900,3500],'band')*(np.exp(-t*150)+.7*np.exp(-np.abs(t-.045)*260)))
def sopro(d=.9,v=1):
    n=int(d*SR); t=np.linspace(0,1,n); x=rng.normal(size=n); return v*(filt(x,500)*(1-t)+filt(x,[500,2200],'band')*np.sin(np.pi*t)+filt(x,[2200,7000],'band')*t*.5)*np.sin(np.pi*t**.8)**2*.5
AC={'E':(40,[52,59,63,66,68,71]),'C#m':(37,[49,56,59,64,68,71]),'A':(33,[45,52,59,61,64,68]),'B':(35,[47,54,59,63,66,70]),'F#m':(30,[42,49,56,61,64,69]),'G#m':(32,[44,51,59,63,66,68])}
PROG=('A B C#m '+'E C#m A B '*3+'E G#m A B C#m A F#m B '*2+'E B C#m A '*4+'F#m A E B '*3+'C#m A E B '*2+'E G#m A B C#m A F#m B '*2).split()[:76]+['A','E','E','E']
def I(t): return 0 if t<6 else .55 if t<18 else .8 if t<33.5 else .35 if t<38 else .85 if t<54 else .6 if t<64 else 1 if t<80 else .8 if t<95 else .95 if t<121 else .8 if t<131 else 1 if t<142 else .7 if t<152.4 else 0
DED=[[0,3,2,4,3,5,4,2],[0,4,3,5,2,4,3,4],[0,2,4,3,5,4,2,3]]
for b,c in enumerate(PROG):
    t0=b*2.; r,v=AC[c]; i0=int(t0*SR)
    if t0>=153: continue
    x=pad([v[1],v[2],v[4],v[5]],2.6); bus['pad'][i0:i0+len(x)]+=x[:N-i0]*(.5 if t0<6 else .36)
    f=I(t0+.01)
    for i in range(8):
        t=t0+i*.25
        if t<6:
            if i in(0,3,6): put('viol',t,tec(v[[2,4,5][[0,3,6].index(i)]]+12,1.8,.6),.24,-.15)
        elif f>.4 or i%2==0: d=DED[b%3][i]; put('viol',t+rng.uniform(0,.005),tec(v[d]+12*(d<2),1.3,(1 if i%4==0 else .7)*rng.uniform(.9,1.05)),.2,-.3+.12*d)
    if t0>=18 and b%4 in(2,3) and f>.5:
        for dt,m in((0,v[5]+12),(.75,v[4]+12),(1.5,v[5]+12-(b%4==3)*3)): put('viol',t0+dt,tec(m,1.6,.8),.17,.35)
    if f>=.5:
        for dt,g in((0,1),(.75,.65),(1.0,.8),(1.75,.5)): put('baixo',t0+dt,baixo(r if r>=33 else r+12,.42 if dt else .65,g),.36)
        for i in range(4): put('bat',t0+i*.5,bumbo(1 if i%2==0 else .75),.5*f)
        for i in(1,3): put('bat',t0+i*.5,palma(1),.3*f,.1)
        for i in range(8): put('bat',t0+i*.25+(.014 if i%2 else 0),ganza(1 if i%2 else .55),.28*f,.3)
    elif t0>=6: put('baixo',t0,baixo(r if r>=33 else r+12,1.7,.7),.34); [put('bat',t0+i*.5,ganza(.7),.22,.3) for i in range(4)]
for t0 in(6,64,96,122): put('sfx',t0-.9,sopro(1.0),.2)
for i,m in enumerate([40,52,59,64,68,71,76]): put('viol',153.6+i*.05,tec(m,5,.9),.3,-.3+.1*i)
put('baixo',153.6,baixo(40,3,1),.45); x=pad([59,64,68,71,78],6.2); i0=int(153.5*SR); bus['pad'][i0:i0+len(x)]+=x[:N-i0]*.5; put('bat',153.6,bumbo(1),.6)
# efeitos
S=lambda t,x,g=1,p=0: put('sfx',t,x,g,p)
def aviso(t,ms=(76,83),g=.17):
    for i,m in enumerate(ms): S(t+.12*i,sino(m,1.3),g,.15)
for t in(.15,5.35,17.65,20.35,25.1,26.0,53.7,63.6,86.8,94.5,98.55,102.4,109.1,112.5,120.9,125.1,131.0,137.7,142.2,145.8,152.35): S(t,sopro(.8),.15)
S(2.1,pop(300),.25); aviso(2.75); S(8.95,encaixe(),.6,.3); S(9.1,sino(80),.08,.3); S(12.2,encaixe(.8),.45,.3); S(13.95,encaixe(),.6); S(14.1,sino(76),.09); aviso(15.2,(71,76,80),.12)
S(19.92,clique(),.5); S(20.2,clique(),.5)
for t in(23,25,29.1,33.1,41,47,53.2,89.4,91.6,94.2,100,101.2,102.4): S(t,clique(),.5)
for t in(30.7,31.4): S(t,sino(80 if t<31 else 83),.13)
for i in range(9): S(33.9+i*.4,pop(480+i*22,.6),.09,-.2+.05*i)
aviso(37.55,(76,80),.12)
for i in range(7): S(41.7+i*.42,pop(420+i*30,.7),.1,-.3)
aviso(44.6,(76,80,83),.13)
for i in range(5): S(47.6+i*.4,pop(520+i*34,.7),.1,.3)
aviso(49.7,(76,80,83,88),.14); S(55.1,encaixe(.8),.5); S(55.3,sopro(.7),.12); S(59.3,encaixe(.7),.55); S(61.35,clique(),.5); aviso(61.75)
aviso(65); aviso(67.15,(76,)); aviso(69.65,(76,73),.17); aviso(72.15,(73,68),.2); S(74.85,encaixe(),.45); aviso(75,(71,76,83),.14); aviso(77.15,(80,76,71),.13)
S(81.75,clique(1.2),.55,-.2); aviso(82.35); S(85.75,clique(1.2),.55,-.2); aviso(91.75); S(96.8,pop(520),.2,-.4); S(96.9,pop(620),.2,.4)
S(103.45,clique(.8),.45,-.4); S(103.75,clique(.8),.45,.4); S(106.35,clique(1.1),.6); aviso(107.8,(76,83),.13); S(108.7,clique(),.5); S(109.85,clique(.8),.45,-.4); S(110.1,sino(80),.1); aviso(111.4,(76,80,83),.14)
S(113.45,clique(.8),.4,-.4); S(114.05,clique(1.1),.55)
for i in range(9): S(114.72+i*.2,pop(560,.8),.12,.35)
S(117.25,clique(.8),.4,-.4); S(117.55,clique(1.1),.55); S(118.05,clique(1.1),.55)
for i in range(9): S(118.72+i*.2,pop(640,.8),.12,.35)
for i in range(4): S(154.45+i*.75,sino([80,83,88,87][i]),.09)
for i in range(4): S(121.5+i*.22,pop(420+i*90),.16,-.3+.2*i)
S(126.75,clique(.8),.45); S(128,clique(.8),.45); S(129,clique(),.5); S(129.75,clique(),.5); aviso(129.8,(80,85),.12)
for i in range(3): S(131.35+i*.5,encaixe(.6),.35,-.3+.3*i)
S(135.9,encaixe(),.5); aviso(136,(76,80,83,88),.14); aviso(138.9); aviso(140.1,(71,76,83),.14); aviso(141.2,(73,68),.18)
for i in range(3): S(143.55+i*.22,pop(600+i*90),.18)
S(143.95,encaixe(),.45); S(148.4,encaixe(),.6,.3); aviso(148.45,(64,58),.2); S(151.1,clique(),.5); aviso(151.2,(76,83),.13)
# mixagem
env=np.ones(N)
for b in range(77):
    if I(b*2+.01)>=.5:
        for i in range(4):
            i0=int((b*2+i*.5)*SR); n=min(int(.28*SR),N-i0); env[i0:i0+n]=np.minimum(env[i0:i0+n],.55+.45*np.linspace(0,1,n)**.7)
bus['pad']*=env[:,None]; bus['baixo']*=(.35+.65*env)[:,None]
n=int(1.7*SR); ir=rng.normal(size=(n,2))*np.exp(-np.arange(n)/SR*4.2)[:,None]
for c in(0,1): ir[:,c]=filt(filt(ir[:,c],5200),220,'high')
ir/=np.sqrt((ir**2).sum(0)); s=bus['viol']*.34+bus['sfx']*.3+bus['pad']*.2+bus['bat']*.05
wet=np.stack([fftconvolve(s[:,c],ir[:,c])[:N] for c in(0,1)],1)
mix=bus['viol']*1.1+bus['pad']*.62+bus['baixo']*.6+bus['bat']*.85+bus['sfx']*1.15+wet
mix=np.stack([filt(mix[:,c],32,'high') for c in(0,1)],1); n=int(2*SR); mix[-n:]*=(np.cos(np.linspace(0,np.pi/2,n))**2)[:,None]
mix=mix/np.percentile(np.abs(mix),99.9)*.8; mix=np.tanh(mix*1.05)/1.05
wavfile.write(sys.argv[1],SR,(np.clip(mix,-1,1)*32767*.94).astype(np.int16))
for k,x in bus.items(): print(k,'rms %.3f pico %.2f'%(np.sqrt((x**2).mean()),np.abs(x).max()))
for a in range(0,160,16): print(a,'s rms %.3f'%np.sqrt((mix[a*SR:(a+16)*SR]**2).mean()),end='; ')
