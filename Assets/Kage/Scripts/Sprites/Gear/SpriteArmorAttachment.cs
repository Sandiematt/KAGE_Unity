using System;
using UnityEngine;

namespace Kage
{
    /// <summary>The armour a sprite Kage wears: its plates ride the joints of the drawing on show, and its cloths hang from them (<see cref="GearCloth"/>).</summary>
    public sealed class SpriteArmorAttachment : IDisposable
    {
        public string Id => Model.Id;
        public GearModel Model { get; }
        public GearCloth[] Cloths { get; }
        SpriteBridge _on;

        SpriteArmorAttachment(GearModel model)
        {
            Model = model;
            Cloths = new GearCloth[model.Cloths.Length];
            for (int i = 0; i < Cloths.Length; i++) Cloths[i] = new GearCloth(model.Cloths[i], model.Bind);
        }

        /// <summary>Null when there is no such armour for the sprites.</summary>
        internal static SpriteArmorAttachment Load(string id, SpriteBridge on) =>
            GearModel.Armor(id) is { } model ? new SpriteArmorAttachment(model) { _on = on } : null;

        /// <summary>Moves the cloths on by <paramref name="dt"/> seconds of his own time. True when their picture has changed.</summary>
        internal bool Step(in GearCarry on, float dt)
        {
            bool moved = false;
            foreach (var cloth in Cloths) moved |= cloth.Step(dt, on);
            return moved;
        }

        /// <summary>The next step finds the cloths hanging at rest: a new round, a leap to another place.</summary>
        internal void Snap() { foreach (var cloth in Cloths) cloth.Snap(); }

        /// <summary>A jolt, metres a second in the world: a blow he takes, a landing, the wind of his own swing.</summary>
        internal void Blow(Vector2 speed) { foreach (var cloth in Cloths) cloth.Blow(speed); }

        /// <summary>
        /// The world place on a line of one of its cloths as it hangs now, 0 at the root to 1 at the hem: for the light on a seam. False when the armour has no
        /// such cloth or line, or while he is not dressed.
        /// </summary>
        public bool Seam(string cloth, int chain, float s, out Vector2 at)
        {
            at = default;
            if (!_on.Dressed || Find(cloth) is not { } found || chain < 0 || chain >= found.Chains || !found.Seam(chain, s, out var cell)) return false;
            at = _on.World(cell);
            return true;
        }

        /// <summary>How many lines a cloth hangs on; 0 when the armour has none of this name.</summary>
        public int Chains(string cloth) => Find(cloth)?.Chains ?? 0;

        GearCloth Find(string name)
        {
            foreach (var cloth in Cloths) if (cloth.Name == name) return cloth;
            return null;
        }

        public void Dispose() { foreach (var cloth in Cloths) cloth.Dispose(); }
    }
}
