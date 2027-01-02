"""Corrupted Rem's paints and his ink. Needs Blender.

Two flat bands with one hard step between them, never a gradient, and paints that take no light at all. Every colour of his is here: nobody mixes one of his own elsewhere.
"""
import numpy as np
import bpy
from costume import srgb

INNER, OUTER = .30, .72         # mm: the thin lines inside him, and the one strong contour round the whole of him
STEP = .37                      # how much light a place needs to get the light band (look.py has the same)

# name: (light band, shade band)
CEL = dict(
    hakama=('#3E323A','#261F29'), gi=('#392E35','#221B22'), wrap=('#3F323A','#281F27'), shin=('#3C2F37','#261F29'), glove=('#392F36','#261F25'), sandal=('#4A3D44','#2A2229'), sole=('#55464C','#33292F'), strap=('#67555B','#473A40'),
    skin=('#C1A496','#95857D'), ivory=('#F2E6DB','#D2C5BD'), hair=('#F1E2D7','#D2C5BD'), forelock=('#2B2329','#1A151A'), violet=('#784585','#552F60'), rope=('#E6DACF','#BFB0A8'), gold=('#E6BE76','#A67B3F'),
    sash=('#5C3E82','#402760'), sashdeep=('#33204C','#281A3C'), sashlit=('#7A3A8E','#572A68'), sashlitdeep=('#461C58','#351342'), chitin=('#3E323A','#221C21'), void=('#2B2231','#16111A'), tatter=('#2A2228','#171217'), mask=('#F3E8F6','#CFC0D8'), ring=('#784585','#552F60'),
)
# what gives light itself, or swallows it: the same from every side
FLAT = dict(
    half='#241D27', bruise='#46295F', bone='#F3E8F6', bonedim='#CFC0D8', bonerim='#B58BE6', crack='#2B1244',        # the corrupted half of his face; the Hollow mask, its shade, its violet rim and its cracks
    chitin_dark='#221C21', void_dark='#16111A', rim='#75646F', ringlight='#9C5AAA', ringdark='#43234D',
    spirit='#E3ACFA', flare='#D47CFA', dusk='#69318D', abyss='#30163E', penumbra='#492057',
    linen='#F2E6DB', linen_low='#D2C5BD', linen_fold='#9E8C88', linen_dark='#6F5B64', linen_mauve='#8A727B', gilt='#E6BE76', gilt_low='#A67B3F', gilt_high='#F7DFA2',
    line='#0D090D', black='#141115', white='#FAF6F3', vein='#F1DEFF', glow='#A855F7', haze='#9D4EDD', core='#F5E6FF', iris='#B04BFF', socket='#5B21B6', hole='#050307', corona='#FAF0FF', slash='#F2EAF2',
)


def rgb(h):
    return srgb(tuple(int(h[i:i+2],16) for i in (1,3,5)))


