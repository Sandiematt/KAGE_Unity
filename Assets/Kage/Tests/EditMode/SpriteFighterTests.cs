using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kage.CombatLab;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// Sprite fighters (SAN-170, ADR-0015), in fights built from the character catalog by id: who is drawn from a sprite set, which clip each
    /// state and move shows, that a strike's drawing shows exactly while the blow is live and ends where it lands, and that the drawing
    /// changes nothing in the fight.
    /// </summary>
    public class SpriteFighterTests
    {
        /// <summary>
        /// Blows that land more than <see cref="SpriteBridge.MaxSlide"/> beyond the drawn weapon, by character: a gap for the
        /// move or the art to close. A blow that no longer belongs here fails the test too, so the list stays true. Kage's two longest
        /// katanas cut 3 cm too far for the approved SwordFlurry (0.48 m, SAN-174).
        /// </summary>
        static readonly Dictionary<string, string[]> TooFar = new()
        {
            ["kage+shinsen"] = new[] { "crownWheel" }, ["kage+mugen_no_ha"] = new[] { "crownWheel" },
        };

        GameObject _root;
        SimulationMode2D _mode;

        [SetUp]
        public void SetUp() => _mode = Physics2D.simulationMode;

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root);
            GameFeel.ManualClock = null;
            Physics2D.simulationMode = _mode;
        }

        /// <summary>
        /// Every character with a set, and Kage once with each weapon he is drawn with: "kage+shizuka". His bare set is Kage with his fists. What only his
        /// own style plays (Rock Smash, Sun Wheel) is in KageWeaponSpriteTests, because here he stands in the foe's place.
        /// </summary>
        static IEnumerable<string> SpriteCharacters() => SpriteSheetMemory.Sets().SelectMany(s => SpriteRoster.KageKatanas.Values.Contains(s.name)
            ? SpriteRoster.KageKatanas.Where(w => w.Value == s.name).Select(w => KageCharacter.Id + "+" + w.Key)
            : new[] { s.name == SpriteRoster.KageBare ? KageCharacter.Id + "+fists"
                : SpriteRoster.KageWeapons.FirstOrDefault(w => w.Value == s.name).Key is string weapon ? KageCharacter.Id + "+" + weapon : s.name });

        static CharacterDef Def(string who)
        {
            var def = CharacterCatalog.Get(who.Split('+')[0]);
            if (who.Contains('+'))
            {
                def.weaponId = who.Split('+')[1];
                def.family = WeaponFamilies.FamilyIdOf(def.weaponId);
            }
            return def;
        }

        (FightLoop loop, Fighter kage, Fighter foe) Fight(string id, float distance = 3f, bool sprites = true, IInputSource kageInput = null, IInputSource foeInput = null)
        {
            if (_root != null) Object.DestroyImmediate(_root);
            _root = new GameObject("Sprite fight");
            var b = new FightBuilder(_root.transform, 170, manualClock: true);
            b.Context.SpriteFighters = sprites;
            b.AddGround();
            var kage = b.Spawn(CharacterCatalog.Get(KageCharacter.Id), 0, kageInput ?? new ScriptedInput());
            var foe = b.Spawn(Def(id), 1, foeInput ?? new ScriptedInput());
            b.Build().Begin();
            kage.ResetForRound(-distance / 2, 1f);
            foe.ResetForRound(distance / 2, -1f);
            kage.BeginFight();
            foe.BeginFight();
            b.Loop.StepHeadless();
            return (b.Loop, kage, foe);
        }

        static void Step(FightLoop loop, int frames) { for (int i = 0; i < frames; i++) loop.StepHeadless(); }

        static void StepUntil(FightLoop loop, System.Func<bool> done, string what, int most = 400)
        {
            for (int i = 0; i < most; i++)
            {
                if (done()) return;
                loop.StepHeadless();
            }
            Assert.Fail("never came: " + what);
        }

        /// <summary>
        /// Every move a fighter can play: his set's, his abilities' with the variant each phase picks, and those that go on from another, follow a hit, answer
        /// a caught blow or a grab that takes nobody.
        /// </summary>
        internal static List<MoveDef> MovesOf(Fighter f)
        {
            var moves = f.moves.All.ToList();
            foreach (string id in f.Character.abilities) moves.Add(f.AbilityMove(id));
            moves.Add(f.Style?.riposte);
            if (f.Phases != null) moves.AddRange(f.Phases.Boss.phases.SelectMany(p => new[] { p.enterMove, p.lastStand }));
            if (f.CharacterId == Utsushi.Id) moves.AddRange(UtsushiInside.TakenHands);      // which of them he plays goes by Kage's last blow
            if (f.CharacterId == Raikon.Id) moves.Add(RaikonAscendant.ArcAnchorRecall);       // a frame of Arc Anchor starts it, so no move leads to it
            // the brothers go on with their bare hands once the wooden swords are down
            if (f.CharacterId == YoungKage.Id) moves.AddRange(SparHands.Elder.buildMoves(new MoveSets().Get(WeaponFamilies.Katana)).All);
            if (f.CharacterId == YoungRem.Id) moves.AddRange(SparHands.Younger.buildMoves(new MoveSets().Get(WeaponFamilies.Katana)).All);
            moves.RemoveAll(m => m == null);
            for (int i = 0; i < (f.Phases?.Count ?? 0); i++)
            {
                f.Phases.JumpTo(i);
                foreach (var move in moves.ToArray())
                    if (move.variantFor?.Invoke(f) is MoveDef variant) moves.Add(variant);
            }
            f.Phases?.JumpTo(0);
            for (int i = 0; i < moves.Count; i++)
                foreach (var next in new[] { moves[i].then, moves[i].onContact, moves[i].counterAnswer, moves[i].braceAnswer, moves[i].whiff })
                    if (next != null && !moves.Contains(next)) moves.Add(next);
            return moves.Distinct().ToList();
        }

        static HitInfo Blow(Fighter from, Fighter to, HitWindow w) => new()
        {
            attacker = from, w = w, dmg = w.dmg, kb = new Vector2(w.kb.x * Mathf.Sign(to.Pos.x - from.Pos.x), w.kb.y),
            contact = to.Pos + Vector2.up, moveId = "test", window = -1,
        };
        static HitWindow Heavy => new() { dmg = 1, level = HitLevel.Mid, stun = 24, kb = new Vector2(1.5f, 0f), heavy = true };
        static HitWindow Launcher => new() { dmg = 1, level = HitLevel.Mid, stun = 20, kb = new Vector2(2.5f, 5.5f), launch = true, heavy = true };

        // ---------------------------------------------------------------------------------------------- who is one
        [Test]
        public void TheIronclad_IsDrawnFromHisSet_AndHisRigIsHidden()
        {
            var (loop, _, foe) = Fight(OrderIronclad.Id);
            Assert.IsNotNull(foe.Sprites, "drawn from a set");
            Assert.IsTrue(foe.Sprites.Body.enabled && foe.Sprites.Body.sprite != null, "a drawing on show");
            Assert.AreEqual(SpriteClips.Idle, foe.Sprites.Clip.id);
            Assert.IsTrue(foe.rig.Renderers.All(r => r.forceRenderingOff), "every part hidden");
        }

        [Test]
        public void AFightInRealTime_AndFoeMenuPortraits_UseTheCurrentSprites()
        {
            // Owner order 2026-12-29: preview screens (campaign sub-boss/foe cards) show the foe's current sprite design, not the old part set.
            _root = new GameObject("Sprite fight");
            var b = new FightBuilder(_root.transform, 170, manualClock: false);
            Assert.IsNotNull(b.Spawn(CharacterCatalog.Get(OrderIronclad.Id), 1, new ScriptedInput()).Sprites, "the arena and the campaign build their fights so");
            ProfileKage card = null;
            var box = new GameObject("Card", typeof(RectTransform));
            box.transform.SetParent(_root.transform, false);
            ProfileKage.EnsureFoe(ref card, _root.transform, (RectTransform)box.transform, OrderIronclad.Id, 300, 400);
            try { Assert.IsNotNull(card.Fighter.Sprites, "a foe's portrait in the menu uses its current sprite set"); }
            finally { Object.DestroyImmediate(card.gameObject); }
        }

        [Test]
        public void TheHudsPortrait_CapturesTheCurrentSpriteHead()
        {
            // Owner order 2026-12-29: HUD medals for sprite fighters capture their current Idle sprite rather than the old part-set rig.
            Color32[] Medal(bool sprites)
            {
                if (_root != null) Object.DestroyImmediate(_root);
                _root = new GameObject("Sprite fight");
                var b = new FightBuilder(_root.transform, 170, manualClock: false);
                b.Context.SpriteFighters = sprites;
                var foe = b.Spawn(CharacterCatalog.Get(OrderIronclad.Id), 1, 2f, -1f, new ScriptedInput());
                var portrait = new HudPortrait();
                var active = RenderTexture.active;
                var read = new Texture2D(HudPortrait.Size, HudPortrait.Size, TextureFormat.RGBA32, false);
                try
                {
                    Assert.IsTrue(portrait.Capture(foe));
                    Assert.AreEqual(sprites, foe.rig.Renderers.All(r => r.forceRenderingOff), "as before the capture");
                    if (sprites) Assert.IsFalse(foe.Sprites.Body.forceRenderingOff, "and the drawing is back");
                    RenderTexture.active = portrait.Texture;
                    read.ReadPixels(new Rect(0, 0, HudPortrait.Size, HudPortrait.Size), 0, 0);
                    return read.GetPixels32();
                }
                finally
                {
                    RenderTexture.active = active;
                    Object.DestroyImmediate(read);
                    foreach (var c in Resources.FindObjectsOfTypeAll<Camera>().Where(c => c.name == "HudPortraitCamera").ToArray()) Object.DestroyImmediate(c.gameObject);
                    Object.DestroyImmediate(portrait.Texture);
                }
            }
            Color32[] parts = Medal(false), drawn = Medal(true);
            Assert.Greater(drawn.Count(p => p.a > 128), 2000, "the current sprite head fills the medal");
            Assert.Greater(parts.Count(p => p.a > 128), 2000, "part-set fallback still draws when sprites are disabled");
        }

        [Test]
        public void Akari_IsDrawnFromHerSet_InTheStanceOfEachPhase()
        {
            var (loop, kage, akari) = Fight(Akari.Id);
            Assert.IsNotNull(akari.Sprites, "she was the last one drawn by her part set, until 2026-12-30");
            var all = akari.Sprites.Set.Whole.Clips;
            SpriteClip Shown(int phase, string id)
            {
                akari.Phases.JumpTo(phase);
                return akari.Sprites.Set.Clips[id];
            }
            Assert.AreSame(all["Idle"], Shown(0, "Idle"));
            Assert.AreSame(all["Idle@crimson"], Shown(1, "Idle"));
            Assert.AreSame(all["Idle@demon"], Shown(2, "Idle"));
            // the rings are out from the second phase on, and the demon moves in drawings of her own
            foreach (string id in new[] { "Walk", "Run", "Block", "HitRecoil" })
            {
                Assert.AreSame(all[id + "@crimson"], Shown(1, id), id);
                Assert.AreSame(all[id + "@demon"], Shown(2, id), id);
            }
            Assert.AreSame(all["Parry"], Shown(1, "Parry"), "what a stance has no drawing for is the one below it");
            Assert.AreSame(all["Parry@demon"], Shown(2, "Parry"));
        }

        [Test]
        public void EverySet_KeepsTheClipContract_AndNamesItsCharactersMoves()
        {
            CollectionAssert.Contains(SpriteCharacters(), OrderIronclad.Id);
            foreach (string id in SpriteCharacters())
            {
                var (loop, kage, foe) = Fight(id);
                var set = foe.Sprites.Set;
                CollectionAssert.IsEmpty(SpriteClips.Problems(set.Library), id);
                Assert.AreEqual(foe.CharacterId, set.Library.character);
                // the clips as drawn: one cut together from others (SpriteSplice) has no pictures of its own, and may stand in the place of one that has
                Assert.AreEqual(set.Library.clips.Sum(c => c.images.Length), set.sprites.Length, id);
                // Kage's approved clips have names of their own and list his moves with any katana: KageSpriteTests holds those
                if (foe.CharacterId == KageCharacter.Id) continue;
                var known = MovesOf(foe).Select(m => m.id).ToHashSet();
                if (foe.Has(CharacterFlags.CanThrowKunai)) known.Add(Fighter.KunaiProjectile.id);        // Special + Down, the one throw no set holds
                // A foe with a set of his own may leave a drawing of his family's move unused: the art stays until it is pruned.
                var family = new MoveSets().Get(foe.Family.id).All.Select(m => m.id).ToHashSet();
                foreach (var clip in set.Clips.Values)
                {
                    // a clip keeps the name of the move it was first drawn for, and may show others now (docs/foe-move-sets.md)
                    if (SpriteClips.IsAttack(clip.id)) Assert.IsTrue(known.Contains(clip.id) || family.Contains(clip.id) || clip.moves.Length > 0, $"{clip.id} shows no move of {id}");
                    foreach (string move in clip.moves) Assert.IsTrue(known.Contains(move), $"{clip.id} names {move}, which is not a move of {id}");
                }
            }
        }

        // ---------------------------------------------------------------------------------------------- blows
        [TestCaseSource(nameof(SpriteCharacters))]
        public void EveryStrikeIsDrawn_ExactlyWhileItIsLive(string id)
        {
            var (loop, kage, foe) = Fight(id, 8f);
            foreach (var move in MovesOf(foe).Where(m => m.hits.Count > 0)) Strikes(loop, foe, move);
        }

        [Test]
        public void AMoveWithSeveralWindows_ShowsAStrikeInEach_AndNoneBetween()
        {
            var (loop, kage, foe) = Fight(OrderIronclad.Id, 8f);
            foe.DrawFrom(Altered(foe.Sprites.Set, m => m.clips.First(c => c.id == "cleaver.charge").strikes = new[] { 2, 6, 10 }));
            var move = new MoveDef("cleaver.charge", "Three blows", 70);
            foreach (var (from, to) in new[] { (14, 17), (30, 36), (50, 52) })
                move.Hit(from, to, new[] { HitPoint.Blade }, 1, HitLevel.Mid, Vector2.zero);
            Strikes(loop, foe, move);
        }

        /// <summary>The hands that play a move to its end: the Tremor Drag goes on only while the Weapon button is down.</summary>
        internal static ScriptedInput HandsFor(MoveDef move) => new() { holdWeapon = move.id == HammerMoves.TremorDragId };

        static void Strikes(FightLoop loop, Fighter f, MoveDef move)
        {
            f.input = HandsFor(move);
            f.ResetForRound(4f, -1f);
            f.BeginFight();
            // room to finish a blow in the air before the floor ends it
            if (move.airborne) f.rb.position = f.transform.position = new Vector2(4f, 9f);
            f.StartMove(move);
            var shown = new HashSet<int>();
            var drawn = new HashSet<HitWindow>();
            int first = move.hits.Min(w => w.from), last = move.hits.Max(w => w.to);
            for (int i = 0; i < move.total + 2; i++)
            {
                loop.StepHeadless();
                if (f.move != move) break;
                bool live = move.hits.Any(w => f.moveFrame >= w.from && f.moveFrame <= w.to);
                var clip = f.Sprites.Clip;
                Assert.IsTrue(clip.strikes.Length > 0, $"{move.id} is shown by {clip.id}, which strikes nothing");
                // a clip with fewer strikes than the move has blows, or with no picture between its strikes, holds one from blow to blow
                bool apart = clip.strikes.Length >= move.hits.Count && clip.strikes.Zip(clip.strikes.Skip(1), (a, b) => b - a).All(d => d > 2);
                bool held = !live && !apart && f.moveFrame > first && f.moveFrame < last;
                if (!held) Assert.AreEqual(live, clip.Live((int)f.Sprites.Exposure), $"{move.id} frame {f.moveFrame}: {clip.id} at {f.Sprites.Exposure}");
                Assert.AreEqual(clip.sprites[clip.At(f.Sprites.Exposure)], f.Sprites.Body.sprite);       // equal, not the same: a sheet read again gets a new wrapper
                if (live) shown.Add(f.moveFrame);
                drawn.UnionWith(move.hits.Where(w => f.moveFrame >= w.from && f.moveFrame <= w.to));
            }
            Assert.AreEqual(move.hits.Count, drawn.Count, move.id + " drew every blow");
            // a quick weapon passes over some frames
            if (Mathf.Approximately(f.PlaybackRate, 1f)) Assert.AreEqual(move.hits.SelectMany(w => Enumerable.Range(w.from, w.to - w.from + 1)).Distinct().Count(), shown.Count, move.id + " played out every live frame");
        }

        [TestCaseSource(nameof(SpriteCharacters))]
        public void TheDrawnWeaponEndsWhereTheBlowLands(string id)
        {
            var (loop, kage, foe) = Fight(id, 8f);
            var far = new List<string>();
            var loose = new List<string>();
            var report = new List<string>();
            foreach (var move in MovesOf(foe).Where(m => m.hits.Count > 0))
            {
                foe.input = HandsFor(move);
                foe.ResetForRound(4f, -1f);
                foe.BeginFight();
                if (move.airborne) foe.rb.position = foe.transform.position = new Vector2(4f, 9f);
                foe.StartMove(move);
                float lands = float.MinValue, drawn = float.MinValue, slide = 0f;
                for (int i = 0; i < move.total && (i == 0 || foe.move == move); i++)
                {
                    loop.StepHeadless();
                    if (foe.move != move) break;
                    Assert.That(foe.Sprites.Slide, Is.InRange(0f, SpriteBridge.MaxSlide + 1e-4f), $"{move.id} frame {foe.moveFrame}");
                    foreach (var w in move.hits.Where(w => foe.moveFrame >= w.from && foe.moveFrame <= w.to))
                    {
                        lands = Mathf.Max(lands, (Tip(foe, w).x - foe.Pos.x) * foe.facing);
                        drawn = Mathf.Max(drawn, (foe.Sprites.Contact.x - foe.Pos.x) * foe.facing);
                        slide = Mathf.Max(slide, foe.Sprites.Slide);
                    }
                }
                float gap = lands - (drawn - slide);
                report.Add($"{move.id}: lands {lands:F2}, drawn {drawn - slide:F2}, gap {gap:F2}, slid {slide:F2}");
                if (gap > SpriteBridge.MaxSlide) far.Add(move.id);
                // the dive's hits are baked from its drawings (YamigamaMoves.FitWeapons), to the centimetre. What is measured here is the chain of the hidden rig, and in the air no picture slides to it
                else if (lands - drawn >= .06f && move.id != "chain.shadowFall") loose.Add(report.Last());
            }
            Debug.Log($"[Sprite reach] {id}\n" + string.Join("\n", report));
            CollectionAssert.IsEmpty(loose, "slid short of the blow");
            CollectionAssert.AreEquivalent(TooFar.TryGetValue(id, out var known) ? known : new string[0], far,
                $"{id}: blows more than {SpriteBridge.MaxSlide} m beyond the drawn weapon\n" + string.Join("\n", report));
        }

        /// <summary>Where the furthest point of a live blow is now: the tip of the part of the weapon that hits, or the fist or boot.</summary>
        internal static Vector2 Tip(Fighter f, HitWindow w) => w.points[0] switch
        {
            HitPoint.Blade when w.chainWhip => f.ActiveWeaponTipWorld(w),
            HitPoint.Blade => f.rig.World(B.Sword, Vector2.Lerp(f.BladeBaseLocal, f.BladeTipLocal, w.bladeTo)),
            HitPoint.BladeN => f.rig.World(B.HandN, f.NearBladeTipLocal),
            HitPoint.Hilt => f.rig.World(B.HandF, f.def.hiltLocal),
            HitPoint.FootN or HitPoint.ShinN => f.rig.World(B.FootN, f.def.footTipLocal),       // a shin's blow reaches as far as its foot
            HitPoint.FootF => f.rig.World(B.FootF, f.def.footTipLocal),
            HitPoint.Fist => f.rig.World(B.HandN, f.def.fistLocal),
            HitPoint.FistF => f.rig.World(B.HandF, f.def.BindLocal(B.Sword)),
            HitPoint.KneeN => f.rig.World(B.LegNL, Vector2.zero),
            HitPoint.Head => f.rig.World(B.Head, f.BrowLocal),
            _ => throw new System.NotSupportedException(w.points[0].ToString()),
        };

        // ---------------------------------------------------------------------------------------------- states
        [Test]
        public void Guard_Walk_Hit_AndThrown_HaveTheirDrawings()
        {
            var (loop, kage, foe) = Fight(OrderIronclad.Id);
            foe.input = new ScriptedInput().Add(20, fwd: 1);
            Step(loop, 10);
            Assert.AreEqual(FState.Walk, foe.state);
            Assert.AreEqual(SpriteClips.Walk, foe.Sprites.Clip.id);
            float at = foe.Sprites.Exposure;
            Step(loop, 4);
            Assert.Greater(Mathf.Repeat(foe.Sprites.Exposure - at, foe.Sprites.Clip.frameCount), 0f, "steps on as he covers ground");

            foe.input = new ScriptedInput().Add(40, buttons: "G");
            Step(loop, 40);
            Assert.AreEqual(SpriteClips.Block, foe.Sprites.Clip.id);
            Assert.AreEqual(foe.Sprites.Clip.frameCount - 1, (int)foe.Sprites.Exposure, "the guard is up and held");

            foe.input = new ScriptedInput();
            Step(loop, 4);
            Assert.AreEqual(SpriteClips.Block, foe.Sprites.Clip.id, "a foe lowers his guard the way he raised it");
            Assert.Less(foe.Sprites.Exposure, foe.Sprites.Clip.frameCount - 1);
            Step(loop, 16);
            Assert.AreEqual(SpriteClips.Idle, foe.Sprites.Clip.id);
            foe.ReceiveHit(Blow(kage, foe, Heavy));
            Step(loop, 1);
            Assert.AreEqual(FState.Hitstun, foe.state);
            Assert.AreEqual(SpriteClips.HitRecoil, foe.Sprites.Clip.id);
            Step(loop, 5);
            float reel = foe.Sprites.Exposure;
            foe.ReceiveHit(Blow(kage, foe, Heavy));
            Step(loop, 1);
            Assert.Less(foe.Sprites.Exposure, reel, "a second blow starts the recoil again");

            StepUntil(loop, () => foe.state == FState.Idle, "out of the stun");
            kage.ResetForRound(0f, 1f);
            foe.ResetForRound(.7f, -1f);
            kage.BeginFight();
            foe.BeginFight();
            kage.StartMove(kage.moves.throwGrab);
            StepUntil(loop, () => foe.state == FState.Thrown, "the throw", 20);
            Step(loop, 2);
            Assert.AreEqual(SpriteClips.HitRecoil, foe.Sprites.Clip.id);
        }

        [Test]
        public void ALaunch_AFall_AndAGetUp_FallBackOnTheDeathClip()
        {
            var (loop, kage, foe) = Fight(OrderIronclad.Id);
            // an incomplete set: SpriteClips.Missing names both clips
            foe.DrawFrom(Altered(foe.Sprites.Set, m => m.clips = m.clips.Where(c => c.id != SpriteBridge.Launched && c.id != SpriteBridge.GetUp).ToArray()));
            foe.ReceiveHit(Blow(kage, foe, Launcher));
            float before = 0f;
            for (int i = 0; i < 30 && foe.state != FState.Down; i++)
            {
                Step(loop, 1);
                if (foe.state != FState.Launched) continue;
                Assert.AreEqual(SpriteClips.Death, foe.Sprites.Clip.id);
                float share = foe.Sprites.Exposure / foe.Sprites.Clip.frameCount;
                Assert.GreaterOrEqual(share, before - 1e-3f, "further over with every picture");
                before = share;
            }
            Assert.That(before, Is.GreaterThan(.3f), "tipping over in the air");

            StepUntil(loop, () => foe.state == FState.Down, "the floor");
            Step(loop, 25);
            Assert.AreEqual(foe.Sprites.Clip.frameCount - 1, (int)foe.Sprites.Exposure, "lying");

            StepUntil(loop, () => foe.move != null && foe.move == foe.moves.getUp, "the get-up");
            float last = float.MaxValue;
            while (foe.move == foe.moves.getUp)
            {
                Assert.AreEqual(SpriteClips.Death, foe.Sprites.Clip.id);
                Assert.LessOrEqual(foe.Sprites.Exposure, last, "the fall run back");
                last = foe.Sprites.Exposure;
                Step(loop, 1);
            }
            Assert.Less(last, 2f, "on his feet at the end");
        }

        [Test]
        public void AKnockOut_ThrowsHimOver_AndAStoryKneelRaisesHim()
        {
            var (loop, kage, foe) = Fight(OrderIronclad.Id);
            foe.health = 1f;
            foe.ReceiveHit(Blow(kage, foe, new HitWindow { dmg = 30, level = HitLevel.Mid, stun = 12, kb = new Vector2(2.6f, 2.2f), heavy = true }));
            Assert.AreEqual(FState.KO, foe.state);
            StepUntil(loop, () => foe.Sprites.Clip.id == SpriteBridge.Launched, "off his feet", 8);       // the knock-out's slow motion holds some frames
            Assert.Less(foe.Sprites.Exposure, 3f, "from the start");
            StepUntil(loop, () => foe.Sprites.Clip.id == SpriteClips.Death, "the deck", 240);
            Step(loop, 240);
            Assert.AreEqual(foe.Sprites.Clip.frameCount - 1, (int)foe.Sprites.Exposure, "held on the floor");
            Assert.AreEqual(0f, foe.Sprites.Body.transform.position.y, .03f);

            foe.StoryKneel(kage, true);
            Step(loop, 1);
            Assert.AreEqual(SpriteClips.Death, foe.Sprites.Clip.id);
            Assert.That(foe.Sprites.Exposure / foe.Sprites.Clip.frameCount, Is.InRange(.3f, .5f), "crouched, not lying");
            Assert.AreEqual(foe.transform.position.x, foe.Sprites.Body.transform.position.x, .01f);
        }

        [Test]
        public void LaunchedGetUpAndKneelClips_AreUsedWhenTheSetHasThem()
        {
            var (loop, kage, foe) = Fight(OrderIronclad.Id);
            foe.DrawFrom(Altered(foe.Sprites.Set, m => m.clips = m.clips.Concat(new[] { SpriteBridge.Launched, SpriteBridge.GetUp, SpriteBridge.Kneel }.Where(id => m.clips.All(c => c.id != id)).Select(id =>
            {
                var copy = JsonUtility.FromJson<SpriteClip>(JsonUtility.ToJson(m.clips.First(c => c.id == SpriteClips.HitRecoil)));
                copy.id = id;
                return copy;
            })).ToArray()));
            foe.ReceiveHit(Blow(kage, foe, Launcher));
            Step(loop, 2);
            Assert.AreEqual(SpriteBridge.Launched, foe.Sprites.Clip.id);
            StepUntil(loop, () => foe.move != null && foe.move == foe.moves.getUp, "the get-up");
            Assert.AreEqual(SpriteBridge.GetUp, foe.Sprites.Clip.id);
            foe.StoryKneel(kage, true);
            Step(loop, 1);
            Assert.AreEqual(SpriteBridge.Kneel, foe.Sprites.Clip.id);
        }

        [Test]
        public void EveryMove_HasADrawing()
        {
            foreach (string id in SpriteCharacters())
            {
                var (loop, kage, foe) = Fight(id, 8f);
                foreach (var move in MovesOf(foe))
                {
                    foe.ResetForRound(4f, -1f);
                    foe.BeginFight();
                    foe.StartMove(move);
                    for (int i = 0; i < move.total; i++)
                    {
                        loop.StepHeadless();
                        Assert.IsNotNull(foe.Sprites.Body.sprite, $"{id} {move.id}");
                    }
                }
            }
        }

        // ---------------------------------------------------------------------------------------------- the look
        static (Vector4 colour, Color flashColour, float flash) Drawn(Fighter f)
        {
            var block = new MaterialPropertyBlock();
            f.Sprites.Body.GetPropertyBlock(block);
            return (block.GetVector(MeshKit.PropColor), block.GetColor(MeshKit.PropFlashColor), block.GetFloat(MeshKit.PropFlash));
        }

        [Test]
        public void Flash_Fade_Hide_Facing_AndDrawOrder_ReachTheDrawing()
        {
            var (loop, kage, foe) = Fight(OrderIronclad.Id);
            var body = foe.Sprites.Body;
            Assert.AreEqual(0f, Drawn(foe).flash, 1e-4f);
            foe.rig.Flash(Color.red, 1f, 1f);
            Step(loop, 1);
            Assert.Greater(Drawn(foe).flash, .9f);
            Assert.AreEqual(Color.red, Drawn(foe).flashColour);

            foe.rig.SetAlpha(.4f);
            Step(loop, 1);
            Assert.AreEqual(.4f, Drawn(foe).colour.w, 1e-4f);
            foe.rig.SetAlpha(1f);
            foe.rig.SetVisible(false);
            Step(loop, 1);
            Assert.IsFalse(body.enabled, "vanished");
            foe.rig.SetVisible(true);
            Step(loop, 1);
            Assert.IsTrue(body.enabled);
            Assert.IsTrue(foe.rig.Renderers.All(r => r.forceRenderingOff), "the parts stay hidden when the fighter is shown again");

            Assert.Less(body.transform.lossyScale.x, 0f, "he faces left");
            kage.ResetForRound(4f, -1f);
            foe.ResetForRound(1.5f, 1f);
            Step(loop, 1);
            Assert.Greater(body.transform.lossyScale.x, 0f, "and right");

            Assert.AreEqual(FightBuilder.FoeSortOrder, body.sortingOrder);
            foe.SetSortBase(700);
            Step(loop, 1);
            Assert.AreEqual(700, body.sortingOrder);
        }

        [Test]
        public void AnAfterimage_IsTheDrawingOnShow()
        {
            var (loop, kage, foe) = Fight(OrderIronclad.Id);
            var ghost = foe.rig.Snapshot(Color.red, 40, silhouette: true);
            try
            {
                var r = ghost.GetComponentsInChildren<MeshRenderer>().Single();
                var body = foe.Sprites.Body;
                Assert.AreEqual(40, r.sortingOrder);
                Assert.AreEqual(0f, Vector2.Distance(body.bounds.center, r.bounds.center), .01f);
                Assert.AreEqual(0f, Vector2.Distance(body.bounds.size, r.bounds.size), .01f);
                var block = new MaterialPropertyBlock();
                r.GetPropertyBlock(block);
                Assert.AreSame(body.sprite.texture, block.GetTexture("_MainTex"));
            }
            finally { Object.DestroyImmediate(ghost); }
        }

        [Test]
        public void AnImpact_ShakesTheDrawing_AndHoldsIt()
        {
            _root = new GameObject("Sprite fight");
            var b = new FightBuilder(_root.transform, 170, manualClock: false);
            var foe = b.Spawn(CharacterCatalog.Get(OrderIronclad.Id), 1, 2f, -1f, new ScriptedInput());
            b.Build();
            // a rendered frame in play: Unity calls this
            var frame = typeof(Fighter).GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic);
            frame.Invoke(foe, null);
            float still = foe.Sprites.Body.transform.position.x;
            foe.rig.HitShake(Vector2.right, .05f, 5f, holdPose: true);
            foe.transform.position += Vector3.left;
            frame.Invoke(foe, null);
            Assert.AreEqual(still + .05f, foe.Sprites.Body.transform.position.x, .01f, "shaken from where it was struck");
            foe.ResetForRound(-1f, -1f);
            frame.Invoke(foe, null);
            Assert.AreEqual(-1f, foe.Sprites.Body.transform.position.x, .01f, "back with the body");
        }

        [Test]
        public void TheGenericWeaponTrails_AreOnlyForARigOnShow()
        {
            var (loop, _, foe) = Fight(OrderIronclad.Id);
            Assert.IsFalse(foe.HasWeaponTrails);
            foe.DrawFrom(null);
            Assert.IsTrue(foe.HasWeaponTrails);
            Assert.IsTrue(foe.rig.Renderers.All(r => !r.forceRenderingOff), "back on his part set");
        }

        // ---------------------------------------------------------------------------------------------- the fight
        [Test]
        public void TheDrawing_ChangesNothingInTheFight()
        {
            List<string> Run(bool sprites)
            {
                var (loop, kage, foe) = Fight(OrderIronclad.Id, 2.4f, sprites, new AIInputSource { level = .7f }, new AIInputSource { level = .7f });
                Assert.AreEqual(sprites, foe.Sprites != null);
                var log = new List<string>();
                for (int i = 0; i < 1500; i++)
                {
                    loop.StepHeadless();
                    // knocked out, his skeleton is a loose ragdoll that nothing in the fight reads: it starts from the squash of the last blow, which only a rig on show plays
                    Vector2 tip = foe.state == FState.KO ? default : foe.rig.World(B.Sword, foe.BladeTipLocal);
                    log.Add($"{i} {foe.state} {foe.move?.id} {foe.moveFrame} {foe.health:F2} {foe.Pos.x:F2} {tip.x:F2},{tip.y:F2} | {kage.state} {kage.move?.id} {kage.health:F2} {kage.Pos.x:F2}");
                }
                return log;
            }
            var plain = Run(false);
            var drawn = Run(true);
            for (int i = 0; i < plain.Count; i++) Assert.AreEqual(plain[i], drawn[i]);
            Assert.IsTrue(plain.Any(l => l.Contains("Hitstun") || l.Contains("Blockstun") || l.Contains("Launched")), "blows landed");
        }

        /// <summary>A copy of a set with its manifest changed; a clip that is new takes its slices from HitRecoil.</summary>
        internal static SpriteFighterSet Altered(SpriteFighterSet set, System.Action<SpriteManifest> change)
        {
            var library = JsonUtility.FromJson<SpriteManifest>(set.timing.text);
            change(library);
            var sprites = set.sprites.ToList();
            foreach (var clip in library.clips.Where(c => !set.Clips.ContainsKey(c.id)))
                for (int i = 0; i < clip.images.Length; i++)
                {
                    var from = set.Clips[SpriteClips.HitRecoil].sprites[i];
                    var pivot = new Vector2(from.pivot.x / from.rect.width, from.pivot.y / from.rect.height);
                    var copy = Sprite.Create(from.texture, from.rect, pivot, from.pixelsPerUnit, 0, SpriteMeshType.FullRect);
                    copy.name = $"{clip.id}_{i:D2}";
                    sprites.Add(copy);
                }
            var altered = ScriptableObject.CreateInstance<SpriteFighterSet>();
            altered.timing = new TextAsset(JsonUtility.ToJson(library));
            altered.sprites = sprites.ToArray();
            return altered;
        }
    }
}
