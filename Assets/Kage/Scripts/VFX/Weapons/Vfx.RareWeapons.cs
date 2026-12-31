using System;
using UnityEngine;

namespace Kage
{
    public partial class Vfx
    {
        /// <summary>
        /// A small history of the drawing itself, held through hit-stop. Each weapon decides
        /// which part to follow and how to paint it. Detached marks run on real time.
        /// </summary>
        public abstract class RareWeaponFx : WeaponFx
        {
            protected struct Sample
            {
                public Vector2 grip, tip, leadGrip, lead, contact;
                public int frame;
            }

            protected readonly Sample[] path = new Sample[8];
            protected int count;
            DynFx _drawing;
            Vfx _stage;
            MoveDef _move;
            bool _shown;

            public override bool OwnStroke(MoveDef move) => move != null && !move.isThrow && move.hits.Count > 0;
            public override bool SwingsExecutions => true;

            public override void MoveStart(MoveDef move)
            {
                _move = move;
                count = 0;
            }

            public override void MoveEnd(MoveDef move, bool cut)
            {
                _move = null;
                count = 0;
            }

            public override void Unequip()
            {
                if (_drawing != null) _drawing.life = 0f;
                _drawing = null;
                _move = null;
                count = 0;
            }

            public override void Tick(float dt, float real)
            {
                // Borrowed throws and falls may have no weapon anchors. Never carry a
                // ready sign across one of those drawings at an invented position.
                var sprites = Kage.Sprites;
                if (sprites == null) return;
                var image = sprites.Clip.images[sprites.Clip.At(sprites.Exposure)];
                _shown = image.Blade_Hilt is { Length: 2 } && image.Blade_Tip is { Length: 2 };
                if (!_shown) { count = 0; return; }
                // Keep one callback per fighter. There is no per-frame effect allocation,
                // and the callback paints nothing from a previous move after MoveEnd.
                if (_move != null && Kage.IsAttacking && Kage.move == _move)
                {
                    int frame = Kage.moveFrame;
                    if (count == 0 || path[0].frame != frame)
                    {
                        count = Mathf.Min(path.Length, count + 1);
                        for (int i = count - 1; i > 0; i--) path[i] = path[i - 1];
                    }
                    var tip = sprites.Weapon(1f);
                    path[0] = new Sample
                    {
                        frame = frame, grip = sprites.Weapon(0f), tip = tip,
                        lead = OffWeapon(1f, out var lead) ? lead : tip,
                        leadGrip = OffWeapon(0f, out var leadGrip) ? leadGrip : sprites.Weapon(0f),
                        contact = image.contact is { Length: 2 } ? sprites.Contact : tip,
                    };
                }
                if (_stage != V || _drawing == null || _drawing.t >= _drawing.life)
                {
                    _stage = V;
                    _drawing = V.Dyn(WeaponId, MeshKit.Alpha, Order + 42, 1f, true, Paint);
                    _drawing.maker = null;   // the callback belongs to the equipped weapon, not a single move
                }
                _drawing.t = 0f;
            }

            void Paint(Ribbon r, float u)
            {
                if (!_shown || Kage == null || !Kage.isActiveAndEnabled) return;
                bool moving = count > 0 && Kage.IsAttacking && Kage.move == _move;
                Draw(r, moving ? _move : null, moving ? path[0].frame : -1);
            }

            protected abstract void Draw(Ribbon r, MoveDef move, int frame);

            // Contact, dash and trait hooks can run outside WeaponFx.Making. Bound every
            // detached mark independently so a cut never needs a second cleanup clock.
            protected void Beat(string name, int frames, Action<Ribbon, float> draw) =>
                V.Dyn(name, MeshKit.Alpha, Order + 54, Mathf.Min(8, frames) / 60f, true, draw);

            protected static Vector2 Axis(Vector2 v) => v.sqrMagnitude > .00001f ? v.normalized : Vector2.right;
            protected static Vector2 Across(Vector2 v) => new(-v.y, v.x);
            protected static float Out(float u) => 1f - (1f - u) * (1f - u);

