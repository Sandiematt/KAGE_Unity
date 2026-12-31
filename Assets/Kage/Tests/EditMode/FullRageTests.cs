using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Kage.Tests
{
    /// <summary>
    /// What a full Rage bar does not change: Special + Down is a kunai at any Rage and with any weapon, plain Special is the weapon's own move, the bar breaks
    /// a lotus bind, and with the plain starter, which has no rage art, the HUD only shows it full. The arts have a button of their own (<see cref="RageArtTests"/>).
    /// Headless fights on a manual clock. Their own colours and stones, which the arts use too, are here as well.
    /// </summary>
    public class FullRageTests
    {
        readonly List<GameObject> _roots = new();
        readonly List<CombatEvent> _events = new();
        SimulationMode2D _simulation;
        FightContext _ctx;
        FightLoop _loop;
        Fighter _kage, _foe;
        ScriptedInput _keys;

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

        void Fight(string weapon, string foe = OrderFootman.Id)
        {
            var root = new GameObject("FullRage_" + weapon);
            _roots.Add(root);
            var b = new FightBuilder(root.transform, 1720, manualClock: true);
            b.AddGround();
            var def = CharacterCatalog.Get(KageCharacter.Id).Clone();
            def.weaponId = weapon;
            _keys = new ScriptedInput();
            _kage = b.Spawn(def, 0, _keys);
            _foe = b.Spawn(CharacterCatalog.Get(foe), 1, new ScriptedInput());
            _ctx = b.Build();
            _ctx.Events.Published += _events.Add;
            _ctx.Begin();
            _loop = b.Loop;
            _kage.ResetForRound(-2f, 1f); _kage.BeginFight();
            _foe.ResetForRound(2f, -1f); _foe.BeginFight();
            Step(2);
            _kage.meter = 100f;
        }

        void Step(int frames = 1) { for (int i = 0; i < frames; i++) _loop.StepHeadless(); }

        string[] KageMoves => _events.Where(e => e.Type == CombatEventType.MoveStarted && e.Source == _kage).Select(e => e.MoveId).ToArray();

        // ---------------------------------------------------------------- Special + Down

        [TestCase("mumei", 100f), TestCase("kagetsu", 100f), TestCase("yamigama", 100f), TestCase("nichirin", 100f), TestCase("iwakudaki", 99f), TestCase("fists", 100f)]
        public void Special_and_Down_throws_a_kunai_and_keeps_the_Rage(string weapon, float rage)
        {
            Fight(weapon);
            _kage.meter = rage;
            int before = _kage.KunaiCount;
            _keys.Add(1, dy: -1, buttons: "X").Add(120);
            Step();
            CollectionAssert.AreEqual(new[] { "kunai" }, KageMoves);
            bool flew = false;
            for (int i = 0; i < 12 && !flew; i++) { Step(); flew = _ctx.Projectiles.Any(p => p.Def == Fighter.KunaiProjectile && p.Owner == _kage); }
            Assert.IsTrue(flew, "the knife left his hand");
            Assert.AreEqual(before - 1, _kage.KunaiCount);
            Assert.AreEqual(rage, _kage.meter, "no Rage is spent");
            Step(40);
            CollectionAssert.AreEqual(new[] { "kunai" }, KageMoves, "and nothing follows it");
        }

        [TestCase("kagetsu", 100f), TestCase("yamigama", 100f), TestCase("iwakudaki", 99f), TestCase("fists", 100f)]
        public void Special_and_Down_with_no_kunai_left_does_nothing_and_keeps_the_Rage(string weapon, float rage)
        {
            Fight(weapon);
            _kage.meter = rage;
            _kage.SetKunaiCount(0);
            _keys.Add(1, dy: -1, buttons: "X").Add(120);
            Step(30);
            Assert.IsEmpty(KageMoves);
            Assert.IsEmpty(_ctx.Projectiles);
            Assert.IsFalse(_kage.Busy);
            Assert.AreEqual(rage, _kage.meter);
        }

        // ---------------------------------------------------------------- plain Special

        [TestCase("mumei", "crescent"), TestCase("kagetsu", "crescent"), TestCase("shizuka", "crescent"), TestCase("fists", "fists.shadowPalm")]
        public void Plain_Special_plays_the_weapons_own_Special_for_its_own_price(string weapon, string special)
        {
            Fight(weapon);
            _keys.Add(1, buttons: "X").Add(120);
            Step();
            Assert.AreEqual(special, _kage.move?.id);
            Assert.Greater(_kage.move.meterCost, 0);
            Assert.AreEqual(100f - _kage.move.meterCost, _kage.meter);
            Assert.AreEqual(_kage.KunaiMax, _kage.KunaiCount);
        }

        /// <summary>
        /// These families have no Special of their own: at a full bar the press is as empty as it is below one. Yamigama's needs its hook mark on the foe.
        /// </summary>
        [TestCase("tsubame"), TestCase("onikiri"), TestCase("mizuchi"), TestCase("nichirin"), TestCase("yamigama"), TestCase("iwakudaki"), TestCase("raiko_no_tachi")]
        public void Plain_Special_does_nothing_with_a_family_that_has_none(string weapon)
        {
            Fight(weapon);
            _keys.Add(1, buttons: "X").Add(120);
            Step(20);
            Assert.IsEmpty(KageMoves);
            Assert.IsFalse(_kage.Busy);
            Assert.AreEqual(100f, _kage.meter);
        }

        // ---------------------------------------------------------------- the lotus bind

        [TestCase(0, "X"), TestCase(-1, "X"), TestCase(0, "R")]
        public void Full_Rage_breaks_the_lotus_and_starts_nothing_else(int dy, string button)
        {
            Fight("kagetsu", Akari.Id);
            BindEnd? ended = null;
            Assert.IsTrue(_kage.TryBind(_foe, 144, (_, how) => ended = how));
            Step(4);
            Assert.IsTrue(_kage.IsBound);
            _keys.Add(1, dy: dy, buttons: button).Add(120);
            Step();
            Assert.AreEqual(BindEnd.Broken, ended);
            Assert.IsFalse(_kage.IsBound);
            Assert.AreEqual(0f, _kage.meter, "it costs the whole bar");
            Assert.AreEqual(FState.Hitstun, _foe.state, "the binder reels");
            Assert.IsFalse(_kage.Busy, "Kage can act at once");
            Step(10);
            Assert.IsEmpty(KageMoves, "no attack and no kunai comes out of the press");
            Assert.AreEqual(_kage.KunaiMax, _kage.KunaiCount);
            Assert.AreEqual(_foe.maxHealth, _foe.health, "the break itself does no damage");
        }

        [Test]
        public void The_lotus_holds_against_Special_below_a_full_bar()
        {
            Fight("kagetsu", Akari.Id);
            Assert.IsTrue(_kage.TryBind(_foe, 144, null));
            _kage.meter = 99f;
            _keys.Add(1, buttons: "X").Add(120);
            Step(3);
            Assert.IsTrue(_kage.IsBound);
            Assert.AreEqual(99f, _kage.meter);
        }

        // ---------------------------------------------------------------- the HUD

        [Test]
        public void The_HUD_shows_a_full_bar_at_its_full_width_with_no_prompt()
        {
            Fight("mumei", Raikon.Id);
            var go = new GameObject("HUD", typeof(RectTransform));
            _roots.Add(go);
            var cam = new GameObject("Camera").AddComponent<Camera>();
            cam.orthographic = true;
            _roots.Add(cam.gameObject);
            var hud = go.AddComponent<Hud>();
            hud.Build(cam);
            hud.Bind(_kage);
            _foe.Stagger(60);                       // open to a big blow: the moment the old cue lit up
            var bar = go.GetComponentsInChildren<RectTransform>(true).Single(t => t.name == "RageBar" && t.gameObject.activeInHierarchy);
            float width = bar.rect.width * bar.localScale.x;
            for (int i = 0; i < 30; i++) hud.Tick(_kage, _foe, 60f, 1, false);
            Assert.AreEqual(1f, hud.Model.Player.RageFill);
            Assert.AreEqual(width, bar.rect.width * bar.localScale.x, 1e-3f, "the bar makes room for nothing");
            foreach (var t in go.GetComponentsInChildren<Text>().Where(t => t.name != "Hint"))        // the dev arena's list of keys names every button
            {
                StringAssert.DoesNotContain("RAGE", (t.text ?? "").ToUpperInvariant(), t.name);
                StringAssert.DoesNotContain("SPECIAL", (t.text ?? "").ToUpperInvariant(), t.name);
            }
            _kage.meter = 40f;
            hud.Tick(_kage, _foe, 60f, 1, false);
            Assert.AreEqual(0.4f, hud.Model.Player.RageFill, 1e-4f, "and it follows the Rage down");
        }

        [Test]
        public void A_blow_of_Kages_caught_by_a_counter_stance_still_says_COUNTERED()
        {
            Fight("kagetsu", Kuroe.Id);
            var model = new FightHudModel();
            model.Tick(1f / 60f, new HudFrame { Layout = HudLayout.Duel, Player = HudReader.Fighter(_kage), Foe = HudReader.Fighter(_foe), HasFoe = true });
            model.Handle(CombatEvent.HitResolved(10, CombatEventType.Countered, _kage, _foe, null, "katana1", 0, 0f, false, HitLevel.Mid, HitZone.Body,
                new Vector2(0.5f, 1.1f), Vector2.zero));
            Assert.AreEqual(CombatCalloutKind.Countered, model.Callouts.LatestKind);
        }

        // ---------------------------------------------------------------- what the weapons share with their arts

        [Test]
        public void The_legendary_weapons_and_Yamigama_keep_their_colours()
        {
            void Same(WeaponLook look, string col, string hot, string deep)
            {
                Assert.AreEqual(KMath.Hex(col), look.col);
                Assert.AreEqual(KMath.Hex(hot), look.hot);
                Assert.AreEqual(KMath.Hex(deep), look.deep);
            }
            Same(WeaponStyles.Of("nichirin").look, "#ffac19", "#fff7ca", "#190e0b");
            Same(WeaponStyles.Of("yamigama").look, "#9a3cff", "#f0c8ff", "#06020c");
            Same(WeaponStyles.Of("iwakudaki").look, "#ffb51f", "#fff1bf", "#1e1200");
            foreach (var s in WeaponStyles.All.Where(s => Rules.GameRules.PhaseOf(s.weaponId) == Rules.WeaponPhase.First))      // the second phase brings its own
                if (s.weaponId is not ("nichirin" or "yamigama" or "iwakudaki")) Assert.IsNull(s.look, s.weaponId);
        }

        [Test]
        public void The_hammers_basalt_still_breaks_out_of_the_shipped_rock()
        {
            var previous = Vfx.I;
            var go = new GameObject("Basalt");
            _roots.Add(go);
            var v = go.AddComponent<Vfx>();
            typeof(Vfx).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(v, null);
            try
            {
                v.BasaltFracture(Vector2.up, Vector2.right, 1f, 5, 0.32f);
                var stones = go.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name == "Basalt").ToArray();
                Assert.AreEqual(5, stones.Length);
                var rock = Resources.Load<Mesh>("Kage/IwakudakiBasalt");
                Assert.IsNotNull(rock);
                Assert.AreSame(rock, stones[0].GetComponent<MeshFilter>().sharedMesh);
                StringAssert.EndsWith("IwakudakiStone", stones[0].sharedMaterials[^1].shader.name, "the stone, over its ink");
            }
            finally { Vfx.I = previous; }
        }
    }
}
