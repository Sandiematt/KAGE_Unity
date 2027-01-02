using UnityEngine;

namespace Kage
{
    public sealed partial class AkariAura
    {
        // ------------------------------------------------------------------------------------------------ the colours of each phase

        static readonly Color[] Edge = { KMath.Hex("#FF8CC4"), KMath.Hex("#FF2E5E"), KMath.Hex("#FF1540") };
        /// <summary>The engraving of the rings about her: they attack nobody, so they have none of the five colours.</summary>
        static readonly Color[] Metal = { KMath.Hex("#FFB0D4"), KMath.Hex("#FF8FAE"), KMath.Hex("#FF6C86") };

        Color Of(Color[] of) => Vfx.Violet(_level <= 1f ? Color.Lerp(of[0], of[1], _level) : Color.Lerp(of[1], of[2], _level - 1f));

        // ------------------------------------------------------------------------------------------------ what it is made of

        const int Ten = 10;

        GameObject _root;
        Vfx _for;

        void Show(Vfx v)
        {
            if (_root != null && _for == v) { if (!_root.activeSelf) _root.SetActive(true); return; }
            Release();
            _for = v;
            _root = new GameObject("AkariAura");
            _root.transform.SetParent(v.transform, false);
            Kindle();
            _placed = false;
        }

        void Hide() { if (_root != null && _root.activeSelf) _root.SetActive(false); Rings = 0; }

        void Release()
        {
            if (_root == null) return;
            PutOut();
            MeshKit.DestroySafe(_root);
            _root = null;
        }

        // ------------------------------------------------------------------------------------------------ where it is

        readonly Bead[] _rings = new Bead[Ten];
        readonly float[] _there = new float[Ten];
        Bead _heart;
        bool _placed;
        float _turn;
        int _called = -1;                       // the ring of the Judgment that comes next

        static readonly int[] Leaves = { 7, 2, 6, 3, 8, 1, 5, 4, 9, 0 };        // the order in which the rings of the arch go, from its feet up

        /// <summary>Her rings start from her wrists again: she has let more of them go.</summary>
        void Scatter()
        {
            for (int i = 0; i < Ten; i++)
            {
                if (_there[i] > 0.5f) continue;
                _rings[i].Put(AkariBody.At(_f, i % 2 == 0 ? AkariLimb.FrontFist : AkariLimb.RearFist));
            }
        }

        void Follow(float dt, bool gone)
        {
            if (gone) return;
            float face = AkariBody.Facing(_f);
            Vector2 heart = AkariBody.Chest(_f);
            if (!_placed || (_heart.at - heart).sqrMagnitude > 4f)
            {
                _placed = true;
                _heart.Put(heart);
                for (int i = 0; i < Ten; i++) _rings[i].Put(Goal(i, face, out _, out _));
            }
            _heart.Follow(heart, 4f, dt);
            _turn += dt * Turns * face;
            int floating = AkariRings.Floating[Phase], away = Mathf.Max(0, AkariRings.Away(_f)), here = _spent ? 0 : Mathf.Max(0, floating - away);
            _called = -1;
            Rings = _alive > 0.5f && _grown > 0.4f ? here : 0;
            for (int i = 0; i < Ten; i++)
            {
                bool stays = !_spent && i < floating && (Phase == 2 ? (_requiem ? Beat(i, face) >= away : Leaving(i) >= floating - here) : i < here);
                if (_requiem && stays && Beat(i, face) == away && _f.move != null && _f.move.id != Judgment) _called = i;
                float was = _there[i];
                _there[i] = Mathf.MoveTowards(was, stays ? 1f : 0f, dt / (stays ? 0.3f : 0.07f));
                // one that comes home comes off her hand
                if (was <= 0f && _there[i] > 0f && !_requiem) _rings[i].Put(AkariBody.At(_f, i % 2 == 0 ? AkariLimb.FrontFist : AkariLimb.RearFist));
                _rings[i].Follow(Goal(i, face, out _, out _), _requiem ? 6f + 0.7f * i : AkariBeads.Lag(i % 5, 5) * 0.75f, dt);
            }
        }

        static int Leaving(int ring) { for (int i = 0; i < Ten; i++) if (Leaves[i] == ring) return i; return 0; }

        /// <summary>Which beat of the Judgment a ring of the arch is: they are called three places on each time (AkariFight.Halo has the same order), counted from the side he is on.</summary>
        static int Beat(int ring, float face) => (face > 0f ? Ten - 1 - ring : ring) * 3 % Ten;

        // two ribbons round her: where their middles are above her chest, how wide, how far they are tilted, how open they are to us
        static readonly Vector2[] Middle = { new(0.02f, 0.42f), new(0f, -0.62f) };
        static readonly float[] Wide = { 0.98f, 1.06f }, Tilt = { -17f, 15f }, Open = { 0.3f, 0.27f };

        /// <summary>Degrees a second that her rings go round her in the second phase: once in ten seconds, slow enough to look past.</summary>
        const float Turns = 36f;

        float Tight => 1f - 0.05f * _pull;

