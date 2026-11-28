using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// A fight line's popup in the HUD view model (SAN-140): a "fight line said" event opens it with the speaker and the text, anchored over
    /// the speaker's head; it pops in, holds about two seconds and fades out like a combat callout; and it sits on the stage, under the side
    /// panels and clear of the boss bar.
    /// </summary>
    public class HudFightLineTests
    {
        const float Dt = 1f / 60f;
        const string Line = "Nobody passes this gate! NOBODY!";

        static HudFrame BossFrame(Vector2? head = null) => new HudFrame
        {
            Layout = HudLayout.Boss,
            Player = new HudFighterState { Id = "kage", Name = "Kage", Health = 100f, MaxHealth = 100f, HealthScale = 1f },
            Foe = new HudFighterState { Id = "raikon", Name = "Raikon", Health = 276f, MaxHealth = 276f, HealthScale = 1f },
            HasFoe = true,
            Speaker = head.HasValue ? new HudSpeakerAnchor { On = true, World = head.Value } : default,
        };

        static FightHudModel Model()
        {
            var m = new FightHudModel();
            m.BindBoss(new HudBossInfo { Id = "raikon", Name = "Raikon", Title = "the Lightning Ascendant", ArtId = "boss_raikon", PhaseNames = new[] { "a", "b", "c" } });
            m.Tick(Dt, BossFrame());
            return m;
        }

        static void Run(FightHudModel m, float seconds, Vector2 head)
        {
            for (float t = 0f; t < seconds - 1e-4f; t += Dt) m.Tick(Dt, BossFrame(head));
        }

        [Test]
        public void A_fight_line_said_opens_a_popup_with_the_speaker_and_the_text_over_the_speakers_head()
        {
            var m = Model();
            Assert.IsFalse(m.FightLine.Visible, "no line, no popup");
            m.Handle(CombatEvent.FightLineSaid(12, null, "raikon", Line, null, 1));
            var head = new Vector2(1.4f, 3.1f);
            m.Tick(Dt, BossFrame(head));
            Assert.IsTrue(m.FightLine.Visible);
            Assert.AreEqual("raikon", m.FightLine.Speaker);
            Assert.AreEqual(Line, m.FightLine.Text);
            Assert.AreEqual(head, m.FightLine.World, "anchored over the speaker's head");

            var moved = new Vector2(-0.6f, 3.0f);
            m.Tick(Dt, BossFrame(moved));
            Assert.AreEqual(moved, m.FightLine.World, "it follows the speaker");
        }

        [Test]
        public void The_popup_pops_in_holds_about_two_seconds_and_fades_out()
        {
            var m = Model();
            var head = new Vector2(1f, 3f);
            m.Handle(CombatEvent.FightLineSaid(0, null, "raikon", Line, null, 1));
            m.Tick(Dt, BossFrame(head));
            Assert.Less(m.FightLine.Alpha, 1f, "popping in");
            Assert.Less(m.FightLine.Scale, 1f, "it pops up from smaller");

            Run(m, 0.2f, head);
            Assert.AreEqual(1f, m.FightLine.Alpha, 1e-3f, "in, and held");
            Run(m, 1.7f, head);
            Assert.AreEqual(1f, m.FightLine.Alpha, 1e-3f, "still held at 1.9 s");
            Run(m, 0.35f, head);
            Assert.IsTrue(m.FightLine.Visible);
            Assert.Less(m.FightLine.Alpha, 1f, "fading after the hold");
            Run(m, 0.5f, head);
            Assert.IsFalse(m.FightLine.Visible, "gone under three seconds after it was said");
        }

        [Test]
        public void A_new_line_takes_the_place_of_the_one_on_screen()
        {
            var m = Model();
            var head = new Vector2(1f, 3f);
            m.Handle(CombatEvent.FightLineSaid(0, null, "raikon", Line, null, 1));
            Run(m, 1.5f, head);
            m.Handle(CombatEvent.FightLineSaid(90, null, "raikon", "Swallow the storm! THUNDER SWING!", null, 2));
            m.Tick(Dt, BossFrame(head));
            Assert.AreEqual("Swallow the storm! THUNDER SWING!", m.FightLine.Text);
            Assert.Less(m.FightLine.Age, 0.1f, "its own pop, hold and fade");
            Run(m, 2.2f, head);
            Assert.IsTrue(m.FightLine.Visible, "the new line keeps its full hold");
        }

        [Test]
        public void The_popup_runs_on_the_HUDs_own_time_not_the_fights()
        {
            // the model is stepped with the HUD's unscaled time: a frame of hitstop or slow motion is a frame like any other
            var m = Model();
            m.Handle(CombatEvent.FightLineSaid(0, null, "raikon", Line, null, 1));
            Run(m, 3f, new Vector2(1f, 3f));
            Assert.IsFalse(m.FightLine.Visible, "three seconds of HUD time and it is gone, whatever the fight's clock did");
        }

        [Test]
        public void The_popup_stays_on_the_stage_under_the_panels_and_clear_of_the_boss_bar()
        {
            const float w = 320f, h = 86f;
            // over a head in the middle of the screen: centred on it, its tail touching it
            var r = HudLayoutRects.FightLinePopup(new Vector2(640f, 320f), w, h, bossBar: true);
            Assert.AreEqual(640f, r.center.x, 0.01f);
            Assert.AreEqual(320f - HudLayoutRects.FightLineTail, r.yMax, 0.01f);

            // a speaker at the screen's edges and low by the boss bar: on the stage and above the bar with its art card
            foreach (var head in new[] { new Vector2(4f, 700f), new Vector2(1276f, 690f), new Vector2(200f, 600f), new Vector2(1000f, 560f) })
            {
                r = HudLayoutRects.FightLinePopup(head, w, h, bossBar: true);
                Assert.GreaterOrEqual(r.xMin, 0f, head.ToString());
                Assert.LessOrEqual(r.xMax, HudLayoutRects.StageW, head.ToString());
                Assert.LessOrEqual(r.yMax, HudLayoutRects.BossBarTop, "clear of the boss bar: " + head);
            }
            Assert.AreEqual(548.8f, HudLayoutRects.BossBarTop, 0.01f, "the bar's art card top (Hud.Boss.cs: 720 - 25.6 - 76 - 69.6)");

            // a head above the top of the screen (a jump, a blink): the popup stays under the side panels
            r = HudLayoutRects.FightLinePopup(new Vector2(640f, -80f), w, h, bossBar: true);
            Assert.GreaterOrEqual(r.yMin, HudLayoutRects.PanelTop + HudLayoutRects.Medal);
        }
    }
}
