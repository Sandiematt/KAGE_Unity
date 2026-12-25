using UnityEngine;

namespace Kage
{
    /// <summary>
    /// The two long scenes of Utsushi's fight, both played on its own body and on masks no larger than its head: the change to its second phase, and the Masquerade, in which three masks hang over
    /// the fight and the one that strikes next opens its eyes and comes down where it will strike. The painted scene stays as it is: nothing here covers, lights or darkens it.
    /// </summary>
    public partial class Vfx
    {
        // =========================================================================================== the phase change

        /// <summary>
        /// "Borrowed Blade" begins: two outlines of itself close on its body from both sides, as if it were put on once more. The rest hangs on the move that turns it round:
        /// <see cref="UtsushiStringsCut"/>, <see cref="UtsushiFaceTurn"/>, <see cref="UtsushiBodyTurn"/>.
        /// </summary>
        public void UtsushiPhaseBurst(Fighter f)
        {
            if (f == null || f.rig == null) return;
            UtsushiPutOn(f, 0.4f);
        }

        /// <summary>Two of its doubles run into it from <paramref name="aside"/> metres to both sides and are gone in it, in a quarter of a second.</summary>
        void UtsushiPutOn(Fighter f, float aside)
        {
            UtsushiDouble(f, UtsushiPuppet.Joins, 0.2f, new Vector2(-f.facing * aside, 0f));
            UtsushiDouble(f, UtsushiPuppet.Joins, 0.24f, new Vector2(f.facing * aside * 0.8f, 0f), true, 0.04f, 44);
        }

        static readonly HitPoint[] UtsushiStrung = { HitPoint.FistF, HitPoint.Fist, HitPoint.Head };

        /// <summary>
        /// The strings that held it are cut: a short one stands taut over each hand and over the head, and they go one after the other, four frames apart, the head's last. The upper ends
        /// whip away in a wide curl, the lower ones fall over the limb.
        /// </summary>
        public void UtsushiStringsCut(Fighter f)
        {
            var m = f != null ? f.move : null;
            if (m == null || f.rig == null) return;
            float from = f.MoveTime, life = UtsushiLasting(m);
            UtsushiTrack(f, 0.1f, "UtsushiStringsCut", MeshKit.Alpha, Order + 14, life, (rib, u) =>
            {
                bool on = f != null && f.rig != null && f.state == FState.Attack && f.move == m;
                if (!on) return false;
                float t = f.MoveTime - from;
                if (t > 34f) return false;
                for (int k = 0; k < UtsushiStrung.Length; k++)
                {
                    Vector2 at = UtsushiSeen.Strung(f, UtsushiStrung[k]), top = at + new Vector2((k - 1) * 0.1f, UtsushiString);
                    float q = (t - 1f - 4f * k) / 14f;
                    if (q < 0f)
                    {
                        UtsushiHungCord(rib, top, (at + top) * 0.5f, at, 0f, 1f, 0.021f, UtsushiEcho, 0.05f);
                        continue;
                    }
                    if (q >= 1f) continue;
                    float cut = 0.24f + 0.05f * k, e = KMath.Apply(Ease.OutCubic, q);
                    Vector2 where = Vector2.Lerp(at, top, cut);
                    // the upper end
                    float side = k == 1 ? -1f : 1f, swing = Mathf.Sin(q * 7f) * (1f - 0.4f * q);
                    Vector2 away = top + new Vector2(side * 0.3f * e, 0.35f * e);
                    UtsushiHungCord(rib, away, Vector2.Lerp(where, away, 0.5f) + new Vector2(-side * 0.42f * swing, 0.05f), Vector2.Lerp(where, away, 0.55f * e) + new Vector2(side * 0.5f * swing, 0f), 0f, 1f, 0.021f * (1f - 0.7f * q), UtsushiEchoDeep);
                    // the lower one goes slack and drops over the limb
                    Vector2 end = Vector2.Lerp(where, at + new Vector2(side * 0.24f, -0.35f), KMath.Apply(Ease.InQuad, q));
                    UtsushiHungCord(rib, at, (at + end) * 0.5f + new Vector2(0.22f * (k % 2 == 0 ? 1f : -1f) * e, 0.2f * (1f - q)), end, 0f, 1f, 0.019f * (1f - 0.7f * q * q), UtsushiEchoDeep);
                    UtsushiStar(rib, where, 0.32f * (1f - Mathf.Clamp01(q * 3f)), 18f + 20f * k);
                }
                return true;
            });
        }