        /// <summary>Where a ring wants to be, what it turns about, and how near to us it is (below 0: behind her).</summary>
        Vector2 Goal(int i, float face, out Vector3 axis, out float near)
        {
            float breath = 0.5f * Mathf.Sin(_t * 1.1f + i * 0.9f);
            if (Phase == 2)
            {
                // the arch: from beside one shoulder over her head to the other. In the Judgment it is a crown over the whole court
                float share = i / (Ten - 1f), up = KMath.Apply(Ease.InOutCubic, _lift), deg = Mathf.Lerp(Mathf.Lerp(206f, 168f, up), Mathf.Lerp(-26f, 12f, up), share) + 1.6f * breath * (1f - up), r = Mathf.Lerp(1.12f * Tight + 0.02f * breath, 1.7f, up);
                Vector2 d = KMath.Dir(deg), middle = Vector2.Lerp(_heart.at + new Vector2(-face * 0.1f, 0.42f), _f.Pos + Vector2.up * 1.2f, up);
                axis = new Vector3(d.x, d.y, 0.62f + 0.12f * breath);
                near = -1f;
                return middle + new Vector2(d.x * r, d.y * r * Mathf.Lerp(1.06f, 1f, up));
            }
            int band = i % 2;
            float at = _turn * (band == 0 ? 1f : -0.86f) + 180f * (i / 2) + 40f * band;
            Vector3 p = AkariBeads.Round(_heart.at + new Vector2(Middle[band].x * face, Middle[band].y), at, Wide[band] * Tight, Tilt[band] * face, Open[band]);
            near = p.z;
            Vector2 lies = KMath.Rot(Vector2.up, Tilt[band] * face + 12f * Mathf.Cos(at * Mathf.Deg2Rad));
            axis = new Vector3(lies.x, lies.y, 0.5f + 0.1f * breath);
            return p;
        }

        // ------------------------------------------------------------------------------------------------ what is drawn with everything else of hers

        /// <summary>Draws the rings she has in the air. The rest of it is drawn by <see cref="RaikonAura"/>.</summary>
        internal void Paint(AkariStage s)
        {
            float whole = KMath.Smooth01(_grown) * _alive;
            if (whole <= 0.02f) return;
            PaintFury(s, whole);
            float halo = 0.45f + 0.5f * _fury;
            if (Phase == 1) for (int i = 0; i < 4; i++) Ring(s, i, whole, 0.185f, halo);
            else if (Phase == 2)
            {
                Arch(s, whole);
                for (int i = 0; i < Ten; i++) Ring(s, i, whole, Mathf.Lerp(0.19f, 0.27f, _lift), halo);
            }
        }

        /// <summary>One thin line of light through the ten in their arch: faint while she stands, bright as she strikes.</summary>
        void Arch(AkariStage s, float whole)
        {
            float a = whole * (0.35f + 0.55f * _fury);
            for (int i = 0; i + 1 < Ten; i++)
            {
                if (_there[i] < 0.3f || _there[i + 1] < 0.3f) continue;
                for (int q = 0; q <= 5; q++)
                    AkariDraw.P[q] = AkariDraw.Curve(_rings[Mathf.Max(0, i - 1)].at, _rings[i].at, _rings[i + 1].at, _rings[Mathf.Min(Ten - 1, i + 2)].at, q / 5f);
                AkariDraw.Hard(s.behind.light, AkariDraw.P, 0, 5, 0.008f, 0.008f, Of(Core).WithA(a), Of(Core).WithA(a));
                AkariDraw.Soft(s.behind.glow, AkariDraw.P, 0, 5, 0.13f, 0.13f, Of(Edge).WithA(0.5f * a), Of(Edge).WithA(0.5f * a));
            }
        }

        void Ring(AkariStage s, int i, float whole, float size, float halo)
        {
            float there = _there[i];
            if (there <= 0.02f) return;
            Goal(i, AkariBody.Facing(_f), out var axis, out _);
            bool called = i == _called;
            float wait = _requiem && !called ? 0.45f : 1f, beat = called ? 0.5f + 0.5f * Mathf.Sin(_t * 9f) : 0f;
            var p = new RingPose(_rings[i].at, size * (0.4f + 0.6f * there) * (called ? 1.3f : 1f), axis, _t * 16f + i * 36f, RingTone.Crimson, (0.75f + 0.6f * _fury + (called ? 0.4f + 0.5f * beat : 0f)) * wait, whole * there) { metal = called ? AkariRings.Edge(AkariFight.BeatTones[Beat(i, AkariBody.Facing(_f))]) : Of(Metal) };
            var layer = s.behind;      // never across her face or her hands: those are what he reads
            AkariDraw.Halo(layer, layer, new RingPose(p.at, p.r, axis, 0f, RingTone.Crimson, 0f, p.alpha) { metal = Of(Edge) }, called ? 0.3f : 0.15f, halo * wait + 0.4f * beat);
            s.Ring(p, layer, layer, 0f);
            if (called) AkariDraw.Circle(layer, layer, p.at, axis, p.r * 1.16f, 0.014f, AkariFight.BeatTones[Beat(i, AkariBody.Facing(_f))], whole, 1.2f);
        }
    }
}
