using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>One depth of the picture: flat pieces, then their glow, then rings, then light over all of it. An empty one costs nothing.</summary>
    internal sealed class AkariLayer
    {
        internal readonly Ribbon under, glow, light;
        internal readonly AkariRingMesh rings;

        internal AkariLayer(string name, Transform parent, Vfx v, int order)
        {
            under = new Ribbon("Akari" + name + "Under", parent, MeshKit.Alpha, order);
            glow = new Ribbon("Akari" + name + "Glow", parent, v.AddHDR(1.3f), order + 1);
            rings = new AkariRingMesh("Akari" + name + "Rings", parent, order + 2);
            light = new Ribbon("Akari" + name + "Light", parent, v.AddHDR(1.9f), order + 3);
        }

        internal void Order(int order)
        {
            if (under.renderer.sortingOrder == order) return;
            under.renderer.sortingOrder = order;
            glow.renderer.sortingOrder = order + 1;
            rings.renderer.sortingOrder = order + 2;
            light.renderer.sortingOrder = order + 3;
        }

        internal void Begin() { under.Begin(); glow.Begin(); light.Begin(); rings.Begin(); }

        internal void End()
        {
            End(under); End(glow); End(light);
            rings.End();
        }

        static void End(Ribbon rib)
        {
            rib.End();
            bool any = rib.Count > 0;
            if (rib.renderer.enabled != any) rib.renderer.enabled = any;
        }

        internal void Free()
        {
            MeshKit.DestroySafe(under.mesh);
            MeshKit.DestroySafe(glow.mesh);
            MeshKit.DestroySafe(light.mesh);
            rings.Free();
        }
    }

    /// <summary>What ends an effect of hers before its time.</summary>
    internal enum AkariHold
    {
        /// <summary>Nothing: a contact, something that has left her.</summary>
        None,
        /// <summary>The move that made it is over, however it ended: what warns, and what belongs to her body.</summary>
        Move,
        /// <summary>She is struck.</summary>
        Struck,
        /// <summary>What it rides is gone.</summary>
        Follow,
    }

    internal delegate void AkariPainter(AkariStage s, RingFx x);

    /// <summary>One effect on show, with room for whatever its painter has to remember. Used again and again.</summary>
    internal sealed class RingFx
    {
        internal const int Kept = 24;

        internal AkariPainter paint;
        internal Fighter f;
        internal MoveDef move;
        internal AkariHold tie;
        internal RingTone tone;
        internal AkariLimb limb;
        internal bool both, real, heavy, begun, spent, spare;
        /// <summary>Where it was asked for, or where what it rides is now.</summary>
        internal Vector2 at;
        internal Vector2 from, dir, size, c_;
        internal Transform follow;
        /// <summary>From what it rides to where it was asked for: a cue rides her body as often as the ring itself.</summary>
        internal Vector2 off;
        /// <summary>Seconds it has been there, seconds it stays, seconds since the last frame.</summary>
        internal float t, life, dt;
        /// <summary>1, and down to 0 within 8 frames once what it was tied to has gone.</summary>
        internal float on;
        internal float seed, a, b, c;
        internal int n;
        internal string id;
        internal readonly Bead[] beads = new Bead[10];
        internal readonly Vector2[] was = new Vector2[Kept];
        internal int wasCount;

        /// <summary>0 at its beginning, 1 at its end.</summary>
        internal float U => Mathf.Clamp01(t / Mathf.Max(1e-4f, life));
        /// <summary>Frames of a sixtieth since it began.</summary>
        internal float F => t * 60f;
        internal float Side => dir.x < 0f ? -1f : 1f;

        /// <summary>Remembers where it is, the newest first.</summary>
        internal void Remember(Vector2 p)
        {
            for (int i = Mathf.Min(wasCount, Kept - 1); i > 0; i--) was[i] = was[i - 1];
            was[0] = p;
            wasCount = Mathf.Min(Kept, wasCount + 1);
        }

        internal void Clean(AkariPainter painter)
        {
            paint = painter;
            (f, move, follow, id) = (null, null, null, null);
            tie = AkariHold.None;
            tone = RingTone.Gold;
            limb = AkariLimb.FrontFist;
            both = real = heavy = begun = spent = spare = false;
            at = from = size = off = c_ = default;
            dir = Vector2.right;
            t = dt = a = b = c = 0f;
            life = 0.3f;
            on = 1f;
            n = wasCount = 0;
            seed = Random.Range(0f, 10f);
        }
    }

    /// <summary>
    /// Where everything of Akari's that the game draws comes together: four depths of the picture (on the deck, behind both fighters, about her, before everybody), one mesh for each kind of thing in each of them,
    /// and the effects that are on show. They are drawn after both fighters have been posed. Every effect is one of <see cref="Vfx"/>'s painters in Vfx.AkariRing*.cs; her aura draws here too.
    /// </summary>
    [DefaultExecutionOrder(290)]
    internal sealed class AkariStage : MonoBehaviour
    {
        const float Leaves = 8f / 60f;
        /// <summary>Her echo has a stage of its own, in violet.</summary>
        Vfx.Voices _voice;

        internal AkariLayer deck, behind, about, front;
        /// <summary>The dark that lies over the court when hers is the only light: over the street, under every mark on the deck.</summary>
        internal Ribbon dread;
        /// <summary>Seconds, standing still in a hit-stop. And seconds that do not.</summary>
        internal float time, realTime;
        readonly List<RingFx> _live = new(32);
        readonly Stack<RingFx> _rest = new(32);
        readonly List<AkariAura> _auras = new(2);
        readonly List<AkariHands> _hands = new(2);

        /// <summary>The one of <paramref name="v"/>, made on first use.</summary>
        internal static AkariStage Of(Vfx v)
        {
            if (v == null) return null;
            if ((Vfx.Hollow ? v.akariEchoStage : v.akariStage) is { } there && there != null) return there;
            var voice = Vfx.Hollow ? Vfx.Voices.HollowIvory : Vfx.Voices.Plain;
            using var _ = Vfx.As(voice);
            var go = new GameObject("AkariStage");
            go.transform.SetParent(v.transform, false);
            var s = go.AddComponent<AkariStage>();
            s.dread = new Ribbon("AkariDread", go.transform, MeshKit.Alpha, AkariAura.DreadOrder);
            s.deck = new AkariLayer("Deck", go.transform, v, AkariInk.FloorOrder);
            s.behind = new AkariLayer("Behind", go.transform, v, FightBuilder.FoeSortOrder - 34);
            s.about = new AkariLayer("About", go.transform, v, FightBuilder.FoeSortOrder + 6);
            s.front = new AkariLayer("Front", go.transform, v, Vfx.Order + 50);
            s._voice = voice;
            return Vfx.Hollow ? v.akariEchoStage = s : v.akariStage = s;
        }

        internal int Count => _live.Count;

        internal RingFx Add(AkariPainter painter, Fighter f, Vector2 at, float seconds, AkariHold tie = AkariHold.None, bool real = false)
        {
            var x = _rest.Count > 0 ? _rest.Pop() : new RingFx();
            x.Clean(painter);
            x.f = f;
            x.move = f != null && f.IsAttacking ? f.move : null;
            x.tie = tie == AkariHold.Move && x.move == null ? AkariHold.Struck : tie;
            (x.at, x.from, x.life, x.real) = (at, at, Mathf.Max(1f / 60f, seconds), real);
            x.dir = new Vector2(AkariBody.Facing(f), 0f);
            _live.Add(x);
            return x;
        }

        /// <summary>The newest effect of <paramref name="painter"/> that is still whole, or null.</summary>
        internal RingFx Find(AkariPainter painter, Fighter f)
        {
            for (int i = _live.Count - 1; i >= 0; i--) if (_live[i] is { spent: false } x && x.paint == painter && x.f == f) return x;
            return null;
        }

        /// <summary>Whether one of <paramref name="painter"/> was asked for on this very frame.</summary>
        internal bool Fresh(AkariPainter painter, Fighter f) => Find(painter, f) is { begun: false };

        /// <summary>Whether one of <paramref name="painter"/> rides <paramref name="what"/>.</summary>
        internal bool Riding(AkariPainter painter, Transform what)
        {
            if (what != null) foreach (var x in _live) if (x != null && x.paint == painter && x.follow == what) return true;
            return false;
        }

        /// <summary>Lets go of every effect of <paramref name="painter"/>: it leaves as if what it was tied to had gone.</summary>
        internal void End(AkariPainter painter, Fighter f)
        {
            foreach (var x in _live) if (x != null && x.paint == painter && x.f == f) x.spent = true;
        }

        internal AkariHands Hands(Fighter f)
        {
            foreach (var h in _hands) if (h.f == f) return h;
            for (int i = _hands.Count - 1; i >= 0; i--) if (_hands[i].f == null) _hands.RemoveAt(i);
            var made = new AkariHands(f);
            made.Step(0f);
            _hands.Add(made);
            return made;
        }

        /// <summary>An aura that wants to be drawn this frame.</summary>
        internal void Show(AkariAura aura) { if (!_auras.Contains(aura)) _auras.Add(aura); }

        /// <summary>A ring with the light it gives off, its far half on one layer and its near half on the other.</summary>
        internal void Ring(in RingPose p, AkariLayer far, AkariLayer near, float halo = 0.5f)
        {
            if (halo > 0f) AkariDraw.Halo(far, near, p, Mathf.Min(0.24f, 0.05f + p.r * 0.42f), halo);
            far.rings.Half(p, false);
            near.rings.Half(p, true);
        }

        /// <summary>
        /// A ring that is no ring of hers but the light of one: the shock of a blow, what gathers before it. Two thin circles and no metal, for whoever counts her ten must never find an eleventh.
        /// </summary>
        internal void Shock(in RingPose p, AkariLayer far, AkariLayer near, float strength = 1f)
        {
            float half = Mathf.Clamp(p.r * (p.band > 0f ? p.band : 0.3f) * 0.24f, 0.008f, 0.05f), a = p.alpha * Mathf.Clamp01(0.55f + strength);
            AkariDraw.Circle(far, near, p.at, p.axis, p.r, half, p.tone, a, 1.3f);
            AkariDraw.Circle(far, near, p.at, p.axis, p.r - half * 3.2f, half * 0.35f, p.tone, a * 0.8f, 0f);
        }

        void LateUpdate() { if (Application.isPlaying) Step(Time.deltaTime); }

        /// <summary>One frame of everything. Public to the pictures that are taken by hand.</summary>
        public void Step(float dt)
        {
            float real = Time.captureDeltaTime > 0f ? Time.captureDeltaTime : Time.unscaledDeltaTime;
            using var voice = Vfx.As(_voice);
            time += dt;
            realTime += real;
            foreach (var h in _hands) h.Step(dt);
            dread.Begin(); deck.Begin(); behind.Begin(); about.Begin(); front.Begin();
            foreach (var aura in _auras)
            {
                if (aura == null) continue;
                about.Order(aura.Order + 6);
                aura.Paint(this);
            }
            _auras.Clear();
            for (int i = 0; i < _live.Count; i++) if (!Run(_live[i], dt, real)) { _rest.Push(_live[i]); _live[i] = null; }
            _live.RemoveAll(Gone);
            dread.End();
            dread.renderer.enabled = dread.Count > 0;
            deck.End(); behind.End(); about.End(); front.End();
        }
        static readonly System.Predicate<RingFx> Gone = x => x == null;

        bool Run(RingFx x, float dt, float real)
        {
            x.dt = x.real ? real : dt;
            if (x.begun) x.t += x.dt; else x.dt = 0f;
            if (x.follow != null && x.follow.gameObject.activeInHierarchy)
            {
                if (!x.begun) x.off = x.at - (Vector2)x.follow.position;
                x.at = (Vector2)x.follow.position + x.off;
            }
            bool holds = !x.spent && x.tie switch
            {
                AkariHold.Move => AkariBody.Playing(x.f, x.move),
                AkariHold.Struck => x.f != null && !AkariBody.Reels(x.f),
                AkariHold.Follow => x.follow != null && x.follow.gameObject.activeInHierarchy,
                _ => true,
            };
            if (!holds) { x.spent = true; x.on -= real / (x.tie == AkariHold.Follow ? Leaves * 0.5f : Leaves); }
            if (x.t >= x.life || x.on <= 0f) return false;
            try { x.paint(this, x); }
            catch (System.Exception e) { Debug.LogException(e, this); return false; }      // it ends alone
            x.begun = true;
            return true;
        }

        void OnDestroy()
        {
            foreach (var layer in new[] { deck, behind, about, front }) layer?.Free();
            if (dread != null) MeshKit.DestroySafe(dread.mesh);
        }
    }

    public partial class Vfx
    {
        internal AkariStage akariStage, akariEchoStage;
    }
}