        /// <summary>
        /// One jerk of the head (three in the move): two flat strokes whip round it, the second an outline, a third of a turn each time. With the last one the smile comes off the back of the
        /// head and breaks, and when the lean face opens its eyes its outline goes out over it.
        /// </summary>
        public void UtsushiFaceTurn(Fighter f)
        {
            var m = f != null ? f.move : null;
            if (m == null || f.rig == null) return;
            int n = 0;
            // the jerks before this one: this one's own cue lies within the last step of the move, however fast it is played
            foreach (var c in m.cues) if (c.cue == UtsushiAbilities.FaceTurnCue && c.frame <= f.MoveTime - f.PlaybackRate) n++;
            float face = f.facing, now0 = 0.17f;
            Vector2 at = UtsushiSeen.Head(f);
            UtsushiDyn(f, "UtsushiFaceTurn", MeshKit.Alpha, Order + 22, now0, false, (rib, u) =>
            {
                // round the crown and under the chin, so its eyes stay in sight
                float turn = 8f - 16f * n, side = n % 2 == 0 ? 1f : -1f;
                Vector2 span = KMath.Rot(new Vector2(-face * side * 0.29f, 0f), turn), bow = KMath.Rot(new Vector2(0f, 0.12f), turn);
                UtsushiEchoCut(rib, at + new Vector2(0f, 0.46f), span * 1.25f, bow * 1.25f, 0.07f, (u - 0.3f) / 0.7f, true, 0.55f);
                UtsushiEchoCut(rib, at + new Vector2(0f, 0.36f), span, bow, 0.06f, u);
                UtsushiEchoCut(rib, at + new Vector2(0f, -0.34f), -span * 0.8f, -bow * 0.8f, 0.045f, u);
                // three ticks over the crown, like the teeth of a ratchet
                for (int k = 0; k < 3; k++)
                {
                    Vector2 d = KMath.Dir(90f + face * (28f - 28f * k) - face * 24f * n);
                    float len = 0.24f * (1f - 0.6f * u), half = 0.036f * (1f - u);
                    Kite(rib, at + d * (0.5f + 0.12f * u), d, 0f, len, half, UtsushiVoid, 0.011f, 0.6f);
                    Kite(rib, at + d * (0.5f + 0.12f * u), d, 0f, len, half, k == 1 ? UtsushiPearl : UtsushiEchoDeep, 0f, 0.6f);
                }
            });
            if (n < 2) return;
            // the smile has gone round to the back of the head, and there it comes off
            UtsushiBreak(f, "UtsushiSmileFalls", at + new Vector2(-face * 0.46f, 0.04f), -face, 0.22f, false, 0.1f, 0.5f, f.rig.groundY, false, BehindBoth(f, 14));
            // and the lean face opens its eyes: its outline goes out over the head, on the move's clock
            float opened = -1f;
            Vector2 eyes = UtsushiSeen.Eyes(f);
            UtsushiTrack(f, 0.36f, "UtsushiLeanFace", MeshKit.Alpha, Order + 10, 3f, (rib, u) =>
            {
                bool on = f != null && f.rig != null && f.state == FState.Attack && f.move == m;
                if (opened < 0f)
                {
                    if (!on) return false;
                    if (f.MoveTime < 43f) return true;
                    opened = u;
                }
                float q = (u - opened) * 3f / 0.36f;
                if (q >= 1f) return false;
                if (on)
                {
                    at = UtsushiSeen.Head(f);
                    eyes = UtsushiSeen.Eyes(f);
                }
                UtsushiMask(rib, at, 0.29f + 0.13f * KMath.Apply(Ease.OutCubic, q), 0f, 0, true, 1f, 0.9f * (1f - q), true, Color.clear);
                float s = 0.2f * Mathf.Sin(Mathf.Pow(q, 0.5f) * Mathf.PI);
                Kite(rib, eyes, KMath.Dir(4f), -s, s * 1.3f, s * 0.13f, UtsushiPearl);
                return true;
            });
        }

