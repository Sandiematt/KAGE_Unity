# Gear on the sprite Kage: the contract

The spaces, joints, files and rules that the art tools and the game's code share. It was written for the run that made his armour, hair and helmets (SAN-261, 2026-12-25): the numbers in brackets are its tickets, the times are of that morning.

## What changed on the way

- 10:30 section 3: `UpLeg` joints are the drawn thighs, bind place (0, 0, -1.8) from the hips.
- 10:31 section 3: details painted on the cloth (lapel, folds, lines) have no depth of their own: no black bar over a breastplate.
- **2026-12-29, the owner's order: an armour replaces his dress and doesn't lie on it.** Section 4 has version 2 of the file, section 7b how the old dress comes off, section 10 `undress` and `outfit.py`. Where an older line says that his clothes show between the plates, it is out of date.
- 10:28 section 7: the hair in the game is `Sprites.HeadPiece`; `Sprites.Head` keeps its old meaning.
- 10:36 section 3: `Leg` joints are the drawn shins: a greave of 3 mm radius covers them.
- 11:10 section 3: in `BIND` knee and foot lie straight under the thigh joint, as the drawn legs do in the pose files. All eight armours are rebuilt with it.
- 10:47 section 4: gear stops at the deck like his body, by the kit, the proofs and the shader. Nothing to do for a model.
- 10:39 modelling: in HighKick, Roll and Death one looks into a breastplate from above or below. Its top and bottom are a dark hollow (ink or the deep value) with a rim of the plate's thickness, never a lid in the trim's colour. The same for the open ends of kote, suneate and shoulder guards.

## 1. The idea

Kage is drawn from sheets, one per weapon, 45 drawings a second. Armour and hair must not multiply those sheets. So:

- Every drawing of his is rendered again from the same pose **without hair** (a bald head, the "base jaw"), in the same place on the same sheet, with a **depth sheet** beside it and the **pose of his 18 joints**.
- Armour, hair and helmets are small **3D meshes authored in Blender/Python**, cel-shaded and inked like every fighter's equipment, bound to those joints.
- In the game a **dresser** draws the gear at the joints of the drawing on show, blends the body sheet over it by depth, and shows the result in place of the sprite. An arm in front of the chest covers the breastplate, a scarf lies over a collar, a far shoulder guard shows behind him: per pixel, with no layer lists.
- One small file per piece. A new armour costs no sheet.

What does not change: moves, timing, hit points, 45 drawings a second, the 768 px cell, his size 1.07, the ink contour, the layout of every sheet (`rect`, `anchor`, `drawings`, `starts`).

## 2. Cell space (everything below uses it)

Millimetres on Kage's Blender rig, exactly as `Tools/kage_combat` has them:

- **x**: depth. The camera looks along +x, so a **smaller x is nearer the camera**. His right side is the near one when he stands in profile.
- **y**: **-y is forward** (to the right in the picture).
- **z**: up. The origin is the foot pivot of the cell (0.5, 0.15).
- One cell (768 px, 5.12 world units) is `CELL_MM = 172/1.07 = 160.7477` mm, so 1 mm = 4.7777 px and 1 game metre = 49.24 mm.
- `u = 0.5 - y/CELL_MM`, `v = 0.15 + z/CELL_MM`.

All mathematics (skinning, chains, light) is done in this right-handed space, in Python and in C#, with the same formulas. Only the very last step maps it to clip space. Facing left mirrors the finished picture, so light and shading mirror with it.

## 3. The joints

18 joints in this order. In C#: `enum GearBone { Hips, Spine, Spine1, Spine2, Neck, Head, ArmR, ForeArmR, HandR, ArmL, ForeArmL, HandL, UpLegR, LegR, FootR, UpLegL, LegL, FootL }`. In Python: `BONES = ('Hips','Spine','Spine1','Spine2','Neck','Head','RightArm','RightForeArm','RightHand','LeftArm','LeftForeArm','LeftHand','RightUpLeg','RightLeg','RightFoot','LeftUpLeg','LeftLeg','LeftFoot')`.

