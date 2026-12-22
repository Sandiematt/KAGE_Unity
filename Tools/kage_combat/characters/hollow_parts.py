"""Shared Hollow lacquer, skin, eyes and ragged cloth (HollowPalette and HollowArt, sRGB).

Merge PAINT into the fighter's paint. In its Blender parts module import hollow_face
and set head.face to 'hollow_face'. Mount any headdress separately. torn_cloth takes
a centre line in mm, a width direction and a torn hem profile. Articulate the result
on the bone at the root. Keep the profile and path counts fixed through the clip.
"""
from math import cos, sin, tau

# Keep the palette importable by pack.py outside Blender.
PAINT = dict(
    seam=(4,3,5), ink=(10,8,16), shadow=(21,16,33), cloth=(33,26,54),
    mid=(44,35,70), lit=(58,45,92), wrap=(58,52,72), skin=(59,51,82),
    skin_dark=(35,30,49), mask=(107,99,130), mask_dark=(54,49,67),
    deep=(78,50,133), rim=(106,66,180), bright=(126,82,212),
    hot=(160,126,234), glow=(185,168,255), white=(236,230,255),
    steel_dark=(106,94,132), steel=(176,166,196))

# Height, half width, nose and nape. The cheek falls away sharply under the brow.
SKULL = [(-1,1.1,7.2,-4.8),(.2,2.9,7.9,-1),(3.6,5.4,9,4.8),
         (5,6.1,9.5,6.7),(7.4,6.6,9.1,7.4),(10,6.8,9.3,7.1),
         (13,6,7.7,6.1),(15.2,4,5.5,4),(16.2,1.8,2,1.6)]


def surface(sign, a, z, lift=0):
    from mathutils import Vector
    from costume import interp
    w, front, back = interp(SKULL,z)
    return Vector((sign*(w+lift)*sin(a), (back-front)/2-((front+back)/2+lift)*cos(a), z))


def hollow_face():
    """An empty jaw under a fractured visor. The light lives inside the socket."""
    from parts import Solid
    face, eyes = Solid(), Solid()
    face.loft([[surface(1,tau*i/24,z) for i in range(24)] for z,*_ in SKULL],
              lambda i,j: 'ink' if i<4 else 'cloth')
    for sign in (-1,1):
        # Brow arches above the temple and projects beyond the socket at the nose.
        rings = []
        for i in range(11):
            a = i*.143
            low = 4.85+2.25*a
            rings.append([surface(sign,a,z,d) for z,d in (
                (low,-.4),(low,.83),(low+.35,1.12),(10.2,1.05),
                (12.2,.87),(13.3,.52),(13.5,-.45))])
        face.loft(rings,lambda i,j: ('ink','deep','skin','lit','rim','cloth','shadow')[j])
        # Broken lower half of the mask, cut back from the eye into a hooked chin.
        face.loft([[surface(sign,a,z,d) for a,d in ((0,.72),(.18,.78),(.51,.35),(.85,.2),(.98,-.8),(0,-.8))]
                   for z in (-.9,2.7,4.25)],lambda i,j: ('rim','lit','mid','shadow','ink','ink')[j])
        # The eye narrows toward the temple. Its upper edge follows the slope of the brow.
        eyes.loft([[surface(sign,a,z,d) for z,d in ((lo,-.3),(lo,.55),(hi,.58),(hi,-.3))]
                   for a,lo,hi in ((.23,4.7,4.82),(.47,4.16,5.35),(.76,4.4,6.02),(1.09,6.6,6.74))],
                  lambda i,j:'white')
        # Raised vitreous seam. Facets keep the crack sharp in profile.
        path = [surface(sign,a,z,lift) for a,z,lift in
                ((.38,5.9,1.1),(.49,7.7,1.15),(.39,8.8,1.15),(.67,10.8,1.04),(.61,12.3,.88),(.81,13.3,.5))]
        eyes.cord(path,[.16,.39,.24,.33,.22,.06],'hot',n=6)
        eyes.cord([path[3],surface(sign,.98,11.1,1.05),surface(sign,1.17,12.25,.86)],
                  [.21,.14,.025],'glow',n=6)
    return face,eyes


def torn_cloth(path, across, widths, hem, tones=('cloth','mid','lit','rim')):
    """Closed, folded cloth. hem gives the fraction of length left at each cut across it."""
    from costume import sample
    from parts import Solid
    cloth = Solid()
    rings = []
    last = len(path)-1
    # Loft across the cloth, turning back along the lining. Each tooth has a full
    # thickness at its end, even where the adjacent columns end much earlier.
    for i,length in enumerate(hem):
        u = 2*i/(len(hem)-1)-1
        outer, inner = [], []
        for j in range(last+1):
            t = j*length/last
            p = sample(path,t)
            way = (sample(path,t+.02)-sample(path,t-.02)).normalized()
            normal = way.cross(across).normalized()
            wide = normal.cross(way)
            width = widths[0]+(widths[1]-widths[0])*t
            p += wide*u*width + normal*(width*(.18*cos(5*u+t)+.16*u*u))
            outer.append(p+normal*.42)
            inner.append(p-normal*.42)
        rings.append(outer+inner[::-1])
    def tone(i,j):
        if i==len(hem)-2:
            return tones[3]
        if j==last:
            return tones[0]
        return tones[(0,1,1,2,1,0,1,2)[i%8]]
    cloth.loft(rings,tone)
    return cloth
