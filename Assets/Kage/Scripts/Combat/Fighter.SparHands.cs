using UnityEngine;

namespace Kage
{
    /// <summary>The middle of the brothers' spar: both bokken go to the floor, and from there it is hands and legs (<see cref="SparHands"/>, <see cref="FightSession"/>).</summary>
    public partial class Fighter
    {
        /// <summary>He has lost his practice sword and fights with his hands and legs, until the next round or weapon.</summary>
        public bool HandsOnly { get; private set; }

        /// <summary>The two of them when they still have their wooden swords.</summary>
        internal static bool CanDropSwords(Fighter a, Fighter b) => a != null && b != null && a.moves is BokkenMoves && b.moves is BokkenMoves;

        /// <summary>On his feet and in nobody's hands: a blow may be cut short for it, a fall or a throw is let end.</summary>
        internal bool FreeForTheDrop => Grounded && !IsThrowing &&
            state is FState.Idle or FState.Walk or FState.Run or FState.Crouch or FState.Skid or FState.Land or FState.Blockstun or FState.Hitstun or FState.Attack;

        bool IsThrowing => state == FState.Attack && move is { isThrow: true };

        /// <summary>He is still in the moment the swords go down.</summary>
        internal bool DroppingSword => state == FState.Attack && move == SparHands.Drop;

        const float LockedApart = 1.16f, FlungBack = 2.3f;      // metres between them with the blades crossed; and how fast each is thrown back from there
        Fighter _sparWith;

        /// <summary>Blades locked with <paramref name="other"/>, and then no blades.</summary>
        internal void DropSwordWith(Fighter other)
        {
            _sparWith = other;
            SetFacing(Mathf.Sign(other.Pos.x - Pos.x), true);
            if (state != FState.Idle) SetState(FState.Idle);
            StartMove(SparHands.Drop);
        }

        /// <summary>Each comes his half of the way, so that they cross blades wherever they stood.</summary>
        internal void SparClose(int framesLeft)
        {
            if (_sparWith == null || rb == null) return;
            float gap = Mathf.Abs(_sparWith.Pos.x - Pos.x) - LockedApart;
            float speed = Mathf.Clamp(gap * .5f / (Mathf.Max(1, framesLeft - 1) / 60f), -3f, 9f);
            rb.linearVelocity = new Vector2(speed * facing, rb.linearVelocity.y);
        }

        /// <summary>The shove that ends it: both swords fly, and the brothers with them, a step each.</summary>
        internal void LoseBokken()
        {
            if (HandsOnly) return;
            Vector2 at = SeenWeapon(.55f);
            bool shown = PresentsCombat && Vfx.I != null;
            if (shown) DroppedBokken.Fling(transform.parent, SeenWeapon(0f), SeenWeapon(1f), new Vector2(-facing * (isPlayer ? 1.5f : 1.9f), isPlayer ? 5.4f : 6.2f), isPlayer ? 560f : -640f, rig.groundY, rig.baseOrder, this);
            HandsOnly = true;
            moves = (ctx != null ? ctx.MoveSets : _ownSets ??= new MoveSets()).Get(WeaponFamilies.Katana, CharacterId == YoungRem.Id ? SparHands.Younger : SparHands.Elder);
            _strikeReach.Clear();
            _strikeExtent.Clear();
            rig.SetSwordVisible(false);
            rig.SetSwordFront(false);
            if (rb != null) rb.linearVelocity = new Vector2(-facing * FlungBack, rb.linearVelocity.y);
            RefreshSprites();
            if (!isPlayer) return;                          // the crossing of the blades is one, and so are its sound and its sparks
            if (_sparWith != null) at = new Vector2((Pos.x + _sparWith.Pos.x) * .5f, at.y);
            GameFeel.Hitstop(9);
            if (!shown) return;
            BokkenImpact.Play(this, at, Vector2.up, 1.7f);
            GameFeel.Shake(.24f);
            GameFeel.Punch(.1f);
        }

        /// <summary>A new round, or a weapon put in his hands: the bokken is his again.</summary>
        void TakeBokkenBack() { HandsOnly = false; _sparWith = null; }
    }
}