- The place is `costume.position(bone)` in the finished drawing (after `rig.location`, so z = 0 is the deck). The turn is `costume.frame(bone)`: the rotation from the **upright frame** (+x his left, -y ahead, +z up). In the upright bind pose every turn is the identity.
- `RightForeArm`, `RightHand`, `LeftForeArm`, `LeftHand` carry the depth shift `KageCostume.shift` the drawing gave them (elbow .6 of it, hand all of it).
- **`RightUpLeg` and `LeftUpLeg` are the drawn thighs**, not the bones (decided 10:30, found by 16). The hakama is flat, near the plane of the hips, while the rig's thigh joints lie 7.7 mm to either side: a guard on them would vanish behind its own trouser leg. So: place = the drawn socket, `y, z` of `hip - up*1.8`, with `x = depth[j] + 4` (`depth` as `KageCostume.step` has it: the near leg about hip.x - 3.7, the far one hip.x - 2.0). Turn = the bone's own turn, swung so that the thigh points from that socket to the drawn knee **in the picture plane** (no slant in depth; its roll about the leg stays). Bind place of both: `(0, 0, -1.8)` from the hips. A guard of about 5 mm radius round that axis lies on the drawn cloth, behind the obi. The far leg shows its **inner** side to the camera: close a thigh guard all round.
- **`RightLeg` and `LeftLeg` are the drawn shins** (10:36, found by 17), for the same reason: place = the knee's y and z with `x = min(cuff.x, foot.x) + 0.3`; turn = the bone's own turn, swung so that the shin points from the knee to the foot in the picture plane. A greave of about 3 mm radius covers shin and laces in every pose. `Foot` is the bone as it is. **In the frames of `UpLeg` and `Leg` the drawn leg runs straight down (-Z)**, so `BIND` has the knee at `(0, 0, -29.2)` and the foot at `(0, 0, -47.9)` from the hips, on both sides (11:10, found by 11 and 13).
- **Head is the drawn head**, not the bone: its place is `skull - travel + Z*2.6` and its turn `costume.head`, as `crown()` uses them.

### pose file: `<manifest name without _anims.json>_pose.bytes`, beside the manifest

Little-endian. `'KPOS'`, int32 version 1, int32 bones (18), int32 clips. For each clip of the set's own: byte length and ASCII id, int32 images, then images x 18 x 7 int16: x, y, z in 1/100 mm, then the quaternion x, y, z, w times 32767. `images` is the manifest's `images`, same order. Borrowed clips are read from the lender's file.

### depth sheet: `Depth/<Clip>.png` in the set's folder

8-bit grey, half the width and height of the clip's sheet (rounded up), the same layout. 0 = he is not there. Otherwise `1 + round(254*clamp((x+45)/90,0,1))` with x in mm: small is near. It holds everything the bald drawing holds: weapon, scarf, ink contours. Rendered with one sample a pixel, so no value lies between two surfaces. Details painted on the cloth (lapel, gi folds, sleeve folds, lines on the trousers) are left out of it, so the cloth under them gives the depth and no black bar crosses a breastplate (10:31, found by 12). Every drawn pixel has a depth: gaps are filled from the nearest neighbour.

### manifest

Each image also gets the points of `ANCHORS` (eyes, hands, feet, knees, elbows, guard, scabbard, chest, hips; README "Points for effects") and `headAnchor: [u, v, degrees, hidden, flip]`: where the drawn head's frame is, its lean in the picture (0 upright, positive counter-clockwise), 1 if something of his is drawn over it, and 1 if he faces the other way (never for Kage today). A clip that has `headAnchor` is **bald** and needs a head piece. One that hasn't still has its old hair baked in and gets none: `kage_tachi` (Raiko no Tachi, never to be touched) and `kage_yari`.

In C#: `SpriteDrawing.headAnchor`, `SpritePoint.Head`, and `fighter.Sprites.Point(SpritePoint.Head, out at, out hidden)`.

## 4. Gear files

`Assets/Kage/Resources/Kage/Gear/Armor/<armour id>.bytes` and `Assets/Kage/Resources/Kage/Gear/Head/<hairstyle or helmet id>.bytes`, written by `gearkit.save()`. Under 2 MB each. Little-endian, strings are a byte length and UTF-8.

**Bind space**: the upright bind pose in cell space, measured from the bind place of the Hips. A piece fixed to one joint is authored in that joint's own upright frame (as `parts.py` models are), and the kit adds the joint's bind place.