        /// <summary>
        /// The body follows the head in one jerk: the robe's turn is drawn round its hips and its chest in two sweeps, each with its outline after it, two outlines of itself close on it, and what
        /// is left of the strings flies off its shoulders.
        /// </summary>
        public void UtsushiBodyTurn(Fighter f)
        {
            if (f == null || f.rig == null) return;
            float face = f.facing, seed = Random.value;
            Vector2 c = UtsushiSeen.Hips(f), chest = UtsushiSeen.Chest(f);
            UtsushiPutOn(f, 0.45f);
            const float life = 0.42f;
            UtsushiDyn(f, "UtsushiRobeTurn", MeshKit.Alpha, Order + 26, life, false, (rib, u) =>
            {
                for (int k = 0; k < 2; k++)
                {
                    float q = Mathf.Clamp01((u - 0.16f * k) / 0.7f), way = k == 0 ? -face : face;
                    Vector2 at = k == 0 ? c + new Vector2(0f, -0.3f) : chest;
                    Vector2 span = new(way * (k == 0 ? 0.66f : 0.46f), k == 0 ? 0.06f : -0.08f), bow = new(0f, k == 0 ? -0.22f : -0.15f);
                    UtsushiEchoCut(rib, at + new Vector2(0f, -0.08f), span * 1.2f, bow * 1.2f, 0.13f, (u - 0.16f * k - 0.17f) / 0.7f, true, 0.55f);
                    if (u > 0.16f * k) UtsushiEchoCut(rib, at, span, bow, k == 0 ? 0.15f : 0.11f, q);
                }
                float e = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(0.1f + u)), thin = 1f - u;
                for (int k = 0; k < 6; k++)
                {
                    Vector2 d = KMath.Dir(60f * k + 25f * Hash(k, seed));
                    d.y = d.y * 0.8f + 0.12f;
                    float from = 0.28f + 0.42f * e * (0.7f + 0.5f * Hash(k + 20, seed)), len = (0.12f + 0.12f * Hash(k + 40, seed)) * thin;
                    Vector2 a = chest + d * from, b = chest + d * (from + len);
                    UtsushiHungCord(rib, a, (a + b) * 0.5f + new Vector2(-d.y, d.x) * (0.1f * Mathf.Sin(u * 14f + k)), b, 0f, 1f, 0.018f * thin, k % 4 == 0 ? UtsushiPearl : UtsushiEchoDeep);
                }
            });
            GameFeel.Shake(0.15f);
        }

        /// <summary>A body struck into the floor: four pointed arcs that run out from the place, and their outlines after them.</summary>
        void UtsushiFloorRing(Vector2 p, float radius)
        {
            float seed = Random.value;
            Dyn("UtsushiFloorRing", MeshKit.Alpha, Order - 14, 0.36f, false, (rib, u) =>
            {
                for (int pass = 0; pass < 2; pass++)
                {
                    float q = pass == 0 ? u / 0.75f : (u - 0.25f) / 0.75f;
                    if (q <= 0f || q >= 1f) continue;
                    float go = KMath.Apply(Ease.OutExpo, Mathf.Clamp01(0.12f + q)), thin = 1f - q * q;
                    for (int layer = pass; layer < 2; layer++)
                        for (int k = 0; k < 4; k++)
                        {
                            float mid = 90f * k + 40f * Hash(k, seed) + 50f * q, half = 17f + 12f * Hash(k + 8, seed), far = radius * go * (0.8f + 0.3f * Hash(k + 4, seed)) * (pass == 0 ? 1f : 1.12f);
                            rib.Break();
                            for (int i = 0; i <= 8; i++)
                            {
                                float s = i / 4f - 1f, w = (pass == 0 ? 0.055f : 0.016f) * thin * (1f - s * s) + (layer == 0 ? 0.013f * thin : 0f);
                                Vector2 d = KMath.Dir(mid + s * half);
                                Color c = layer == 0 ? UtsushiVoid : UtsushiEchoDeep;
                                rib.Add(p + new Vector2(d.x * (far + w), d.y * (far + w) * 0.18f + 0.02f), p + new Vector2(d.x * (far - w), d.y * (far - w) * 0.18f + 0.02f), c, c);
                            }
                            rib.Break();
                        }
                }
            });
        }

