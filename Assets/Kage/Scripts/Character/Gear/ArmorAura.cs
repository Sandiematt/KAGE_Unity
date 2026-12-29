using System.Collections.Generic;
using Kage.CombatLab;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Kage
{
    /// <summary>
    /// The light the two Legendary armours carry in a fight and in the Armory. This file holds what both share: the layers behind him, on the mantle
    /// and in front of him, the places of his picture they hang on, how lively the light is, and when it shows. What each armour draws is in
    /// ArmorAura.Yurei.cs and ArmorAura.Mugen.cs. On a sprite fighter it hangs on the drawing, on the old rig on the bones and the simulated cape.
    /// </summary>
    [DefaultExecutionOrder(240)]
    public sealed partial class ArmorAura : MonoBehaviour
    {
        /// <summary>The furthest a halo may reach from the middle of his head, metres at body scale 1, spikes and glow with it.</summary>
        internal const float HaloReach = 0.52f;
        /// <summary>The furthest anything but the halo may reach beyond his outline, metres.</summary>
        const float Beyond = 0.33f;

        static readonly Color Gold = new(1f, 0.57f, 0.18f);
        static readonly Color Champagne = new(1f, 0.94f, 0.77f);
        static readonly Color Violet = new(0.74f, 0.24f, 1f);
        static readonly Color Lilac = new(0.96f, 0.79f, 1f);

        // ---------------------------------------------------------------- what the armours draw
        // Each armour's file implements its own two. Without them the armour simply has no light. Names of an armour's own begin with its name.

        /// <summary>One frame of Yūrei's light on the drawing, in world metres. The layers are begun and empty.</summary>
        partial void DrawYurei();
        /// <summary>The same for Mugen.</summary>
        partial void DrawMugen();
        /// <summary>The light on the old rig, in the fighter's own space, as it was before he was drawn from sprites.</summary>
        partial void DrawYureiOnRig();
        partial void DrawMugenOnRig();

        // ---------------------------------------------------------------- the layers
        // Light is additive and lies over the ink of its own layer. Ink is alpha blended: anything dark belongs there. Black in a light layer draws nothing.
        // How alive the light is lies on the whole layer (Paint), so no drawing multiplies by it.
        Ribbon back, backInk, cloth, clothInk, front, frontInk;
        Ribbon[] layers;
        /// <summary>How far above white the light layers go.</summary>
        float glow = 1.55f;

        readonly List<Vector2> points = new(24);
        Fighter fighter;
        MaterialPropertyBlock tint;
        SpriteFighterView view;

        // ---------------------------------------------------------------- the clock
        /// <summary>Seconds on his own time, which a surge quickens. It stands still in a hit-stop.</summary>
        float time;
        /// <summary>Seconds since the last frame on his own time, not quickened: for what flies and falls.</summary>
        float delta;
        /// <summary>0 to 1: a dash, a parry, a rage art; .5 in an attack.</summary>
        float surge;
        /// <summary>0 while he stands about, 1 in a fight.</summary>
        float awake;
        /// <summary>Seconds since his last parry and since a foot last came down hard; that foot's place on the deck and its weight, 0 to 1.</summary>
        float sinceParry = Never, sinceStep = Never, stepWeight;
        Vector2 stepAt;
        /// <summary>True on the first frame after the light was out, in a new round or after a jump to another place: let go of what is in the air.</summary>
        bool fresh = true;
        const float Never = 99f;

        float alive = 1f, calm;
        int parries;

        public ArmorAuraKind Kind { get; private set; }
        internal bool PreviewInput { get; set; }

        /// <summary>
        /// Gives <paramref name="f"/> the light of the armour he puts on, or takes it off him in this call. Call it again whenever his armour changes.
        /// </summary>
        public static ArmorAura AttachIfLegendary(Fighter f, string armorId)
        {
            if (f == null) return null;
            f.TryGetComponent<ArmorAura>(out var aura);
            var design = ArmorDesigns.Get(armorId);
            var kind = design?.aura ?? ArmorAuraKind.None;
            if (kind == ArmorAuraKind.None)
            {
                if (aura != null)
                {
                    aura.Kind = kind;
                    aura.enabled = false;
                    aura.Hide();
                }
                return null;
            }
            if (aura == null) aura = f.gameObject.AddComponent<ArmorAura>();
            if (aura.Kind != kind)
            {
                aura.Hide();
                HideWire(f, design);
                aura.Rest();
                aura.parries = f.ParriesMade;
            }
            aura.fighter = f;
            aura.Kind = kind;
            aura.enabled = true;
            return aura;
        }

        // Standalone rigs and portraits use the painted arc. On a fighter the animated halo replaces it.
        static void HideWire(Fighter f, ArmorDesign design)
        {
            var wire = f.rig?.Bone(B.Head).Find($"Armor_{design.look}_HaloFrame");
            if (wire != null) wire.gameObject.SetActive(false);
        }

        /// <summary>Puts out the painted arc of an armour whose light is on, on a rig that got its parts after the light.</summary>
        internal static void HidePaintedHalo(Fighter f)
        {
            if (f.TryGetComponent<ArmorAura>(out var aura) && aura.Kind != ArmorAuraKind.None && ArmorDesigns.Get(f.Character?.armor) is { } design) HideWire(f, design);
        }

        void Rest()
        {
            time = surge = awake = calm = delta = 0f;
            sinceParry = sinceStep = Never;
            alive = 1f;
            following = false;
        }

        void LateUpdate()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
            Tick(Time.deltaTime);
        }

        /// <summary>
        /// Draws the light round him as he is now, <paramref name="dt"/> seconds after the last call, once his picture is drawn. Unity's frames do it by
        /// themselves; a gallery that steps him by hand calls it.
        /// </summary>
        public void Tick(float dt)
        {
            if (Kind == ArmorAuraKind.None || fighter == null || fighter.rig == null || !fighter.rig.enabled || !fighter.rig.gameObject.activeInHierarchy ||
                fighter.rig.VisibleAlpha <= 0f || (fighter.Sprites != null ? !Worn : fighter.rig.ArmorCape == null))
            {
                Hide();
                return;
            }
            Make();
            if (fighter.Sprites != null) OnDrawing(dt * fighter.WorldTimeScale);
            else OnRig(dt);
        }

        /// <summary>
        /// Draws the light at once as it is after <paramref name="seconds"/> at rest, whole and without a surge, on the picture as it stands: for a portrait
        /// that is taken in the frame it is set up in. Works in edit mode. Every renderer is a child of the fighter.
        /// </summary>
        public void Still(float seconds)
        {
            const float Step = 1f / 30f;
            Rest();
            if (fighter != null) parries = fighter.ParriesMade;
            fresh = true;
            // what flies has to have flown there, so its last second is played
            int steps = Mathf.Clamp(Mathf.CeilToInt(seconds / Step), 1, 40);
            time = Mathf.Max(0f, seconds - steps * Step);
            still = true;
            for (int i = 0; i < steps; i++) Tick(Step);
            still = false;
        }
        bool still;

        // ---------------------------------------------------------------- on the drawing
        /// <summary>
        /// The armour this light belongs to is on the picture on show. His drawings with Raiko no Tachi and the yari wear none, and what he wears may have
        /// changed since he was given his light.
        /// </summary>
        bool Worn => fighter.Sprites.Dressed && fighter.Sprites.Armor is { } armour && ArmorDesigns.Get(armour.Id)?.aura == Kind && !Blinked;

        bool Blinked
        {
            get
            {
                if (view == null) view = fighter.Sprites.Body.GetComponentInParent<SpriteFighterView>(true);
                return view != null && view.Blinked;
            }
        }

        void OnDrawing(float dt)
        {
            Feel(dt);
            Follow(dt);
            if (alive <= 0f) { Hide(); return; }
            int own = fighter.rig.baseOrder, behind = Mathf.Min(own, FightBuilder.FoeSortOrder) - 32;
            // over his picture, under the ink of his blows (KageInk) and every impact
            Stand(behind - 1, behind, own + 2, own + 3, own + 4, own + 5, true);
            Paint(alive * fighter.rig.VisibleAlpha);
            Begin();
            if (Kind == ArmorAuraKind.Void) DrawMugen();
            else DrawYurei();
            End();
            fresh = false;
        }

        // How lively the light is: quiet while he stands about, awake in a fight, and a surge with a dash, a parry and a rage art.
        void Feel(float dt)
        {
            var state = fighter.state;
            bool ko = state == FState.KO || fighter.health <= 0f;
            alive = Mathf.MoveTowards(alive, ko && !still ? 0f : 1f, dt * (ko ? 1.8f : 6f));

            if (fighter.ParriesMade > parries) { sinceParry = 0f; surge = 1f; }
            else sinceParry += dt;
            parries = fighter.ParriesMade;
            float target = ko || still ? 0f :
                           state == FState.Ultimate || state == FState.Dash || DashHeld ? 1f :
                           state == FState.Attack ? 0.5f : 0f;
            surge = Mathf.MoveTowards(surge, target, dt * (target > surge ? 9f : 2.4f));

            bool busy = !still && (surge > 0f || state is not (FState.Idle or FState.Walk or FState.Crouch or FState.Intro or FState.Victory or FState.Land));
            calm = busy ? 0f : calm + dt;
            awake = Mathf.MoveTowards(awake, busy || calm < 1.6f && awake > 0f ? 1f : 0f, dt * (busy ? 4f : 0.8f));

            delta = dt;
            time += dt * (1f + 1.4f * surge);
        }

        bool DashHeld => PreviewInput
            ? KeyBindings.Held(GameAction.Dash, Keyboard.current, Gamepad.current)
            : fighter.DashInputActive;

        // ---------------------------------------------------------------- his places in the picture, world metres
        // A drawing changes 45 times a second and moves a point by a centimetre or two each time. The places are eased against his own body, so a dash, a
        // jump and a turn take them along at once, and only the trembling goes. The shake of an impact is laid on after.
        struct Place { public Vector2 at; public bool hidden; }
        const int PHead = 0, PChest = 1, PHips = 2, PFootR = 3, PFootL = 4, Places = 5;
        readonly Place[] places = new Place[Places];
        readonly bool[] lifted = new bool[2];
        bool following;
        float face = 1f;
        Vector2 shake, body, axis = Vector2.up;

        /// <summary>The middle of his head, his breastbone and the middle of his hips.</summary>
        Vector2 Head => places[PHead].at + shake;
        Vector2 Chest => places[PChest].at + shake;
        Vector2 Hips => places[PHips].at + shake;
        /// <summary>His right boot, the one nearer the camera when he faces right, or his left, just over its sole; and the middle between them.</summary>
        Vector2 Foot(bool right) => places[right ? PFootR : PFootL].at + shake;
        Vector2 Feet => (places[PFootR].at + places[PFootL].at) * 0.5f + shake;
        /// <summary>Something of his is drawn in front of his head: nothing should shine there over the picture.</summary>
        bool HeadHidden => places[PHead].hidden;
        /// <summary>1 when he faces right, -1 when he faces left.</summary>
        float Face => face;
        /// <summary>The line of his body in the picture, hips to chest: up while he stands, level when he lies. Ahead is square to it, on the side he faces.</summary>
        Vector2 Up => axis;
        Vector2 Ahead => new Vector2(axis.y, -axis.x) * face;
        /// <summary>1 for Kage as he always is. Multiply sizes by it.</summary>
        float Scale => fighter.Sprites != null ? fighter.Sprites.Scale * (2.98f / 1.9f) : 1f;
        /// <summary>The height light lies on the ground at, and how far his lower boot is above it.</summary>
        float Deck => fighter.rig.groundY + 0.013f;
        float Lift => Mathf.Max(0f, Mathf.Min(places[PFootR].at.y, places[PFootL].at.y) - fighter.rig.groundY - FootRests * Scale);
        const float FootRests = 0.04f, FootLifts = 0.11f, FootLands = 0.065f;      // metres of the boot's point above the deck: planted, off it, down again

        /// <summary>
        /// The two half axes of a ring round his head. It stands behind him upright, and never goes under the deck: the lower his head, the flatter it
        /// lies, until he is on his back and it is a pool of light round his head.
        /// </summary>
        void Ring(float radius, out Vector2 middle, out Vector2 across, out Vector2 over)
        {
            middle = Head;
            float room = middle.y - Deck;
            across = new Vector2(radius * face, 0f);
            over = new Vector2(0f, Mathf.Clamp(room, 0.18f * radius, radius));
            middle.y = Mathf.Max(middle.y, Deck + over.y);
        }

        /// <summary>The place, kept out of the ground.</summary>
        Vector2 OverDeck(Vector2 at) => new(at.x, Mathf.Max(at.y, Deck));

        void Follow(float dt)
        {
            var sprites = fighter.Sprites;
            var rig = fighter.rig;
            shake = rig.PaintOffset;
            float turned = Mathf.Sign(sprites.Facing);
            Vector2 now = (Vector2)fighter.transform.position + new Vector2(sprites.Slide * rig.facing, 0f);
            // a blow that holds his picture lets the body move on under it
            Vector2 carried = rig.PaintingHeld && following ? Vector2.zero : now - body;
            if (!rig.PaintingHeld || !following) body = now;
            bool jumped = !following || carried.sqrMagnitude > 1.6f * 1.6f;
            if (jumped) { fresh = true; sinceStep = Never; }

            for (int i = 0; i < Places; i++)
            {
                ref var place = ref places[i];
                Find(i, out var at, out place.hidden);
                at -= shake;
                if (i >= PFootR && !jumped) Tread(i - PFootR, at);
                if (jumped) { place.at = at; continue; }
                place.at += carried;
                if (turned != face) place.at.x = 2f * body.x - place.at.x;
                float off = (at - place.at).magnitude / Mathf.Max(0.1f, Scale);
                float ease = Mathf.Lerp(0.06f, 0.012f, Mathf.Clamp01((off - 0.03f) / 0.17f));      // seconds: slow for a tremor, at once for a leap
                place.at = Vector2.Lerp(place.at, at, 1f - Mathf.Exp(-dt / ease));
            }
            face = turned;
            following = true;
            sinceStep += dt;
            Vector2 line = places[PChest].at - places[PHips].at;
            if (line.sqrMagnitude > 0.0025f) axis = line.normalized;
        }

        static readonly SpritePoint[] Points = { SpritePoint.Head, SpritePoint.Chest, SpritePoint.Hips, SpritePoint.FootR, SpritePoint.FootL };
        static readonly GearBone[] Bones = { GearBone.Head, GearBone.Spine2, GearBone.Hips, GearBone.FootR, GearBone.FootL };
        const float SkullUp = 0.10f, SkullAhead = 0.025f;       // metres from the head's joint, at the foot of the skull, to its middle

        // The point of the drawing, or the joint when the manifest hasn't got the point. A dressed picture always has its joints.
        void Find(int place, out Vector2 at, out bool hidden)
        {
            var sprites = fighter.Sprites;
            bool joint = sprites.Bone(Bones[place], out var bone, out float lean, out _);
            if (!sprites.Point(Points[place], out at, out hidden)) at = bone;
            if (place != PHead || !joint) return;
            float a = lean * Mathf.Deg2Rad;
            Vector2 up = new(-Mathf.Sin(a), Mathf.Cos(a));
            at += (up * SkullUp + new Vector2(up.y, -up.x) * (SkullAhead * Mathf.Sign(sprites.Facing))) * Scale;
        }

        // A foot that was off the deck comes down on it.
        void Tread(int foot, Vector2 at)
        {
            float height = (at.y - Deck) / Mathf.Max(0.1f, Scale);
            if (height > FootLifts) lifted[foot] = true;
            else if (lifted[foot] && height < FootLands)
            {
                lifted[foot] = false;
                float weight = fighter.state switch
                {
                    FState.Land or FState.Down => 1f,
                    FState.Attack or FState.Dash or FState.Ultimate => 0.8f,
                    FState.Run or FState.Skid => 0.6f,
                    _ => 0.25f,
                };
                var place = new Vector2(at.x, Deck);
                if (sinceStep < 0.1f)       // both feet of a landing are one step, between them
                {
                    stepAt = (stepAt + place) * 0.5f;
                    stepWeight = Mathf.Max(stepWeight, weight);
                    return;
                }
                (sinceStep, stepAt, stepWeight) = (0f, place, weight);
            }
        }

        // ---------------------------------------------------------------- the seams of the mantle
        /// <summary>The cloth of the armour's gear file the old drawing's light runs on, and where a seam is asked for without a name.</summary>
        const string Mantle = "Mantle";
        bool missed;

        /// <summary>
        /// A place on a seam of the armour's cloth: its name and chain as the gear file has them, 0 at the root to 1 at the hem. It moves as smoothly as the
        /// cloth does. A cloth the armour hasn't got gives a line from his shoulder down behind him, and says so once.
        /// </summary>
        Vector2 Seam(string cloth, int chain, float s)
        {
            var armour = fighter.Sprites.Armor;
            if (armour != null && armour.Seam(cloth, chain, s, out var at)) return at;
            if (armour != null && !missed && chain >= armour.Chains(cloth))
            {
                missed = true;
                Debug.LogWarning($"ArmorAura: {armour.Id} has no cloth \"{cloth}\" with a chain {chain}. Its light runs on a line of its own.");
            }
            Vector2 root = Vector2.Lerp(Hips, Chest, 1.15f) - Ahead * (0.10f * Scale), hem = Hips - Ahead * ((0.34f + 0.10f * chain) * Scale) - Up * (0.52f * Scale);
            return OverDeck(Vector2.Lerp(root, hem, s) - Ahead * (Mathf.Sin(s * Mathf.PI) * 0.10f * Scale));
        }

        /// <summary>A place on the mantle's seam, on the drawing or on the old rig's simulated cape.</summary>
        Vector2 Hang(int chain, float s) =>
            fighter.Sprites != null ? Seam(Mantle, chain, s) : Local(fighter.rig.ArmorCape.SeamPoint(chain, s));

        // ---------------------------------------------------------------- on the old rig
        void OnRig(float dt)
        {
            var rig = fighter.rig;
            bool ko = fighter.state == FState.KO || fighter.health <= 0f;
            alive = Mathf.MoveTowards(alive, ko ? 0f : rig.VisibleAlpha, dt * 2f);
            if (fighter.ParriesMade > parries) surge = 1f;
            parries = fighter.ParriesMade;
            float target = DashHeld || fighter.state is FState.Dash or FState.Ultimate ? 1f :
                           fighter.state == FState.Attack ? 0.65f : 0f;
            surge = Mathf.MoveTowards(surge, ko ? 0f : target, dt * (target > surge ? 7f : 2.8f));
            time += delta = dt;
            face = rig.facing;
            if (alive <= 0f) { Hide(); return; }
            // The luminous threads lie over the coat, underneath the face and the near arm.
            int behind = Mathf.Min(rig.baseOrder, FightBuilder.FoeSortOrder) - 32, over = rig.baseOrder + 239;
            Stand(behind - 1, behind, over - 1, over, over, over, false);
            Paint(alive);
            Begin();
            if (Kind == ArmorAuraKind.Void) DrawMugenOnRig();
            else DrawYureiOnRig();
            End();
            fresh = false;
        }

        Vector2 Local(Vector2 world) => transform.InverseTransformPoint(world + fighter.rig.PaintOffset);

        Vector2 Pin(B bone, float x, float y) => Local(fighter.rig.World(bone,
            KageModel.P(x, y) - fighter.rig.def.pivot[(int)bone]));

        /// <summary>What both armours wear on the old rig: the halo, the two sweeps round the coat, the light on the ground and the motes.</summary>
        void OrnamentsOnRig()
        {
            // Match the painted HaloFrame in the head's bind pose, including flips and impact offsets.
            Vector2 center = Pin(B.Head, 899, 144);
            Halo(center, Pin(B.Head, 760, 144) - center, Pin(B.Head, 899, 5) - center);
            Orbit(Pin(B.Hips, 870, 422));
            // Ground stays on the stage during jumps; the reflection fades as the boots lift.
            Vector2 feet = (Pin(B.FootN, 824, 811) + Pin(B.FootF, 944, 811)) * 0.5f;
            feet.y = transform.InverseTransformPoint(new Vector3(0f, 0.013f, 0f)).y;
            Footlight(feet, Mathf.Max(0f, fighter.Pos.y));
        }

        // ---------------------------------------------------------------- what both wore on the old rig
        /// <summary>Two engraved rails, revolving lozenges and four spikes round a head, on two half axes.</summary>
        void Halo(Vector2 center, Vector2 xAxis, Vector2 yAxis)
        {
            bool spirit = Kind == ArmorAuraKind.Spirit;
            Color edge = spirit ? Gold : Violet;
            Color core = spirit ? Champagne : Lilac;
            Vector2 Radial(float angle) => xAxis * Mathf.Cos(angle) + yAxis * Mathf.Sin(angle);
            float rotation = time * (spirit ? 0.39f : -0.32f);
            float pulse = 0.89f + 0.11f * Mathf.Sin(time * 2.1f);
            float light = pulse * (0.90f + 0.10f * surge);
            const int steps = 88;
            Vfx.SoftBlob(back, center, xAxis.magnitude * 1.35f, yAxis.magnitude * 1.35f,
                         edge.WithA(light * 0.13f), 0.45f, 40);
            // Two engraved rails enclose a band of slowly revolving lozenges.
            for (int rail = 0; rail < 2; rail++)
            {
                float radius = rail == 0 ? 0.872f : 1f;
                for (int i = 0; i <= steps; i++)
                {
                    Vector2 ray = Radial(i * (2f * Mathf.PI / steps));
                    Color metal = edge.WithA(light * (rail == 0 ? 0.68f : 0.94f));
                    float w = rail == 0 ? 0.007f : 0.012f;
                    back.Add(center + ray * (radius - w), center + ray * (radius + w), metal, metal);
                }
                back.Break();
            }
            for (int i = 0; i < 32; i++)
            {
                float a = rotation * 0.27f + i * (2f * Mathf.PI / 32f);
                Vector2 ray = Radial(a), tangent = Radial(a + Mathf.PI * 0.5f);
                Vector2 p = center + ray * 0.936f;
                Color ink = edge.WithA(light);
                if (i % 2 == 0)
                {
                    float span = spirit ? 0.022f : 0.032f;
                    back.AddTriangle(p + ray*0.038f, p - tangent*span, p - ray*0.036f, core.WithA(light), ink, ink);
                    back.AddTriangle(p + ray*0.038f, p - ray*0.036f, p + tangent*span, ink, ink, core.WithA(light));
                }
                else
                    back.AddTriangle(p - ray*0.026f, p + tangent*0.024f, p + ray*0.029f, ink, ink, ink);
            }
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI * 0.5f;
                Vector2 ray = Radial(a), tangent = Radial(a + Mathf.PI * 0.5f);
                Vector2 p = center + ray;
                Color enamel = edge.WithA(light), hot = core.WithA(light);
                float spike = i == 1 ? 0.29f : 0.15f;
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector2 wing = tangent * (0.042f * side);
                    back.AddTriangle(p + ray*spike, p + wing, p, enamel, enamel, hot);
                    back.AddTriangle(p - ray*0.12f, p, p + wing, enamel, hot, enamel);
                    back.AddTriangle(p + tangent*(0.104f*side), p + ray*0.023f, p - ray*0.023f, enamel, hot, enamel);
                }
                Glint(back, p, i == 1 ? 0.065f : 0.038f, hot);
            }
            for (int i = 0; i <= steps; i++)
            {
                float angle = i * (2f * Mathf.PI / steps);
                Vector2 ray = Radial(angle);
                float wave = 0.5f + 0.5f * Mathf.Cos(angle - rotation - 2.3f);
                float highlight = wave * wave * wave;
                float width = (0.006f + 0.014f * highlight) * pulse;
                Color ink = Color.Lerp(edge, core, highlight * (spirit ? 0.90f : 0.46f))
                    .WithA(light * (0.28f + 0.70f * highlight));
                back.Add(center + ray * (1f - width), center + ray * (1f + width), ink, ink);
            }
            back.Break();

            // The gold lights orbit continuously. The violet charge runs a short jagged arc, then goes dark.
            float beat = Mathf.Repeat(time + 0.18f, 1.92f);
            float flicker = Mathf.Clamp01(1f - Mathf.Abs(beat - 0.22f) / 0.22f);
            float head = rotation + (spirit ? 2.3f : beat * 4.4f);
            for (int i = 0; i < (spirit ? 3 : 1); i++)
            {
                float energy = light * (spirit ? (0.65f + 0.35f * flicker) / (1f + i * 0.6f) : flicker);
                if (energy < 0.01f) continue;
                points.Clear();
                for (int j = 0; j <= 14; j++)
                {
                    float u = j / 14f;
                    float a = head + i * 2.35f - (1f - u) * (spirit ? 0.40f : 0.86f);
                    float kink = spirit ? 0f : 0.043f * Mathf.Sin(j * 2.24f + Mathf.Floor(beat * 21f));
                    points.Add(center + Radial(a) * (1f + kink));
                }
                Vfx.SoftLine(back, points, 0.002f, 0.016f, edge.WithA(energy));
                Vfx.SoftLine(back, points, 0.001f, 0.006f, core.WithA(energy));
                Glint(back, points[points.Count - 1], (spirit ? 0.020f : 0.031f) * (1f + flicker * 0.3f), core.WithA(energy));
            }
        }

        /// <summary>Two sweeps round his hips.</summary>
        void Orbit(Vector2 waist)
        {
            bool spirit = Kind == ArmorAuraKind.Spirit;
            Color edge = spirit ? Gold : Violet;
            Color core = spirit ? Champagne : Lilac;
            Vector2 hem = Hang(1, 0.85f);
            Vector2 center = Vector2.Lerp(waist, hem, 0.30f);
            float radius = Mathf.Clamp(Mathf.Abs(hem.x - waist.x) * 0.60f + 0.23f, 0.38f, 0.64f);
            // Two tapered sweeps pass alternately behind and in front of the lower coat.
            for (int side = 0; side < 2; side++)
            {
                Ribbon layer = side == 0 ? back : cloth;
                layer.Break();
                for (int j = 0; j <= 30; j++)
                {
                    float u = j / 30f;
                    float a = (side + u) * Mathf.PI;
                    float x = Mathf.Cos(a);
                    float y = Mathf.Sin(a) * (0.16f + 0.04f * Mathf.Cos(time * 1.32f))
                            + x * (0.14f + 0.07f * Mathf.Sin(time * 1.32f));
                    Vector2 pos = center + new Vector2(Face * x * radius, y);
                    float wave = 0.5f + 0.5f * Mathf.Cos(a - time * 1.63f);
                    float weight = (0.23f + 0.77f * wave * wave) * Mathf.Sin(Mathf.PI * u);
                    float w = weight * (spirit ? 0.014f : 0.009f) * (1f + surge * 0.35f);
                    layer.Add(pos - Vector2.up * w, pos + Vector2.up * w,
                              edge.WithA(weight * 0.50f), core.WithA(weight * 0.84f));
                }
                layer.Break();
            }
        }

        /// <summary>The light on the ground under his feet: two rings and a flame to either side. It fades as his boots leave the deck.</summary>
        void Footlight(Vector2 feet, float lift)
        {
            bool spirit = Kind == ArmorAuraKind.Spirit;
            Color edge = spirit ? Gold : Violet;
            Color core = spirit ? Champagne : Lilac;
            float shine = Mathf.Clamp01(1f - lift / 0.75f) * (0.72f + 0.18f * surge + 0.10f * Mathf.Sin(time * 2.1f));
            Vfx.SoftBlob(back, feet, 0.49f, 0.057f, edge.WithA(shine * 0.42f), 0.02f, 36);
            Vfx.SoftBlob(back, feet, 0.33f, 0.013f, core.WithA(shine * 0.56f), 0.04f, 32);
            if (shine <= 0.01f) return;
            for (int side = -1; side <= 1; side += 2)
            {
                float wind = Mathf.Sin(time * 1.7f + side) * 0.065f;
                Vector2 P(float x, float y) => feet + new Vector2(x * side, y);
                Color shadow = (spirit ? new Color(0.47f, 0.37f, 0.46f) : new Color(0.32f, 0.10f, 0.43f)).WithA(shine * 0.75f);
                Stroke(P(0.27f,0.02f), P(0.77f,0.03f), P(0.45f,0.17f+wind), P(0.70f,0.30f+wind),
                       0.031f, shadow, edge.WithA(shine * 0.70f));
                Stroke(P(0.39f,0.03f), P(0.70f,0.06f), P(0.58f,0.23f+wind), P(0.75f,0.18f+wind),
                       0.010f, shadow, core.WithA(shine * 0.82f));
            }
            for (int ring = 0; ring < 2; ring++)
            {
                for (int j = 0; j <= 64; j++)
                {
                    float a = j * (2f * Mathf.PI / 64f);
                    Vector2 ray = new(Mathf.Cos(a) * (ring == 0 ? 0.54f : 0.42f),
                                      Mathf.Sin(a) * (ring == 0 ? 0.060f : 0.044f));
                    Vector2 p = feet + ray;
                    Vector2 n = new Vector2(Mathf.Cos(a) * 0.11f, Mathf.Sin(a)).normalized * 0.0037f;
                    float sweep = Mathf.Cos(3f * a + time * 1.8f);
                    Color ink = Color.Lerp(edge, core, 0.5f + 0.5f * sweep).WithA(shine * (0.75f + 0.24f * sweep));
                    back.Add(p - n, p + n, ink, ink);
                }
                back.Break();
            }
            Glint(back, feet + Vector2.down * 0.06f, 0.037f, core.WithA(shine));
        }

        /// <summary>Eight motes that rise off the mantle.</summary>
        void Motes()
        {
            for (int i = 0; i < 8; i++)
            {
                float age = Mathf.Repeat(time * (0.67f + i * 0.021f) + i * 0.38197f, 1f);
                Vector2 p = Hang(i % 2, Mathf.Repeat(i * 0.618f, 1f));
                p.x += Face * (i % 3 == 0 ? 1f : -1f) * (0.16f + age * 0.35f);
                p.y += age * (0.35f + 0.018f * i);
                Color color = Kind == ArmorAuraKind.Void ? Lilac : Gold;
                float intensity = Mathf.Sin(age * Mathf.PI);
                Glint(back, p, 0.014f + surge * 0.006f, color.WithA(intensity));
                if (i % 2 == 0)
                    back.AddTriangle(p + new Vector2(-0.006f, 0.028f), p + Vector2.right * 0.004f,
                                         p - Vector2.up * 0.005f, color.WithA(0f), color.WithA(intensity), color.WithA(intensity));
            }
        }

        // ---------------------------------------------------------------- brushes
        /// <summary>A star of light with four points, on the mantle unless another layer is named.</summary>
        void Glint(Vector2 p, float size, Color color) => Glint(cloth, p, size, color);

        static void Glint(Ribbon layer, Vector2 p, float size, Color color)
        {
            Vfx.SoftBlob(layer, p, size * 0.36f, size, color, 0.12f, 8);
            Vfx.SoftBlob(layer, p, size * 0.8f, size * 0.24f, color, 0.12f, 8);
        }

        /// <summary>A brushstroke along a curve, <paramref name="width"/> to either side at its middle and pointed at its ends.</summary>
        static void Stroke(Ribbon layer, Vector2 a, Vector2 b, Vector2 c, Vector2 d, float width, Color left, Color right)
        {
            layer.Break();
            for (int j = 0; j <= 24; j++)
            {
                float u = j / 24f, v = 1f - u;
                Vector2 p = v*v*v*a + 3f*v*v*u*b + 3f*v*u*u*c + u*u*u*d;
                Vector2 n = Vector2.Perpendicular(v*v*(b-a) + 2f*v*u*(c-b) + u*u*(d-c)).normalized;
                n *= width * Mathf.Sin(u * Mathf.PI);
                layer.Add(p - n, p + n, left, right);
            }
            layer.Break();
        }

        void Stroke(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float width, Color left, Color right) => Stroke(backInk, a, b, c, d, width, left, right);

        // ---------------------------------------------------------------- the layers
        void Make()
        {
            if (layers != null) return;
            tint = new MaterialPropertyBlock();
            backInk = new Ribbon("ArmorAura_Ink", transform, MeshKit.Alpha, 0);
            back = new Ribbon("ArmorAura_Back", transform, MeshKit.Additive, 0);
            clothInk = new Ribbon("ArmorAura_ClothInk", transform, MeshKit.Alpha, 0);
            cloth = new Ribbon("ArmorAura_Cloth", transform, MeshKit.Additive, 0);
            frontInk = new Ribbon("ArmorAura_FrontInk", transform, MeshKit.Alpha, 0);
            front = new Ribbon("ArmorAura_Front", transform, MeshKit.Additive, 0);
            layers = new[] { backInk, back, clothInk, cloth, frontInk, front };
        }

        // Puts the layers in their order, and on the world's own metres or in the fighter's space.
        void Stand(int inkBehind, int behind, int inkOnCloth, int onCloth, int inkInFront, int inFront, bool world)
        {
            (backInk.renderer.sortingOrder, back.renderer.sortingOrder) = (inkBehind, behind);
            (clothInk.renderer.sortingOrder, cloth.renderer.sortingOrder) = (inkOnCloth, onCloth);
            (frontInk.renderer.sortingOrder, front.renderer.sortingOrder) = (inkInFront, inFront);
            Vector3 size = transform.lossyScale;
            foreach (var layer in layers)
            {
                var t = layer.renderer.transform;
                if (world)
                {
                    t.SetPositionAndRotation(new Vector3(0f, 0f, transform.position.z), Quaternion.identity);
                    t.localScale = new Vector3(1f / size.x, 1f / size.y, 1f);
                }
                else
                {
                    t.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                    t.localScale = Vector3.one;
                }
            }
        }

        // How alive the light is, on every layer: the drawings never need to fade themselves.
        void Paint(float alpha)
        {
            foreach (var layer in layers)
            {
                bool ink = layer == backInk || layer == clothInk || layer == frontInk;
                float bright = ink ? 1f : glow;
                tint.SetVector(MeshKit.PropColor, new Vector4(bright, bright, bright, alpha));
                layer.renderer.SetPropertyBlock(tint);
            }
        }

        void Begin()
        {
            foreach (var layer in layers) layer.Begin();
        }

        void End()
        {
            foreach (var layer in layers)
            {
                layer.End();
                layer.renderer.enabled = layer.Count > 0;
            }
        }

        void Hide()
        {
            fresh = true;
            following = false;
            if (layers == null) return;
            foreach (var layer in layers) layer.renderer.enabled = false;
        }

        void OnDisable() => Hide();

        void OnDestroy()
        {
            if (layers == null) return;
            foreach (var layer in layers)
            {
                MeshKit.DestroySafe(layer.mesh);
                if (layer.renderer != null) MeshKit.DestroySafe(layer.renderer.gameObject);
            }
        }
    }
}