```
'KGER'  int32 version (1 or 2)   string id   string kind ('armor' | 'head')
byte[3] rim colour sRGB, byte pad                      the rim light of this piece
  version 2 only:  byte flags (1 the old dress comes off, 2 the scarf has colours, 4 the boots have one)  byte[3] pad
                   5 x (byte[3] sRGB, byte pad)        the scarf's light, middle, shade and deep, and the boots
int32 virtualBones          each: string name, byte at, byte a, byte b, byte pad, float t
                            place = place(at), turn = slerp(turn a, turn b, t). Index 18, 19, ... (14 at most)
float3 x (18 + virtualBones)                           bind places, mm
int32 locks (16 at most)    each: float2 root (y,z), float2 tip (y,z)   mm in the head's frame
                            float stiffness, drag, most (radians it may swing), sweep, gust
int32 vertices              each: float3 place (bind mm), float3 normal (unit, shading), float3 hull (mm, the ink offset; zero = no contour)
                            byte4 colour sRGB+a, byte4 flags (unlit, rim, glow, spare; 0-255), byte4 bone, byte4 weight (sum 255), byte4 lock, byte4 lock weight
int32 indices               int32 each, triangles, counter-clockwise seen from outside
int32 cloths                each:
    string name  byte root (joint or virtual)  byte flags (1 floor, 2 keeps clear of the legs)  byte[2] pad
    float stiffness, drag, gravity, wind, lift, wave, waveHz, leash (mm)
    int32 chains            each: int32 nodes, float3 x nodes        bind mm
    int32 vertices          each: float3 place, float3 hull, byte4 colour, byte4 flags, byte chainA, byte chainB, byte2 pad, float sA, sB, wB
    int32 indices           int32 each
```

**A vertex**: `v' = sum w_i * (place_i + turn_i * (v - bind_i))`, where lock vertices first get `v += sum lw_k * (0, drift_k.y, drift_k.z)`.

