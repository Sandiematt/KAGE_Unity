using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Kage.CombatLab
{
    [Serializable] public class Exposure
    {
        public float[] Blade_Hilt, Blade_Tip, contact, pivot;
    }

    [Serializable] public class CombatClip
    {
        public string id, fileName, attackType;
        public int cellWidth, cellHeight, frameCount, fps, activeStartFrame, activeEndFrame;
        public bool loop;
        public float[] pivotNormalized;
        public Exposure[] frames;
        [NonSerialized] public Sprite[] sprites;
    }

    [Serializable] public class CombatLibrary { public CombatClip[] clips; }

    public sealed class CombatArena : MonoBehaviour
    {
        public TextAsset timing;
        public Sprite[] sprites;
        public SpriteRenderer player;
        public Transform shadow;
        public BoxCollider2D dummy;
        public InkImpact effects;
        public Text readout;
        public int Hits { get; private set; }
        public int Frame { get; private set; }
        public string Move => current?.id;

        static readonly string[] Sword = { "Horizontal", "Shield", "SwordFight" };
        static readonly string[] Arts = { "Boxing", "Martelo", "Chapa" };
        // Forward speed on the strike exposure. Travel in open space is speed / Friction.
        static readonly Dictionary<string, float> Lunges = new() {
            ["Horizontal"] = 7.5f, ["Shield"] = 7, ["SwordFight"] = 8.5f, ["Thrust"] = 12,
            ["Boxing"] = 6.5f, ["Martelo"] = 7, ["Chapa"] = 8.5f
        };
        const float Friction = 13;
        // Centers ease apart inside Contact and never close past Core on foot.
        const float Contact = 1.1f, Core = .85f;
        const int RollSafeEnd = 6;
        readonly Dictionary<string, CombatClip> clips = new();
        CombatClip current;
        string queued;
        Vector3 rest;
        int combo, martial, facing = 1, rollDirection;
        float x, y, velocity, elapsed, stagger, knockback, strideTime, drive, side = -1;
        Vector2 bladeOffset;
        float bladeAngle, strikeAngle;
        bool struck;

        /// <summary>Roll frames that ignore attacks and body separation.</summary>
        public bool RollSafe => Move == "Roll" && Frame <= RollSafeEnd;

        void Awake()
        {
            var bank = new Dictionary<string, Sprite>();
            foreach (var sprite in sprites) bank.Add(sprite.name, sprite);
            foreach (var clip in JsonUtility.FromJson<CombatLibrary>(timing.text).clips)
            {
                clip.sprites = new Sprite[clip.frameCount];
                for (int i = 0; i < clip.frameCount; i++)
                    clip.sprites[i] = bank[$"{clip.id}_{i:D2}"];
                clips.Add(clip.id, clip);
            }
            rest = dummy.transform.position;
            x = player.transform.position.x;
            side = x <= rest.x ? -1 : 1;
            Pose();
        }

        void Update()
        {
            var kb = Keyboard.current;
            int axis = 0;
            if (kb != null)
            {
                axis = (kb.dKey.isPressed ? 1 : 0) - (kb.aKey.isPressed ? 1 : 0);
                if (current == null && y == 0 && kb.wKey.wasPressedThisFrame) velocity = 7.4f;
                if (kb.spaceKey.wasPressedThisFrame || kb.leftShiftKey.wasPressedThisFrame ||
                    kb.rightShiftKey.wasPressedThisFrame) queued = "Roll";
                else if (kb.jKey.wasPressedThisFrame) queued = "Sword";
                else if (kb.kKey.wasPressedThisFrame) queued = "Thrust";
                else if (kb.lKey.wasPressedThisFrame) queued = "Art";
            }
            Tick(Time.unscaledDeltaTime, axis);
        }

        void Tick(float dt, int axis)
        {
            float frozen = effects.FreezeRemaining;
            effects.Advance(dt);
            dt = Mathf.Max(0, dt - frozen);
            if (dt == 0) return;
            float before = x;
            stagger = Mathf.Max(0, stagger - dt);
            // The post kicks away from the impact, then springs back around its base.
            float recoil = Mathf.Sin((.32f - stagger) * 30) * stagger * knockback;
            float lean = -42 * recoil;
            // Rock on the edge of the 1.04-unit stand instead of sinking into the deck.
            float lift = .52f * Mathf.Abs(Mathf.Sin(lean * Mathf.Deg2Rad));
            dummy.transform.SetPositionAndRotation(rest + Vector3.up * lift, Quaternion.Euler(0, 0, lean));

            if (current == null)
            {
                facing = x <= rest.x ? 1 : -1;
                if (queued != null)
                {
                    if (y > 0 || velocity > 0)
                    {
                        if (queued == "Sword") Begin("Air");
                    }
                    else if (queued == "Sword") Begin(Sword[combo++ % Sword.Length]);
                    else if (queued == "Art") Begin(Arts[martial++ % Arts.Length]);
                    else Begin(queued);
                    queued = null;
                    rollDirection = axis == 0 ? facing : axis;
                    if (Move == "Roll") facing = rollDirection;
                }
            }
            if (current == null)
            {
                strideTime = axis == 0 ? 0 : strideTime + dt;
                x += axis * 4.1f * dt;
                velocity -= 19 * dt;
                y = Mathf.Max(0, y + velocity * dt);
                if (y == 0) velocity = 0;
            }
            else
            {
                if (Move == "Roll") x += rollDirection * dt * 5.4f;
                // Exact friction integral, so the step is the same at any frame rate.
                float slow = Mathf.Exp(-Friction * dt);
                x += drive * (1 - slow) / Friction;
                drive *= slow;
                elapsed += dt;
                int next = Mathf.FloorToInt(elapsed * current.fps);
                // Visit crossed exposures, including the contact frame on a slow render.
                while (Frame < next && current != null)
                {
                    if (++Frame == current.frameCount)
                    {
                        current = null;
                        Frame = 0;
                        drive = 0;
                        break;
                    }
                    if (Frame < current.activeStartFrame || Frame > current.activeEndFrame) continue;
                    if (Frame == current.activeStartFrame) Strike();
                    TryHit(Frame == current.activeEndFrame);
                    if (effects.FreezeRemaining > 0)
                    {
                        elapsed = Frame / (float)current.fps;
                        break;
                    }
                }
            }
            Separate(before, dt);
            float limit = Mathf.Clamp(effects.view.aspect * effects.view.orthographicSize - 1, 1, 5);
            x = Mathf.Clamp(x, -limit, limit);
            Pose();
            Track();
            // The stroke moves with the lunge. Anything it visibly reaches is a hit.
            if (current != null && Frame >= current.activeStartFrame && effects.StrokeVisible) TryHit(false);
        }

        void Separate(float before, float dt)
        {
            float offset = x - rest.x;
            if (RollSafe)
            {
                // Leave on the far side once the roll has reached the post.
                side = -offset * rollDirection < .4f ? rollDirection : -rollDirection;
                return;
            }
            if (Mathf.Abs(offset) >= Contact && offset * side < 0 && Mathf.Abs(before - rest.x) >= Contact)
                side = Mathf.Sign(before - rest.x); // A long frame may not tunnel through the post.
            float gap = offset * side;
            if (gap >= Contact) return;
            gap = Mathf.Max(gap, Mathf.Min((before - rest.x) * side, Core));
            gap = Mathf.Lerp(Contact, gap, Mathf.Exp(-14 * dt));
            x = rest.x + side * gap;
        }

        void Begin(string id)
        {
            current = clips[id];
            strideTime = elapsed = y = velocity = 0; // The air attack has its own baked vertical travel.
            Frame = 0;
            struck = false;
            drive = 0;
            readout.text = $"{id.ToUpperInvariant()}     /     {Hits:D3} HITS";
        }

        void Pose()
        {
            var run = clips["Stride"];
            int step = Mathf.FloorToInt(strideTime * run.fps) % run.frameCount;
            player.sprite = current != null ? current.sprites[Frame] :
                y > 0 ? clips["Stride"].sprites[6] :
                strideTime > 0 ? run.sprites[step] : clips["Horizontal"].sprites[0];
            player.flipX = facing < 0;
            player.transform.position = new Vector3(x, y, 0);
            shadow.position = Vector3.right * x;
        }

        Vector2 Anchor(float[] uv)
        {
            float ppu = player.sprite.pixelsPerUnit;
            return new Vector2(x + facing * (uv[0] - current.pivotNormalized[0]) * current.cellWidth / ppu,
                               y + (uv[1] - current.pivotNormalized[1]) * current.cellHeight / ppu);
        }

        void Strike()
        {
            Exposure frame = current.frames[Frame], windup = current.frames[Frame - 1];
            Vector2 hilt = Anchor(frame.Blade_Hilt), tip = Anchor(frame.Blade_Tip);
            bool heavy = Move == "SwordFight" || Move == "Air" || Move == "Chapa" || Move == "Thrust";
            effects.Strike(current.attackType, heavy, new Vector2(x, y), hilt, tip, Anchor(frame.contact),
                Anchor(frame.pivot), Anchor(windup.contact), facing, Move == "Chapa" ? 178 : 158);
            bladeOffset = tip - new Vector2(x, y);
            strikeAngle = Vector2.SignedAngle(Vector2.right, tip - hilt);
            bladeAngle = 0;
            if (Lunges.TryGetValue(Move, out float speed)) drive = facing * speed;
        }

        // A thrust stays on the blade tip until the sword recoils. Other strokes ride with the body.
        void Track()
        {
            if (!effects.StrokeVisible) return;
            Vector2 body = new(x, y);
            if (current == null || current.attackType != "thrust")
            {
                effects.Follow(effects.Pinned ? body + bladeOffset : body, bladeAngle);
                return;
            }
            if (Frame <= current.activeEndFrame + 1)
            {
                Exposure frame = current.frames[Frame];
                Vector2 tip = Anchor(frame.Blade_Tip);
                bladeOffset = tip - body;
                bladeAngle = Mathf.DeltaAngle(strikeAngle, Vector2.SignedAngle(Vector2.right, tip - Anchor(frame.Blade_Hilt)));
            }
            effects.Follow(body + bladeOffset, bladeAngle);
        }

        void TryHit(bool wholeStroke)
        {
            if (struck) return;
            Physics2D.SyncTransforms(); // The post and stroke both move by Transform.
            Vector2 end = Anchor(current.frames[Frame].contact), at = default;
            bool hit = false;
            if (Frame <= current.activeEndFrame && (end.x - x) * facing >= 0)
            {
                // Sweep from the shoulder to the weapon or limb.
                Vector2 start = new(x, y + 1.24f);
                var cast = Physics2D.CircleCast(start, .22f, end - start, (end - start).magnitude,
                    1 << dummy.gameObject.layer);
                hit = cast.collider == dummy;
                at = cast.point;
            }
            if (!hit && !effects.Touches(dummy, end, wholeStroke, out at)) return;
            struck = true;
            Hits++;
            knockback = facing;
            stagger = .32f;
            effects.Hit(at);
            readout.text = $"{Move.ToUpperInvariant()}     /     {Hits:D3} HITS";
        }
    }
}
