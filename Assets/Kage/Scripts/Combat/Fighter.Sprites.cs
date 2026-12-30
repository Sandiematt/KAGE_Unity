using Kage.CombatLab;
using UnityEngine;

namespace Kage
{
    /// <summary>The fighter's sprite drawing (ADR-0015): a sprite fighter's rig is hidden, and still decides everything.</summary>
    public partial class Fighter
    {
        /// <summary>What draws this fighter from his sprite set; null while his part set does.</summary>
        public SpriteBridge Sprites { get; private set; }

        /// <summary>Kage's strokes and impacts, while he is drawn from his sprites with a weapon in hand; null for everyone else and for empty hands.</summary>
        public KageInk Ink { get; private set; }

        /// <summary>A sprite fighter only keeps a trail that its own look draws on the picture.</summary>
        public bool HasWeaponTrails => Sprites == null || Look?.SpriteTrail == true;

        /// <summary>Finds the set for the fighter as he is armed now and draws him from it, or by his part set when there is none.</summary>
        internal void RefreshSprites() =>
            DrawFrom(ctx != null && ctx.SpriteFighters ? SpriteRoster.For(this) : null);

        /// <summary>Draws the fighter from <paramref name="set"/>, or by his part set when it is null.</summary>
        public void DrawFrom(SpriteFighterSet set)
        {
            if (rig == null) return;
            if (set == null) BuildHiddenParts();
            if (Sprites == null && set == null) return;
            if (set == null)
            {
                Sprites.Remove();
                Sprites = null;
                rig.ResetSoft();       // his hair, cloth and scarf stood still while nobody saw them
            }
            else if (Sprites == null) Sprites = new SpriteBridge(this, set);
            else
            {
                if (Sprites.Set != set) Ink?.Clear();       // a stroke of the weapon he put away
                Sprites.Use(set);
            }
            rig.DrawAs(Sprites?.Body);      // again for the same set: a new weapon brings parts of its own to hide
            if (Sprites != null && SpriteRoster.WeaponInHand(this)) Ink ??= new KageInk(this);
            else { Ink?.Remove(); Ink = null; }
        }

        /// <summary>
        /// The weapon family's own drawing on the rig. A rig whose parts nobody sees gets none (<see cref="BuildHiddenParts"/> draws it if that changes), but
        /// its sword still shows and hides as the family has it, which the fight reads.
        /// </summary>
        void AttachVisual()
        {
            var visual = Family?.visual;
            if (!rig.PartsDeferred) { visual?.Attach(rig, WeaponId); return; }
            rig.ClearFamilyParts();
            if (visual is FistsVisual) rig.SetSwordVisible(false);
            else if (visual is KatanaVisual) rig.SetSwordVisible(true);
        }

        /// <summary>His part set draws him after all (a set that isn't built, a weapon without drawings): the meshes his spawn left out, and his weapon's.</summary>
        void BuildHiddenParts()
        {
            if (!rig.PartsDeferred) return;
            bool sword = rig.SwordVisible, sheathed = rig.Sheathed;
            rig.BuildDeferredParts();
            Family?.visual?.Attach(rig, WeaponId);
            if (rig.SwordVisible != sword) rig.SetSwordVisible(sword);
            if (sheathed) rig.SetSheathed(true);
            ArmorAura.HidePaintedHalo(this);
        }

        /// <summary>Draws a sprite fighter as he is now, <paramref name="dt"/> seconds of his own time and <paramref name="real"/> real ones after the last call.</summary>
        internal void DrawSprites(float dt, float real)
        {
            WeaponLeftWatch();        // the finisher may have ended since his last frame began (Fighter.Finisher.cs)
            if (Sprites == null) return;
            Sprites.Draw(dt);
            ShaftThroughDrawnHead();
            if (PresentsCombat && HasWeaponTrails) UpdateTrails();
            Ink?.Draw(dt, real);
            DrawFx(dt, real);        // his weapon's own effects (Fighter.Weapon.cs)
        }

        void OnDisable() { Ink?.Clear(); DropFx(); }

        /// <summary>Where the weapon is seen, 0 at the grip to 1 at the tip: on the drawing of a sprite fighter, else on the rig.</summary>
        internal Vector2 SeenWeapon(float along) =>
            SeenWeapon(along, rig.World(B.Sword, def.bladeTipLocal * along));

        /// <summary>A place on the drawn weapon of a sprite fighter, else <paramref name="onRig"/>.</summary>
        internal Vector2 SeenWeapon(float along, Vector2 onRig) => Sprites != null ? Sprites.Weapon(along) : onRig;

        /// <summary>Where the body is seen, at the height of its hips: what the contact shadow lies under.</summary>
        public Vector2 SeenHips
        {
            get
            {
                Vector2 hips = rig.Bone(B.Hips).position;
                return Sprites != null ? new Vector2(Sprites.X, hips.y) : hips;
            }
        }

        // What the bridge reads and nothing else needs.
        internal int StateEntries => _stateEntries;
        internal int StunLeft => _stun;
        /// <summary>The way he steps, against the way he faces: -1 back. His own step, whatever pushes him, and it holds through a hit-stop.</summary>
        internal float GaitDir => _gaitDir;
        internal int LandingFrames => Mathf.Max(1, _landFrames);
        internal bool InGuardStance => _guardPose;

        /// <summary>How far ahead of the fighter a window's weapon or limb gets, world metres: its hit points, without their radius.</summary>
        internal float StrikeExtent(MoveDef attack, HitWindow window)
        {
            if (!_strikeExtent.TryGetValue(window, out float far)) _strikeExtent[window] = far = MeasureExtent(attack, window);
            return far;
        }
    }
}
