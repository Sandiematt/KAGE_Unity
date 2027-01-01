using UnityEngine;
using static Kage.PoseLib;

namespace Kage
{
    /// <summary>
    /// Sword break (SAN-113): a guarded hit from a <see cref="HitWindow.breaksWeapon"/> window shatters the
    /// katana. The fighter is then unarmed for the rest of the fight: sword moves do nothing, the second punch
    /// is the far fist (<c>crossFist</c>) and both fists guard. <see cref="ResetForFight"/> restores it.
    /// </summary>
    public partial class Fighter
    {
        /// <summary>True from a sword break until the next fight.</summary>
        public bool SwordBroken { get; private set; }

        /// <summary>Shatters the katana (a guarded breaksWeapon hit, or the dev hotkey).</summary>
        public void BreakSword()
        {
            if (SwordBroken || !HasBlade) return;
            SwordBroken = true;
            _strikeReach.Clear();
            Vector2 mid = SeenWeapon(0.4f, rig.World(B.Sword, Vector2.Lerp(def.bladeBaseLocal, def.bladeTipLocal, 0.4f)));
            Vfx.I?.BlockBurst(mid, new Vector2(-facing, 0.3f));
            Vfx.I?.Glint(mid, Color.white);
            CombatAudio?.Play("def_sword_break", SfxKind.Block);
            rig.SetSwordVisible(false);
            rig.SetSwordFront(false);
            RefreshSprites();                          // Kage goes on with empty hands (SAN-189); a set holds a whole katana
        }

        public void RestoreSword()
        {
            SwordBroken = false;
            TakeWeaponBack();
            if (HandsOnly) { EquipWeapon(WeaponId, WeaponLevel); return; }       // the bokken off the floor, and the form that goes with it
            _strikeReach.Clear();
            rig.SetSwordVisible(true);
            AttachVisual();                            // the family's own drawing (bare hands hide the sword again)
            RefreshSprites();
        }

        /// <summary>The start of a fight (not a round): the full kunai count and the sword back.</summary>
        public void ResetForFight()
        {
            ResetKunai();
            RestoreSword();
        }

        /// <summary>
        /// The move to play for a selected one. Bare-handed (sword broken, or the fists family) the set's stand-in
        /// plays instead (the Pommel Strike becomes the far-fist cross), and blade moves are out.
        /// </summary>
        MoveDef Armed(MoveDef m)
        {
            if (_moonOut && moves is NisshokuMoves sun) m = sun.WithoutMoon(m);         // his moon is out there (NisshokuMoves.Moon.cs)
            if (m == null || !BareHanded) return m;
            var bare = moves.BareHanded(m);
            if (bare != null) return bare;
            if (m.swordFront || (m.HasProjectile && !IsKunaiThrow(m))) return null;
            foreach (var w in m.hits) if (w.sword) return null;
            return m;
        }

        readonly Pose _unarmed = new();

        /// <summary>Bare-handed (sword broken, or the fists family) a held stance shows both fists up instead of the two-handed grip.</summary>
        Pose Unarmed(Pose p)
        {
            if (!BareHanded) return p;
            _unarmed.CopyFrom(p);
            if (p.hip.y < -0.2f) _unarmed.HandN(0.26f, 1.06f, 10f).HandF(0.18f, 0.96f, 10f);
            else FistGuard(_unarmed);
            _unarmed.MarkDirty();
            return _unarmed;
        }
    }
}
