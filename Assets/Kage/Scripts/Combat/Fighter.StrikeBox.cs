using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Whether a blow reaches somebody at another height (SAN-340): for the AI's choices in an arena with ledges alone. What a blow hits is still decided by the live rig
    /// and its sweeps.
    /// </summary>
    public partial class Fighter
    {
        /// <summary>The body a blow has to meet, from the feet up and to either side of the middle, at body scale 1.</summary>
        const float BodyLow = .05f, BodyHigh = 1.6f, BodyHalf = .2f;

        /// <summary>
        /// He walks to where a way to another floor begins, and turns to where he walks instead of going there backwards (<see cref="TurnToWalk"/>). Set anew by his AI on
        /// every frame, and only in an arena with ledges.
        /// </summary>
        [System.NonSerialized] internal bool walksHisWay;

        /// <summary>He waits on high ground: he sits at the end of a ledge, or hangs from a climb (the clips Perch and Hang). Set anew by his AI on every frame, like the above.</summary>
        [System.NonSerialized] internal bool perches;

        readonly Dictionary<HitWindow, Rect> _strikeBox = new();
        (Vector2 tip, float reach, bool bare) _strikeBoxOf;

        /// <summary>Everything a window's weapon or limb passes through, in root space facing right, its radius included and the move's travel not.</summary>
        internal Rect StrikeBox(MoveDef attack, HitWindow window)
        {
            var holds = (StaticBladeTip, Weapon.reach, BareHanded);
            if (_strikeBoxOf != holds) { _strikeBox.Clear(); _strikeBoxOf = holds; }       // another weapon, or none
            if (_strikeBox.TryGetValue(window, out var box)) return box;
            if (_strikeFk == null || _strikeFk.def != def) _strikeFk = new PoseFK(def);
            Vector2 low = new(float.MaxValue, float.MaxValue), high = new(float.MinValue, float.MinValue);
            void Take(Vector2 p) { low = Vector2.Min(low, p); high = Vector2.Max(high, p); }
            for (int frame = window.from; frame <= window.to; frame++)
            {
                attack.Evaluate(def, frame, _ref, StrikePoseTmp);
                ApplyGrip(StrikePoseTmp, attack.airborne);
                var pose = _strikeFk.Solve(StrikePoseTmp);
                foreach (var point in window.points) StrikePoints(pose, point, attack, window, frame, Take);
                if (window.line != null) { var (from, to) = window.line(frame); Take(from); Take(to); }
            }
            float scale = Mathf.Abs(transform.localScale.x), radius = StrikeRadius(window);
            box = low.x > high.x ? default : Rect.MinMaxRect(low.x * scale - radius, low.y * scale - radius, high.x * scale + radius, high.y * scale + radius);
            _strikeBox.Add(window, box);
            return box;
        }

        /// <summary>The ends of a hit point's striking part on a posed frame. <see cref="ForwardExtent"/> knows the same points by their x alone.</summary>
        void StrikePoints(PoseFK pose, HitPoint point, MoveDef attack, HitWindow window, int frame, System.Action<Vector2> take)
        {
            switch (point)
            {
                case HitPoint.Blade:
                    if (WhipPoint(pose, attack, window, frame) is { } whip) { take(pose.NearFist); take(whip); break; }
                    var tip = StaticBladeTip + BladeDirLocal * (attack.ExtensionAt(frame) * Weapon.reach);
                    take(pose.Point(B.Sword, Vector2.Lerp(BladeBaseLocal, tip, window.bladeFrom)));
                    take(pose.Point(B.Sword, Vector2.Lerp(BladeBaseLocal, tip, window.bladeTo)));
                    break;
                case HitPoint.BladeN: take(pose.Point(NearBladeBone, NearBladeBaseLocal)); take(pose.Point(NearBladeBone, NearBladeTipLocal)); break;
                case HitPoint.Fist: take(pose.NearFist); break;
                case HitPoint.FistF: take(pose.Point(B.HandF, def.BindLocal(B.Sword))); break;
                case HitPoint.Hilt: take(pose.Point(B.HandF, def.hiltLocal)); break;
                case HitPoint.FootN:
                case HitPoint.FootF:
                    var foot = point == HitPoint.FootN ? B.FootN : B.FootF;
                    take(pose.Point(foot, def.footTipLocal)); take(pose.Point(foot, def.heelLocal));
                    break;
                case HitPoint.ShinN: take(pose.Point(B.LegNL, ShinLocal)); break;
                case HitPoint.ShinF: take(pose.Point(B.LegFL, ShinLocal)); break;
                case HitPoint.KneeN: take(pose.pos[(int)B.LegNL]); break;
                case HitPoint.Head: take(pose.Point(B.Head, BrowLocal)); break;
            }
        }

        /// <summary>Metres a move carries him forward from its frame <paramref name="after"/> to <paramref name="until"/>, by its own data.</summary>
        internal static float Travelled(MoveDef m, int until, int after = -1)
        {
            float metres = 0f;
            foreach (var e in m.motions) metres += e.vel.x * Mathf.Max(0, Mathf.Min(e.to, until) - Mathf.Max(e.from, after + 1) + 1) / 60f;
            return metres;
        }

        /// <summary>
        /// A blow of <paramref name="attack"/> would touch <paramref name="target"/> where he is by then, up and down as well as sideways. Begun now, or, when it is the
        /// move he is in, by what is left of it.
        /// </summary>
        internal bool WouldTouch(MoveDef attack, Fighter target)
        {
            bool running = IsAttacking && move == attack;
            if (!running) attack = Armed(attack);
            if (attack == null || target == null) return false;
            float side = target.Pos.x - Pos.x, ahead = running || !Grounded || Mathf.Abs(side) <= FlowT.turnDeadZone ? side * facing : Mathf.Abs(side);
            float face = ahead == side * facing ? facing : -facing, rate = Mathf.Max(.1f, PlaybackRate);
            foreach (var w in attack.hits)
            {
                if (running && moveFrame > w.to) continue;
                int ticks = running ? TicksUntil(w.from) : 2 + Mathf.CeilToInt(w.from / rate);
                float travel = Travelled(attack, w.from, running ? moveFrame : -1);
                float x = ahead - travel + (target.Grounded ? 0f : target.LogicVelocity.x * face * Mathf.Min(ticks, 20) / 60f);
                if (Meets(StrikeBox(attack, w), x, target.HeightIn(ticks) - HeightIn(ticks), target)) return true;
            }
            return false;
        }

        static bool Meets(Rect box, float x, float up, Fighter target)
        {
            float scale = Mathf.Abs(target.transform.localScale.y);
            return x >= box.xMin - BodyHalf * scale && x <= box.xMax + BodyHalf * scale && up + BodyHigh * scale >= box.yMin && up + BodyLow * scale <= box.yMax;
        }

        /// <summary>How far from under a <paramref name="target"/> whose feet are <paramref name="up"/> over his own he has to begin <paramref name="attack"/> to touch him, or null: it doesn't reach so high.</summary>
        internal float? KnocksFrom(MoveDef attack, Fighter target, float up)
        {
            attack = Armed(attack);
            if (attack == null) return null;
            foreach (var w in attack.hits)
            {
                var box = StrikeBox(attack, w);
                if (box.xMax > 0f && Meets(box, box.center.x, up, target)) return Mathf.Max(0f, Mathf.Max(box.center.x, 0f) + Travelled(attack, w.from));
            }
            return null;
        }

        /// <summary>The highest any blow of <paramref name="attack"/> reaches over his feet, and how far ahead of where he begins it that is.</summary>
        internal float HighestOf(MoveDef attack, out float ahead)
        {
            float high = 0f;
            ahead = 0f;
            attack = Armed(attack);
            if (attack == null) return 0f;
            foreach (var w in attack.hits)
            {
                var box = StrikeBox(attack, w);
                if (box.yMax <= high) continue;
                (high, ahead) = (box.yMax, Mathf.Max(0f, box.center.x) + Travelled(attack, w.from));
            }
            return high;
        }

        /// <summary>The height of his feet <paramref name="ticks"/> frames from now, if nothing happens to him in the air.</summary>
        internal float HeightIn(int ticks)
        {
            float y = Pos.y;
            if (Grounded || state == FState.Climb || rb.bodyType != RigidbodyType2D.Dynamic) return y;
            float v = LogicVelocity.y, floor = FloorAt(Pos.x, y), dt = 1f / 60f;
            var t = MotionT;
            for (int i = 0; i < Mathf.Min(ticks, 60) && y > floor; i++)
            {
                float g = Mathf.Abs(v) < t.apexSpeed ? t.apexGravity : v < 0f ? t.fallGravity : t.riseGravity;
                v = Mathf.Max(-t.maxFall, v + Physics2D.gravity.y * g * dt);
                y += v * dt;
            }
            return Mathf.Max(y, floor);
        }

        /// <summary>He has an end of his ledge right behind him, seen from <paramref name="other"/>. Never on a stage without ledges.</summary>
        internal bool EdgeBehind(Fighter other)
        {
            if (FloorLedge is not { } l || team == 0) return false;
            return (other.Pos.x > Pos.x ? Pos.x - l.Left : l.Right - Pos.x) < .7f;
        }
    }
}