        // =========================================================================================== the play

        /// <summary>One performance of the Masquerade: its three masks and where each of them is in the piece.</summary>
        sealed class UtsushiPlay
        {
            public const int Masks = 3;
            /// <summary>Hung and waiting; its eyes open, on the way down to where it strikes; on its face; back up, spent.</summary>
            public enum Is { Away, Hangs, Lit, Worn, Spent }

            public Fighter f;
            /// <summary>How many hang already, and the one whose turn it is.</summary>
            public int hung, now = -1;
            public readonly Is[] state = new Is[Masks];
            public readonly float[] since = new float[Masks];
            public readonly Vector2[] at = new Vector2[Masks], from = new Vector2[Masks];
            /// <summary>World x of the middle of the stage and the top of the view: what hangs moves with the camera.</summary>
            public float middle, top;
            public float clock, brokeAt = -1f, lost;
            public bool over;

            /// <summary>Whether it is still giving the play: the opening, the steps between the masks, their blows, the end.</summary>
            public bool Playing
            {
                get
                {
                    if (f == null || f.rig == null || f.state != FState.Attack || f.move == null) return false;
                    string id = f.move.id;
                    return id == UtsushiAbilities.Masquerade || id == UtsushiAbilities.Unmasked || id == "utsushi.betweenMasks" || id.StartsWith("utsushi.mask");
                }
            }
        }

        UtsushiPlay _utsushiPlay;

        /// <summary>No larger than its head.</summary>
        const float UtsushiMaskR = 0.22f;

        /// <summary>The play <paramref name="f"/> is giving, or a new one.</summary>
        UtsushiPlay UtsushiPlayOf(Fighter f, bool first = false)
        {
            if (first && _utsushiPlay != null) UtsushiEndPlay(_utsushiPlay);
            if (_utsushiPlay != null && !_utsushiPlay.over && _utsushiPlay.f == f) return _utsushiPlay;
            var sight = ViewRect(ViewCam(f));
            var play = new UtsushiPlay { f = f, middle = (sight.xMin + sight.xMax) * 0.5f, top = sight.yMax };
            _utsushiPlay = play;
            const float most = 25f;
            float ground = f.rig.groundY;
            // behind the fighters, before the painted scene
            UtsushiTrack(play.f, 0.74f, "UtsushiMasks", MeshKit.Alpha, BehindBoth(f, 24), most, (rib, u) =>
            {
                float t = u * most, dt = t - play.clock;
                var view = ViewRect(ViewCam(play.f));
                play.clock = t;
                play.middle = Mathf.Lerp(play.middle, (view.xMin + view.xMax) * 0.5f, dt * 2f);
                play.top = view.yMax;
                if (play.over)
                {
                    play.lost -= dt / 0.7f;
                    if (play.lost <= 0f) return false;
                }
                else if (!play.Playing)
                {
                    // one move follows the other without a gap: a play that is not on for five frames was broken off
                    play.lost += dt;
                    if (play.lost > 0.08f || UtsushiStruck(play.f)) UtsushiEndPlay(play);
                }
                else play.lost = 0f;
                UtsushiDrawMasks(rib, play, ground);
                return true;
            });
            return play;
        }

        /// <summary>The play is over, played to its end or broken off: every mask that hangs breaks, one after the other, and all are gone in 0.7 s.</summary>
        void UtsushiEndPlay(UtsushiPlay play)
        {
            if (play.over) return;
            play.over = true;
            play.lost = 1f;
            play.brokeAt = play.clock;
        }

