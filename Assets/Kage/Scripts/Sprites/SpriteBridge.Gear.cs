using Kage.CombatLab;
using Kage.Rules;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Kage in his gear (ADR-0016). His drawings are bald and come with their joints and their depth: the armour and the hair or helmet he has equipped are
    /// put on whatever drawing is on show, and <see cref="KageDresser"/> shows the two as one picture in the sprite's place. A weapon he takes up or breaks
    /// leaves them on. Everybody else, and a clip without joints or depth, is shown as before.
    /// </summary>
    public sealed partial class SpriteBridge
    {
        const float LongestStep = .1f;      // seconds of cloth and hair in one picture at most
        const float Forgotten = .25f;       // seconds out of sight after which they hang at rest again
        const float Standing = .03f;        // metres over the floor at which he still stands on it
        const float SameDeck = .1f;         // millimetres the floor may move in the drawing and still cut his gear at the same pixel

        KageDresser _dresser;               // Kage's alone; null for everybody else
        Vector3[] _place;                   // the 18 joints of the drawing on show, in cell space
        Quaternion[] _turn;
        bool _posed;
        readonly GearLayer[] _layers = new GearLayer[2];
        Vector3[][] _places;                // the same and the piece's own joints, for the armour and for the head piece
        Quaternion[][] _turns;
        string _armor, _head, _handArmor, _handHead;
        bool _worn, _byHand, _changed, _snap = true;
        SpriteClip _drawnClip;
        int _drawnImage;
        float _unseen, _air, _drawnDeck;

        /// <summary>True while a dressed picture is on show in place of the plain sprite.</summary>
        public bool Dressed => _dresser is { Shown: true };
        /// <summary>The armour he wears; null without one that is drawn on the sprites, and with a weapon whose drawings take none.</summary>
        public SpriteArmorAttachment Armor { get; private set; }
        /// <summary>His hair or his helmet; null for everybody else.</summary>
        public SpriteHeadAttachment HeadPiece { get; private set; }
        /// <summary>What draws his gear, for an effect that lights it; null for everybody else.</summary>
        public KageDresser Dresser => _dresser;

        /// <summary>Picture pixels for each of the sheet's, 1 or 2: 2 for a screen that shows him much larger than a fight does.</summary>
        public int Density
        {
            get => _dresser?.Density ?? 1;
            set
            {
                if (_dresser == null || _dresser.Density == value) return;
                _dresser.Density = value;
                _changed = true;
            }
        }

        void MakeDresser()
        {
            if (!Kage) return;
            (_place, _turn) = (new Vector3[GearSpace.Bones], new Quaternion[GearSpace.Bones]);
            _places = new[] { new Vector3[GearSpace.MostBones], new Vector3[GearSpace.MostBones] };
            _turns = new[] { new Quaternion[GearSpace.MostBones], new Quaternion[GearSpace.MostBones] };
            _dresser = _view.Dresser = new KageDresser(Body) { Gone = TakeOff };
        }

        void TakeOff()
        {
            Armor?.Dispose();
            Armor = null;
            HeadPiece?.Dispose();
            HeadPiece = null;
            _worn = false;
        }

        /// <summary>
        /// Puts this armour and this hair or helmet on him in place of what his character has equipped, null for none, from the next picture on.
        /// <see cref="Wear()"/> gives him his own back. Nothing has to be called when what he has equipped changes: every picture looks.
        /// </summary>
        public void Wear(string armor, string head) => (_byHand, _handArmor, _handHead) = (true, armor, head);

        public void Wear() => _byHand = false;

        void Attire()
        {
            var (armor, head) = _byHand ? (_handArmor, _handHead) : (_f.Character?.armor, Hairstyles.Resolve(_f.Character?.hairstyle));
            if (SpriteRoster.DrawnWithHair(Set)) (armor, head) = (null, _view.Of(_clip) == Set ? null : Hairstyles.Default);       // a clip from beside it is bald: his hair, and no armour
            if (_worn && armor == _armor && head == _head) return;
            if (!_worn || armor != _armor)
            {
                Armor?.Dispose();
                Armor = SpriteArmorAttachment.Load(armor, this);
                if (Armor != null) ArmorAura.AttachIfLegendary(_f, Armor.Id);       // its light, for one he puts on after he was spawned
            }
            if (!_worn || head != _head)
            {
                HeadPiece?.Dispose();
                // a piece that is not there must not leave him bald
                HeadPiece = head == null ? null : SpriteHeadAttachment.Load(head) ?? (head != Hairstyles.Default ? SpriteHeadAttachment.Load(Hairstyles.Default) : null);
                LegendaryHelmetFire.Dress(_f, Body, HeadPiece?.Id);
            }
            (_worn, _armor, _head, _changed) = (true, armor, head, true);
        }

        /// <summary>Draws him in his gear as he is now. False when the plain sprite has to show him.</summary>
        bool Dress(float dt, float alpha)
        {
            if (_dresser == null) return false;
            int image = _clip.At(Exposure);
            // A drawing with his old hair on has no joints of its own, whatever a pose file may know of a clip with its name.
            _posed = _clip.images[image].headAnchor is { Length: >= 4 } && _view.Of(_clip).Joints(_clip, image, _place, _turn);
            var jolt = _f.rig.TakeJolt();
            if (alpha <= 0f)
            {
                _unseen += dt;
                return false;
            }
            Attire();
            var depth = _posed ? _view.Of(_clip).Depth(_clip, image) : null;
            if (depth == null || !KageDresser.Ready)
            {
                _snap = true;
                return false;
            }

            if (_unseen > Forgotten) _snap = true;
            _unseen = 0f;
            dt = Mathf.Clamp(dt, 0f, LongestStep);
            _air += dt;
            var rig = _f.rig;
            var on = new GearCarry
            {
                feet = _feet, facing = Facing, metre = 1f / Mathf.Max(1e-5f, GearSpace.Unit * Scale), deck = rig.groundY, air = rig.wind.At(_air, _feet.x),
            };
            int count = 0;
            bool moved = _changed || _snap || _clip != _drawnClip || image != _drawnImage || _dresser.Stale;
            if (Armor != null)
            {
                Pose(Armor.Model, 0, ref on);
                if (_snap) Armor.Snap();
                else if (jolt != Vector2.zero) Armor.Blow(jolt);
                moved |= Armor.Step(on, dt);
                _layers[count++] = new GearLayer { model = Armor.Model, place = on.place, turn = on.turn, cloths = Armor.Cloths };
            }
            if (HeadPiece != null)
            {
                Pose(HeadPiece.Model, 1, ref on);
                if (_snap) HeadPiece.Snap();
                else if (jolt != Vector2.zero) HeadPiece.Blow(jolt);
                moved |= HeadPiece.Step(on, dt);
                _layers[count++] = new GearLayer { model = HeadPiece.Model, place = on.place, turn = on.turn, drifts = HeadPiece.Drifts, cloths = HeadPiece.Cloths };
            }
            _snap = false;
            if (count == 0) return false;
            // the floor in the drawing: under his feet, and as far below them as he is over it
            float deck = -Mathf.Max(0f, _feet.y - rig.groundY - Standing) * on.metre;
            moved |= Mathf.Abs(deck - _drawnDeck) > SameDeck && Mathf.Max(deck, _drawnDeck) > -GearSpace.CellMm / 2f;       // it may stop something it did not reach before
            if (!moved) return true;
            if (!_dresser.Draw(_clip, image, depth, _layers, count, deck)) return false;
            (_drawnClip, _drawnImage, _drawnDeck, _changed) = (_clip, image, deck, false);
            return true;
        }

        void Pose(GearModel model, int piece, ref GearCarry on)
        {
            (on.place, on.turn) = (_places[piece], _turns[piece]);
            System.Array.Copy(_place, on.place, GearSpace.Bones);
            System.Array.Copy(_turn, on.turn, GearSpace.Bones);
            model.Pose(on.place, on.turn);
        }

        /// <summary>
        /// The world place of a point of the drawing on show, given in cell space (<see cref="GearSpace"/>), with his breath in it: the fire of a helmet and the light of
        /// a plate stay on them.
        /// </summary>
        internal Vector2 World(Vector3 cell)
        {
            Vector2 at = GearSpace.Picture(cell) * (GearSpace.Unit * Scale), stands = _view.transform.position;
            at = new Vector2(stands.x + Facing * at.x, stands.y + at.y);
            return Breath != null ? at + Breath.Carries(at) : at;
        }

        /// <summary>
        /// Where a joint of the drawing on show is in the world, how far it leans on the screen (degrees, 0 upright, positive counter-clockwise, whichever way he
        /// faces) and how far it is turned from the profile towards the camera (degrees). False when the drawing has no joints: everybody but Kage, and his
        /// drawings with Raiko no Tachi and the yari.
        /// </summary>
        public bool Bone(GearBone bone, out Vector2 at, out float angle, out float yaw)
        {
            (at, angle, yaw) = (default, 0f, 0f);
            if (!_posed) return false;
            var turn = _turn[(int)bone];
            (at, angle, yaw) = (World(_place[(int)bone]), GearSpace.Lean(turn) * Facing, GearSpace.Yaw(turn));
            return true;
        }

        /// <summary>
        /// The world place of a point that is fixed to a joint, given in the joint's own upright frame in millimetres: x away from the camera, -y ahead of
        /// him, z up. The stone on a breastplate is where its model has it. False when the drawing has no joints.
        /// </summary>
        public bool Gear(GearBone bone, Vector3 mm, out Vector2 at)
        {
            at = _posed ? World(_place[(int)bone] + _turn[(int)bone] * mm) : default;
            return _posed;
        }
    }
}
