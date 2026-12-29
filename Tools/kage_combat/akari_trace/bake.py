"""Traces shapes.py onto the cloth as it hangs in Idle, and writes the patterns into akari_skirt.py. Runs inside Blender, by probe.py (PROBE=bake)."""
import importlib, os, re
import numpy as np
import shapes as S
K = 14.08       # painting pixels to a mm
import os
FILE = os.path.join(os.path.dirname(os.path.abspath(__file__)),'work_skirt.py')

def simplify(p, tol):
    if len(p)<3: return p
    a,b=np.array(p[0][:2])*[.25,1],np.array(p[-1][:2])*[.25,1]; q=np.array([x[:2] for x in p])*[.25,1]; d=b-a
    t=np.clip(((q-a)@d)/max(1e-9,d@d),0,1); e=np.linalg.norm(q-(a+d*t[:,None]),axis=1); i=int(e.argmax())
    return simplify(p[:i+1],tol)[:-1]+simplify(p[i:],tol) if e[i]>tol else [p[0],p[-1]]

class Tracer:
    """Pattern coordinates of a painting pixel, on a sheet drawn as picture(deg, v) with a lift."""
    def __init__(self, at, shift, vmax, dv):
        self.d, self.v = np.arange(-180,180,1.), np.arange(-1.2 if vmax>20 else 0,vmax,dv)
        D,V_=np.meshgrid(self.d,self.v,indexing='ij'); p=at(D.ravel(),V_.ravel())
        self.q=np.stack([600-p[:,1]*K,1372-p[:,2]*K],1).reshape(*D.shape,2); self.shift=shift
        du=(np.roll(self.q,-1,0)-np.roll(self.q,1,0))/2; dw=np.gradient(self.q,axis=1); self.du,self.dw=du/1.,dw/dv
        self.near=(du[...,0]*dw[...,1]-du[...,1]*dw[...,0])>0
        self.worst=0
    def fit(self, left=(), right=()):
        "Near the painting's outline the shapes follow ours: what ends on its edge ends on the edge of our cloth."
        self.edges=[]; qx,qy=self.q[...,0],self.q[...,1]
        for line,s in ((left,-1),(right,1)):
            if not line: continue
            ys=np.arange(line[0][1],line[-1][1]+1,6.); xs=np.interp(ys,[p[1] for p in line],[p[0] for p in line]); c=[]
            for x,y in zip(xs,ys):
                m=self.near&(np.abs(qy-y)<3); c.append((qx[m]*s).max()*s-(x-self.shift(y)))
            c=np.convolve(np.pad(c,3,'edge'),np.ones(7)/7,'valid'); self.edges.append((ys,xs,c)); print('DBG   edge moved by',np.round(c[::max(1,len(c)//6)]).tolist(),'px')
    def find(self, pt):
        x,y=pt[0]-self.shift(pt[1]),pt[1]
        for ys,xs,c in getattr(self,'edges',()):
            if len(pt)<3 and ys[0]-25<y<ys[-1]+25: x+=np.interp(y,ys,c)*max(0,1-abs(pt[0]-np.interp(y,ys,xs))/120)**1.5
        want=self.near if len(pt)<3 else ~self.near
        e=((self.q-(x,y))**2).sum(2)+np.where(want,0,1e7); i,j=np.unravel_index(e.argmin(),e.shape)
        J=np.stack([self.du[i,j],self.dw[i,j]],1); r=np.array([x,y])-self.q[i,j]; off=np.hypot(*r)
        d,v=self.d[i],self.v[j]
        if abs(np.linalg.det(J))>1 and off<6:
            s=np.linalg.solve(J,r); d+=np.clip(s[0],-1,1); v+=np.clip(s[1],-.2,.2)
        else: self.worst=max(self.worst,off); self.far=(pt,round(off,1))
        return float(d),float(v),off

def dense(poly, closed=True, step=12):
    out=[]
    for a,b in zip(poly,poly[1:]+(poly[:1] if closed else [])):
        out.append(a)
        if a[0]!='d' and b[0]!='d' and len(a)==len(b):
            n=int(np.hypot(b[0]-a[0],b[1]-a[1])/step)
            out+=[(a[0]+(b[0]-a[0])*i/(n+1),a[1]+(b[1]-a[1])*i/(n+1),*a[2:]) for i in range(1,n+1)]
    return out if closed else out+[poly[-1]]

def onto(tr, poly, report=None, tol=.05, closed=True):
    out=[]
    for pt in dense(poly,closed):
        if pt[0]=='d': d,v=pt[1],pt[2]
        else:
            d,v,off=tr.find(pt)
            if off>9 and report is not None: report.append((tuple(round(c) if not isinstance(c,str) else c for c in pt),round(off)))
        if out: d+=360*round((out[-1][0]-d)/360) if abs(d-out[-1][0])>180 else 0
        out.append((d,v))
    if not closed: return simplify(out,tol)
    n=len(out)//2
    return simplify(out[:n+1],tol)[:-1]+simplify(out[n:]+out[:1],tol)[:-1]

def into(poly, lo, hi):
    """The same shape a whole turn further, if that is where the piece is."""
    c=[p[0] for p in poly]; mid=(min(c)+max(c))/2
    k=min((-360,0,360),key=lambda k:(max(0,lo-(mid+k),(mid+k)-hi),abs(k)))
    return [(a+k,v) for a,v in poly]

def crossed(poly):
    "Whether a closed line runs over itself: the triangles of such a shape come out wrong."
    p=[np.array(q[:2]) for q in poly]; n=len(p); side=lambda a,b,c:(b[0]-a[0])*(c[1]-a[1])-(b[1]-a[1])*(c[0]-a[0])
    for i in range(n):
        for j in range(i+2,n):
            if i==0 and j==n-1: continue
            a,b,c,d=p[i],p[(i+1)%n],p[j],p[(j+1)%n]
            if side(a,b,c)*side(a,b,d)<-1e-9 and side(c,d,a)*side(c,d,b)<-1e-9: return tuple(np.round((a+b)/2,1))

def text(poly): return '['+','.join(f'({round(a,1):g},{round(v,2):g})' for a,v in poly)+']'

def bake(self, m, sheet):
    d=640-(600-self.skirt_waist.y*K); shift=lambda y: d*(1-(1-np.clip((1040-np.asarray(y,float))/(1040-592),0,1))**1.8)
    out=['# <traced>','# The skirt of the painting, shape by shape, as it lies on the cloth in Idle: degrees round her and mm down. Each piece: its ground, its outline, and the','# shapes painted on it, the last on top. Traced by output/akari/design-proof/skirt/bake.py from the pixels in shapes.py beside it.','TRACED = {']
    ex=lambda D,V_,l: sheet.at((D+360)/720,V_/m.LONG,l)
    keep={}
    for name,p in S.PANELS.items():
        lift=m.tuck(*m.LAYERS[name])[1]
        tr=Tracer(lambda D,V_: ex(D,V_,np.tile([lift(0,v) for v in np.arange(-1.2,44,.2)],360)),shift,44,.2); keep[name]=tr; rep=[]; tr.fit(p.get('left',()),p.get('right',()))
        edge=onto(tr,p['outline'],rep); lo,hi=min(a for a,_ in edge),max(a for a,_ in edge); shapes=[]
        for shape in p['shapes']:
            if shape[1]=='back':
                # One band all the way round behind her, that runs on from the traced gold at both ends without a step.
                hem=onto(tr,[S.INK_LOW[-1]]+S.BACK+[(893,942)],None,.05,False); hem=[(a-360*round((a+218)/360),v-.3) for a,v in hem]
                low=[tr.find(q)[:2] for q in dense(S.GOLD_LOW[:4],False)]; far=[(a-360,v) for a,v in (tr.find(q)[:2] for q in dense(S.OVER_LOW[2:],False))]
                a0,a1=min(a for a,_ in low),max(a for a,_ in far); line=sorted([q for q in hem if a1+4<q[0]<a0-4]+low+far); x=np.arange(line[0][0],line[-1][0],2.); y=np.interp(x,[q[0] for q in line],[q[1] for q in line])
                soft=np.convolve(np.pad(y,4,'edge'),np.array([1,2,3,4,5,4,3,2,1])/25,'valid'); near=np.exp(-((x-a0)/9)**2)+np.exp(-((x-a1)/9)**2); y=y+(soft-y)*np.clip(near*1.3+.25,0,1)*((x<a0)&(x>a1))
                # Where it runs under the traced gold it is a hair narrower, and past it as broad as that is there.
                v=lambda q: tr.find(q)[1]
                t0,t1=v((310,1023))-v((310,1008)),v((870,924))-v((870,909)); under=(x>=a0)|(x<=a1)
                wide=np.where(x>(a0+a1)/2,t0+(shape[2]-t0)*np.clip((a0-x)/14,0,1),t1+(shape[2]-t1)*np.clip((x-a1)/14,0,1))-under*.02; y=y-under*.02
                band=[(p,q,w) for p,q,w in zip(x,y,wide)]
                shapes+=[('seam',[(a,v+2.5) for a,v,_ in band]+[(a,v-.3) for a,v,_ in band[::-1]]),(shape[0],simplify([(a,v) for a,v,_ in band],.04)+simplify([(a,v-w) for a,v,w in band],.04)[::-1])]
                self.hem_line=band
            else: shapes.append((shape[0],into(onto(tr,shape[1],rep),lo,hi)))
        for c,q in [('outline',edge)]+shapes:
            if crossed(q): print('DBG CROSSED',name,c,'near',crossed(q))
        print('DBG',name,'from',round(lo),'to',round(hi),'deg, down to',round(max(v for _,v in edge),1),'mm; off the cloth:',rep[:12])
        out.append(f"    {name!r}: ({p['ground']!r},{text(edge)},[")
        out+=[f'        ({c!r},{text(q)}),' for c,q in shapes]; out[-1]=out[-1][:-1]+']),' if shapes else out[-1]+']),'
    out.append('}'); out.append('# Her obi, on its own sheet.'); out.append('BANDS = {')
    osheet=self.obi_sheet()
    for name,p in S.BANDS.items():
        l=m.OBI_LAYERS[name][1]; tr=Tracer(lambda D,V_: osheet.at((D+360)/720,V_/m.OBI_LONG,np.full(len(D),l)),shift,m.OBI_LONG,.05)
        c=onto(tr,[(690,560)])[0][0]                    # the middle of the bow, which the obi is alike on both sides of
        def ring(poly, more=0.):
            near=[(a,v) for a,v in (tr.find(q)[:2] for q in dense(poly,False,8))]; near=[q for q in near if q[0]<c]; near.sort(); first=near[0][1]
            half=[(a-c,v) for a,v in near]+[(0,near[-1][1])]                # from her near side to the bow
            side=[(-186,first),(-150,first)]+[q for q in half if q[0]>-140]
            return simplify([(c+a,v+more) for a,v in side],.03)[:-1]+simplify([(c-a,v+more) for a,v in side[::-1]],.03)
        top,low=ring(p['top']),ring(p['low']); shapes=[(k,onto(tr,q)) for k,q in p['shapes']]
        print('DBG',name,'bow at',round(c,1),'top',round(top[0][1],2),'low',round(low[0][1],2))
        if name=='Obi upper':
            shapes=[(k,q) for k,q in shapes]+[('dark',[(c+186,low[0][1]-1.0),(c+186,low[0][1]+1),(c+40,low[0][1]+1),(c+40,low[0][1]-.8)]),('dark',[(c-186,low[0][1]-1.0),(c-186,low[0][1]+1),(-110,low[0][1]+1),(-110,low[0][1]-1.)])]
            up,dn=ring(p['gold'][0]),ring(p['gold'][1]); shapes+=[('seam',[(a,v+.2) for a,v in dn]+up[::-1]),('gold',dn+up[::-1]),('seam',up+[(a,v-1.2) for a,v in up[::-1]])]
            shapes.append(('seam',[(a,v-.27) for a,v in low]+[(a,v+.5) for a,v in low[::-1]]))
        else: shapes.append(('seam',[(a,v-.22) for a,v in low]+[(a,v+.5) for a,v in low[::-1]]))
        out.append(f"    {name!r}: ({p['ground']!r},{text(top+low[::-1])},["); out+=[f'        ({k!r},{text(q)}),' for k,q in shapes]; out[-1]=out[-1][:-1]+']),'
    out.append('}')
    at,on,up,_=self.obi_knot(); x0,y0=600-at.y*K,1372-at.z*K
    print('DBG knot is at',(round(x0+float(shift(573))),round(y0)),'want (688,573)')
    M=np.linalg.inv(np.array([[-on.y,-up.y],[-on.z,-up.z]])*K); s0=float(shift(573))
    flat=lambda q: '['+','.join('(%g,%g)'%tuple(np.round(M@np.array([x-s0-x0,y-y0]),2)) for x,y in q)+']'
    out+=['# The bow, flat: how far ahead of its plane, its paint, its outline, its holes and what is painted on it. mm from the knot, to her left and up.','BOW = {']
    for name,(o,g,e,h,sh) in S.BOW.items():
        out.append(f"    {name!r}: ({o:g},{g!r},{flat(e)},[{','.join(flat(q) for q in h)}],["+','.join(f'({k!r},{flat(q)})' for k,q in sh)+']),')
    out.append('}')
    out+=['# Her blossoms: degrees, mm down, radius, degrees they are turned.','BLOSSOMS = (']
    tr=keep['Skirt']
    for x,y,r,t in S.BLOSSOMS:
        a,v,_=tr.find((x,y)); print('DBG blossom at',round(a),round(v,1)); out.append(f'    ({a:.1f},{v:.2f},{r/K:.2f},{t:g}),')
    out+=[')','# </traced>']
    s=open(FILE,encoding='utf-8').read(); s=re.sub(r'# <traced>.*?# </traced>',lambda _:'\n'.join(out),s,flags=re.S); compile(s,FILE,'exec'); open(FILE,'w',encoding='utf-8',newline='').write(s)