        /// <summary>Where mask <paramref name="k"/> hangs: over both fighters under the top of the view, a metre apart, the one that strikes first in the middle and lowest.</summary>
        static Vector2 UtsushiMaskPlace(UtsushiPlay play, int k) =>
            new(play.middle + (k == 2 ? 0f : k == 1 ? 1f : -1f), play.top - (k == 2 ? 0.72f : 0.6f));

        void UtsushiDrawMasks(Ribbon rib, UtsushiPlay play, float ground)
        {
            var f = play.f;
            float now = play.clock;
            for (int k = 0; k < UtsushiPlay.Masks; k++)
            {
                var state = play.state[k];
                if (state == UtsushiPlay.Is.Away) continue;
                float age = now - play.since[k];
                Vector2 home = UtsushiMaskPlace(play, k);
                bool lean = k == 1;                              // the two faces take turns
                if (play.over)
                {
                    float q = (now - play.brokeAt - 0.07f * k) / 0.6f;
                    if (q < 0f) UtsushiHungMask(rib, play.at[k], UtsushiMaskR, 0f, lean, 0f, 0.5f, now);
                    else if (q < 1f) UtsushiMaskBreak(rib, play.at[k], UtsushiMaskR, k == 0 ? -1f : 1f, lean, q, 0.2f + 0.3f * k, ground);
                    continue;
                }
                float sway = 4f * Mathf.Sin(now * 1.8f + k * 2f), r = UtsushiMaskR;
                if (state == UtsushiPlay.Is.Hangs)
                {
                    float drop = KMath.Apply(Ease.OutBack, Mathf.Clamp01(age / 0.3f));
                    play.at[k] = home + Vector2.up * (0.9f * (1f - drop));
                    UtsushiHungMask(rib, play.at[k], r, sway + 16f * (1f - drop), lean, 0f, 0.5f, now);
                }
                else if (state == UtsushiPlay.Is.Lit)
                {
                    // its eyes open at once, and it comes down to the mark while the fighter is gone
                    bool stepping = f != null && f.move != null && f.move.id == "utsushi.betweenMasks";
                    float q = stepping ? Mathf.Clamp01(f.MoveTime / 13f) : 1f;
                    Vector2 to = f != null ? new Vector2(f.MarkedBlinkX, ground + 2.15f) : home;
                    play.at[k] = Vector2.Lerp(play.from[k], to, KMath.Apply(Ease.InOutCubic, q));
                    r *= 1f + 0.22f * Mathf.Sin(Mathf.Clamp01(age / 0.14f) * Mathf.PI);
                    UtsushiHungMask(rib, play.at[k], r, sway * (1f - q), lean, Mathf.Clamp01(age / 0.05f), 0.5f, now);
                    UtsushiMask(rib, play.at[k], r * (1.1f + 0.3f * Mathf.Repeat(age * 3.2f, 1f)), 0f, 0, lean, 1f, 0.5f * (1f - Mathf.Repeat(age * 3.2f, 1f)), true);
                }
                else if (state == UtsushiPlay.Is.Worn)
                {
                    // it shrinks onto the face, and from then on it is drawn there (UtsushiWornMask)
                    float q = Mathf.Clamp01(age / 0.1f);
                    if (f != null && f.rig != null) play.at[k] = Vector2.Lerp(play.at[k], UtsushiSeen.Head(f), 0.35f + 0.65f * q);
                    if (q < 1f) UtsushiHungMask(rib, play.at[k], Mathf.Lerp(r, 0.26f, q), 0f, lean, 1f, 0.5f * (1f - q), now);
                }
                else
                {
                    // spent: reeled back up with its eyes shut
                    float q = KMath.Apply(Ease.InOutCubic, Mathf.Clamp01(age / 0.4f));
                    play.at[k] = Vector2.Lerp(play.from[k], home + Vector2.up * 0.12f, q);
                    UtsushiHungMask(rib, play.at[k], Mathf.Lerp(0.26f, r * 0.9f, q), sway + 24f * (1f - q), lean, 0f, 0.5f, now);
                }
            }
        }

