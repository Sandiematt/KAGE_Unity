"""Makes what Corrupted Rem is drawn with out of the owner's model and pictures. Run it again only when one of those, or a rule in here, has changed.

  blender -b --factory-startup -P corrupted_rem_model.py -- <work folder>     step 1: reads Rem_rigged.fbx, writes its mesh and its paint to the work folder
  py corrupted_rem_model.py <work folder> [output folder]                      step 2: writes the four files beside this one, in half a minute

  corrupted_rem_body.npz        his body: the model without its head, hands, collar, coat tails and belt ends, which the costume draws itself. Points in mm upright at 51 mm a metre, triangles,
                                places on the paint, weights, joints, and the surface the coat tails hang on (rim, with its weights)
  corrupted_rem_paint.png       the model's own paint in the flat tones of the pictures. Folds of trousers and coat sides, which its painter never saw, are hard wedges (LEG, INSIDE, BEHIND),
                                his back with the crescent is taken from hollow-rem.png, and the wrappings are drawn line by line
  corrupted_rem_cloth.png       eight cells of 512 x 768: three torn strips of the coat, both headband ribbons out of hollow-rem-parts.png laid straight, a belt end and a sleeve
  corrupted_rem_cloth_ink.png   the same a little larger and black, for the outline
"""
import sys
from pathlib import Path
import numpy as np

HERE = Path(__file__).resolve().parent
FBX = HERE.parent/'assets/corrupted_rem/Rem_rigged.fbx'
REF = HERE.parents[2]/'docs/reference'
FOLDERS = sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else sys.argv[1:]
D = Path(FOLDERS[0]) if FOLDERS else Path('.')
OUT = Path(FOLDERS[1]) if len(FOLDERS)>1 else HERE
S = 51.         # mm of the game's files to a metre of the model


def read():
    """In Blender."""
    import bpy
    D.mkdir(parents=True,exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(FBX))
    me=bpy.data.objects['REM']; arm=bpy.data.objects['Armature']
    d=me.data
    p=np.array([tuple(me.matrix_world@v.co) for v in d.vertices])
    mid=p[:,0].mean(); 
    p=p*S
    t=np.array([tuple(f.vertices) for f in d.polygons])
    uv=np.empty(len(d.loops)*2); d.uv_layers[0].data.foreach_get('uv',uv)
    names=[g.name.split(':')[-1] for g in me.vertex_groups]
    w=np.zeros((len(p),len(names)),np.float32)
    for i,v in enumerate(d.vertices):
        for g in v.groups: w[i,g.group]=g.weight
    j={b.name.split(':')[-1]:np.array(arm.matrix_world@b.head_local)*S for b in arm.data.bones}
    np.savez_compressed(str(D/'mesh.npz'),p=p,t=t,uv=uv.reshape(-1,3,2),w=w,names=names,jn=list(j),jp=np.array(list(j.values())))
    print(w.sum(1).min(),w.sum(1).max(),(w>0).sum(1).max())
    image=next(i for i in bpy.data.images if i.packed_file)
    image.filepath_raw,image.file_format=str(D/'paint_of_the_model.png'),'PNG'
    image.save()


