from pathlib import Path
import numpy as np
from scipy.signal import butter,sosfilt,fftconvolve
from scipy.io.wavfile import write
fs=48000
t=np.arange(504000)/fs
w=2*np.pi
rng=np.random.default_rng(153)
def hz(note):return 440*2**((note-69)/12)
def pulse(x,d):return np.exp(-(x/d)**2)
def band(lo,hi):
 a=sosfilt(butter(3,[lo,hi],btype='bandpass',fs=fs,output='sos'),rng.normal(size=len(t)))
 return a/a.std()
def env(x,a,d):
 u=np.maximum(0,x)
 return (1-np.exp(-u/a))*np.exp(-u/d)
def stereo(x,pan=0):
 return np.array([x*np.sqrt(.5-.46*pan),x*np.sqrt(.5+.46*pan)])
def hall(x,rt=.53):
 z=[]
 for i in [0,1]:
  ir=(.7*band(140,1900)+.18*band(1800,8000))*np.exp(-t/rt)*(t>.034)
  ir/=np.linalg.norm(ir)
  z.append(fftconvolve(ir,x[i]*.87+x[1-i]*.13)[:len(t)])
 return np.stack(z)
# 配器以低弦、玻璃琴和柔软的铜管为主，尾和弦保留九度音。
music=np.zeros((2,len(t)))
for j,(at,end,chord) in enumerate([(0,2.87,[38,45,53,57,64]),(2.68,4.36,[34,41,53,57,62]),(4.17,6.54,[29,41,48,55,57,60]),(6.37,8.45,[36,43,50,55,58]),(8.49,10.1,[38,45,50,54,57,64])]):
 for i,n in enumerate(chord):
  f=hz(n);x=t-at-.014*i
  attack=.24 if j<4 else .091
  bounds=(1-np.exp(-x.clip(min=0)/attack))*np.exp(-(t-end).clip(min=0)/.44)
  for v in range(3):
   det=(v-1)*.0019
   angle=w*f*x*(1+det)+rng.uniform(0,w)+.078*np.sin(5.2*w*x+v)+.04*np.sin(w*7*x+i)
   tone=np.sin(angle)+.33*np.sin(2*angle)+.096*np.sin(3*angle)+.04*np.sin(4*angle)+.014*np.sin(7*angle)
   music+=stereo(tone*bounds*(.038 if i>1 else .052),.62*(v-1)+.23*np.sin(i*5))
# 双声道回声尾音，玻璃琴弱起，眼睛睁开时用高音回应。
def key(n,when,gain,pan):
 x=t-when
 y=sum(np.sin(w*hz(n)*k*x)*a*env(x,.003,d) for k,a,d in [(1,1,.87),(2.002,.3,.44),(3.994,.11,.28),(5.42,.061,.17),(8.07,.018,.12)])
 return stereo(y*gain,pan)
for n,a,g,p in [(81,.52,.084,-.32),(84,1.17,.073,.38),(76,1.83,.074,-.22),(77,2.69,.088,-.45),(81,3.22,.081,.34),(74,3.59,.075,-.3),(86,4.25,.136,.16),(93,4.32,.048,.62),(81,4.75,.078,-.33),(76,5.31,.072,.17),(72,5.87,.086,.54),(79,6.4,.077,-.47),(81,6.89,.066,.16),(86,7.29,.087,-.3),(88,7.86,.066,.42),(90,8.56,.135,-.28),(86,8.74,.11,.25),(81,9.02,.078,.19),(93,9.29,.05,.35)]:
 music+=key(n,a,g,p)
music=music+.37*hall(music)
# 距离变化和声像移动由单独的风、晶片滑行和电荷频率表现。
fx=stereo(band(63,550)*.016,0)
for a,d,sg,g in [(1.31,.48,1,.048),(1.81,.53,-1,.047),(3.20,.35,1,.067),(4.22,.17,-1,.028),(5.84,.32,-1,.067),(6.97,.49,1,.042),(8.12,.3,-1,.049),(8.56,.156,1,.118)]:
 x=t-a
 y=(band(180,1200)*.55+band(1700,8400)*.12+band(50,230)*.59)*pulse(x,d)
 fx+=stereo(y*g,sg*np.tanh(x*3/d))
for a,v in [(.06,.19),(3.22,.18),(5.88,.14),(8.56,.37)]:
 x=(t-a).clip(min=0)
 fx+=stereo(np.sin(w*(45*x+2.48*(1-np.exp(-26*x))))*env(x,.009,.38)*v)
 fx+=stereo(band(44,160)*env(x,.006,.29)*v*.24)
for i in range(31):
 a=6.28+2.1*(1-(1-i/31)**1.43)
 fx+=key([74,81,84,86,88,93,100][i%7],a,.009+.011*i/31,np.sin(a*5.4))
x=(t-6.49).clip(min=0)
fx+=stereo((np.sin(w*(82*x+22*x*x+32*x**3))*.037+np.sin(w*(164*x+103*x*x))*.021)*pulse(t-8.24,.63),np.sin(t*5)*.63)
fx+=stereo((band(1100,7100)*.019+band(105,640)*.055)*env(t-8.554,.005,.34))
fx+=.26*hall(fx,.35)
z=fx+music*(1-.44*pulse(t-8.40,.122))
z*=np.sin(np.pi*.5*np.minimum(1,t/.115))**2*np.sin(np.pi*.5*np.minimum(1,(10.5-t)/.81))**2
z=np.tanh(z*1.21)
z=z.T*(.84/np.max(abs(z)))
print('RMS',np.std(z),'stereo',np.corrcoef(z.T)[0,1])
write('build/score.wav',fs,np.int16(32767*z))