        static void UtsushiTurn(UtsushiPlay play, int k, UtsushiPlay.Is to)
        {
            play.state[k] = to;
            play.since[k] = play.clock;
            play.from[k] = play.at[k];
        }

        /// <summary>One more mask is let down on its string, eyes shut. The last one hung strikes first.</summary>
        public void UtsushiMaskHang(Fighter f)
        {
            if (f == null || f.rig == null) return;
            // the first mask opens a new play: one whose pictures were swept away in the middle, as at the start of a round, never ended by itself
            var play = UtsushiPlayOf(f, f.MoveTime < UtsushiAbilities.MasksHung[0] + 5f);
            if (play.hung >= UtsushiPlay.Masks) return;
            play.at[play.hung] = UtsushiMaskPlace(play, play.hung) + Vector2.up * 0.9f;
            UtsushiTurn(play, play.hung, UtsushiPlay.Is.Hangs);
            play.hung++;
        }

        /// <summary>The next mask opens its eyes and comes down to where it will strike, over a mark on the floor. The one before it goes back up.</summary>
        public void UtsushiMaskLight(Fighter f)
        {
            if (f == null || f.rig == null) return;
            var play = UtsushiPlayOf(f);
            if (play.now >= 0 && play.state[play.now] != UtsushiPlay.Is.Spent) UtsushiTurn(play, play.now, UtsushiPlay.Is.Spent);
            UtsushiBlinkMark(f);
            int next = play.now < 0 ? play.hung - 1 : play.now - 1;
            if (next < 0) return;
            play.now = next;
            UtsushiTurn(play, next, UtsushiPlay.Is.Lit);
        }

        /// <summary>It steps out of the air behind the mask: a tear, and its doubles run into it.</summary>
        public void UtsushiMaskStep(Fighter f) => UtsushiBlinkArrive(f, f != null ? f.Pos : Vector2.zero);

        /// <summary>The mask is on its face, and its strings are tied for the blow.</summary>
        public void UtsushiMaskWorn(Fighter f)
        {
            if (f == null || f.rig == null) return;
            var play = UtsushiPlayOf(f);
            if (play.now < 0) return;
            UtsushiTurn(play, play.now, UtsushiPlay.Is.Worn);
            var m = f.move;
            bool lean = play.now == 1;
            float life = m != null ? UtsushiLasting(m) : 0f, last = m != null ? Fighter.LastActiveFrame(m) + 2f : 0f;
            // a bare outline round the drawn face: what strikes stays in sight
            UtsushiTrack(f, 0.1f, "UtsushiWornMask", MeshKit.Alpha, Order + 9, life, (rib, u) =>
            {
                if (f == null || f.rig == null || f.state != FState.Attack || f.move != m || f.MoveTime > last + 6f) return false;
                float on = Mathf.Clamp01((f.MoveTime - 3f) / 4f), off = Mathf.Clamp01((f.MoveTime - last) / 6f);
                UtsushiMask(rib, UtsushiSeen.Head(f), 0.3f + 0.12f * off, 0f, 0, lean, 1f, 0.95f * on * (1f - off), true, Color.clear);
                // the mask's light rides on what will strike, until it has
                int k = UtsushiNextBlow(m, f.MoveTime);
                if (k < 0) return true;
                foreach (var point in m.hits[k].points)
                {
                    if (point != HitPoint.Blade && point != HitPoint.BladeN) { UtsushiLitEdge(rib, UtsushiSeen.Joint(f, m.hits[k].points[0]), UtsushiSeen.Strung(f, m.hits[k].points[0]), on, f.MoveTime); break; }
                    UtsushiLitEdge(rib, UtsushiSeen.Blade(f, point == HitPoint.BladeN, 0.05f), UtsushiSeen.Blade(f, point == HitPoint.BladeN, 1.04f), on, f.MoveTime);
                }
                return true;
            });
        }