def taken_apart():
    """Which triangle belongs to what. Coat flaps and belt ends are pieces of their own below the height they are cut at."""
    from PIL import Image
    m=np.load(D/'mesh.npz'); p,t,uv,w=m['p'],m['t'],m['uv'],m['w']; names=list(m['names']); 
    jn={str(n):q for n,q in zip(m['jn'],m['jp'])}
    im=np.asarray(Image.open(D/'paint_of_the_model.png').convert('RGB')).astype(int)
    c=uv.mean(1); col=im[np.clip(((1-c[:,1])*4096).astype(int),0,4095),np.clip((c[:,0]*4096).astype(int),0,4095)]
    q=p[t].mean(1); W=lambda n:w[:,names.index(n)]
    def flood(keep):      # label connected pieces among the kept triangles
        import collections
        lab=np.arange(len(p)); tt=t[keep]
        while True:
            lo=lab[tt].min(1); new=lab.copy()
            for k in range(3): np.minimum.at(new,tt[:,k],lo)
            new=new[new]
            if (new==lab).all(): return new
            lab=new
    part=np.full(len(t),'body',dtype='U8')
    z=p[:,2]
    part=np.full(len(t),'body',dtype='U8')
    keep=(z[t].max(1)<.86*S); lab=flood(keep); tl=np.where(keep,lab[t[:,0]],-1)
    for l in np.unique(tl[tl>=0]):
        s=tl==l
        b=q[s]
        if 60<s.sum()<8000: part[s]='flap' if s.sum()>1000 else 'belt'
    ax=jn['Head']; r=np.hypot(q[:,0],q[:,1]-0)
    hw=W('Head')[t].mean(1)
    part[(hw>.5)&((q[:,2]>77.5)|(np.hypot(q[:,0],q[:,1])>6.6))]='head'
    for h in (.94,1.08):
        keep=z[t].max(1)<h*S; lab=flood(keep); tl=np.where(keep,lab[t[:,0]],-1)
        for l in np.unique(tl[keep&(q[:,1]<-7)&(q[:,0]>0)&(q[:,0]<8)]):
            r=tl==l
            if 15<r.sum()<600: part[r]='belt'
    part[(part=='body')&(p[t][:,:,0].min(1)>2.2)&(p[t][:,:,0].max(1)<6.)&(p[t][:,:,1].max(1)<-7.5)&(p[t][:,:,2].min(1)>46)&(p[t][:,:,2].max(1)<54.6)]='belt'
    part[(part=='body')&(q[:,2]>73.5)&(np.hypot(q[:,0],q[:,1]+.2)<4.0)&(col.max(1)<32)&(p[t][:,:,2].min(1)>72.5)]='neck'
    part[(part=='body')&(q[:,2]>75.6)&(q[:,1]<-2.3)&(abs(q[:,0])<3.5)]='neck'
    part[(part=='body')&(p[t][:,:,2].min(1)>73.9)&(np.hypot(q[:,0],q[:,1]-.2)>2.9)]='collar'
    hands=(part=='body')&((W('RightHand')+W('LeftHand'))[t].mean(1)>.5); part[hands]='hand'
    np.savez_compressed(D/'cut.npz',p=p,t=t,uv=uv,w=w,names=m['names'],jn=m['jn'],jp=m['jp'],part=part)
    print({k:(part==k).sum() for k in set(part)})


def rot(a,b):
    a=a/np.linalg.norm(a); b=b/np.linalg.norm(b); v=np.cross(a,b); c=a@b; K=np.array([[0,-v[2],v[1]],[v[2],0,-v[0]],[-v[1],v[0],0]]); return np.eye(3)+K+K@K/(1+c)
def straight(m):
    p,w=m['p'],m['w']; names=[str(n) for n in m['names']]; j={str(n):q for n,q in zip(m['jn'],m['jp'])}
    T={n:(np.eye(3),j[n]) for n in names}
    for s in ('Left','Right'):
        for a,b,c in (('Arm','ForeArm','Hand'),('UpLeg','Leg','Foot')):
            at=j[s+a]; r=rot(j[s+b]-j[s+a],np.array((0,0,-1.))); T[s+a]=(r,at)
            at=at+r@(j[s+b]-j[s+a]); r=rot(j[s+c]-j[s+b],np.array((0,0,-1.))); T[s+b]=(r,at)
            at=at+r@(j[s+c]-j[s+b]); T[s+c]=(r if a=='Arm' else np.eye(3),at)
            if c=='Foot': T[s+'ToeBase']=(np.eye(3),at+j[s+'ToeBase']-j[s+'Foot'])
    out=np.zeros_like(p)
    for i,n in enumerate(names):
        r,at=T[n]; out+=w[:,i:i+1]*((p-j[n])@r.T+at)
    return out,T


def straightened():
    """The same with arms and legs hanging straight down, to paint from the side."""
    m = dict(np.load(D/'cut.npz'))
    m['p'], _ = straight(m)
    np.savez_compressed(D/'straight.npz',**m)


