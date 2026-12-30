using System.Collections.Generic;
using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Shizuka, "Silence" (docs/weapon-vfx/shizuka.md). Every cut is one straight line, whole on its first frame, whatever way the blade was swung. What it crossed comes open late. While the
    /// blade is home and a silent cut is still to come, petals hang round him and nothing moves; the cut opens and they drop. The shapes are in Vfx.Shizuka.cs.
    /// </summary>
    public sealed class ShizukaFx : WeaponFx
    {
        public override string WeaponId => "shizuka";

        // =====================================================================================
        //  THE LINES: one for each blow
        // =====================================================================================
        /// <summary>
        /// The line of a blow through the drawn point: which way it leans in degrees, facing right (<see cref="Blade"/>: as the drawn blade lies), metres behind the point and beyond it, and
        /// half its width at its thickest.
        /// </summary>
        readonly struct Cut
        {
            public readonly float lean, behind, beyond, half;
            public Cut(float lean, float behind, float beyond, float half) { this.lean = lean; this.behind = behind; this.beyond = beyond; this.half = half; }
        }

        const float Blade = float.NaN;

        static readonly Dictionary<string, Cut[]> Cuts = new()
        {
            // the draws: out of the scabbard, along the blade, through the foe
            ["shizuka.nukitsuke"] = new[] { new Cut(Blade, 1.55f, 1.35f, .017f) },
            ["shizuka.kiriage"] = new[] { new Cut(108f, 1.95f, .8f, .018f) },
            ["shizuka.tsuki"] = new[] { new Cut(3f, .85f, 1.3f, .0125f), new Cut(-3f, .85f, 1.95f, .015f) },
            [ShizukaMoves.NotoId] = new[] { new Cut(Blade, 2.55f, 2.25f, .029f) },
            [ShizukaMoves.CounterId] = new[] { new Cut(Blade, 3f, 2.6f, .033f) },
            // the katana's own
            ["iai"] = new[] { new Cut(-20f, 1.95f, .9f, .018f) },
            ["risingMoon"] = new[] { new Cut(74f, 1.6f, 1.35f, .029f) },
            ["cleave"] = new[] { new Cut(-63f, 2.3f, 1f, .032f) },
            ["tameCut"] = new[] { new Cut(-58f, 2.4f, 1f, .032f) },
            ["mikazuki"] = new[] { new Cut(-2f, 2.6f, 1.2f, .022f) },
            ["counterSlash"] = new[] { new Cut(Blade, 1.7f, 2.6f, .032f) },
            ["shadowStep"] = new[] { new Cut(3f, 1.2f, 3.4f, .029f) },
            ["lowReap"] = new[] { new Cut(-2f, 2.1f, 1f, .02f) },
            ["crownWheel"] = new[] { new Cut(2f, 1.8f, 1f, .016f), new Cut(-5f, 2.3f, 1.5f, .029f) },
            ["airSlash"] = new[] { new Cut(-34f, 1.8f, .9f, .017f), new Cut(-64f, 2f, .9f, .022f) },
            ["airCleave"] = new[] { new Cut(-66f, 2.3f, 1.2f, .032f) },
            ["kage.swallowRun"] = new[] { new Cut(12f, 1.6f, 1f, .016f), new Cut(-9f, 2.2f, 1.6f, .028f) },
            ["kage.leapingWheel"] = new[] { new Cut(-61f, 2.4f, 1.1f, .032f) },
            ["kage.crossCut"] = new[] { new Cut(-26f, 1.7f, 1f, .016f), new Cut(27f, 1.8f, 1.1f, .018f) },
            ["kage.deepLunge"] = new[] { new Cut(Blade, 1.3f, 2.3f, .029f) },
            ["kage.stormWheel"] = new[] { new Cut(34f, 1.7f, .9f, .016f), new Cut(-6f, 2f, 1.1f, .018f), new Cut(51f, 1.9f, 1.4f, .029f) },
            ["kage.fallingStar"] = new[] { new Cut(-69f, 2.6f, .9f, .033f) },
        };

        const float Frame = 1f / 60f;

        // =====================================================================================
        //  THE PETALS: where they hang, metres ahead of him and up
        // =====================================================================================
        readonly struct Hung
        {
            public readonly float x, y, size, turn, fold;
            public readonly bool behind;
            public Hung(float x, float y, float size, float turn, float fold, bool behind = false) { this.x = x; this.y = y; this.size = size; this.turn = turn; this.fold = fold; this.behind = behind; }
        }

        // round him and between him and the foe, uneven, his face and hands free
        static readonly Hung[] Round =
        {
            new(-.95f, 1.6f, .19f, 24f, .9f), new(.34f, 2.12f, .17f, 152f, .55f, true), new(.86f, 1.4f, .2f, -38f, .8f), new(-1.2f, .62f, .15f, 200f, .6f, true),
            new(.74f, .42f, .17f, 68f, .95f), new(1.62f, 1.12f, .18f, 118f, .45f), new(2.05f, 1.92f, .15f, 10f, .7f, true),
        };
        static readonly Hung[] Few =
        {
            new(-.78f, 1.66f, .18f, 28f, .85f), new(.5f, 2.02f, .19f, 140f, .6f), new(1.22f, .62f, .15f, 62f, .9f, true), new(-1.1f, .58f, .15f, 205f, .5f, true), new(1.5f, 1.66f, .17f, -30f, .75f),
        };
        // over both of them and on both sides, for he ends two metres past the foe; metres from the foe
        static readonly Hung[] Wide =
        {
            new(-2.5f, 1.5f, .19f, 24f, .9f), new(-2.05f, .55f, .15f, 200f, .6f, true), new(-1.55f, 2.2f, .18f, 150f, .55f, true), new(-.78f, 1.58f, .17f, 62f, .8f), new(-.7f, 2.45f, .20f, -34f, .85f),
            new(-.3f, .4f, .15f, 118f, .5f, true), new(.42f, 2.3f, .17f, 12f, .7f, true), new(.72f, .7f, .19f, 74f, .95f), new(1.1f, 1.72f, .18f, 160f, .6f), new(1.6f, .38f, .15f, 40f, .8f, true),
            new(1.95f, 2.2f, .20f, -22f, .75f), new(3.2f, .66f, .17f, 130f, .5f), new(2.95f, 1.95f, .15f, 95f, .9f, true),
        };

        ShizukaLine _line;                  // of the blow he is making
        ShizukaPetals _petals;              // those that wait for a cut, a stance or the finisher
        ShizukaLine _across;                // the finisher's, whose ink stays until the blade is home
        bool _clicked, _hit, _imaged;       // this move: the blade is home; a blow of it landed; he has left his outline

        float Deck => Kage.rig != null ? Kage.rig.groundY : 0f;
        Vector2 Feet => Kage.Sprites != null ? Kage.Sprites.Stands : Kage.Pos;

        // =====================================================================================
        //  THE MOVE
        // =====================================================================================
        public override bool OwnStroke(MoveDef move) => true;               // the brush is loud: every blow with this sword at his side is a line
        public override bool OwnFinisherStroke(string finisherId) => true;
        public override bool SwingsExecutions => true;

        public override void Unequip()
        {
            _across?.Leave();
            _petals?.Fold();
            _line = _across = null;
            _petals = null;
        }

        public override void MoveStart(MoveDef move)
        {
            if (move == null) return;
            _line = null;
            _clicked = _hit = _imaged = false;
            switch (move.id)
            {
                case "counterStance":
                    V.ShizukaEdge(Kage, move, move.counterTo - 2f, move.counterTo + 2f);
                    Hang(Few, 3, Feet, null, 0f, 1.2f);
                    return;
                case ShizukaMoves.CounterId:
                    Mouth(.34f, 5f);
                    Hang(Few, Few.Length, Feet, null, 0f, 2f);
                    return;
                case "shizuka.nukitsuke" or ShizukaMoves.NotoId:
                    Mouth(.26f, 4f);
                    return;
            }
            // the blade is out: a hair on its edge until the first blow of it
            int first = int.MaxValue;
            foreach (var w in move.hits) if (w.sword) first = Mathf.Min(first, w.from);
            if (first is > 3 and < int.MaxValue) V.ShizukaEdge(Kage, move, Mathf.Max(0f, first - 6f), first);
        }

        // What it has drawn is hurried off by WeaponFx when it is broken off. The petals are nobody's but this class's (Vfx.ShizukaHang).
        public override void MoveEnd(MoveDef move, bool cut)
        {
            _line = null;
            if (_petals is not { Hanging: true } || Kage.PendingSilentCuts > 0) return;
            if (cut) _petals.Fold();
            else _petals.Fall();
        }

        /// <summary>The small effects written on a move. One outline is left where he was, however many the move asks for; no dust, no glint, no crimson line.</summary>
        public override bool MoveFx(FxKind kind, MoveDef move, int frame, Vector2 at)
        {
            switch (kind)
            {
                case FxKind.AfterImage:
                    if (!_imaged) Leaves(move.id == "backflip" ? -Facing : Facing);
                    _imaged = true;
                    return true;
                case FxKind.Dust or FxKind.Glint or FxKind.SlashLine:
                    return true;
                default:
                    return false;
            }
        }

        // =====================================================================================
        //  THE BLOW
        // =====================================================================================
        public override void Swing(in SwingFx s)
        {
            if (s.window == null) return;
            if (!s.window.sword) { Limb(s); return; }
            Cut cut = Cuts.TryGetValue(s.move.id, out var cuts) ? cuts[Mathf.Clamp(s.index, 0, cuts.Length - 1)]
                : new Cut(Lean(s.dir, s.facing), s.heavy ? 2.2f : 1.7f, s.heavy ? 1.6f : 1f, s.heavy ? .029f : .017f);
            float lean = float.IsNaN(cut.lean) ? Mathf.Clamp(Lean(s.tip - s.grip, s.facing), -9f, 9f) : cut.lean;
            Vector2 way = KMath.Dir(lean);
            way.x *= s.facing;
            Vector2 a = Above(s.tip - way * cut.behind, s.tip), b = Above(s.tip + way * cut.beyond, s.tip);
            _line = V.ShizukaDraw(a, b, cut.half, (s.heavy ? 19f : 12f) * Frame, (s.heavy ? 32f : 20f) * Frame);
        }

        // A fist or a boot: a short dark hair through it, with no light in it.
        void Limb(in SwingFx s)
        {
            Vector2 way = s.dir.sqrMagnitude > 1e-4f ? s.dir.normalized : new Vector2(s.facing, 0f);
            float reach = s.heavy ? 1.05f : .7f;
            _line = V.ShizukaDraw(Above(s.tip - way * reach, s.tip), Above(s.tip + way * (reach * .75f), s.tip), s.heavy ? .015f : .01f, 9f * Frame, (s.heavy ? 20f : 14f) * Frame, true);
        }

        public override void SwingEnd(in SwingFx s, bool landed)
        {
            if (s.move.id != ShizukaMoves.NotoId || !_hit || _line == null) return;       // a guard stopped it: no cut comes, and nothing waits for one
            // they come loose from the line as it thins, and are at rest before the blade is home
            float home = (s.move.sheathFrom - Kage.MoveTime - 2f) * Frame;
            Hang(Round, Round.Length, Feet, _line, Mathf.Clamp(home, .12f, .3f), 1.6f);
        }

        public override bool Hit(in HitInfo info, Vector2 at, Vector2 dir, bool strong)
        {
            if (info.origin != HitOrigin.Melee || info.w == null) return false;
            _hit = true;
            Contact(at, info.w.sword && _line != null ? _line.Way : dir, info.w.sword, strong);
            return true;
        }

        void Contact(Vector2 at, Vector2 dir, bool blade, bool strong)
        {
            float lean = KMath.Ang(dir), side = dir.x < 0f ? -1f : 1f;
            V.ShizukaNick(at, lean + 5f * side, blade ? strong ? .62f : .36f : strong ? .42f : .24f, strong);
            V.ShizukaSlivers(at, lean, blade ? strong ? 9 : 4 : strong ? 7 : 3, blade ? 17f : 48f, strong ? .95f : .5f, (strong ? 20f : 14f) * Frame);
            if (blade)
            {
                V.ShizukaLens(at, lean - 13f * side, strong ? .6f : .34f, strong ? .034f : .021f, 3f, strong ? 18f : 12f, false);
                if (strong) V.ShizukaLens(at + Vector2.up * .05f, lean + 47f * side, .44f, .028f, 6f, 17f, false);
            }
            else if (strong) V.ShizukaHush(at, .55f, 1f, 13f, .22f);
            if (strong) Shed(at, side, 3);
        }

        public override bool Guarded(in HitInfo info, Vector2 at, Vector2 dir)
        {
            if (info.origin != HitOrigin.Melee || info.w == null) return false;
            bool blade = info.w.sword;
            Vector2 way = blade && _line != null ? _line.Way : dir;
            _line?.StopAt(at);
            V.ShizukaBar(at, KMath.Ang(way), blade ? .34f : .22f);
            V.ShizukaSlivers(at, KMath.Ang(-way), blade ? 5 : 3, 42f, .55f, 14f * Frame);
            return true;
        }

        // =====================================================================================
        //  THE SCABBARD AND THE SILENT CUT
        // =====================================================================================
        public override bool Trait(string trait, Vector2 at, Vector2 dir, float amount)
        {
            switch (trait)
            {
                case "sheathe":
                    return true;                            // nothing shines on the foe: he does not know yet
                case "echo":
                    V.ShizukaSilentCuts(at, dir.x < 0f ? -1f : 1f, amount > 1f);
                    _petals?.Fall();
                    return true;
                case "ready":
                    V.ShizukaReady(Kage, amount);
                    return true;
                case "riposte":
                    return true;                            // the needle at the scabbard and the petals say it (MoveStart)
                case "quake":
                    V.ShizukaStep(at + new Vector2(0f, Deck), 1.6f);
                    V.ShizukaSlivers(at + new Vector2(0f, Deck + .06f), 90f, 7, 66f, .6f, 16f * Frame);
                    return true;
                default:
                    return false;
            }
        }

        public override void Tick(float dt, float real)
        {
            var move = Kage.IsAttacking ? Kage.move : null;
            if (move is { sheathFrom: >= 0 })
            {
                if (!_clicked && Kage.MoveTime >= move.sheathFrom)
                {
                    _clicked = true;
                    V.ShizukaMouth(MouthAt, 90f, move.id == ShizukaMoves.NotoId ? .46f : .32f, 5f * Frame);
                    if (!_hit) _petals?.Fold();             // it met nobody: there is nothing to wait for
                }
                // the foe the cut was waiting for is gone: let them go
                if (Kage.MoveTime > move.sheathTo && Kage.PendingSilentCuts == 0) _petals?.Fall();
            }
            if (_petals is { Hanging: false }) _petals = null;
        }

        // The mouth of the scabbard, or the hilt at his hip where the drawing does not say.
        Vector2 MouthAt => At(SpritePoint.Scabbard, Weapon(.04f));

        void Mouth(float size, float frames)
        {
            Vector2 at = MouthAt, along = Weapon(1f) - Weapon(0f);
            V.ShizukaMouth(at, KMath.Ang(along) + 90f, size, frames * Frame);
        }

        // =====================================================================================
        //  DEFENCE AND FOOTWORK
        // =====================================================================================
        public override bool Parry(Vector2 at, Vector2 toward, bool perfect)
        {
            V.ShizukaParry(at, toward, perfect, Deck);
            if (perfect) Shed(at, toward.x < 0f ? -1f : 1f, 3, .3f);
            return true;
        }

        public override bool Dash(int frame, float dir, bool grounded)
        {
            if (frame == 0) Leaves(dir);
            return true;                                    // one outline, one petal, and then nothing
        }

        // His outline stays where he was, with one petal beside it that drops as it folds.
        void Leaves(float dir)
        {
            V.ShizukaAfterimage(Kage.rig);
            Vector2 at = Feet + new Vector2(-dir * .34f, 1.42f);
            var one = new[] { new ShizukaPetals.Petal { from = at, rest = at, size = .18f, turn = dir > 0f ? 32f : 148f, fold = .8f } };
            V.ShizukaHang(new ShizukaPetals { all = one, deck = Deck, most = 12f * Frame }, Kage);
        }

        public override bool OwnSteps => true;              // his feet make no dust
        public override void Step(Vector2 at, float weight) => V.ShizukaStep(at, Mathf.Clamp01(weight));

        // =====================================================================================
        //  THE FINISHER
        // =====================================================================================
        public override bool Finisher(string finisherId, int blow, bool last, Vector2 at, Vector2 dir)
        {
            float side = dir.x < 0f ? -1f : 1f;
            if (finisherId != SpriteClips.FinisherBladeCut)
            {
                Contact(at, dir, false, last);
                if (!last) return true;
                V.ShizukaLens(at, side > 0f ? -24f : 204f, .8f, .042f, 0f, 22f, true);
                V.ShizukaLens(at, side > 0f ? 36f : 144f, .65f, .036f, 3f, 22f, true);
                return true;
            }
            if (last)
            {
                V.ShizukaLastCuts(at, side);
                _across?.Leave();
                _petals?.Fall();
                _across = null;
                return true;
            }
            if (blow < 7)
            {
                Contact(at, dir, false, blow is 3 or 4 or 5);
                // the last kick: they go up off him, and hang before his thumb is on the guard
                if (blow == 6) Hang(Wide, Wide.Length, new Vector2(at.x, Deck), null, .4f, 3.5f, at);
                return true;
            }
            // the draw: one line through the foe and out over both sides of him. Its ink stays until the blade is home
            Vector2 way = new Vector2(side, -.03f).normalized;
            _across = V.ShizukaDraw(at - way * 3.6f, at + way * 3.4f, .038f, 26f * Frame, 84f * Frame);
            V.ShizukaNick(at, KMath.Ang(way) + 4f * side, .75f, true);
            V.ShizukaSlivers(at, KMath.Ang(way), 8, 10f, 1.1f, 20f * Frame);
            return true;
        }

        // Between the blows only his feet are to be seen: a hair on the deck where the shared effects throw dust.
        public override bool FinisherBeat(string finisherId, int beat, FinisherCue cues, Vector2 at)
        {
            const FinisherCue Feet = FinisherCue.Stomp | FinisherCue.Dust | FinisherCue.Leap | FinisherCue.Land;
            if ((cues & Feet) != 0) V.ShizukaStep(new Vector2(this.Feet.x, Deck), (cues & (FinisherCue.Stomp | FinisherCue.Land)) != 0 ? 1.2f : .6f);
            return true;
        }

        // =====================================================================================
        //  HELP
        // =====================================================================================
        /// <summary>
        /// Petals that wait: the first <paramref name="n"/> of <paramref name="where"/> about <paramref name="feet"/>. They come off <paramref name="line"/>, or out of <paramref name="off"/>, in
        /// <paramref name="gather"/> seconds; with none they are there at once.
        /// </summary>
        void Hang(Hung[] where, int n, Vector2 feet, ShizukaLine line, float gather, float most, Vector2? off = null)
        {
            _petals?.Fall();
            var all = new ShizukaPetals.Petal[n];
            float facing = Facing >= 0f ? 1f : -1f;
            for (int i = 0; i < n; i++)
            {
                var h = where[i];
                Vector2 rest = new(feet.x + h.x * facing, Deck + h.y);
                all[i] = new ShizukaPetals.Petal
                {
                    from = line != null ? line.At(.12f + .7f * i / Mathf.Max(1, n - 1)) : off ?? rest, rest = rest,
                    size = h.size, turn = facing > 0f ? h.turn : 180f - h.turn, fold = h.fold, behind = h.behind,
                };
            }
            _petals = V.ShizukaHang(new ShizukaPetals { all = all, deck = Deck, gather = gather, most = most }, Kage);
        }

        // A few petals off a heavy blow. They stop, wait half a second and drop.
        void Shed(Vector2 at, float side, int n, float most = .4f)
        {
            var all = new ShizukaPetals.Petal[n];
            for (int i = 0; i < n; i++)
                all[i] = new ShizukaPetals.Petal
                {
                    from = at, rest = new Vector2(at.x + side * (.3f + .34f * i), Mathf.Max(Deck + .3f, at.y + (i % 2 == 0 ? .5f - .14f * i : -.28f))),
                    size = .15f + .02f * (i % 3), turn = 30f + 74f * i, fold = .9f - .2f * (i % 3),
                };
            V.ShizukaHang(new ShizukaPetals { all = all, deck = Deck, gather = 14f * Frame, most = most }, Kage);
        }

        /// <summary>The lean of a direction in degrees, as if he faced right.</summary>
        static float Lean(Vector2 way, float facing) => way.sqrMagnitude < 1e-6f ? 0f : KMath.Ang(new Vector2(way.x * (facing < 0f ? -1f : 1f), way.y));

        /// <summary>An end of a line, drawn back along it to where it leaves the deck.</summary>
        Vector2 Above(Vector2 end, Vector2 through)
        {
            float low = Deck + .05f;
            if (end.y >= low) return end;
            return through.y <= low + .02f ? new Vector2(end.x, low) : Vector2.Lerp(through, end, (through.y - low) / (through.y - end.y));
        }
    }
}