        /// <summary>Light along a blade or a limb: a lavender lens round it, a pearl line in it, and a bead that runs to its end.</summary>
        static void UtsushiLitEdge(Ribbon rib, Vector2 from, Vector2 to, float a, float frame)
        {
            Vector2 d = to - from;
            float len = d.magnitude, run = Mathf.Repeat(frame / 9f, 1f), breathe = 1f + 0.25f * Mathf.Sin(frame * 0.7f);
            if (len < 0.05f || a <= 0.01f) return;
            d /= len;
            Kite(rib, from, d, 0f, len, 0.05f * breathe * a, UtsushiEchoDeep.WithA(0.55f * a), 0.012f, 0.55f);
            Kite(rib, from, d, 0.03f, len, 0.014f * breathe * a, UtsushiPearl, 0f, 0.55f);
            GlintShape(rib, from + d * (len * run), 0.11f * a * Mathf.Sin(run * Mathf.PI), 20f, UtsushiPearl, UtsushiPearl.WithA(0f));
        }

        /// <summary>The end of the play: all three masks break.</summary>
        public void UtsushiMasksBreak(Fighter f)
        {
            if (_utsushiPlay == null || _utsushiPlay.f != f || _utsushiPlay.over) return;
            if (_utsushiPlay.now >= 0) UtsushiTurn(_utsushiPlay, _utsushiPlay.now, UtsushiPlay.Is.Spent);
            UtsushiEndPlay(_utsushiPlay);
            GameFeel.Shake(0.12f);
        }

        /// <summary>
        /// The borrowed face cracks: light runs down the drawn face from the brow for 14 frames of the move, inside the shaking outline of the smile. Then the smile stands out behind the head,
        /// breaks in two and falls to the floor.
        /// </summary>
        public void UtsushiFaceCrack(Fighter f)
        {
            var m = f != null ? f.move : null;
            if (m == null || f.rig == null) return;
            float from = f.MoveTime, face = f.facing, floor = f.rig.groundY, brokeAt = -1f, seed = Random.value;
            Vector2 at = UtsushiSeen.Head(f);
            const float life = 3.5f;
            // behind it, so that the hands on the drawn face stay in sight
            UtsushiTrack(f, 0.7f, "UtsushiSmileBreaks", MeshKit.Alpha, BehindBoth(f, 14), life, (rib, u) =>
            {
                if (brokeAt < 0f) return true;
                float k = (u * life - brokeAt) / 0.7f;
                if (k >= 1f) return false;
                UtsushiMaskBreak(rib, at, 0.34f, face, false, k, seed, floor);
                return true;
            });
            UtsushiTrack(f, 0.7f, "UtsushiFaceCrack", MeshKit.Alpha, Order + 30, life, (rib, u) =>
            {
                float now = u * life;
                bool on = f != null && f.rig != null && f.state == FState.Attack && f.move == m;
                if (brokeAt < 0f)
                {
                    float q = on ? (f.MoveTime - from) / 14f : 1f;
                    if (q < 1f)
                    {
                        at = UtsushiSeen.Head(f);
                        Vector2 brow = UtsushiSeen.Eyes(f) + new Vector2(-face * 0.02f, 0f);
                        UtsushiMask(rib, at, 0.31f + 0.03f * q, 4f * Mathf.Sin(now * 60f) * q, 0, false, 1f, 0.9f, true, Color.clear);
                        for (int layer = 0; layer < 2; layer++)
                        {
                            float half = layer == 0 ? 0.019f : 0.008f;
                            Color c = layer == 0 ? UtsushiVoid : UtsushiPearl;
                            rib.Break();
                            for (int i = 0; i <= 12; i++)
                            {
                                float y = 1f - 2f * q * i / 12f;
                                Vector2 p = brow + new Vector2(UtsushiMaskSeam(y) * 1.8f, y) * 0.22f;
                                rib.Add(p + Vector2.right * half, p - Vector2.right * half, c, c);
                            }
                            rib.Break();
                        }
                        return true;
                    }
                    brokeAt = now;
                    // struck before that, it keeps its role: the smile only breaks
                    if (on) UtsushiRoleLeaves(f, at, face, floor);
                }
                float wide = (now - brokeAt) / 0.3f;
                if (wide >= 1f) return false;
                UtsushiMask(rib, at, 0.34f + 0.12f * KMath.Apply(Ease.OutCubic, wide), 0f, 0, false, 0f, 0.7f * (1f - wide), true, Color.clear);
                return true;
            });
        }

