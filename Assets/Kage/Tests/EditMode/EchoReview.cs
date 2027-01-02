using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Kage.Tests
{
    /// <summary>
    /// The echoes of Act IV beside the fighters they repeat (Screenshots/review/act4-echoes): the upper row is the original, the lower one the echo, in front of the plain purple of Hollow Point. A move is
    /// started and looked at; nobody plays, and nothing is asserted. What broke is in Logs/echo-review.txt.
    /// <code>py Tools/kage_unity.py echoes -executeMethod Kage.Tests.EchoReview.Render -quit [-only raikon-phases,foes]</code>
    /// </summary>
    public static class EchoReview
    {
        const string Dir = "Screenshots/review/act4-echoes";
        const int W = 560, H = 315;
        /// <summary>Between the pale and the middle lavender that stands behind them.</summary>
        static readonly Color Ground = KMath.Hex("#B29AD8"), Pale = KMath.Hex("#DCCBF2");

        static ActTwoGalleryStage S;
        static readonly StringBuilder Said = new();

        static Fighter F => S.Foe;

        public static void Render()
        {
            Directory.CreateDirectory(Dir);
            var args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-only");
            var only = at >= 0 && at + 1 < args.Length ? args[at + 1].Split(',') : new string[0];
            void Heard(string text, string stack, LogType type)
            {
                if (type is LogType.Exception or LogType.Error) Said.AppendLine("FAULT " + text.Split('\n')[0] + " @ " + (stack ?? "").Split('\n').FirstOrDefault(l => l.Contains("Kage")));
            }
            Application.logMessageReceived += Heard;
            foreach (var (name, take) in Sheets())
            {
                if (only.Length > 0 && !only.Contains(name)) continue;
                try { take(name); }
                catch (Exception e) { Said.AppendLine($"{name} BROKE {e}"); }
            }
            foreach (var note in ActTwoGalleryStage.Notes) Said.AppendLine("note: " + note);
            Application.logMessageReceived -= Heard;
            File.WriteAllText("Logs/echo-review.txt", Said.ToString());
        }

        static IEnumerable<(string, Action<string>)> Sheets()
        {
            yield return ("raikon-phases", n => Both(n, "act1.boss", Raikon.Id, HollowEchoes.RaikonId, () => Phases(4, 1.9f)));
            yield return ("akari-phases", n => Both(n, "act2.boss", Akari.Id, HollowEchoes.AkariId, () => Phases(3, 1.9f)));
            yield return ("takashi-phases", n => Both(n, "act3.boss", Takashi.Id, HollowEchoes.TakashiId, () => Phases(4, 2.3f)));
            yield return ("raikon-close", n => Both(n, "act1.boss", Raikon.Id, HollowEchoes.RaikonId, () => Close(0, 2)));
            yield return ("akari-close", n => Both(n, "act2.boss", Akari.Id, HollowEchoes.AkariId, () => Close(0, 1, 2)));
            yield return ("takashi-close", n => Both(n, "act3.boss", Takashi.Id, HollowEchoes.TakashiId, () => Close(0, 1)));
            yield return ("raikon-verdict", n => Both(n, "act1.boss", Raikon.Id, HollowEchoes.RaikonId, () => Move(2, 3.2f, RaikonAscendant.HeavensVerdict, .25f, .5f, .62f, .75f)));
            yield return ("raikon-overload", n => Both(n, "act1.boss", Raikon.Id, HollowEchoes.RaikonId, () => Move(3, 2.6f, RaikonAscendant.FinalOverload, .2f, .42f, .6f, .8f)));
            yield return ("raikon-zenith", n => Both(n, "act1.boss", Raikon.Id, HollowEchoes.RaikonId, () => Move(2, 3f, RaikonAscendant.ZenithGuillotine, .15f, .45f, .6f, .75f)));
            yield return ("raikon-tells", n => Both(n, "act1.boss", Raikon.Id, HollowEchoes.RaikonId, () => Cues(1, RaikonAscendant.SteelCue, RaikonAscendant.EyeCue, RaikonAscendant.AuraCue)));
            yield return ("akari-heart", n => Both(n, "act2.boss", Akari.Id, HollowEchoes.AkariId, () => Move(2, 3f, AkariFight.HeartOfTenId, .2f, .4f, .55f, .68f)));
            yield return ("akari-prison", n => Both(n, "act2.boss", Akari.Id, HollowEchoes.AkariId, () => Move(2, 3f, AkariFight.HannyasPrisonId, .25f, .45f, .6f, .8f)));
            yield return ("akari-signs", n => Both(n, "act2.boss", Akari.Id, HollowEchoes.AkariId, Signs));
            yield return ("akari-shift", n => Both(n, "act2.boss", Akari.Id, HollowEchoes.AkariId, () => Move(0, 2.6f, AkariFight.ShiftHannya, .3f, .6f, .75f, .92f)));
            yield return ("takashi-titan", n => Both(n, "act3.boss", Takashi.Id, HollowEchoes.TakashiId, () => Move(2, 3.2f, TakashiAbilities.HeavenSplitter, .2f, .42f, .55f, .7f)));
            yield return ("takashi-grasp", n => Both(n, "act3.boss", Takashi.Id, HollowEchoes.TakashiId, () => Move(2, 2.6f, TakashiAbilities.TitanGrasp, .15f, .3f, .45f, .65f)));
            yield return ("takashi-cuts", n => Both(n, "act3.boss", Takashi.Id, HollowEchoes.TakashiId, () => Move(3, 3.4f, TakashiAbilities.InfiniteCuts, .3f, .5f, .65f, .8f)));
            yield return ("takashi-rush", n => Both(n, "act3.boss", Takashi.Id, HollowEchoes.TakashiId, () => Move(3, 3.4f, TakashiAbilities.SwordRush, .25f, .45f, .6f, .8f)));
            yield return ("takashi-fire", n => Both(n, "act3.boss", Takashi.Id, HollowEchoes.TakashiId, () => Move(3, 2.2f, TakashiAbilities.SolarCleave, .25f, .45f, .55f, .7f)));
            yield return ("takashi-verdict", n => Both(n, "act3.boss", Takashi.Id, HollowEchoes.TakashiId, () => Move(3, 3f, TakashiAbilities.JudgmentsMove, .15f, .4f, .65f, .9f)));
            yield return ("takashi-erasure", n => Both(n, "act3.boss", Takashi.Id, HollowEchoes.TakashiId, () => Move(3, 3f, TakashiAbilities.ErasureMove, .2f, .4f, .55f, .7f)));
            yield return ("akari-judgment", n => Both(n, "act2.boss", Akari.Id, HollowEchoes.AkariId, () => Move(2, 3f, AkariFight.TenfoldJudgment, .2f, .4f, .6f, .85f)));
            yield return ("takashi-words", n => Both(n, "act3.boss", Takashi.Id, HollowEchoes.TakashiId, Words));
            yield return ("takashi-grey", n => Both(n, "act3.boss", Takashi.Id, HollowEchoes.TakashiId, Grey));
            yield return ("takashi-rage", n => Both(n, "act3.boss", Takashi.Id, HollowEchoes.TakashiId, () => Rage(1, 2.4f, 17, 67, 128, 180)));
            yield return ("takashi-pillar", n => Both(n, "act3.boss", Takashi.Id, HollowEchoes.TakashiId, () => Rage(3, 2.4f, 190, 262, 268, 284)));
            yield return ("takashi-bursts", n => Both(n, "act3.boss", Takashi.Id, HollowEchoes.TakashiId, () => Move(2, 2.6f, TakashiAbilities.AwakeningMove, .2f, .4f, .42f, .47f)));
            yield return ("raikon-steel", n => Both(n, "act1.boss", Raikon.Id, HollowEchoes.RaikonId, Steel));
            yield return ("takashi-steel", n => Both(n, "act3.boss", Takashi.Id, HollowEchoes.TakashiId, Steel));
            yield return ("signs", Warned);
            yield return ("signs-rest", WarnedToo);
            yield return ("in-their-stages", InPlace);
            yield return ("foes", Foes);
            yield return ("tears", Tears);
        }

        // ---------------------------------------------------------------- the rows
        static List<Texture2D> Phases(int count, float apart)
        {
            var tiles = new List<Texture2D>();
            for (int phase = 0; phase < count; phase++)
            {
                Stand(phase, apart);
                for (int i = 0; i < 70; i++) S.Step();
                tiles.Add(Game());
            }
            return tiles;
        }

        static List<Texture2D> Close(params int[] phases)
        {
            var tiles = new List<Texture2D>();
            foreach (int phase in phases)
            {
                Stand(phase, 2.6f);
                for (int i = 0; i < 40; i++) S.Step();
                S.Close();
                tiles.Add(S.Shoot(W, H));
                S.Game();
            }
            return tiles;
        }

        static List<Texture2D> Move(int phase, float apart, string id, params float[] shares) => Move(phase, apart, AbilityCatalog.Get(id)?.move, shares);

        /// <summary>One move of his, at these shares of its length.</summary>
        static List<Texture2D> Move(int phase, float apart, MoveDef m, params float[] shares)
        {
            var tiles = new List<Texture2D>();
            Stand(phase, apart);
            F.StartMove(m);
            int step = 0;
            foreach (float share in shares)
            {
                for (; step < 900 && F.IsAttacking && F.move == m && F.moveFrame < share * m.total; step++) S.Step();
                tiles.Add(Game());
                Said.AppendLine($"  {F.OwnId} {m.id} {F.move?.id}@{F.moveFrame} of {m.total}");
            }
            return tiles;
        }

        static List<Texture2D> Cues(int phase, params string[] cues)
        {
            var tiles = new List<Texture2D>();
            foreach (string cue in cues)
            {
                Stand(phase, 3f);
                EffectCues.Play(cue, F.Pos + Vector2.up * 1.4f, new CueArgs { owner = F, dir = new Vector2(F.facing, 0f), scale = 1f });
                for (int i = 0; i < 5; i++) S.Step();
                S.Close();
                tiles.Add(S.Shoot(W, H));
                S.Game();
            }
            return tiles;
        }

        /// <summary>
        /// The two warnings of the echoes as they stand in the act, at the size of the game. Above, a parry stops it and a guard doesn't: the eyes before Crimson Flash, the mark of Zenith Guillotine, the ring at his hip before the Flash-Draw,
        /// the lane of the last draw and the ring of his rage art. Below, nothing does: the aura of the Static Palm, the wave of the Raijin Arc, the hand of the Sovereign's Grip, the ground of Takashi's giant and of its grasp.
        /// </summary>
        static void Warned(string name)
        {
            List<Texture2D> parried = new(), nothing = new();
            using (S = Open("act4.sub1"))
            {
                S.Enter(HollowEchoes.RaikonId);
                S.Effects = true;
                parried.AddRange(At(1, 2.6f, RaikonAscendant.CrimsonFlash, 8));
                parried.AddRange(At(2, 2.6f, RaikonAscendant.ZenithGuillotine, 29));
                nothing.AddRange(At(1, 2.6f, RaikonAscendant.StaticPalm, 20));
                nothing.AddRange(At(1, 3.4f, RaikonAscendant.RaijinArc, 34));
            }
            using (S = Open("act4.sub3"))
            {
                S.Enter(HollowEchoes.TakashiId);
                S.Effects = true;
                parried.AddRange(At(1, 2.6f, AbilityCatalog.Get(TakashiAbilities.IaiFlash).move, 9));
                parried.AddRange(At(3, 3f, TakashiAbilities.ErasureMove, 31));
                parried.AddRange(At(1, 3f, TakashiAbilities.RageCatchMove, 15));
                nothing.AddRange(At(0, 1.6f, AbilityCatalog.Get(TakashiAbilities.Grip).move, 8));
                nothing.AddRange(At(2, 3.2f, AbilityCatalog.Get(TakashiAbilities.HeavenSplitter).move, 33));
                nothing.AddRange(At(2, 2.6f, AbilityCatalog.Get(TakashiAbilities.TitanGrasp).move, 24));
            }
            Save(name, parried, nothing);
        }

        static List<Texture2D> At(int phase, float apart, MoveDef m, int frame) => Move(phase, apart, m, frame / (float)m.total);

        /// <summary>The other signs. Above, Raikon's: the eyes before the Thunder Step, which a guard stops too, the eyes before Gale Sever and its crescent, which nothing stops, the line his Crimson Flash leaves, and the bolts of the Thunder Procession. Below, the lane and the wave of the Eclipse Core.</summary>
        static void WarnedToo(string name)
        {
            List<Texture2D> raikons = new(), takashis = new();
            using (S = Open("act4.sub1"))
            {
                S.Enter(HollowEchoes.RaikonId);
                S.Effects = true;
                raikons.AddRange(At(1, 2.6f, RaikonAscendant.ThunderStep, 6));
                raikons.AddRange(At(2, 3f, RaikonAscendant.GaleSever, 8));
                raikons.AddRange(At(2, 4.4f, RaikonAscendant.GaleSever, 27));
                raikons.AddRange(At(1, 3f, RaikonAscendant.CrimsonFlashStorm, 54));
                raikons.AddRange(At(2, 3f, RaikonAscendant.ThunderProcession, 46));
            }
            using (S = Open("act4.sub3"))
            {
                S.Enter(HollowEchoes.TakashiId);
                S.Effects = true;
                takashis.AddRange(Move(2, 4f, TakashiAbilities.EclipseBeam, 50f / 140f, 66f / 140f));
            }
            Save(name, raikons, takashis);
        }

        /// <summary>The four signs of her rings: what can be parried, what nothing stops, where nothing strikes, and what comes late.</summary>
        static List<Texture2D> Signs()
        {
            var tiles = new List<Texture2D>();
            foreach (var tone in new[] { RingTone.Gold, RingTone.Crimson, RingTone.Ivory, RingTone.Purple })
            {
                Stand(1, 3.4f);
                var ahead = new Vector2(F.Pos.x + F.facing * 1.7f, F.Pos.y);
                void Play(RingCue cue, Vector2 p, Vector2 size) => EffectCues.Play(AkariRings.Cue(cue, tone), p, new CueArgs { owner = F, dir = new Vector2(F.facing, 0f), scale = 1f, seconds = .7f, size = size });
                if (tone == RingTone.Ivory) Play(RingCue.Floor, ahead, new Vector2(2f, .2f));
                else
                {
                    var ring = new GameObject("Ring");
                    ring.transform.SetParent(F.transform.parent, false);
                    ring.transform.position = ahead + Vector2.up * 1.2f;
                    EffectCues.Play(AkariRings.Cue(RingCue.Flight, tone), ring.transform.position, new CueArgs { owner = F, dir = new Vector2(F.facing, 0f), scale = 1f, seconds = .9f, follow = ring.transform });
                    Play(RingCue.Tell, F.Pos + Vector2.up * 1.3f, default);
                }
                for (int i = 0; i < 14; i++) S.Step();
                S.Game();
                S.Look(ahead + new Vector2(-F.facing * .7f, 1.2f), 1.5f);
                tiles.Add(S.Shoot(W, H));
                S.Game();
            }
            return tiles;
        }

        static void Foes(string name)
        {
            var upper = new List<Texture2D>();
            var lower = new List<Texture2D>();
            using (S = Open("act3.boss"))
                foreach (string id in new[] { HollowEchoes.StalkerId, HollowEchoes.DancerId, HollowEchoes.HalberdierId, HollowEchoes.MuteId, HollowEchoes.BreakerId })
                    foreach (string who in new[] { HollowEchoes.Original(id), id })
                    {
                        S.Empty();
                        S.Enter(who);
                        S.Place(1.5f);
                        var m = F.moves.All.Where(x => x.hits.Count > 0 && !x.airborne).OrderByDescending(x => x.hits[0].dmg).First();
                        F.StartMove(m);
                        for (int i = 0; i < 200 && F.IsAttacking && F.moveFrame < m.hits[0].from + 2; i++) S.Step();
                        S.Close();
                        (who == id ? lower : upper).Add(S.Shoot(W, H));
                        S.Game();
                        Said.AppendLine($"  {F.OwnId}: {m.id}, health {F.maxHealth:0}, guard {F.PostureMax:0}, damage {F.DamageMul:0.00}, set {F.Sprites?.Set.Library.id}, tier {F.Tier}, plays {F.CharacterId}");
                    }
            Save(name, upper, lower);
        }

        // ---------------------------------------------------------------- what Takashi writes on the screen, and the verdict without colour
        const System.Reflection.BindingFlags Any = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;

        static List<Texture2D> Words()
        {
            var tiles = new List<Texture2D>();
            Stand(3, 3.4f);
            S.Game();
            S.Rig.Snap();
            S.Step();
            using var hud = new KageGalleryHud(S.Fight, () => S.Hero, () => F, S.Shoot, S.Rig.cam, W, H);
            foreach (var (method, frames, args) in new (string, int, object[])[]
            {
                ("DomainInvocation", 39, new object[] { 1.1f }), ("TakashiRageWarning", 13, new object[] { .5f }), ("TakashiRageWord", 17, new object[] { "ECLIPSE" }),
                ("EraseScreen", 27, new object[] { S.Hero.Pos + Vector2.up * 1.2f, 1f }), ("SilenceBreaks", 12, new object[] { F.Pos }), ("NegativeFrames", 1, new object[] { 3 }),
            })
            {
                Object.DestroyImmediate(hud.Over(S.Shoot(W, H)));
                using (Vfx.As(F)) typeof(Hud).GetMethod(method, Any).Invoke(hud.Hud, args);      // as his own moves ask for them
                for (int i = 0; i < frames; i++) hud.Tick();
                tiles.Add(hud.Over(S.Shoot(W, H)));
                for (int i = 0; i < 90; i++) hud.Tick();
            }
            return tiles;
        }

        static List<Texture2D> Grey()
        {
            var tiles = new List<Texture2D>();
            Stand(3, 2.6f);
            S.Game();
            S.Rig.Snap();
            for (int i = 0; i < 20; i++) S.Step();
            foreach (bool on in new[] { true, false })
            {
                TakashiDomain.Monochrome(F, on);
                for (int i = 0; i < 12; i++) S.Step();
                tiles.Add(Game());
            }
            return tiles;
        }

        /// <summary>His rage art from its catch, at these frames of its own clock.</summary>
        static List<Texture2D> Rage(int phase, float apart, params int[] frames)
        {
            var clock = typeof(RageArt).GetProperty("F", Any);
            var tiles = new List<Texture2D>();
            Stand(phase, apart);
            F.StartMove(TakashiAbilities.RageCatchMove);
            int step = 0;
            foreach (int frame in frames)
            {
                for (; step < 1500 && !(F.Art != null && (int)clock.GetValue(F.Art) >= frame); step++) S.Step();
                tiles.Add(Game());
                Said.AppendLine($"  {F.OwnId} art {(F.Art != null ? clock.GetValue(F.Art) : "none")}");
            }
            return tiles;
        }

        // ---------------------------------------------------------------- steel on steel
        /// <summary>A blow of Kage's that he parries and one that he guards; then one of his that Kage guards, parries, and guards once too often.</summary>
        static List<Texture2D> Steel()
        {
            var tiles = new List<Texture2D>();
            Texture2D Near() { S.Close(); var shot = S.Shoot(W, H); S.Game(); return shot; }
            foreach (bool parries in new[] { true, false })
            {
                Texture2D shot = null;
                ActTwoGalleryTake.Defends(S, 0, -1f, parries, i => { if (i == 2) shot = Near(); return i < 2; });
                if (shot != null) tiles.Add(shot); else Said.AppendLine($"  {F.OwnId} {(parries ? "parried" : "guarded")} nothing");
            }
            var blow = F.moves.All.First(m => m.hits.Count > 0 && !m.airborne && !m.isThrow && !m.hits[0].unguardable && m.hits[0].level is HitLevel.Mid or HitLevel.High);
            foreach (string how in new[] { "guard", "parry", "broken" })
            {
                Stand(0, F.CharacterId == Raikon.Id ? 1f : 1.3f);
                var kage = S.Hero;
                if (how == "broken") kage.AddPosture(kage.PostureMax * .99f, F);
                if (how != "parry") kage.input = new ScriptedInput().Add(600, buttons: "G");
                HitResult? met = null;
                void Meets(Fighter by, Fighter _, HitResult what) { if (by == F) met ??= what; }
                S.Met += Meets;
                F.StartMove(blow);
                bool pressed = false;
                for (int i = 0; i < 90 && met == null; i++)
                {
                    if (how == "parry" && !pressed && F.moveFrame >= blow.hits[0].from - 3) { pressed = true; kage.input = new ScriptedInput().Add(8, buttons: "G").Add(600); }
                    S.Step();
                }
                S.Met -= Meets;
                S.Step();
                S.Step();
                tiles.Add(Near());
                Said.AppendLine($"  {F.OwnId} {blow.id}: Kage {how}, {met}, his guard {(kage.GuardBroken ? "broken" : "whole")}");
            }
            return tiles;
        }

        /// <summary>The three in Hollow Point itself: the first phase above, the last below.</summary>
        static void InPlace(string name)
        {
            var upper = new List<Texture2D>();
            var lower = new List<Texture2D>();
            foreach (var (stage, id) in new[] { ("act4.sub1", HollowEchoes.RaikonId), ("act4.sub2", HollowEchoes.AkariId), ("act4.sub3", HollowEchoes.TakashiId) })
                using (S = new ActTwoGalleryStage(stage))
                {
                    S.Enter(id);
                    S.Effects = true;
                    Stand(0, 2f);
                    for (int i = 0; i < 70; i++) S.Step();
                    upper.Add(Game());
                    Stand(2, 2f);
                    for (int i = 0; i < 70; i++) S.Step();
                    lower.Add(Game());
                }
            Save(name, upper, lower);
        }

        /// <summary>The same picture whole, torn, and flashing white.</summary>
        static void Tears(string name)
        {
            var upper = new List<Texture2D>();
            var lower = new List<Texture2D>();
            foreach (var (stage, id, row) in new[] { ("act1.boss", HollowEchoes.RaikonId, upper), ("act2.boss", HollowEchoes.AkariId, lower) })
                using (S = Open(stage))
                {
                    S.Enter(id);
                    Stand(0, 2.6f);
                    for (int i = 0; i < 20; i++) S.Step();
                    S.Close();
                    row.Add(S.Shoot(W, H));
                    var block = new MaterialPropertyBlock();
                    F.Sprites.Body.GetPropertyBlock(block);
                    CombatLab.SpriteFighterView.Tear(block, 3f, 11f);
                    F.Sprites.Body.SetPropertyBlock(block);
                    row.Add(S.Shoot(W, H));
                    CombatLab.SpriteFighterView.Tear(block, 0f, 0f);
                    block.SetColor("_FlashColor", Color.white);
                    block.SetFloat("_Flash", 1f);
                    F.Sprites.Body.SetPropertyBlock(block);
                    row.Add(S.Shoot(W, H));
                }
            Save(name, upper, lower);
        }

        // ---------------------------------------------------------------- what they have in common
        static ActTwoGalleryStage Open(string stage)
        {
            var s = new ActTwoGalleryStage(stage, "bright");
            s.Rig.cam.backgroundColor = Ground;
            return s;
        }

        static void Both(string name, string stage, string original, string echo, Func<List<Texture2D>> row)
        {
            var rows = new List<Texture2D>[2];
            for (int i = 0; i < 2; i++)
                using (S = Open(stage))
                {
                    S.Enter(i == 0 ? original : echo);
                    if (i == 1) Said.AppendLine($"  {F.OwnId}: {F.Character.displayName}, {F.Character.title}, health {F.maxHealth:0}, guard {F.PostureMax:0}, damage {F.DamageMul:0.00}, tier {F.Tier}, set {F.Sprites?.Set.Library.id}, boss {F.Phases?.Boss.name}");
                    S.Effects = true;
                    rows[i] = row();
                }
            Save(name, rows[0], rows[1]);
        }

        static void Stand(int phase, float apart)
        {
            TakashiDomain.Close(F, true);
            S.Heal = true;
            S.Place(apart);
            for (int i = 0; i < 3; i++) S.Step();
            if (phase > 0) F.Phases.JumpTo(phase);
            for (int i = 0; i < 6; i++) S.Step();
            if (F.CharacterId != Takashi.Id || phase != 3) return;
            TakashiDomain.Close(F, true);
            TakashiDomain.Open(F, true);
            for (int i = 0; i < 30; i++) S.Step();
        }

        static Texture2D Game()
        {
            S.Game();
            S.Rig.Snap();
            return S.Shoot(W, H);
        }

        static void Save(string name, List<Texture2D> upper, List<Texture2D> lower)
        {
            int columns = Mathf.Max(upper.Count, lower.Count);
            var sheet = new Texture2D(columns * W, 2 * H, TextureFormat.RGB24, false);
            for (int row = 0; row < 2; row++)
            {
                var tiles = row == 0 ? upper : lower;
                for (int i = 0; i < tiles.Count; i++)
                {
                    sheet.SetPixels32(i * W, (1 - row) * H, W, H, tiles[i].GetPixels32());
                    Object.DestroyImmediate(tiles[i]);
                }
            }
            sheet.Apply();
            File.WriteAllBytes(Path.Combine(Dir, name + ".png"), sheet.EncodeToPNG());
            Object.DestroyImmediate(sheet);
            Said.AppendLine(name + ": done");
        }
    }
}
