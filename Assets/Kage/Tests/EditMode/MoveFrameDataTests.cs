using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace Kage.Tests
{
    /// <summary>
    /// Gameplay timing is frozen while the poses are reworked (SAN-118): every move of every registered weapon family keeps
    /// its frame data (length, hit windows and their numbers and flags, root motion, cancels, invulnerability, armour,
    /// counter, spin, throw and effect frames). The expected text is a snapshot of main before SAN-118
    /// (<c>Data/MoveFrameData.txt</c>, generated from 0cf7534); a pose-only change leaves it equal. Intended changes since: the SAN-118 cleave rework (Kage Cleave stays
    /// on the ground, its leap replaced by a stepping root motion at frames 15-20; the leaping style became <c>airCleave</c>, Down + S in the air), and
    /// the combat-flow pass (docs/combat-flow.md): the backflip became the back hop, its 360° spin gone (spin 0), every frame the same; and the
    /// upright-and-grounded pass: the spin field is gone from the snapshot (no move spins), the roll and the back hop became flat slides (X-only
    /// root motion in three phases, never airborne), every other frame the same; and the two reference kata (the contact-matched parry pass):
    /// <c>katana.crownWheel</c>, <c>katana.tameCut</c>, <c>tachi.crownWheel</c> and <c>tachi.tameCut</c> added, with their chain links (iai, cross
    /// and lowReap into the Crown Wheel; risingMoon, kick2 (shared by the fists) and the Crown Wheel into the Poised Fang; the tachi's cut1, cut2 and
    /// sweep likewise) and the cancel frames those links need (lowReap 14, tachi.sweep 25). No existing katana/fists/twin/tachi move's frames changed;
    /// and the four-weapon combat overhaul (Mizuchi spear, Yamigama chain sickle, Iwakudaki war hammer, Onikiri heavy cleaver): updated the
    /// spear, chain and cleaver family move sets with martial-arts-authentic 4-phase pacing, sliding spear thrusts, dynamic weighted-chain whip
    /// arcs, ground-impact/spark-drag cues and active ClashGeometry hit segments while keeping katana, fists, twin and tachi byte-for-byte identical;
    /// and the Back + Weapon counters (2026-11-27): <c>spear.counterGuard</c>/<c>counterThrust</c>, <c>chain.counterGuard</c>/<c>counterReap</c> and
    /// <c>cleaver.counterGuard</c>/<c>counterHack</c> added, plus Mumei's rage art <c>katana.mikazuki</c> (gone again with the rage arts, SAN-172). No existing move's frames changed;
    /// and the drawings pass (2026-12-23, docs/combat-nine-sols.md): the spear, cleaver, twin and tachi families and two fists moves are timed and stepped from
    /// their clips (62 of the 194 moves: windows, lengths, cancels, root motion, and the stun of nine links that would have stopped being combos). No katana
    /// or chain move and no blow's damage changed;
    /// and Kage's own techniques (2026-12-24, KageArts.cs): the lines <c>kage:</c> at the end, what his copy of each family adds to it and the moves it links on
    /// from. No line of a family changed;
    /// and the seven push kicks (2026-12-29): they strike with the shin and the knee too, or at full stretch the boot went past whoever stood against him.
    /// </summary>
    public class MoveFrameDataTests
    {
        static string Expected => Path.Combine(Application.dataPath, "Kage", "Tests", "EditMode", "Data", "MoveFrameData.txt");
        static string Actual => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "MoveFrameData.actual.txt"));

        static readonly string[] Families =
        {
            WeaponFamilies.Katana, WeaponFamilies.Fists, WeaponFamilies.Twin, WeaponFamilies.Spear,
            WeaponFamilies.Chain, WeaponFamilies.Cleaver, WeaponFamilies.Tachi,
        };

        [Test]
        public void EveryMovesFrameDataMatchesTheSnapshotTakenBeforeThePoseRework()
        {
            string actual = Snapshot();
            Directory.CreateDirectory(Path.GetDirectoryName(Actual));
            File.WriteAllText(Actual, actual);
            Assert.IsTrue(File.Exists(Expected), $"no snapshot at {Expected}; this run's is at {Actual}");
            string[] want = File.ReadAllText(Expected).Replace("\r\n", "\n").Split('\n');
            string[] got = actual.Split('\n');
            for (int i = 0; i < Mathf.Min(want.Length, got.Length); i++)
                Assert.AreEqual(want[i], got[i], $"line {i + 1} (this run's snapshot: {Actual})");
            Assert.AreEqual(want.Length, got.Length, "line count");
        }

        static string F(float v) => v.ToString("R", CultureInfo.InvariantCulture);
        static string V(Vector2 v) => F(v.x) + "," + F(v.y);

        static string Snapshot()
        {
            var sb = new StringBuilder();
            foreach (var fam in Families)
            {
                var set = new MoveSets().Get(fam);
                foreach (var m in set.All.Where(x => x != null).Distinct().OrderBy(x => x.id, System.StringComparer.Ordinal))
                    Write(sb, fam, m);
            }
            // what Kage's own copy of each family adds or links differently (KageArts.cs). Anything else in it is the family's, frame for frame
            foreach (var fam in Families)
            {
                var sets = new MoveSets();
                var theirs = sets.Get(fam).All.Where(x => x != null).Distinct().ToDictionary(x => x.id, x => Text(fam, x));
                foreach (var m in sets.Kage.Get(fam).All.Where(x => x != null).Distinct().OrderBy(x => x.id, System.StringComparer.Ordinal))
                    if (!theirs.TryGetValue(m.id, out string same) || same != Text(fam, m)) Write(sb, "kage:" + fam, m);
            }
            return sb.ToString().Replace("\r\n", "\n");
        }

        static string Text(string fam, MoveDef m)
        {
            var sb = new StringBuilder();
            Write(sb, fam, m);
            return sb.ToString();
        }

        static void Write(StringBuilder sb, string fam, MoveDef m)
        {
            sb.Append($"{fam}.{m.id} total={m.total} cancel={m.cancelFrom} jumpCancel={m.jumpCancelFrom} invuln={m.invulnFrom}..{m.invulnTo} " +
                      $"noPush={m.noPushFrom}..{m.noPushTo} armour={m.armorFrom}..{m.armorTo} counter={m.counterFrom}..{m.counterTo} " +
                      $"gravOff={m.gravityOffFrom}..{m.gravityOffTo} air={m.airborne}/{m.endsOnLanding} " +
                      $"sword={m.swordFront} norm={m.normalizeAtEnd} throw={m.isThrow}:{m.grabFrame}..{m.grabTo}/{m.releaseFrame}/{m.throwDmg} " +
                      $"meter={m.meterCost} proj={m.projectileFrame} hazard={m.hazardFrame} vault={m.vaultFrom}..{m.vaultTo} brace={m.braceFrom}..{m.braceTo} " +
                      $"wallStagger={m.wallStagger}\n");
            foreach (var h in m.hits)
                sb.Append($"  hit {h.from}..{h.to} pts={string.Join("+", h.points)} r={F(h.radius)} dmg={h.dmg} lvl={h.level} kb={V(h.kb)} stun={h.stun} " +
                          $"kd={h.knockdown} launch={h.launch} otg={h.otg} heavy={h.heavy} sword={h.sword} breaks={h.breaksWeapon} stop={h.hitstop} " +
                          $"shake={F(h.shake)} posture={F(h.postureMul)} crit={h.critical} fixed={h.fixedDamage}\n");
            foreach (var mv in m.motions) sb.Append($"  move {mv.from}..{mv.to} v={V(mv.vel)} setY={mv.setY}\n");
            foreach (var fx in m.fx) sb.Append($"  fx {fx.from}..{fx.to} {fx.kind}\n");
            foreach (var e in m.extension) sb.Append($"  ext {e.frame} {F(e.metres)} {e.ease}\n");
            foreach (var c in m.cues) sb.Append($"  cue {c.frame} {c.cue}\n");
            foreach (var kv in m.chain.OrderBy(k => k.Key)) sb.Append($"  chain {kv.Key}->{kv.Value?.id}\n");
        }
    }
}