            protected static void Strip(Ribbon r, Vector2 a, Vector2 b, float start, float end, Color c)
            {
                Vector2 side = Across(Axis(b - a));
                r.Break();
                r.Add(a - side * start, a + side * start, c, c);
                r.Add(b - side * end, b + side * end, c, c);
            }

            /// <summary>The way an end of the weapon came, newest first. Between two drawings it is turned round the grip, so that a swing of three drawings is an arc and no bent wire.</summary>
            protected readonly Vector2[] arc = new Vector2[57];

            /// <summary>Fills <see cref="arc"/> from the samples of this move since frame <paramref name="from"/>, for the lead hand's weapon or the rear one's. Returns the number of points.</summary>
            protected int Swept(int from, bool lead)
            {
                const int steps = 8;
                int n = 0;
                (Vector2 grip, Vector2 tip) At(int i) => lead ? (path[i].leadGrip, path[i].lead) : (path[i].grip, path[i].tip);
                for (int i = 0; i < count && path[i].frame >= from; i++)
                {
                    var (g, t) = At(i);
                    if (i == 0) { arc[n++] = t; continue; }
                    var (wasG, wasT) = At(i - 1);
                    Vector2 a = wasT - wasG, b = t - g;
                    // his turning round flips the whole drawing over: that is no swing
                    float turn = Vector2.SignedAngle(a, b);
                    if (Mathf.Abs(turn) > 155f || (t - wasT).sqrMagnitude < .0002f) continue;
                    for (int k = 1; k <= steps && n < arc.Length; k++)
                    {
                        float u = k / (float)steps;
                        arc[n++] = Vector2.Lerp(wasG, g, u) + KMath.Rot(Axis(a), turn * u) * Mathf.Lerp(a.magnitude, b.magnitude, u);
                    }
                }
                // The hand itself goes straight from one drawing to the next, and on a short weapon that is most of the way: round the corners off, and leave both ends where they are.
                for (int pass = 0; pass < 10; pass++)
                {
                    Vector2 before = arc[0];
                    for (int i = 1; i < n - 1; i++)
                    {
                        Vector2 here = arc[i];
                        arc[i] = (before + 2f * here + arc[i + 1]) / 4f;
                        before = here;
                    }
                }
                return n;
            }

            /// <summary>One unbroken band along <see cref="arc"/>. <paramref name="blunt"/>: full at its head, else pointed at both ends. <paramref name="off"/> shifts it to one side, in widths.</summary>
            protected void Band(Ribbon r, int n, float width, Color c, bool blunt, float off = 0f)
            {
                if (n < 3) return;
                r.Break();
                for (int i = 0; i < n; i++)
                {
                    float t = i / (n - 1f);
                    float w = width * (blunt ? Mathf.Pow(1f - t, .7f) : Mathf.Min(1f, t * 7f) * Mathf.Pow(1f - t, .9f));
                    Vector2 side = Across(Axis(arc[Mathf.Max(0, i - 1)] - arc[Mathf.Min(n - 1, i + 1)]));
                    Vector2 p = arc[i] + side * (off * w);
                    r.Add(p - side * w, p + side * w, c, c);
                }
            }

            // The common move dust uses a particle system that can outlive an interruption.
            // Keep foot scuffs on the same short clock as the contact instead.
            protected void Scuff(Vector2 at, float way, float size)
            {
                Beat("Scuff", 8, (r, u) =>
                {
                    for (int i = 0; i < 4; i++)
                    {
                        float distance = size * (.06f + .11f * i) * Out(u);
                        Vector2 p = at + new Vector2(way * distance, size * (.025f + (i % 2) * .036f) * (1f - u));
                        r.AddSoftBlob(p, size * (.065f + .11f * u), size * .064f * (1f - u), new Color(.52f, .4f, .31f, .56f * (1f - u)));
                    }
                });
            }

            public override bool MoveFx(FxKind kind, MoveDef move, int frame, Vector2 at)
            {
                if (kind == FxKind.Dust && Kage.Grounded) Scuff(at, -Facing, .84f);
                return kind is FxKind.Dust or FxKind.AfterImage or FxKind.ChargeDark or FxKind.Glint or FxKind.SlashLine;
            }
        }
    }
}
