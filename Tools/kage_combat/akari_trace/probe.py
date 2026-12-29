"""Hooks for measuring. Run before render.py: blender -b ... -P probe.py -P render.py -- ... --measure Clip. PROBE names the hook."""
import os, sys
sys.path.insert(0,'D:/GAME DEV/KAGE/kage_unity/Tools/kage_combat'); sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import numpy as np
import preload
import characters.akari_skirt as m
kind = os.environ.get('PROBE','map')
lay = m.Skirt.skirt_petals
def petals(self, sheet):
    if kind=='map':
        for d in range(-180,181,15):
            r=[]
            for v in (0,6,12,20,28,36,44):
                p=sheet.at(np.array([(d+360)/720]),np.array([v/m.LONG]),np.array([1.]))[0]
                r.append(f'({610-p[1]*14:4.0f},{1370-p[2]*14:4.0f},{"near" if sheet.at(np.array([(d+360)/720]),np.array([v/m.LONG]),np.array([2.]))[0][0]<p[0] else "far "})')
            print('DBG',f'{d:5d}',*r)
    return lay(self,sheet)
m.Skirt.skirt_petals = petals
TRACE = {
 'tier1 hem':[(562,305),(690,270),(815,225)], 'swag2 hem':[(480,515),(600,455),(720,395),(800,330),(835,300)], 'swag2 band':[(530,460),(640,400),(800,318)],
 'tail':[(850,300),(740,615),(705,715),(885,575),(885,535),(885,300)],
 'stripe':[(830,305),(430,1140),(545,1190),(845,305)], 'sliver':[(620,1085),(595,1215),(635,1225)],
 'wedgeA':[(705,405),(640,520),(510,790),(590,600)], 'wedgeB':[(680,650),(590,790),(430,920),(345,1050),(410,940),(520,810),(600,730)],
 'gold low':[(50,1055),(200,1045),(335,1075),(420,1175),(630,1255)],
 'A wine':[(680,780),(750,730),(700,1100),(605,1070)], 'A crimson':[(760,700),(810,660),(785,1150),(700,1100)], 'gap':[(815,640),(830,630),(800,1040),(785,1150)],
 'B':[(830,630),(865,610),(885,1000),(800,1040)], 'C':[(860,590),(940,580),(960,785),(1010,990),(885,980),(875,750)],
 'D':[(980,800),(1015,765),(1130,1030),(1070,1012),(1010,985)], 'low1':[(790,1100),(890,1065),(905,1240),(785,1165)], 'low2':[(895,985),(1000,990),(1020,1210),(900,1140)],
 'apron':[(895,500),(930,715),(1125,740),(1050,480)], 'over hem':[(1085,785),(1200,820),(1285,875)], 'far1':[(950,290),(1045,340)], 'far2':[(1040,480),(1165,585)],
 'blossoms':[(310,875),(218,975)]}
def petals2(self, sheet):
    if kind=='trace':
        D,VV=np.meshgrid(np.arange(-150,100,1.),np.arange(0,46,.25),indexing='ij')
        p=sheet.at((D.ravel()+360)/720,VV.ravel()/m.LONG,np.full(D.size,1.)); q=sheet.at((D.ravel()+360)/720,VV.ravel()/m.LONG,np.full(D.size,1.3))
        px=np.c_[610-p[:,1]*14,1370-p[:,2]*14]; near=q[:,0]<p[:,0]+.02
        for k,pts in TRACE.items():
            r=[]
            for cx,cy in pts:
                x,y=cx/2+250,cy/2+500
                x-=30*np.clip((950-y)/350,0,1); y+=8*np.clip((900-y)/300,0,1)
                e=((px-(x,y))**2).sum(1)+np.where(near,0,1e6); i=e.argmin()
                r.append(f'({D.ravel()[i]:.0f},{VV.ravel()[i]:.1f}'+(f'!{e[i]**.5:.0f}' if e[i]>60 else '')+')')
            print('DBG',k,*r)
    return petals(self,sheet)
m.Skirt.skirt_petals = petals2
def petals3(self, sheet):
    if kind=='trace':
        for k in (1,1.2,1.34,1.6,2): 
            p=[self.skirt_round(k,d,.5) for d in (0,90,180,270)]; print('DBG k',k,[ (round(610-q.y*14),round(1370-q.z*14)) for q in p])
    return petals2(self,sheet)