def painted():
    from PIL import Image, ImageFilter
    N=2048
    m=np.load(D/'straight.npz'); p,t,uv,w,part=m['p'],m['t'],m['uv'],m['w'],m['part']; names=[str(n) for n in m['names']]
    # ---- where every texel lies
    tri=np.full((N,N),-1,int); bar=np.zeros((N,N,3),np.float32)
    U=uv.copy(); U[...,0]*=N; U[...,1]=(1-U[...,1])*N
    for k,q in enumerate(U):
        lo=np.maximum(0,np.floor(q.min(0)-1.5)).astype(int); hi=np.minimum(N-1,np.ceil(q.max(0)+1.5)).astype(int)
        x,y=np.meshgrid(np.arange(lo[0],hi[0]+1),np.arange(lo[1],hi[1]+1)); a,b,c=q
        d=(b[0]-a[0])*(c[1]-a[1])-(c[0]-a[0])*(b[1]-a[1])
        if abs(d)<1e-9: continue
        u=((x+.5-a[0])*(c[1]-a[1])-(c[0]-a[0])*(y+.5-a[1]))/d; v=((b[0]-a[0])*(y+.5-a[1])-(x+.5-a[0])*(b[1]-a[1]))/d
        e=1.2/max(1,abs(d)**.5); inside=(u>-e)&(v>-e)&(u+v<1+e)
        full=(u>=0)&(v>=0)&(u+v<=1)
        sub=tri[lo[1]:hi[1]+1,lo[0]:hi[0]+1]; on=inside&((sub<0)|full)
        sub[on]=k; bar[lo[1]:hi[1]+1,lo[0]:hi[0]+1][on]=np.stack([1-u-v,u,v],-1)[on]
    there=tri>=0
    fn=np.cross(p[t[:,1]]-p[t[:,0]],p[t[:,2]]-p[t[:,0]])
    vn=np.zeros_like(p); [np.add.at(vn,t[:,k],fn) for k in range(3)]; vn/=np.linalg.norm(vn,axis=1)[:,None]+1e-9
    T=t[np.maximum(tri,0)]; P=(p[T]*bar[...,None]).sum(2); M=(vn[T]*bar[...,None]).sum(2)
    W=lambda *n: sum(w[:,names.index(x)] for x in n)[T].mean(2)
    # ---- tones of the owner's paint
    im=Image.open(D/'paint_of_the_model.png').convert('RGB').filter(ImageFilter.MedianFilter(5)).resize((N,N),Image.Resampling.BOX)
    c=np.asarray(im).astype(float); r,g,b=c[...,0],c[...,1],c[...,2]; lum=c.mean(-1)
    PAL=dict(ink=(9,6,9),shade=(27,21,27),coat=(72,59,71),wrap=(84,70,83),wrapshade=(40,32,40),plate=(98,84,96),rim=(140,122,131),linen=(206,185,187),linenshade=(158,137,145),
             blue=(112,102,139),obi=(99,86,112),obishade=(58,48,66),blueshade=(58,52,80),violet=(133,76,146),violetshade=(88,48,100))
    K=list(PAL); C=np.array([PAL[k] for k in K],float)
    out=np.zeros((N,N),int); put=lambda k,on: out.__setitem__(on,K.index(k))
    put('shade',there); put('coat',lum>41); put('ink',lum<16)
    put('plate',(lum>84)&(b-r<14)); put('rim',lum>112); put('linenshade',lum>140); put('linen',lum>168)
    blue=(b-r>13)&(b-g>18); put('blueshade',blue&(lum>42)); put('blue',blue&(lum>88))
    viol=(r-g>26)&(b-g>34); put('violetshade',viol); put('violet',viol&(lum>82))
    z=P[...,2]; x,y=P[...,0],P[...,1]
    fore=W('RightForeArm','LeftForeArm','RightHand','LeftHand')>.5; shin=(W('RightLeg','LeftLeg')>.4)&(z<18)
    foot=z<6.2
    for on in (fore&(z<53.2),shin&~foot): put('wrap',on&(out==K.index('coat'))); put('wrap',on&(out==K.index('shade'))&(lum>22)); put('wrapshade',on&(out==K.index('shade'))); put('wrap',on&(out==K.index('plate')))
    foot&=there; put('linenshade',foot&(out==K.index('rim')))
    # ---- drawings laid on
    sheet=np.asarray(Image.open(REF/'hollow-rem-parts.png')).astype(float)
    def tone_of(px, among):
        c2=np.array([PARTS[k] for k in among],float); d=((px[...,None,:]-c2)**2).sum(-1).argmin(-1); return np.array([K.index(k) for k in among])[d]
    PARTS=dict(ink=(10,6,11),shade=(28,21,29),coat=(76,62,79),blue=(112,98,136),linen=(196,178,183),blueshade=(60,50,75))
    def drawn(on, rect, u, v, among, inset=.05, v0=0., v1=1.):
        """on: texels. u 0..1 across the silhouette (0 is the left of the drawing), v 0..1 down. Each row of the drawing is stretched to its own outline."""
        X,Y,Wd,H=rect; a=sheet[Y:Y+H,X:X+Wd]; al=a[...,3]>200
        rows=np.where(al.any(1))[0]; left=np.array([al[i].argmax() if al[i].any() else 0 for i in range(H)],float); right=np.array([Wd-1-al[i][::-1].argmax() if al[i].any() else Wd-1 for i in range(H)],float)
        k=np.ones(9)/9; left=np.convolve(np.pad(left,4,'edge'),k,'valid'); right=np.convolve(np.pad(right,4,'edge'),k,'valid')
        vv=(v0+(v1-v0)*np.clip(v[on],0,1))*(H-1); i=np.clip(vv,6,H-7).astype(int)
        uu=inset+(1-2*inset)*np.clip(u[on],0,1); j=np.clip(left[i]+(right[i]-left[i])*uu,0,Wd-1).astype(int)
        out[on]=tone_of(a[i,j,:3],among)
    def across(val, on, lo, hi, bins=60):
        """val as a share of its extent at each height."""
        b_=np.clip(((z-lo)/(hi-lo)*bins).astype(int),0,bins-1); A=np.full(bins,1e9); B=np.full(bins,-1e9); np.minimum.at(A,b_[on],val[on]); np.maximum.at(B,b_[on],val[on])
        ok=A<1e8; k=np.arange(bins); A=np.interp(k,k[ok],A[ok]); B=np.interp(k,k[ok],B[ok])
        for _ in range(4): A=np.convolve(np.pad(A,1,'edge'),(.25,.5,.25),'valid'); B=np.convolve(np.pad(B,1,'edge'),(.25,.5,.25),'valid')
        at=np.clip((z-lo)/(hi-lo)*bins-.5,0,bins-1); a_,b2=np.interp(at,k,A),np.interp(at,k,B)
        return (val-a_)/np.maximum(.1,b2-a_)
    nx,ny=M[...,0],M[...,1]; body=(part[np.maximum(tri,0)]=='body')&there
    def wedges(on, u, v, shapes, tone='shade'):
        """Triangles of shadow, each three corners (u, v)."""
        hit=np.zeros_like(on)
        for a,b_,c_ in shapes:
            s=lambda p,q:(q[0]-p[0])*(v-p[1])-(q[1]-p[1])*(u-p[0]); k=[s(a,b_),s(b_,c_),s(c_,a)]
            hit|=((k[0]>=0)&(k[1]>=0)&(k[2]>=0))|((k[0]<=0)&(k[1]<=0)&(k[2]<=0))
        put(tone,on&hit)
    # the folds of a leg, seen from its side: 0 is the back of it, 1 the front. They hang from the hip, and gather over the band at the calf
    LEG=[((.16,-.05),(.34,-.05),(.40,.66)),((.66,-.05),(.80,-.05),(.52,.50)),((-.02,.62),(.02,.48),(.56,.80)),((.30,.99),(.96,.66),(.72,.99)),((1.02,.44),(1.02,.66),(.60,.58)),((-.02,.88),(.34,.92),(-.02,1.02))]
    INSIDE=[((.20,-.05),(.44,-.05),(.28,.60)),((.74,-.05),(.90,-.05),(.66,.56)),((1.02,.56),(1.02,.74),(.42,.82)),((.05,1.),(.58,.74),(.46,1.)),((-.02,.34),(-.02,.52),(.46,.64)),((1.02,.30),(1.02,.46),(.50,.44))]
    BEHIND=[((.24,-.05),(.40,-.05),(.34,.62)),((.66,-.05),(.80,-.05),(.72,.50)),((-.02,.56),(-.02,.72),(.52,.84)),((.44,1.),(1.02,.62),(.92,1.))]
    for side,sg in (('Right',-1),('Left',1)):
        leg=body&(W(side+'UpLeg',side+'Leg',side+'Foot')>.5)&(z>17.6)&(z<48)
        isblue=np.isin(out,[K.index('blue'),K.index('blueshade')])&((ny<-.2)|(y>4.5))&(z>37)
        v=(46-z)/(46-17.6); fr=across(-y,leg,16,48); xs=across(x,leg,16,48)
        front=(ny<-.55)&(y<-2.)
        outer=leg&~isblue&~front&(nx*sg>=-.15); inner=leg&~isblue&~front&(nx*sg<-.15); back=leg&~isblue&(ny>.66)
        put('coat',leg&~isblue&~front)
        wedges(outer&~back,fr,v,LEG); wedges(inner&~back,fr,v,INSIDE); wedges(back,xs,v,BEHIND)
        put('shade',leg&~isblue&(z<18.5))
        put('coat',leg&front&np.isin(out,[K.index('linen'),K.index('linenshade'),K.index('plate'),K.index('rim')]))
        # Under the bell of a sleeve his arm is in its shadow.
        arm=body&(W(side+'Arm',side+'ForeArm')>.5)&(x*sg>0)
        if side=='Right': arm&=(z<61.4)
        put('blue',arm&(z>58)&(z<70)&np.isin(out,[K.index('blueshade')]))
        put('shade',arm&(z>52.9)&(z<58))
    # ---- his back, with the crescent, out of the picture of it
    pic=np.asarray(Image.open(REF/'hollow-rem.png').convert('RGB').filter(ImageFilter.MedianFilter(5))).astype(float)
    trunk=body&(W('Hips','Spine','Spine1','Spine2','RightShoulder','LeftShoulder','Neck')>.55)
    on=trunk&(ny>.25)&(z>58.2)&(z<73.5)&(np.abs(x)<6.2)
    px,py=np.clip(676-x[on]/.1069*.97,0,1535).astype(int),np.clip(405-(z[on]-58.4)/.1069*1.02,0,1023).astype(int)
    q=pic[py,px]; L=q.mean(-1); out[on]=np.where(L>112,K.index('linen'),np.where(L>40,K.index('coat'),K.index('shade')))
    bad=trunk&(ny>.1)&np.isin(out,[K.index('plate'),K.index('rim'),K.index('blueshade')])&(z>59); put('coat',bad)
    on=body&(z>17)&(z<53.9)&((z<51)|((np.abs(x-3)<5)&(y<-6.5)))&(W('RightHand','LeftHand','RightForeArm','LeftForeArm')<.3); pale=on&np.isin(out,[K.index(k) for k in ('linen','linenshade','rim','plate')]); put('coat',pale)
    on=trunk&(z>53.6)&(z<58.6)&(y>-9.5); put('obi',on&np.isin(out,[K.index(k) for k in ('plate','rim','blue','linenshade')])); put('obishade',on&np.isin(out,[K.index('blueshade')]))
    # ---- the bands wound round shins and forearms: one dark line for each turn, a little askew, and some that cross it
    turnaz=np.arctan2(x-np.where(x<0,-6.6,6.6),-y)
    for on,base in ((shin&~foot&body,z),(fore&body&(z<53.2)&(z>42),z)):
        on=on&~np.isin(out,[K.index('linen'),K.index('linenshade')])
        put('wrap',on)
        a=(base+.30*np.sin(turnaz+.6))/1.35; f=a-np.floor(a); n=np.floor(a)
        put('shade',on&(f<.13))
        b=(base-.55*np.sin(turnaz-.4+n*1.7))/1.35; fb=b-np.floor(b); put('wrapshade',on&(fb<.07)&(n%2==0))
        put('wrapshade',on&(ny>.55)&(nx*x>-.4*abs(x)))
    # ---- the sides of his coat, under the arms: cloth and folds, not one patch of black
    side_=trunk&(z>58.8)&(z<72.5)&(np.abs(ny)<.80)&(np.abs(x)>3.2)&~np.isin(out,[K.index('linen'),K.index('linenshade'),K.index('blue')])
    u=np.clip((-y+5)/10,0,1); v=(72.5-z)/(72.5-58.8)
    put('coat',side_); wedges(side_,u,v,[((.10,-.02),(.34,-.02),(.24,.80)),((.52,.05),(.70,.0),(.60,.62)),((.0,1.02),(.40,1.02),(.22,.70)),((.55,1.02),(.95,1.02),(.80,.66))])
    out=np.asarray(Image.fromarray(out.astype(np.uint8)).filter(ImageFilter.ModeFilter(5))).astype(int)
    # the palette at last
    cur=C[out].astype(np.uint8)
    # spread the islands over their rims so that no seam shows
    fill=there.copy(); col=cur.astype(float)
    for _ in range(6):
        acc=np.zeros_like(col); n=np.zeros((N,N)); 
        for dy,dx in ((0,1),(0,-1),(1,0),(-1,0)):
            s=np.roll(fill,(dy,dx),(0,1)); acc+=np.roll(col,(dy,dx),(0,1))*s[...,None]; n+=s
        new=~fill&(n>0); col[new]=acc[new]/n[new][:,None]; fill|=new
    Image.fromarray(col.astype(np.uint8)).save(OUT/'corrupted_rem_paint.png',optimize=True)