class Paints:
    """The materials, each made when it is first asked for."""
    def __init__(self):
        self.made = {}

    def __call__(self, name, double=True):
        if name not in self.made:
            self.made[name] = self.flat(name) if name in FLAT else self.cel(name)
        return self.made[name]

    def hull(self, name='line'):
        """An outline: the far side alone of a grown copy. name may be any flat paint, glow for a vein with a violet edge."""
        key = 'hull '+name
        if key not in self.made:
            m = self.made[key] = self.flat(name,key)
            m.use_backface_culling = True
        return self.made[key]

    @staticmethod
    def blank(name):
        m = bpy.data.materials.new('Rem '+name)
        m.use_nodes = True
        t = m.node_tree
        t.nodes.clear()
        out, glow = t.nodes.new('ShaderNodeOutputMaterial'), t.nodes.new('ShaderNodeEmission')
        t.links.new(glow.outputs[0],out.inputs[0])
        return m, t, glow, out

    def flat(self, name, key=None):
        m, _, glow, _ = self.blank(key or name)
        glow.inputs[0].default_value = (*rgb(FLAT[name]),1)
        return m

    def step(self, tree):
        """1 where the light band is. The attribute tone of a point (-1 to 1) pushes it: +1 is always light, -1 always shade. The attribute soft is a normal of its own, in the world."""
        nodes, link = tree.nodes, tree.links.new
        def math_(op, a, b):
            n = nodes.new('ShaderNodeMath')
            n.operation = op
            for i,v in enumerate((a,b)):
                if isinstance(v,(int,float)):
                    n.inputs[i].default_value = v
                else:
                    link(v,n.inputs[i])
            return n.outputs[0]
        soft, tone, real = nodes.new('ShaderNodeAttribute'), nodes.new('ShaderNodeAttribute'), nodes.new('ShaderNodeNewGeometry')
        soft.attribute_name, tone.attribute_name = 'soft', 'tone'
        size = nodes.new('ShaderNodeVectorMath')
        size.operation = 'LENGTH'
        link(soft.outputs['Vector'],size.inputs[0])
        pick = nodes.new('ShaderNodeMix')
        pick.data_type = 'VECTOR'
        put = [i for i in pick.inputs if i.enabled]
        link(math_('GREATER_THAN',size.outputs['Value'],.1),put[0])
        link(real.outputs['Normal'],put[1])
        link(soft.outputs['Vector'],put[2])
        diffuse, lit = nodes.new('ShaderNodeBsdfDiffuse'), nodes.new('ShaderNodeShaderToRGB')
        diffuse.inputs['Color'].default_value = (1,1,1,1)
        link(next(o for o in pick.outputs if o.enabled),diffuse.inputs['Normal'])
        link(diffuse.outputs[0],lit.inputs[0])
        return math_('GREATER_THAN',math_('ADD',lit.outputs[0],math_('MULTIPLY',tone.outputs['Fac'],1.2)),STEP)

    def cel(self, name):
        m, t, glow, _ = self.blank(name)
        mix = t.nodes.new('ShaderNodeMix')
        mix.data_type = 'RGBA'
        put = [i for i in mix.inputs if i.enabled]
        t.links.new(self.step(t),put[0])
        put[2].default_value, put[1].default_value = ((*rgb(c),1) for c in CEL[name])
        t.links.new(next(o for o in mix.outputs if o.enabled),glow.inputs[0])
        return m

    def printed(self, key, light, shade=None, cut=False):
        """A paint that is a picture (paths of PNG files), laid on by the part's uv. shade: the same picture as the shade band has it; without one the picture takes no light.
        cut: what is clear in the picture is not there. An outline does not know of it: cut the mesh itself (corrupted_rem_cut.py) where the edge wants ink."""
        if key in self.made:
            return self.made[key]
        m, t, glow, out = self.blank(key)
        self.made[key] = m
        def picture(path):
            n = t.nodes.new('ShaderNodeTexImage')
            n.image, n.interpolation, n.extension = bpy.data.images.load(str(path),check_existing=True), 'Cubic', 'EXTEND'
            return n
        first = picture(light)
        colour = first.outputs[0]
        if shade:
            mix = t.nodes.new('ShaderNodeMix')
            mix.data_type = 'RGBA'
            put = [i for i in mix.inputs if i.enabled]
            t.links.new(self.step(t),put[0])
            t.links.new(picture(shade).outputs[0],put[1])
            t.links.new(colour,put[2])
            colour = next(o for o in mix.outputs if o.enabled)
        t.links.new(colour,glow.inputs[0])
        if cut:
            clear, both, hard = t.nodes.new('ShaderNodeBsdfTransparent'), t.nodes.new('ShaderNodeMixShader'), t.nodes.new('ShaderNodeMath')
            hard.operation = 'GREATER_THAN'
            hard.inputs[1].default_value = .5
            t.links.new(first.outputs[1],hard.inputs[0])
            t.links.new(hard.outputs[0],both.inputs[0])
            t.links.new(clear.outputs[0],both.inputs[1])
            t.links.new(glow.outputs[0],both.inputs[2])
            t.links.new(both.outputs[0],out.inputs[0])
        return m


def normals(v, f):
    """Normals of the points of a triangle or quad mesh, as numpy arrays."""
    n = np.zeros_like(v)
    cross = np.cross(v[f[:,1]]-v[f[:,0]],v[f[:,2]]-v[f[:,0]])
    for k in range(f.shape[1]):
        np.add.at(n,f[:,k],cross)
    return n/np.maximum(np.linalg.norm(n,axis=1,keepdims=True),1e-9)