m.Skirt.skirt_petals = petals3
import bpy
seen=[]
def seg(p,a,b):
    a,b=np.array(tuple(a)),np.array(tuple(b)); d=b-a; t=np.clip(((p-a)@d)/(d@d),0,1); return np.linalg.norm(p-(a+d*t[...,None]),axis=-1)
def petals4(self, sheet):
    if kind=='check':
        bpy.context.scene.render.resolution_percentage=4
        g=sheet.p[:72,:28]; n=sheet.n[:72,:28]; hip=np.array(tuple(self.skirt_waist)); deep=0; out=0
        for side,(t,k,f) in self.legs_now.items():
            deep=max(deep,(3.6-seg(g[:,2:],t,k)).max(),(2.6-seg(g[:,2:],k,k.lerp(f,.7))).max())
            for a,b in ((t.lerp(k,.25),k),(k,k.lerp(f,.6))):
                for i in range(9):
                    p=np.array(tuple(a.lerp(b,i/8))); d=np.linalg.norm(g-p,axis=2); j=np.unravel_index(d.argmin(),d.shape)
                    if j[1]<24: out=max(out,float((p-g[j])@n[j]))
        leg=np.array([tuple(q) for v in self.legs_now.values() for q in v])-hip
        seen.append((g-hip,leg)); step=jerk=lstep=ljerk=0
        if len(seen)>1:
            step=np.linalg.norm(seen[-1][0]-seen[-2][0],axis=2).max(); lstep=np.linalg.norm(seen[-1][1]-seen[-2][1],axis=1).max()
        if len(seen)>2:
            jerk=np.linalg.norm(seen[-1][0]-2*seen[-2][0]+seen[-3][0],axis=2).max(); ljerk=np.linalg.norm(seen[-1][1]-2*seen[-2][1]+seen[-3][1],axis=1).max()
        edge=np.linalg.norm(np.diff(g,axis=0),axis=2).max(); tas=[np.round(np.array(h[2])[-1]-hip,1).tolist() for h in getattr(self,'obi_hung',[])]
        fold=(np.einsum('ijk,ijk->ij',n[1:],n[:-1])).min()
        print('DBG',f'{self.clip.get("source","")[-14:]:14s} {self.now:6.1f} leg in cloth {deep:4.1f} axis outside {out:4.1f} | step {step:5.1f} (leg {lstep:5.1f}) bend {jerk:5.1f} (leg {ljerk:4.1f}) widest gap {edge:4.1f} normal turn {fold:5.2f}')
    return petals3(self,sheet)
m.Skirt.skirt_petals = petals4
if kind in ('check','stage'):
    real = bpy.ops
    class Quiet:
        render = type('R',(),{'render':staticmethod(lambda **k: None)})
        def __getattr__(self, name): return getattr(real,name)
    bpy.ops = Quiet()
def worst(g):
    n=m.Drape(np.concatenate([g[-3:],g,g[:3]]),1,2).n[3:-2]; f=np.einsum('ijk,ijk->ij',n[1:],n[:-1]); i=np.unravel_index(f.argmin(),f.shape)
    e=np.linalg.norm(np.diff(np.concatenate([g,g[:1]]),axis=0),axis=2); j=np.unravel_index(e.argmax(),e.shape)
    return f'turn {f.min():5.2f} at col {i[0]*5:3d} row {i[1]:2d}, gap {e.max():4.1f} at {j[0]*5:3d},{j[1]:2d}'
if kind=='stage':
    sh, cl = m.Skirt.skirt_sheet, m.Skirt.skirt_clear
    def s1(self, spin):
        self.r_ = sh(self,spin); return self.r_
    def c1(self, g):
        o=cl(self,g); print('DBG',self.now and round(self.now,1),'| rest',worst(self.r_),'| swung',worst(g),'| cleared',worst(o), '| push',round(float(np.linalg.norm(o-g,axis=2).max()),1)); return o
    m.Skirt.skirt_sheet, m.Skirt.skirt_clear = s1, c1