def cloth():
    from PIL import Image, ImageDraw, ImageFilter
    im=Image.open(REF/'hollow-rem-parts.png').convert('RGBA'); Z=6
    W,H=512,768         # one cell of the atlas
    PAL=np.array([(10,7,10),(27,21,27),(72,59,71),(133,76,146),(88,48,100),(206,185,187),(158,137,145),(112,102,139)],float)
    def big(box):
        c=im.crop(box); a=c.getchannel('A'); rgb=Image.new('RGB',c.size,(10,7,10)); rgb.paste(c.convert('RGB'),mask=a.point(lambda v:255*(v>150)))
        return np.asarray(rgb.resize((c.width*Z,c.height*Z),3)).astype(float),np.asarray(a.resize((c.width*Z,c.height*Z),3)).astype(float)
    M=.045
    def sample(box, place, pal=None):
        """place(u,v) -> pixel of the sheet"""
        rgb,a=big(box); u,v=np.meshgrid((np.arange(W)+.5)/W,(np.arange(H)+.5)/H); u=(u-M)/(1-2*M); v=v/(1-M); x,y=place(u,v)
        i=((y-box[1])*Z).astype(int); j=((x-box[0])*Z).astype(int); ok=(i>=0)&(j>=0)&(i<a.shape[0])&(j<a.shape[1])
        i=np.clip(i,0,a.shape[0]-1); j=np.clip(j,0,a.shape[1]-1)
        c=rgb[i,j]; al=np.where(ok,a[i,j],0)>128
        D=((c[...,None,:]-PAL)**2).sum(-1)
        if pal: D[...,[i for i in range(len(PAL)) if i not in pal]]=1e9
        k=D.argmin(-1)
        return k,al
    def along(box, line):
        """line: (x,y,half width) from the root to the tips. v runs along it, u across."""
        p=np.array(line,float); s=np.concatenate([[0],np.cumsum(np.hypot(*np.diff(p[:,:2],axis=0).T))]); s/=s[-1]
        d=np.gradient(p[:,:2],s,axis=0); n=np.stack([d[:,1],-d[:,0]],1); n/=np.hypot(*n.T)[:,None]
        def place(u,v):
            f=lambda a: np.interp(v,s,a); q=(u-.5)*2*f(p[:,2]); return f(p[:,0])+f(n[:,0])*q,f(p[:,1])+f(n[:,1])*q
        return sample(box,place,(0,3,4))
    def strip(n):
        """One torn strip of his coat, its rear edge on the left: hard wedges of shadow, a violet lining along its front edge, a ragged violet border and black teeth."""
        rng=np.random.default_rng((5,11,23)[n]); z=3; w,h=W*z,H*z
        def torn(y0, y1, teeth, deep, lean=.35):
            """A ragged line from the front edge (right, height y0) to the rear one (left, y1): teeth of uneven size that point to the rear."""
            p=[]; xs=np.linspace(1.,0.,teeth+1)
            for i,(a,b) in enumerate(zip(xs,xs[1:])):
                wide=a-b; at=lambda x:y0+(y1-y0)*(1-x)**1.25; big=deep*rng.uniform(.55,1.25)
                p+=[(a-wide*.12,at(a)-big*.25),(a-wide*(.45+lean*.4),at(b)+big),(a-wide*(.62+lean*.3),at(b)+big*.25),(b+wide*.10,at(b)+big*.55*rng.uniform(.5,1.))]
            return p[:-1]+[(0.,y1)]
        m=.06; X=lambda u:(m+(1-2*m)*u)*w; Y=lambda v:v*h
        L=Image.new('L',(w,h),2); d=ImageDraw.Draw(L); al=Image.new('L',(w,h),0); e=ImageDraw.Draw(al)
        P=lambda pts:[(X(u),Y(v)) for u,v in pts]
        hem=torn((.74,.74,.80)[n],.94,(4,5,4)[n],.085)
        black=torn((.64,.66,.71)[n],.85,(4,5,5)[n],.05); violet=torn((.50,.52,.61)[n],.71,(4,5,4)[n],.055)
        d.polygon(P([(1,0)]+violet+[(0,0)]),fill=2)
        d.polygon(P(violet+[(0,1),(1,1)]),fill=3); d.polygon(P(black+[(0,1.),(1,1.)]),fill=1)
        # the lining that turns out along the front edge
        d.polygon(P([(1,.20),(1,.66),(.84,.60),(.93,.44)]),fill=3)
        for wedge in ([[(.30,0),(.52,0),(.20,.50)],[(.78,.10),(.92,.0),(.60,.46)]],[[(.20,-.02),(.40,-.02),(.30,.54)],[(.74,-.02),(.90,-.02),(.62,.50)],[(.0,.12),(.0,.40),(.16,.62)]],[[(.52,0),(.70,0),(.40,.52)],[(.90,.0),(.97,.0),(.80,.34)]])[n]: d.polygon(P(wedge),fill=1)
        out=P([(1,0)]+hem+[(0,0)]); e.polygon(out,fill=255)
        d.line(out,fill=0,width=int(7*z),joint='curve')
        L=L.resize((W,H),Image.Resampling.NEAREST); al=al.resize((W,H),Image.Resampling.LANCZOS).point(lambda v:255*(v>127))
        return np.asarray(L),al
    c=lambda X,Y,x0,y0,z: (x0+X/z,y0+Y/z)
    def rib(pts): return [(*c(X,Y,425,75,3),w/3) for X,Y,w in pts]
    cells=[strip(0),strip(1),strip(2),
           along((433,83,673,184),rib([(716,64,34),(640,60,36),(560,56,38),(480,84,44),(400,122,50),(300,140,62),(210,160,86),(120,205,110),(30,260,120)])),
           along((427,174,678,274),rib([(730,344,36),(650,338,40),(560,336,46),(470,368,54),(380,410,66),(290,455,84),(200,500,104),(110,545,112),(20,590,112)]))]
    A=np.zeros((H*2,W*4,4),np.uint8)
    def put(i,k,al):
        X,Y=i%4*W,i//4*H; A[Y:Y+H,X:X+W,:3]=PAL[k]; A[Y:Y+H,X:X+W,3]=np.asarray(al)
    for i,(k,al) in enumerate(cells):
        m=al if i<3 else Image.fromarray((al*255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.5)).point(lambda v:255*(v>127))
        put(i,k if i<3 else np.asarray(Image.fromarray(k.astype(np.uint8)).filter(ImageFilter.ModeFilter(5))),m)
    # a belt end: flat linen, one fold, and an end that was cut with one stroke
    L=Image.new('L',(W,H),5); d=ImageDraw.Draw(L); al=Image.new('L',(W,H),0); e=ImageDraw.Draw(al)
    e.polygon([(30,0),(482,0),(482,736),(30,640)],fill=255)
    d.polygon([(30,0),(482,0),(482,736),(30,640)],outline=0,width=34); d.polygon([(300,0),(352,0),(330,430)],fill=6); d.polygon([(120,668),(250,300),(200,690)],fill=6)
    put(5,np.asarray(L),al)
    # a sleeve: both halves alike, the lower side in the middle of the cell, the mouth at its foot. Long hard wedges, and the pale band with its line
    L=Image.new('L',(W,H),7); d=ImageDraw.Draw(L)
    def both(points, c):
        for s in (1,-1): d.polygon([(W/2+s*x*W/2,y*H*.94) for x,y in points],fill=c)
    both([(0,.16),(.34,.02),(.10,.86),(0,.90)],1); both([(.42,.30),(1.,.52),(.60,.46)],1); both([(.16,.88),(.62,.60),(.50,.88)],1); both([(.78,.88),(1.,.62),(1.,.88)],1); both([(.52,.0),(.72,.0),(.50,.24)],1)
    both([(0,.865),(1,.865),(1,1.02),(0,1.02)],5); both([(0,.845),(1,.845),(1,.872),(0,.872)],0); both([(.0,.885),(.30,.885),(.12,1.02),(0,1.02)],6)
    d.rectangle([0,int(H*.955),W,H],fill=1)
    put(6,np.asarray(L),Image.new('L',(W,H),255))
    al=Image.fromarray(A[...,3]); cellsink=Image.new('L',al.size)
    for j in range(2):
        for i in range(4):
            box=(i*W,j*H,(i+1)*W,(j+1)*H); q=al.crop(box).filter(ImageFilter.GaussianBlur(4)).point(lambda v:255*(v>26)); cellsink.paste(q,box)
    I=np.zeros((H*2,W*4,4),np.uint8); I[...,3]=np.asarray(cellsink); Image.fromarray(I).save(OUT/'corrupted_rem_cloth_ink.png',optimize=True)
    Image.fromarray(A).save(OUT/'corrupted_rem_cloth.png',optimize=True)


