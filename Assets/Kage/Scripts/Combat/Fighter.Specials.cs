using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>Mirror Guard counter, Crescent spawn and the Special + Down press.</summary>
    public partial class Fighter
    {
        // =====================================================================================
        //  COUNTER + PROJECTILE
        // =====================================================================================
        void TriggerCounter(Fighter attacker)
        {
            if (attacker == null) return;
            Vfx.I?.Glint(SeenWeapon(0.5f), Color.white);
            Vfx.I?.Ghost(rig, fxMain, 0.35f);
            GameFeel.Hitstop(10);
            GameFeel.Flash(new Color(1f, 1f, 1f, 0.5f), 0.12f);
            float side = -attacker.facing;
            float x = Mathf.Clamp(attacker.Pos.x + side * 0.75f, StageMin, StageMax), y = attacker.Floor + 0.02f;
            if (attacker.FloorLedge is { } ledge) x = Mathf.Clamp(x, ledge.Left, ledge.Right);        // behind him on his ledge, not past the end of it
            rb.position = new Vector2(x, y);
            transform.position = new Vector3(x, y, 0f);
            SetFacing(Mathf.Sign(attacker.Pos.x - x), true);
            attacker.Stagger(24);
            StartMove(moves.counterSlash);
            CombatAudio?.Play("def_counter_catch", SfxKind.Counter);
        }

        /// <summary>A counter stance's catch (<see cref="MoveDef.counterFrontOnly"/>): a melee blow from an attacker in front of this fighter.</summary>
        bool CounterCatches(in HitInfo info) =>
            info.origin == HitOrigin.Melee && info.attacker != null && Mathf.Sign(info.attacker.Pos.x - Pos.x) == facing;

        /// <summary>
        /// A counter stance caught a blow (<see cref="MoveDef.counterAnswer"/>, Kuroe's Censure; the JS Combat.applyHit counter stance): the
        /// blow is turned aside as by a parry (the attacker reels and loses posture by its role), and the answer plays where this fighter stands.
        /// </summary>
        void TriggerCounterAnswer(in HitInfo info, MoveDef answer)
        {
            var attacker = info.attacker;
            if (attacker != null)
            {
                SetFacing(Mathf.Sign(attacker.Pos.x - Pos.x), true);
                attacker.GetParried(this, info);
            }
            if (answer.id is not ("hibari.bind" or "kannuki.answer") ||
                !OwnsTrait("bind", info.contact, Vector2.right * facing, 1f))
                Vfx.I?.Glint(info.contact, fxCore);
            GameFeel.Hitstop(8);
            GameFeel.Shake(0.2f);
            rig.Flash(fxMain, 0.4f, 10f);
            StartMove(answer);
            if (moves is BokkenMoves)
            {
                if (PresentsCombat) BokkenImpact.Play(this, info.contact, Vector2.right * facing, .95f);
            }
            else if (answer.id == "hibari.bind") CombatAudio?.PlayAt(info.contact, "wpn_hibari_bind", SfxKind.Counter);
            else if (answer.id == "kannuki.answer") CombatAudio?.PlayAt(info.contact, "def_block_kannuki", SfxKind.Counter);
            else if (answer.id != RemAbilities.ReversalHeel) CombatAudio?.Play("def_counter_catch", SfxKind.Counter);      // his rings have a sound of their own, and on this frame the heel's warning
        }

        /// <summary>The Crimson Crescent as data for the generic projectile (SAN-75): the numbers it always had.</summary>
        public static readonly ProjectileDef CrescentProjectile = new()
        {
            id = "crescent",
            hit = new HitWindow { dmg = 10, level = HitLevel.Mid, kb = new Vector2(2.6f, 1.2f), stun = 22, hitstop = 7, shake = 0.22f, heavy = true, radius = 0.32f, sword = true },
            speed = 8.2f,
            radius = 0.32f,
            lifeFrames = 69,                 // 1.15 s
            maxHits = 1,
            samples = new[] { new Vector2(0.3f, -0.32f), new Vector2(0.3f, 0f), new Vector2(0.3f, 0.32f) },    // its leading arc
            flightCue = CrescentCues.Flight, hitCue = CrescentCues.Hit, endCue = CrescentCues.Fade,
        };

        void SpawnCrescent()
        {
            if (ctx == null) return;
            Vector2 p = rig.World(B.Sword, def.bladeTipLocal * 0.55f);
            Projectile.Spawn(ctx, this, CrescentProjectile, new Vector2(p.x, Floor + 1.05f), facing);
            GameFeel.Shake(0.1f);
            CombatAudio?.Play("wpn_katana_crescent_cast", SfxKind.Crescent);
        }

        /// <summary>
        /// Special + Down: a kunai if any are left, else nothing. At any Rage: the rage art has a button of its own (<see cref="TryRagePress"/>).
        /// Returns true when the press was used up (including the "nothing" case); false when it is not for this
        /// method (in the air), so the caller falls through to the move table.
        /// </summary>
        bool TrySpecialDown()
        {
            if (!Grounded) return false;
            ConsumeBuffer();
            if (StartKunaiThrow()) return true;
            if (Has(CharacterFlags.CanThrowKunai)) KageGame.I?.Hud?.Float(Pos + Vector2.up * 2.1f, "NO KUNAI", new Color(0.7f, 0.7f, 0.7f), 0.7f);
            return true;
        }
    }
}