if kind=='deep':
    sh, cl = m.Skirt.skirt_sheet, m.Skirt.skirt_clear
    def s1(self, spin): self.r_=sh(self,spin); return self.r_
    def dd(self,g):
        names=['R thigh','R shin','L thigh','L shin','R foot','L foot']; o=[]
        for nm,(a,b,r) in zip(names,self.skirt_limbs()):
            q=r-seg(g,a,b); i=np.unravel_index(q.argmax(),q.shape)
            if q.max()>.1: o.append(f'{nm} {q.max():.1f} at {i[0]*5},{i[1]}')
        return '; '.join(o)
    def c1(self,g):
        o=cl(self,g); A=self.skirt_axis; w=np.array(tuple(self.skirt_waist))
        print('DBG',round(self.now,1),'REST',dd(self,self.r_),'| SWUNG',dd(self,g),'| OUT',dd(self,o),'| legs depth',[[round(float((np.array(tuple(p))-w)@A),1) for p in v] for v in self.legs_now.values()]); return o
    m.Skirt.skirt_sheet, m.Skirt.skirt_clear = s1, c1
    class Quiet2:
        render = type('R',(),{'render':staticmethod(lambda **k: None)})
        def __getattr__(self, name): return getattr(bpy_ops,name)
    bpy_ops = bpy.ops; bpy.ops = Quiet2()
import json
def scale_():
    'Painting pixels to a mm, by the rule of skirt_compare.py: her eyes at one height. From the last full Look.'
    e=json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'Look.json')))['images'][0]['eye'][1]
    return 768/(.172/(1.07*1.40)*1000)/((e-.15)*768/1147)
K_=scale_()
PX = lambda p: np.stack([600-p[...,1]*K_,1372-p[...,2]*K_],-1)
WAISTX = 640.
def shear(self):
    """How far the painting is moved at each height so that its waist is over hers: all of it at the obi and nothing at the hem."""
    d = WAISTX-(600-self.skirt_waist.y*K_)
    return lambda y: d*(1-(1-np.clip((1040-np.asarray(y,float))/(1040-592),0,1))**1.8)
OUTL = [(563,592),(547,615),(528,650),(541,662),(515,707),(491,757),(474,780),(420,843),(370,907),(320,966),(276,1026)]
OUTR = [(713,592),(731,617),(773,657),(772,671),(800,703),(836,758),(828,795),(860,850),(884,900),(894,944)]
def petals5(self, sheet):
    if kind=='outline':
        f=shear(self); q=PX(sheet.p[:72]); X_=q[:,:26,0].ravel(); Y_=q[:,:26,1].ravel()
        print('DBG waist',[round(c,2) for c in self.skirt_waist],'px',np.round(PX(np.array(tuple(self.skirt_waist)))),'shift',round(float(f(592)),1))
        for nm,o,s_ in (('L',OUTL,-1),('R',OUTR,1)):
            for x,y in o:
                near=np.abs(Y_-y)<9; e=(X_[near]*s_).max()*s_ if near.any() else 0
                print('DBG',nm,(x,y),'want',round(float(x-f(y))),'sheet',round(float(e)),'off mm',round(float((e-(x-f(y)))*s_/K_),2))
    return petals4(self,sheet)
m.Skirt.skirt_petals = petals5
if kind in('outline','trace','bake'):
    real2=bpy.ops
    class Quiet3:
        render = type('R',(),{'render':staticmethod(lambda **k: None)})
        def __getattr__(self, name): return getattr(real2,name)
    bpy.ops=Quiet3()
if kind=='bake':
    sys.path.insert(0,os.path.dirname(os.path.abspath(__file__))); print('DBG scale',round(K_,2)); import bake; bake.K=K_
    def petals6(self, sheet):
        if not getattr(self,'baked',False): bake.bake(self,m,sheet); self.baked=True
    m.Skirt.skirt_petals = petals6
if kind=='stack':
    def petals7(self, sheet):
        for i,(p,q,w,fr,bk) in enumerate(self.stack): print('DBG',i,'px',np.round(PX(np.array(tuple(p)))),'z',round(p.z,1),'y',round(p.y,2),'w',w,fr,bk)
        for k in (1,1.3,1.66,2,2.3): print('DBG k',k,np.round(PX(np.array(tuple(self.skirt_round(k,0,0))))))
        print('DBG hips',[round(c,2) for c in self.position('Hips')],{k:[[round(float(c),1) for c in p] for p in v] for k,v in self.legs_now.items()})
    m.Skirt.skirt_petals=petals7

if kind=='lift':
    up_=m.Skirt.obi_lift
    def lift(self,at,*a):
        r=up_(self,at,*a); print('DBG',round(self.now,1),'bow moved',round((r-at).length,2)); return r
    m.Skirt.obi_lift=lift