def finished():
    m=np.load(D/'cut.npz'); p,t,uv,w,part=(m[k] for k in ('p','t','uv','w','part'))
    # columns of the tails: degrees round from ahead, and the flap's outer side at each height
    q=p[t[(part=='flap')]].mean(1); more=p[t[(part=='body')]].mean(1)
    COL=np.array([46,92,138,104,142,177.]); H=np.array([51.,48.5,46.,43.,40.])
    rim=np.zeros((2,len(COL),len(H),3))
    for s,sg in enumerate((-1,1)):
        for i,c in enumerate(COL):
            for k,h in enumerate(H):
                pool=q if h<44 else more; on=(abs(pool[:,2]-h)<1.1)&(pool[:,0]*sg>0)
                a=np.degrees(np.arctan2(pool[on,0]*sg,-pool[on,1])); r=np.hypot(pool[on,0],pool[on,1]); near=abs(a-c)<9
                r=r[near&(r<17)]; R=r.max() if len(r) else np.hypot(*rim[s,i,k-1,:2])*1.05
                rim[s,i,k]=(sg*np.sin(np.radians(c))*R,-np.cos(np.radians(c))*R,h)
    # the sheets lie a little outside what they hang on, and go with it
    rad=rim*np.array((1,1,0)); rim+=rad/np.linalg.norm(rad,axis=-1,keepdims=True)*.55
    pv=np.unique(t[(part=='body')|(part=='flap')]); near=((rim[...,None,:]-p[pv])**2).sum(-1).argmin(-1); rimw=w[pv[near]]
    def ease(a): a=np.clip(a,0,1); return a*a*(3-2*a)
    on=part=='body'; used=np.unique(t[on]); new=np.full(len(p),-1); new[used]=np.arange(len(used))
    # Under the bell of the sleeve (corrupted_rem_garments.py) the model's own, closed one is drawn in.
    jn={str(n):v for n,v in zip(m['jn'],m['jp'])}; names=[str(n) for n in m['names']]
    for s in ('Right','Left'):
        a=jn[s+'Arm']; d=jn[s+'ForeArm']-a; d/=np.linalg.norm(d)
        arm=w[:,[names.index(s+k) for k in ('Arm','ForeArm')]].sum(1)
        along=(p-a)@d; off=p-a-along[:,None]*d; r=np.linalg.norm(off,axis=1)
        g=arm*ease((along-(6.5 if s=='Right' else 3.5))/3)*ease((17.5-along)/1.5)*ease((r-1.9)/.6)
        p=p-off*(g*np.clip(1-2.55/np.maximum(r,.1),0,1))[:,None]
    np.savez_compressed(OUT/'corrupted_rem_body.npz',p=p[used].astype(np.float32),t=new[t[on]].astype(np.int32),uv=uv[on].astype(np.float32),w=w[used],names=m['names'],jn=m['jn'],jp=m['jp'],rim=rim,rimw=rimw)


if __name__=='__main__':
    if 'bpy' in sys.modules:
        read()
    else:
        for step in (taken_apart,straightened,painted,cloth,finished):
            step()
