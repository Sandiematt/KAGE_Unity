using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kage.Rules;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    /// <summary>
    /// The rage arts (docs/weapon-styles.md, docs/legendary-arts.md): one button at a full Rage bar, an art for each of the seventeen weapons above common that are sold and none
    /// for the plain starter and bare hands, the bosses' answer to it, how great an art is by its weapon's tier, and that one cut short gives everything back.
    /// Headless fights on a manual clock, and for what is seen the stage of the picture tool (<see cref="KageGalleryStage"/>).
    /// </summary>
    public class RageArtTests
    {
        static readonly string[] Legendary = { "nichirin", "iwakudaki", "nisshoku", "ryujin", "tenkai" },
            Epic = { "yamigama", "shizuka", "onikiri", "mizuchi", "yamaneko", "shiranui", "kurokiba" }, Rare = { "kagetsu", "tsubame", "kannuki", "hibari", "tetsugan" };
        static readonly string[] Armed = Legendary.Concat(Epic).Concat(Rare).ToArray(), Without = { "mumei", "fists" };
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        readonly List<GameObject> _roots = new();
        readonly List<CombatEvent> _events = new();
        SimulationMode2D _simulation;
        FightContext _ctx;
        FightLoop _loop;
        Fighter _kage, _foe;
        ScriptedInput _keys, _foeKeys;

        [SetUp]
        public void SetUp() => _simulation = Physics2D.simulationMode;

        [TearDown]
        public void TearDown()
        {
            foreach (var go in _roots) if (go != null) Object.DestroyImmediate(go);
            _roots.Clear();
            _events.Clear();
            GameFeel.ManualClock = null;
            GameFeel.trauma = GameFeel.punch = 0f;
            Physics2D.simulationMode = _simulation;
        }

        /// <param name="apart">Metres between them; Kage stands on the left unless it is negative.</param>
        void Fight(string weapon, string foe = OrderFootman.Id, float apart = 1.7f, float middle = 0f)
        {
            var root = new GameObject("RageArt_" + weapon);
            _roots.Add(root);
            var b = new FightBuilder(root.transform, 1720, manualClock: true);
            b.AddGround();
            var def = CharacterCatalog.Get(KageCharacter.Id).Clone();
            def.weaponId = weapon;
            _keys = new ScriptedInput();
            _foeKeys = new ScriptedInput();
            _kage = b.Spawn(def, 0, _keys);
            _foe = b.Spawn(CharacterCatalog.Get(foe), 1, _foeKeys);
            _ctx = b.Build();
            _ctx.Events.Published += _events.Add;
            _ctx.Begin();
            _loop = b.Loop;
            float face = Mathf.Sign(apart);
            _kage.ResetForRound(middle - apart / 2f, face); _kage.BeginFight();
            _foe.ResetForRound(middle + apart / 2f, -face); _foe.BeginFight();
            Step(2);
            _kage.meter = 100f;
        }

        void Step(int frames = 1) { for (int i = 0; i < frames; i++) _loop.StepHeadless(); }

        void PressRage() { _keys.Add(1, buttons: "R").Add(2000); Step(); }

        string[] KageMoves => _events.Where(e => e.Type == CombatEventType.MoveStarted && e.Source == _kage).Select(e => e.MoveId).ToArray();

        // ---------------------------------------------------------------- the button

        [Test]
        public void The_rage_art_has_one_key_and_one_button_that_nothing_else_has()
        {
            CollectionAssert.AreEqual(new[] { Key.I }, KeyBindings.KeysOf(GameAction.RageArt).ToArray(), "the owner's key");
            CollectionAssert.AreEqual(new[] { GamepadButton.RightStick }, KeyBindings.ButtonsOf(GameAction.RageArt).ToArray());
            foreach (GameAction other in Enum.GetValues(typeof(GameAction)))
            {
                if (other == GameAction.RageArt) continue;
                CollectionAssert.DoesNotContain(KeyBindings.KeysOf(other), Key.I, other.ToString());
                CollectionAssert.DoesNotContain(KeyBindings.ButtonsOf(other), GamepadButton.RightStick, other.ToString());
            }
            CollectionAssert.IsNotEmpty(KeyBindings.KeysOf(GameAction.Special), "the Special has moved, and is still there");
            Assert.AreEqual("R3", KeyBindings.ShortLabel(GameAction.RageArt, InputDeviceKind.Gamepad));
        }

        [Test]
        public void Every_weapon_that_is_sold_has_an_art_and_the_plain_starter_and_bare_hands_have_none()
        {
            var sold = JsTables.AllWeapons.Select(w => w.Id).Where(id => ArmoryListing.Listed(GearKind.Weapons, id)).ToArray();
            CollectionAssert.AreEquivalent(sold.Where(id => GameRules.Item(GearKind.Weapons, id).Tier != "common"), Armed);
            foreach (string w in Armed)
            {
                Assert.IsTrue(RageArt.Has(w), w);
                var art = RageArt.For(w);
                Assert.AreEqual(w, art.WeaponId);
                foreach (string text in new[] { art.Name, art.Kanji, art.Word, art.Clip }) Assert.IsNotEmpty(text, w);
            }
            Assert.AreEqual(Armed.Length, Armed.Select(w => RageArt.For(w).Word).Distinct().Count(), "a word each");
            foreach (string w in Without.Append("raiko_no_tachi").Append("chain_hook")) Assert.IsFalse(RageArt.Has(w), w);
        }

        [Test]
        public void One_press_at_a_full_bar_starts_the_art_of_the_weapon_in_his_hands([ValueSource(nameof(Armed))] string weapon)
        {
            Fight(weapon);
            Assert.IsTrue(_kage.HasRageArt);
            Assert.IsTrue(_kage.RageArtReady);
            PressRage();
            Assert.AreEqual(FState.Ultimate, _kage.state, "at once");
            Assert.AreEqual(weapon, _kage.Art?.WeaponId);
            Assert.AreEqual(0f, _kage.meter, "it costs the whole bar");
            Assert.AreEqual(0f, _ctx.Clock.WorldScale, "the world is held");
            Assert.AreEqual(_kage.KunaiMax, _kage.KunaiCount);
            Assert.IsEmpty(KageMoves);
        }

        [Test]
        public void A_press_at_the_end_of_a_blow_waits_for_it()
        {
            Fight("kagetsu", apart: 6f);
            _keys.Add(1, buttons: "P");
            Step();
            Assert.IsTrue(_kage.IsAttacking);
            for (int i = 0; i < 90 && _kage.IsAttacking && _kage.moveFrame < _kage.move.total - 4; i++) Step();
            Assert.IsTrue(_kage.IsAttacking, "still in it");
            _keys.Add(1, buttons: "R").Add(200);
            Step(8);
            Assert.IsNotNull(_kage.Art);
        }

        [Test]
        public void Below_a_full_bar_the_press_does_nothing([ValueSource(nameof(Armed))] string weapon)
        {
            Fight(weapon);
            _kage.meter = 99f;
            PressRage();
            Step(20);
            Assert.IsNull(_kage.Art);
            Assert.IsFalse(_kage.Busy);
            Assert.IsEmpty(KageMoves);
            Assert.AreEqual(99f, _kage.meter);
        }

        [Test]
        public void The_plain_starter_and_bare_hands_have_nothing_to_press_for([ValueSource(nameof(Without))] string weapon)
        {
            Fight(weapon, Kuroe.Id);
            _foe.Stagger(60);
            Assert.IsFalse(_kage.HasRageArt);
            Assert.IsFalse(_kage.RageArtReady);
            Assert.IsFalse(HudReader.RageArtOpening(_kage, out _), "no mark over a boss that is open");
            PressRage();
            Step(20);
            Assert.IsNull(_kage.Art);
            Assert.IsFalse(_kage.Busy);
            Assert.IsEmpty(KageMoves);
            Assert.AreEqual(100f, _kage.meter, "and it costs nothing");
        }

        [Test]
        public void Special_and_Down_is_a_kunai_at_a_full_bar_with_every_weapon([ValueSource(nameof(Armed))] string weapon)
        {
            Fight(weapon, apart: 4f);
            _keys.Add(1, dy: -1, buttons: "X").Add(120);
            Step();
            CollectionAssert.AreEqual(new[] { "kunai" }, KageMoves);
            Step(40);
            Assert.IsNull(_kage.Art);
            Assert.AreEqual(_kage.KunaiMax - 1, _kage.KunaiCount);
            Assert.AreEqual(100f, _kage.meter);
        }

        [Test]
        public void A_broken_weapon_has_no_art()
        {
            Fight("iwakudaki");
            typeof(Fighter).GetProperty(nameof(Fighter.SwordBroken)).GetSetMethod(true).Invoke(_kage, new object[] { true });
            Assert.IsFalse(_kage.HasRageArt);
            PressRage();
            Assert.IsNull(_kage.Art);
        }

        [Test]
        public void The_button_breaks_the_lotus_and_starts_no_art()
        {
            Fight("nichirin", Akari.Id);
            BindEnd? ended = null;
            Assert.IsTrue(_kage.TryBind(_foe, 144, (_, how) => ended = how));
            Step(4);
            PressRage();
            Assert.AreEqual(BindEnd.Broken, ended);
            Assert.AreEqual(0f, _kage.meter);
            Step(10);
            Assert.IsNull(_kage.Art);
        }

        // ---------------------------------------------------------------- what an art does

        [Test]
        public void An_art_plays_to_its_end_and_nobody_falls_before_the_finisher(
            [ValueSource(nameof(Armed))] string weapon, [Values(1.7f, -1.7f)] float apart, [Values("open", "his wall", "the foe's wall")] string where)
        {
            Fight(weapon, apart: apart);
            if (where != "open")
            {
                // one of the two has his back to the end of the stage
                bool right = where == "his wall" ? apart < 0f : apart > 0f;
                float wall = right ? _kage.StageRight - .1f : _kage.StageLeft + .1f;
                (float mine, float other) = where == "his wall" ? (wall, wall + (right ? -1.4f : 1.4f)) : (wall + (right ? -1.4f : 1.4f), wall);
                _kage.ResetForRound(mine, Mathf.Sign(apart)); _kage.BeginFight();
                _foe.ResetForRound(other, -Mathf.Sign(apart)); _foe.BeginFight();
                Step(2);
                _kage.meter = 100f;
            }
            _foe.maxHealth = _foe.health = 6f;              // far less than any of them takes: the blows before the last leave it a point
            PressRage();
            var art = _kage.Art;
            Assert.IsNotNull(art);
            int frames = 0;
            while (_kage.Art == art && frames < 700)
            {
                if (!art.Finished) Assert.GreaterOrEqual(_foe.health, .99f, $"frame {frames}: it stands until the finisher");
                Assert.That(_kage.Pos.x, Is.InRange(_kage.StageLeft - .02f, _kage.StageRight + .02f), $"frame {frames}");
                Step();
                frames++;
            }
            Assert.IsTrue(art.Finished, "the finisher came");
            Assert.IsTrue(art.Killed, "and knocked it out");
            Assert.AreEqual(FState.KO, _foe.state);
            Assert.AreEqual(1f, _ctx.Clock.WorldScale, "the world runs again");
            Assert.AreNotEqual(FState.Ultimate, _kage.state);
            Step(30);
            Assert.Less(_kage.Pos.y, .1f, "he stands on the deck");
        }

        [Test]
        public void An_art_is_as_long_and_as_strong_as_its_tier([ValueSource(nameof(Armed))] string weapon)
        {
            int total = RageArt.For(weapon).Total;
            var (from, to) = Legendary.Contains(weapon) ? (330, 372) : Epic.Contains(weapon) ? (210, 288) : (132, 192);
            Assert.That(total, Is.InRange(from, to), "fight frames, 60 a second");
        }

        [Test]
        public void The_Legendary_arts_take_the_most_and_the_Rare_ones_the_least()
        {
            float Takes(string weapon)
            {
                Fight(weapon);
                _foe.maxHealth = _foe.health = 10000f;
                PressRage();
                Assert.IsNotNull(_kage.Art, weapon);
                for (int i = 0; i < 700 && _kage.Art != null; i++) Step();
                return 10000f - _foe.health;
            }
            float legendary = Legendary.Min(Takes), epicMost = Epic.Max(Takes), epicLeast = Epic.Min(Takes), rare = Rare.Max(Takes);
            Assert.Greater(legendary, epicMost);
            Assert.Greater(epicLeast, rare);
        }

        // ---------------------------------------------------------------- the bosses read it

        [Test]
        public void A_boss_that_is_not_open_turns_every_art_aside([ValueSource(nameof(Armed))] string weapon)
        {
            Fight(weapon, Kuroe.Id);
            Assert.IsFalse(_foe.OpenToRageArt(_kage));
            Assert.IsTrue(_foe.WouldTurnAside(_kage));
            Assert.IsFalse(HudReader.RageArtOpening(_kage, out _));
            float health = _foe.health;
            PressRage();
            Assert.IsNull(_kage.Art);
            Assert.AreEqual(FState.Hitstun, _kage.state, "he reels");
            Assert.AreEqual(0f, _kage.meter, "and the Rage is spent");
            Assert.AreEqual(health, _foe.health);
            Assert.AreEqual(1f, _ctx.Clock.WorldScale);
            Assert.IsTrue(_events.Any(e => e.Type == CombatEventType.Countered));
        }

        [Test]
        public void A_boss_that_reels_is_open_to_every_art([ValueSource(nameof(Armed))] string weapon)
        {
            Fight(weapon, Kuroe.Id);
            _foe.Stagger(60);
            Step();
            Assert.IsTrue(_foe.OpenToRageArt(_kage));
            Assert.IsFalse(_foe.WouldTurnAside(_kage));
            Assert.IsTrue(HudReader.RageArtOpening(_kage, out _), "the gold mark says so");
            PressRage();
            Assert.IsNotNull(_kage.Art);
        }

        // ---------------------------------------------------------------- cut short

        [Test]
        public void A_new_round_cuts_an_art_short_and_the_fight_has_everything_back([ValueSource(nameof(Armed))] string weapon, [Values(.12f, .5f, .9f)] float through)
        {
            Fight(weapon);
            _foe.maxHealth = _foe.health = 10000f;
            PressRage();
            var art = _kage.Art;
            Step(Mathf.RoundToInt(art.Total * through));
            Assert.AreSame(art, _kage.Art, "it is in the middle of it");
            _kage.ResetForRound(-2f, 1f); _kage.BeginFight();
            _foe.ResetForRound(2f, -1f); _foe.BeginFight();
            Assert.IsNull(_kage.Art);
            Assert.AreEqual(1f, _ctx.Clock.WorldScale);
            _keys.Add(12, fwd: 1);
            float x = _kage.Pos.x;
            int guard = 0;
            while (_ctx.Clock.InHitstop && guard++ < 60) Step();
            Step(30);
            Assert.AreNotEqual(FState.Ultimate, _kage.state);
            Assert.AreEqual(-2f, x, .2f);
            Assert.AreNotEqual(FState.Hitstun, _foe.state, "the foe has let go of it too");
        }

        static readonly FieldInfo Batches = typeof(Vfx).GetField("_dynBatchList", Any), LiveFx = typeof(Vfx).GetField("_live", Any);

        /// <summary>The effects in the air by name, with how many frames each has left.</summary>
        static List<(object fx, string name, float left)> InTheAir()
        {
            var all = new List<object>();
            foreach (var fx in (IList)LiveFx.GetValue(Vfx.I)) all.Add(fx);
            foreach (var batch in (IList)Batches.GetValue(Vfx.I)) foreach (var fx in (IList)batch.GetType().GetField("items", Any).GetValue(batch)) all.Add(fx);
            float Of(object fx, string name) => (float)fx.GetType().GetField(name, Any | BindingFlags.FlattenHierarchy).GetValue(fx);
            return all.Select(fx => (fx, fx.GetType().GetField("name", Any)?.GetValue(fx) as string ?? fx.GetType().Name, (Of(fx, "life") - Of(fx, "t")) * 60f)).ToList();
        }

        /// <summary>
        /// As it is seen: ten frames of the fight after it was cut short (the eight, and one each to be drawn in and to be taken away) nothing that the art began is in the air. What a blow of any
        /// kind leaves on a foe, and what comes after the cut (he lands, he steps), is the fight's and runs its course.
        /// </summary>
        [Test]
        public void Cut_short_an_art_takes_its_effects_with_it_within_eight_frames([ValueSource(nameof(Armed))] string weapon, [Values(.3f, .55f, .8f)] float through)
        {
            using var stage = new KageGalleryStage(weapon, null, Hairstyles.Default, "act1.stretch4", OrderFootman.Id, "stage");
            stage.Heal = false;
            stage.Place(1.7f);
            stage.Foe.maxHealth = stage.Foe.health = 10000f;
            stage.Kage.meter = 100f;
            stage.Kage.input = new ScriptedInput().Add(1, buttons: "R").Add(KageGalleryStage.Forever);
            for (int i = 0; i < 6 && stage.Kage.Art == null; i++) stage.Step();
            var art = stage.Kage.Art;
            Assert.IsNotNull(art);
            var before = InTheAir().Select(e => e.fx).ToHashSet();
            for (int i = 0; i < art.Total * through; i++) stage.Step();
            Assert.AreSame(art, stage.Kage.Art);
            typeof(Fighter).GetMethod("LeaveArt", Any).Invoke(stage.Kage, new object[] { true });
            Assert.IsNull(stage.Kage.Art);
            var began = InTheAir().Select(e => e.fx).Where(fx => !before.Contains(fx)).ToHashSet();
            // frames of the fight: a hit-stop holds its effects where they are, and the slow motion of a finisher stretches them
            var inner = typeof(KageGalleryStage).GetField("_stage", Any).GetValue(stage);
            var clock = inner.GetType().GetField("_time", Any);
            float until = (float)clock.GetValue(inner) + 10.5f / 60f;
            for (int i = 0; i < 300 && (float)clock.GetValue(inner) < until; i++) stage.Step();
            string[] shared = { "HitBurst", "Star", "Flash", "Dust", "Number", "Ring", "Ink" };
            var left = InTheAir().Where(e => began.Contains(e.fx) && e.left > .5f && !shared.Any(s => e.name.StartsWith(s, StringComparison.Ordinal))).Select(e => $"{e.name} ({e.left:0} left)").Distinct().ToArray();
            Assert.IsEmpty(left, string.Join(", ", left));
            Assert.IsFalse(stage.Kage.transform.parent.Cast<Transform>().Any(t => t.name.StartsWith("Art scene", StringComparison.Ordinal)), "its backdrop is gone");
            Assert.AreEqual(1f, stage.Fight.Clock.WorldScale);
        }

        /// <summary>A knock-out is seen, whoever it is: some foes of the road have no drawing of being felled, and stood there dead.</summary>
        [Test]
        public void A_foe_that_an_art_knocks_out_goes_down([Values(OrderFootman.Id, OrderRunner.Id, OrderChainthrower.Id, OrderShieldbearer.Id, OrderIronclad.Id)] string foe)
        {
            using var stage = new KageGalleryStage("kagetsu", null, Hairstyles.Default, "act1.stretch4", foe, "stage");
            stage.Heal = false;
            stage.Effects = false;
            stage.Place(1.7f);
            stage.Foe.maxHealth = stage.Foe.health = 5f;
            stage.Kage.meter = 100f;
            stage.Kage.input = new ScriptedInput().Add(1, buttons: "R").Add(KageGalleryStage.Forever);
            for (int i = 0; i < 400 && stage.Foe.state != FState.KO; i++) stage.Step();
            Assert.AreEqual(FState.KO, stage.Foe.state);
            Assert.IsNotNull(stage.Foe.Sprites, "he is drawn");
            for (int i = 0; i < 400; i++) stage.Step();
            var clip = stage.Foe.Sprites.Clip;
            CollectionAssert.Contains(new[] { CombatLab.SpriteClips.Death, CombatLab.SpriteClips.KnockOutLoser }, clip.id);
            Assert.Greater(stage.Foe.Sprites.Exposure, clip.frameCount - 2f, "he lies on the deck");
        }

        // ---------------------------------------------------------------- the HUD

        [Test]
        public void The_band_and_the_word_are_trimmed_by_the_weapons_tier([ValueSource(nameof(Armed))] string weapon)
        {
            Fight(weapon);
            var go = new GameObject("HUD", typeof(RectTransform));
            _roots.Add(go);
            var cam = new GameObject("Camera").AddComponent<Camera>();
            cam.orthographic = true;
            _roots.Add(cam.gameObject);
            var hud = go.AddComponent<Hud>();
            hud.Build(cam);
            hud.Bind(_kage);
            typeof(Hud).GetMethod("ArtBegins", Any).Invoke(hud, new object[] { RageArt.For(weapon) });
            bool rainbow = Legendary.Contains(weapon);
            string title = rainbow ? "LEGENDARY RAGE ART" : Epic.Contains(weapon) ? "EPIC RAGE ART" : "RARE RAGE ART";
            var band = go.GetComponentsInChildren<RectTransform>(true).Single(t => t.name == "ArtBand");
            Assert.IsTrue(band.GetComponentsInChildren<Text>().Any(t => t.text.StartsWith(title + "  ·  ", StringComparison.Ordinal)), title);
            typeof(Hud).GetMethod("ArtWord", Any).Invoke(hud, new object[] { RageArt.For(weapon) });
            var word = go.GetComponentsInChildren<RectTransform>(true).Single(t => t.name == "ArtWord");
            Assert.IsTrue(word.GetComponentsInChildren<Text>().Any(t => t.text == RageArt.For(weapon).Word));
            foreach (var part in new[] { band, word })
                foreach (var r in part.GetComponentsInChildren<Rainbow>(true)) Assert.AreEqual(rainbow, r.enabled, $"{part.name}, {r.name}: the rainbow is the Legendary's alone");
        }

        /// <summary>What a Legendary's knock-out does to the whole screen holds a picture of it. An art that is cut, and one that begins, let go of it.</summary>
        [Test]
        public void A_knock_out_that_takes_the_screen_apart_gives_its_frame_back(
            [Values("CleaveScreen", "SplitCrescentShutter", "SplitStorm")] string start, [Values("ArtEnds", "ArtBegins")] string clears)
        {
            Fight("tenkai");
            var go = new GameObject("HUD", typeof(RectTransform));
            _roots.Add(go);
            var cam = new GameObject("Camera").AddComponent<Camera>();
            cam.orthographic = true;
            _roots.Add(cam.gameObject);
            var screen = new RenderTexture(320, 180, 0);
            try
            {
                cam.targetTexture = screen;         // the frame is there at once
                var hud = go.AddComponent<Hud>();
                hud.Build(cam);
                hud.Bind(_kage);
                static int Frames() => Resources.FindObjectsOfTypeAll<RenderTexture>().Count(t => t.name == "Glass");
                int before = Frames();
                var (begins, shows, second) = start switch
                {
                    "CleaveScreen" => (start, nameof(Hud.ScreenCleft), (object)1f),
                    "SplitStorm" => (start, nameof(Hud.StormSplitShowing), WeaponLook.For("ryujin")),
                    _ => (start, nameof(Hud.CrescentShutterShowing), (object)WeaponLook.For("nisshoku")),
                };
                bool Shows() => (bool)typeof(Hud).GetProperty(shows).GetValue(hud);
                typeof(Hud).GetMethod(begins, Any).Invoke(hud, new[] { Vector2.up, second, 0f });
                Assert.IsTrue(Shows());
                Assert.AreEqual(before + 1, Frames(), "one picture of the screen, and no second one");
                typeof(Hud).GetMethod(clears, Any).Invoke(hud, new object[] { clears == "ArtEnds" ? true : RageArt.For("tenkai") });
                Assert.IsFalse(Shows());
                Assert.AreEqual(before, Frames());
            }
            finally
            {
                cam.targetTexture = null;
                screen.Release();
                Object.DestroyImmediate(screen);
            }
        }

        [Test]
        public void RAGE_READY_shows_with_its_key_for_a_weapon_that_has_an_art()
        {
            Fight("kagetsu");
            var go = new GameObject("HUD", typeof(RectTransform));
            _roots.Add(go);
            var cam = new GameObject("Camera").AddComponent<Camera>();
            cam.orthographic = true;
            _roots.Add(cam.gameObject);
            var hud = go.AddComponent<Hud>();
            hud.Build(cam);
            hud.Bind(_kage);
            hud.Tick(_kage, _foe, 60f, 1, false);
            var texts = go.GetComponentsInChildren<Text>().Select(t => t.text).ToArray();
            CollectionAssert.Contains(texts, "RAGE READY");
            CollectionAssert.Contains(texts, KeyBindings.ShortLabel(GameAction.RageArt, InputDeviceTracker.LastUsed));
            _kage.meter = 80f;
            hud.Tick(_kage, _foe, 60f, 1, false);
            CollectionAssert.DoesNotContain(go.GetComponentsInChildren<Text>().Select(t => t.text).ToArray(), "RAGE READY");
        }
    }
}