**The deck** (10:47, found by 13). His own body is never drawn under the deck, so gear isn't either: after skinning (and after a cloth has moved), `v'.z = max(v'.z, deck + .22 + .48)`, and the place pushed out by the hull `z = max(z, deck + .22)`. `deck` is where the real floor lies in cell space: 0 while he stands or lies on it, and minus his height above it (in mm) while he is in the air, so nothing is squashed against thin air in a launch or a jump. In the shader it is `_Deck`; in the proofs 0 for every clip but Jump, Launched and the blows in the air, which have none.

**A cloth vertex** hangs on one or two chains. `s` runs 0 to 1 along a chain by node count. At `s` the bind chain has the point B and the tangent T, the moving one P and t, both flattened into the picture plane; n = X x t. With `d = v - B`: `v' = P + (d.x)X + (d.T)t + (d.N)n`, blended between chain A and B by `wB`. The hull offset turns the same way.

**Chains** move by `Chain.step` of `Tools/kage_combat/costume.py` (the guide is the bind chain carried by its root joint and bent by gravity, wind, wave and speed). The game steps them at 60 Hz with stiffness and drag converted from the 30 Hz the tables are written for: `k60 = 1 - sqrt(1-k)`, `drag60 = sqrt(drag)`, forces x 1/4. They run in world millimetres, so a dash, a jump and a turn move them.

## 5. The look

- **Two bands.** Light from `L = normalize(-.3,-.4,.6)`. `dot(N,L) > .332` keeps the colour, anything else is `x .55` in linear light. `unlit` keeps the colour everywhere. Facets are flat-shaded, as Blender's are.
- **Rim.** `R = normalize(-.25,.55,.80)`: light from behind and above. Where `dot(N,R) > .80` the colour goes to the piece's rim colour by `rim/255`. Bevel the upper and rear edges of a plate and give those facets `rim`, and the line is crisp.
- **Ink.** `.6 mm x .8 = .48 mm`, which is 2.29 px, colour `(4,3,3)`: the mesh pushed out by `hull`, front faces culled. Small details `.3` to `.45` nominal. Never a grey or coloured contour.
- **Flat art** (a crest, embroidery, lacing) is geometry .1 mm above the surface it lies on, `unlit` or lit, no texture. Under .1 mm the depth speckles.
- Colours are flat sRGB. Two or three values per material: base, a light plane, a deep plane. A saturated accent stays under a tenth of the figure.
- He stays Kage: black face, white eye, and the **scarf always on top** of everything at his neck, crimson or in the four colours of the armour. The scarf is in the body sheet and its depth keeps it there: leave it 8.5 mm toward the camera from the neck.
- No red belt and no ribbed charcoal trousers on any armour: they are the old dress.

## 6. Where his body is (mm, in each joint's upright frame, half widths)

From `KageCostume` in `dynamics.py`, which is the truth: read `torso`, `arm`, `hakama`, `sash`, `collar` before you model.

- **Trunk**: Hips +-6.6 wide, front 5.4, back 5.6; Spine1 7.1 / 6.2 / 6.1; Spine2 7.8 / 7.0 / 7.3; Neck 3.4. The drawn trunk is thinned to .6 in depth, and the lapel lies 5.2 nearer than the spine. A breastplate needs its near face at x of about -7 to -8.5.
- **Obi**: x = hip.x - 5.8 or nearer, from -2.2 to +5.2 up, 6.5 ahead and behind; the knot 1.35 nearer. It may lie over the armour, as an uwa-obi does.
- **Arms**: sleeve radius 2.7 to 4.2 from shoulder to elbow, forearm 2.3 to 1.55, fist about 5 x 5.
- **Legs**: the hakama is flat, its bell 8.4 to 8.8 mm either side of the leg at .87 of its length, closed by a band at half shin; the shin below is 1.9 to 2.45.
- **Head**: flat, 6.0 to 7.2 mm nearer than the skull.

## 7. The API the game offers

```csharp
// SpriteBridge (fighter.Sprites)
bool Dressed { get; }                                   // a dressed picture is on show
bool Point(SpritePoint p, out Vector2 at, out bool hidden)      // as before, now for Kage too, with SpritePoint.Head
bool Bone(GearBone b, out Vector2 at, out float angle, out float yaw)   // world place; its lean in the picture, degrees; its turn toward the camera, degrees
bool Gear(GearBone b, Vector3 mm, out Vector2 at)       // world place of a point given in the joint's upright frame
SpriteArmorAttachment Armor { get; }                    // null without armour gear
SpriteHeadAttachment HeadPiece { get; }                 // hair or helmet; null without one. (The old `Head`, skull and crown of a clip, keeps its name and its callers.)
// SpriteArmorAttachment
string Id; bool Seam(string cloth, int chain, float s, out Vector2 at); int Chains(string cloth);
```

`Assets/Kage/Scripts/Sprites/Gear/`: `SpritePose.cs`, `GearModel.cs`, `KageDresser.cs`, `SpriteArmorAttachment.cs` (03), `SpriteHeadAttachment.cs` (04), `GearCloth.cs` (05). Shaders in `Assets/Kage/Resources/Kage/Gear/`.

### How the dresser draws

Into a render texture at the sheet's density (4.7777 px/mm), 4x MSAA with its own depth buffer, sRGB, cleared to nothing: (1) the gear's ink pass and fill pass, depth on; (2) the body sheet's rect with premultiplied blending, writing `SV_Depth` from the depth sheet for every sample, depth test on. Gear behind him is covered by him with clean edges, gear in front of him stays. The resolved picture is shown by one quad in the sprite's place and order, with the flash, tint and alpha the sprite had. No gear, no pose or no depth: the plain sprite, as today.

## 7b. The old dress comes off

For a file of version 2 the body pass leaves pixels of the drawing out. `undress.py` is the text of the rule; `KageUndress.cs` and `Undress()` in `KageBody.shader` do the same, sum for sum.

1. **Colour** (sRGB, 0 to 255; g and b count as one, the greater). *Red*: `r > 1.6 cool + 9` and `cool < 62`. *Dark*: under 62 with less than 12 between its channels, or black on its way to red. *Steel*: anything his clothes never have. A pixel that is neither red nor dark stays.
2. **Place**: y and z from the pixel, x from the depth sheet at its middle. `volumes()` makes 14 capsules of the old cloth from the joints (shins and bands, thighs, calves, sleeves, trunk, seat), each with its nearest and farthest x, and 8 of what stays (boots, gloves, head, neck, grip, blade). Trouser legs were drawn flat, 4 mm before the `UpLeg` joint. The obi and its tails have a depth of their own, and so has the scabbard, whose curve is known.
3. **Red** goes in the belt, among the tails of the obi and on the shins. The scarf's tails lie on the plane x = -5.65 of the cell and its wrap 7.4 to 10.8 before the neck: that red takes the armour's colours by how red it was. Every other red is a weapon's and stays. So does a red inside the volume of the grip or the blade that has more than 29 of green, or more green than blue: his own red never has.
4. **Dark** goes inside a capsule of cloth, unless it is in one that stays, on the scabbard, or a contour (under 17) with steel or scarf three pixels from it.

If the drawings are ever made again with other clothes, these numbers have to follow `dynamics.py`.

## 8. Weapon effects

One class per weapon, one file per weapon: `Assets/Kage/Scripts/VFX/Weapons/<Name>Fx.cs`, a subclass of `WeaponFx` (`WeaponFx.cs`, exists now). The bank finds it by `WeaponId`. Ticket 07 calls the hooks from the fight. A hook you don't override keeps what the game does today. Shapes only your weapon needs go into `Vfx.<Name>.cs` beside it, as `public partial class Vfx`.

The craft rules, beside `docs/weapon-styles.md` and `.agents/skills/effekseer-vfx/references/`:

- **Three values**: a white-hot core, a saturated body, a dark ink rim or residue in **alpha blend**. Black in an additive layer draws nothing.
- **Time**: anticipation (small, on the weapon), a contact flash of 2 to 5 frames, a body that **changes shape**, secondary debris, a residue that fades. Nothing only scales and fades. Particles start fast and slow down.
- A weapon is recognised by silhouette, rhythm and motion, not by its colour.
- Effects hang on the **drawing** (`fighter.Sprites.Weapon(0..1)`, `.Contact`, `.Point(...)`), never on the hidden rig where a sprite is on show.
- Light blows small, heavy blows large. Nothing but a finisher or a rage art goes over about a third of the screen.
- What a broken-off move has put into the air is gone 8 frames later. `GameFeel.reduceFlash` dims flashes.
- Effekseer accents (`vfx/briefs/`, `vfx/src/`) play only in Play mode, so an effect must be whole without them.

## 9. Rage arts

Only the two Legendary weapons have one: **Reaper's Requiem** (`yamigama`) and **Earthsplitter** (`iwakudaki`). Special + Down with a full Rage bar, on the ground, with a foe. Everything else keeps throwing the kunai. The core (47) is `Assets/Kage/Scripts/Combat/RageArts/`: a `RageArt` base class with beats on a frame clock. It holds the world, spends the bar, frames the camera, shows the name band and the word, and hands blows to the fight. Each art is one file. The old arts are in git: `git show 10d121e9^:Assets/Kage/Scripts/Combat/RageArts/Fighter.Art.ReaperRequiem.cs` and its neighbours.

## 10. Writing armour: `Tools/armor_art/gear/<armour id>.py`

The kit (ticket 02) is `Tools/armor_art/gear/gearkit.py`. Write your model against this now; the kit follows it to the letter.

```python
from gearkit import *       # Gear, V, X, Y, Z, radial, and the math names sin cos tau pi radians hypot

def build():
    g = Gear('raiko_yoroi', rim='#ffd66e', paint=dict(iron='#1c1a22', ironlit='#35323f', irondeep='#0e0c12', gold='#d9a441'))
    do = g.solid()                                      # a Solid as in Tools/kage_combat/parts.py: loft, profile, cord, ring, plates, translate
    do.profile(V((0,0,0)), X, Y, [(-6,7.2,6.8,1), ...], ['iron','ironlit^',...], n=20, bevel=.4)
    g.rigid('Do', 'Spine1', do)                         # authored in that joint's own upright frame, mm
    g.bone('SodeR', at='RightArm', turn=('Spine2','RightArm',.4))      # a joint between two others: a shoulder guard follows the arm by four tenths
    g.rigid('Sode R', 'SodeR', sode)
    g.skin('Kusazuri 0', panel, {'Hips': 1, 'RightUpLeg': lambda p: max(0,min(1,-p.z/14))*.8})     # authored in bind space: mm from the hips
    g.art('Mon', 'Spine1', [(f,h),...], x=-8.7, paint='gold!')         # a flat shape in the picture plane of that frame: mm ahead, mm up; x its depth
    g.cloth('Coat tail', root='Hips', chains=[[(x,y,z),...],[...]],    # 1 to 4 lines from root to hem in the root joint's frame, 4 to 10 points each, front to back
            shapes=[('coat', [(a,s),...], 0), ('coatlit', [...], .15), ('gold!', [...], .3)],     # a: 0 on the first chain, 1 on the second ...; s: 0 root to 1 hem;
            line=.6, stiffness=.14, drag=.72, gravity=.05, wind=.05, lift=.3, wave=.07, waveHz=.8, leash=9, floor=True, legs=True)   # depth: mm nearer than the cloth
    g.mirror('Sode R', 'Sode L')                        # the same piece on his other side (Right and Left joints change places, x changes sign)
    return g
```

- **Paint marks**: a paint name may end in `!` (unlit), `^` (a rim facet, for the bevel that catches the back light) or `*` (glows: unlit, and the game may light it). `'gold!'`, `'iron^'`.
- `line=` is the nominal contour in mm (`.6`; details `.3` to `.45`; `0` none).
- A piece is one closed solid with a back, a rim and thickness. It is seen from the side, from the front (idle turns his chest 43 degrees, a guard 59) and from behind.
- `g.undress(scarf=('light','mid','shade','deep'), boots='boot')` makes it a whole outfit. Then it has to dress all of him from the neck to the boots; the parts for that are in `outfit.py`.
- Budget: 14,000 triangles and 2 MB a set. Cloth: at most 6 pieces, 14 chains.
- `python Tools/armor_art/gear/proof.py raiko_yoroi` saves the `.bytes` and draws the proof. Arguments: `--poses Idle:0,Run:6,Parry` (`Clip` alone is its middle drawing, `Clip:n` picture n), `--close` (chest and head large), `--head topknot`, `--silhouette` (black shapes at fight size), `--set KageOnikiri`, `--bare` (no gear, for comparison), `--blow` (cloth in a run's wind).

## 11. Writing hair: `Tools/hair_art/styles/<style id>.py`

Flat ink shapes in profile, as `Tools/kage_combat/head.py` holds them today, in its design units: x ahead, y **down**, 37.5 units to the mm, the eye at (954,766). The kit (ticket 04) is `Tools/hair_art/hairkit.py`.

```python
from hairkit import *        # resample, inset, stroke, flank and lens, as in head.py and costume.py

LOCKS = [((1045,625),(1146,752),22), ...]     # root, tip, half width at the root: what swings. 16 at most. A fourth field: dict(stiff=, drag=, most=, sweep=, gust=)
INK    = [polygon, ...]                       # the silhouette. The kit adds the ink rim of the contour's width round it
EDGE   = [...]     # '#cc1b2b' crimson rim band   HOT = [...]  '#ee3545' its brightest pieces   FLANK = [...]  '#85202b' the dark side of a lock
CORE   = [...]     # '#100c10' the black inside   PLANES = [...] '#21191c' charcoal planes       GLINTS = [...] '#33282c' cool sheen   STRANDS = [...] ink lines
FADE   = [...]     # only the undercut: the shaved temple
TAILS  = [dict(name='Tail', root=(700,820), links=9, step=3.2, widths=[...half widths in mm...], paint=('core','plane'), edge='edge', depth=.3,
               droop=.5, sag=.9, curl=-.4, wave=.12, waveHz=.9, stiff=.2, drag=.76, lift=.3)]       # ribbons, a ponytail, a mane: chains of their own, 6 at most
```

- Layers lie in that order, back to front, all at the head's depth (6.0 to 7.2 mm nearer than the skull). `TAILS` with a negative `depth` lie behind the scarf.
- The bald head under it (`BALD` in `head.py`, ticket 01) is a small ink skull with brow, eye, jaw and neck. A style covers the crown; what it leaves open is that skull. The eye stays free in every pose.
- `python Tools/hair_art/preview.py topknot` saves `Gear/Head/topknot.bytes` and draws the proof. Arguments: `--poses`, `--close`, `--armor raiko_yoroi`, `--silhouette`, `--all` (every style side by side), `--blow`.
