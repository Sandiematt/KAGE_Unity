using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>Horizontal reach for AI decisions only. Hit resolution still uses the live rig and sweeps.</summary>
    public partial class Fighter
    {
        readonly Dictionary<HitWindow, float> _strikeReach = new(), _strikeExtent = new();

        float CurrentMoveRate(MoveDef m)
        {
            float rate = PlaybackRate * StyleRate(m);
            return input is AIInputSource ai && InWindup() ? rate / ai.WindupScale(m) : rate;
        }

        internal int TicksUntil(int frame)
        {
            float rate = CurrentMoveRate(move);
            return frame <= MoveTime || rate <= 0f ? 0 : Mathf.CeilToInt((frame - MoveTime) / rate);
        }

        internal bool InStrikeRange(MoveDef attack, HitWindow window, Fighter target, float distance)
        {
            if (!_strikeReach.TryGetValue(window, out float reach))
            {
                reach = MeasureReach(attack, window);
                _strikeReach.Add(window, reach);
            }
            // A distance between roots includes the defender's hurt radius. The pose, height and
            // movement of either fighter can still turn an anticipated contact into a miss.
            float radius = 0f;
            foreach (var circle in target.def.hurt) radius = Mathf.Max(radius, circle.radius);
            return distance <= reach + radius * target._contactScale;
        }

        internal bool CanPoke(MoveDef attack, Fighter target, float distance)
        {
            attack = Armed(attack);
            if (attack == null || attack.isThrow || attack.meterCost > meter || attack.hits.Count == 0) return false;
            return InStrikeRange(attack, attack.hits[0], target, distance);
        }

        // Sample each authored frame once per equipped weapon, in the same root space as the rig.
        // Measuring from the reference pose keeps the cached reach independent of the previous move.
        // What is thrown out from the hand counts here and not in the extent of the blow, which is what a drawing is held to.
        float MeasureReach(MoveDef attack, HitWindow window) => Mathf.Max(StrikeExtent(attack, window), LineExtent(window)) + StrikeRadius(window);

        static float LineExtent(HitWindow window)
        {
            float far = 0f;
            if (window.line != null) for (int frame = window.from; frame <= window.to; frame++) far = Mathf.Max(far, window.line(frame).to.x);
            return far;
        }

        float MeasureExtent(MoveDef attack, HitWindow window)
        {
            if (_strikeFk == null || _strikeFk.def != def) _strikeFk = new PoseFK(def);
            float far = 0f;
            for (int frame = window.from; frame <= window.to; frame++)
            {
                attack.Evaluate(def, frame, _ref, StrikePoseTmp);
                ApplyGrip(StrikePoseTmp, attack.airborne);
                var pose = _strikeFk.Solve(StrikePoseTmp);
                foreach (var point in window.points)
                    far = Mathf.Max(far, ForwardExtent(pose, point, attack, window, frame));
            }
            return far * Mathf.Abs(transform.localScale.x);
        }

        /// <summary>
        /// Where the live stretch of a flung chain gets furthest ahead on a frame of an attack, in the root space of the rig: the same sum as
        /// <see cref="ForwardExtent"/>'s, with its height. Null while no chain is out. For <see cref="SpriteBridge.Furthest"/>, not for a fight.
        /// </summary>
        internal Vector2? WhipPoint(PoseFK pose, MoveDef attack, HitWindow window, int frame)
        {
            if (!window.chainWhip || !attack.ChainAt(frame, out float length, out float angle, out float bow, out float spin)) return null;
            var hand = pose.NearFist;
            ComputeChainCurve(RootFrame.Of(Vector2.zero, 1f, 1f), hand, length * Weapon.reach, angle, bow, spin, 0f, out var weight, out var control);
            Vector2 a = ChainBezier(hand, control, weight, window.bladeFrom), b = ChainBezier(hand, control, weight, window.bladeTo);
            return a.x > b.x ? a : b;
        }

        float ForwardExtent(PoseFK pose, HitPoint point, MoveDef attack, HitWindow window, int frame)
        {
            // SpriteBridge uses this too. Never slide the sickle forward by the length of its other hand's chain.
            if (moves is YamigamaMoves y && point is HitPoint.Blade or HitPoint.BladeN &&
                y.Strike(point, window, frame, Weapon.reach, RootFrame.Of(Vector2.zero, 1f, 1f), null, out var grip, out var end))
                return Mathf.Max(grip.x, end.x);
            switch (point)
            {
                case HitPoint.Blade:
                    if (window.chainWhip && attack.ChainAt(frame, out float length, out float angle, out float bow, out float spin))
                    {
                        var hand = pose.NearFist;
                        ComputeChainCurve(RootFrame.Of(Vector2.zero, 1f, 1f), hand, length * Weapon.reach, angle, bow, spin, 0f,
                            out var weight, out var control);
                        return Mathf.Max(ChainBezier(hand, control, weight, window.bladeFrom).x,
                            ChainBezier(hand, control, weight, window.bladeTo).x);
                    }
                    var tip = StaticBladeTip + BladeDirLocal * (attack.ExtensionAt(frame) * Weapon.reach);
                    return Mathf.Max(pose.Point(B.Sword, Vector2.Lerp(BladeBaseLocal, tip, window.bladeFrom)).x,
                        pose.Point(B.Sword, Vector2.Lerp(BladeBaseLocal, tip, window.bladeTo)).x);
                case HitPoint.BladeN:
                    return Mathf.Max(pose.Point(NearBladeBone, NearBladeBaseLocal).x, pose.Point(NearBladeBone, NearBladeTipLocal).x);
                case HitPoint.Fist: return pose.NearFist.x;
                case HitPoint.FistF: return pose.Point(B.HandF, def.BindLocal(B.Sword)).x;
                case HitPoint.Hilt: return pose.Point(B.HandF, def.hiltLocal).x;
                case HitPoint.FootN:
                case HitPoint.FootF:
                    var foot = point == HitPoint.FootN ? B.FootN : B.FootF;
                    return Mathf.Max(pose.Point(foot, def.footTipLocal).x, pose.Point(foot, def.heelLocal).x);
                case HitPoint.ShinN: return pose.Point(B.LegNL, ShinLocal).x;
                case HitPoint.ShinF: return pose.Point(B.LegFL, ShinLocal).x;
                case HitPoint.KneeN: return pose.pos[(int)B.LegNL].x;
                case HitPoint.Head: return pose.Point(B.Head, BrowLocal).x;
                default: return 0f;
            }
        }
    }
}