        /// <summary>
        /// The end of the play, as the borrowed face bursts: a flash over it for a tenth of a second, the splinters of all three masks thrown out from it, and the role it stole is pulled out of its
        /// body and reeled up on its strings, twice, the second time only the outline. What is left goes down on its knee. No larger than its own body, and gone in half a second.
        /// </summary>
        void UtsushiRoleLeaves(Fighter f, Vector2 at, float face, float floor)
        {
            float seed = Random.value;
            const float life = 0.55f;
            UtsushiDyn(f, "UtsushiRoleLeaves", MeshKit.Alpha, Order + 34, life, false, (rib, u) =>
            {
                float t = u * life;
                for (int k = 0; k < 14; k++)
                {
                    float r0 = Hash(k, seed), r1 = Hash(k + 20, seed);
                    Vector2 way = KMath.Dir(360f / 14f * k + 20f * (r0 - 0.5f));
                    Vector2 p = Thrown(at + way * 0.24f, way * (3.2f + 3.4f * r1) + Vector2.up * 1.1f, t, 3.2f, 7f, floor + 0.02f);
                    float size = (0.08f + 0.09f * r1) * (1f - u * u);
                    Vector2 d = KMath.Dir(KMath.Ang(way) + 260f * u * (k % 2 == 0 ? 1f : -1f));
                    Kite(rib, p, d, -size, size * 1.5f, size * 0.42f, UtsushiVoid, 0.013f);
                    Kite(rib, p, d, -size, size * 1.5f, size * 0.42f, k % 3 == 0 ? UtsushiPearl : UtsushiEchoDeep);
                }
                float q = Mathf.Clamp01(t / 0.16f);
                UtsushiStar(rib, at, 0.95f * (0.8f + 0.5f * q) * (1f - q * q), 8f + 24f * q);
            });
            if (f != null && f.rig != null)
            {
                UtsushiDouble(f, UtsushiPuppet.Reeled, 0.42f, new Vector2(-face * 0.12f, 0.06f));
                UtsushiDouble(f, UtsushiPuppet.Reeled, 0.42f, new Vector2(-face * 0.34f, 0f), true, UtsushiEchoDelay, 44);
            }
            GameFeel.Shake(0.3f);
        }

        /// <summary>It is down on one knee with nothing to say: what is left of its strings comes down over its shoulders and lies on the floor round it.</summary>
        public void UtsushiKneel(Fighter f)
        {
            if (f == null || f.rig == null) return;
            float seed = Random.value;
            Vector2 at = UtsushiSeen.Floor(f);
            const float fall = 1.1f;
            UtsushiDyn(f, "UtsushiFallenStrings", MeshKit.Alpha, Order + 9, fall, false, (rib, u) =>
            {
                for (int k = 0; k < 5; k++)
                {
                    float r = Hash(k, seed), late = 0.05f * k, t = Mathf.Clamp01((u * fall - late) / 0.42f), y = Mathf.Lerp(2.1f, 0.03f, t * t), x = (k - 2) * 0.24f + 0.16f * (r - 0.5f);
                    float len = Mathf.Lerp(0.34f, 0.17f, t) * Mathf.Clamp01(t * 6f) * (1f - KMath.Smooth01((u - 0.6f) / 0.4f)), flat = KMath.Smooth01((t - 0.8f) / 0.2f);
                    Vector2 d = Vector2.Lerp(Vector2.up, KMath.Dir(8f - 16f * r), flat) * len, p = at + new Vector2(x, y);
                    if (len > 0.01f) UtsushiHungCord(rib, p, p + d * 0.5f + new Vector2(0.1f * Mathf.Sin(u * 9f + k * 2f) * (1f - flat), 0.04f * flat), p + d, 0f, 1f, 0.015f, k % 3 == 0 ? UtsushiPearl : UtsushiEchoDeep);
                }
            });
        }
    }
}
