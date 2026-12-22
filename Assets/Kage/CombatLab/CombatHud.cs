using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Kage.CombatLab
{
    public sealed class CombatHud : MonoBehaviour
    {
        public Text moveName, hits, combo, note;
        public GameObject moves;
        /// <summary>One highlight per entry of Moves, in the same order.</summary>
        public Image[] rows;

        /// <summary>The F1 list. Scene setup builds one row each. ids are the clips that light the row.</summary>
        public static readonly (string group, string key, string name, string ids)[] Moves =
        {
            ("Movement", "A / D", "Run", "Run"),
            ("Movement", "S", "Crouch", "Crouch"),
            ("Movement", "W", "Jump", "Jump"),
            ("Movement", "SPACE / SHIFT", "Roll", "Roll"),
            ("Movement", "F", "Guard", SpriteClips.Block),
            ("Movement", "TAP F LATE", "Parry", "Parry"),
            ("Sword", "J J J", "Light cuts 1-3", "LightCut1 LightCut2 LightCut3"),
            ("Sword", "S + J", "Slide slash", "SlideSlash"),
            ("Sword", "AIR J", "Air dive slash", "AirDiveSlash"),
            ("Sword", "U / HOLD J", "Heavy overhead", "HeavyOverhead"),
            ("Sword", "K", "Thrust", "Thrust"),
            ("Sword", "I", "Spin slash", "SpinSlashHigh"),
            ("Sword", "S + I", "Low sweep", "LowSweepSpin"),
            ("Sword", "P", "Power up + flurry", "PowerUp SwordFlurry"),
            ("Kicks", "L L L", "High kick", "HighKick"),
            ("Kicks", "S + L", "Front kick", "FrontKick"),
            ("Kicks", "S+L  S+L", "Spin kick", "SpinKick"),
            ("Kicks", "AIR / RUN L", "Drop kick", "DropKick"),
            ("Hands", "L", "Palm strike", "PalmStrike1"),
            ("Hands", "L L", "Cross palm", "PalmStrike2"),
            ("Hands", "O", "Shadow palm burst", "ShadowPalmBurst"),
            ("Training", "T", "Dummy strikes back", ""),
            ("Training", "F2", "Dummy / Ironclad", ""),
            ("Training", "F1", "Moves", ""),
        };

        const float PopTime = .16f, ComboFade = .5f, NoteTime = .9f, NoteFade = .3f;
        string shown;
        int row = -1, shownTotal = -1, shownCombo;
        float pop, comboLeft, noteLeft;

        public bool MovesOpen => moves.activeSelf;

        static (string name, string key) Title(string id) => id switch
        {
            "Run" => ("RUN", "A / D"), "Crouch" => ("CROUCH", "S"), "Jump" => ("JUMP", "W"),
            "Roll" => ("ROLL", "SPACE"), SpriteClips.Block => ("GUARD", "F"), "Parry" => ("PARRY", "F"),
            "LightCut1" => ("LIGHT CUT 1", "J"), "LightCut2" => ("LIGHT CUT 2", "J J"),
            "LightCut3" => ("LIGHT CUT 3", "J J J"), "SlideSlash" => ("SLIDE SLASH", "S + J"),
            "AirDiveSlash" => ("AIR DIVE SLASH", "AIR J"), "HeavyOverhead" => ("HEAVY OVERHEAD", "U / HOLD J"),
            "Thrust" => ("THRUST", "K"), "SpinSlashHigh" => ("SPIN SLASH", "I"),
            "LowSweepSpin" => ("LOW SWEEP", "S + I"), "PowerUp" => ("POWER UP", "P"),
            "SwordFlurry" => ("SWORD FLURRY", "P"), "HighKick" => ("HIGH KICK", "L L L"),
            "FrontKick" => ("FRONT KICK", "S + L"), "SpinKick" => ("SPIN KICK", "S+L  S+L"),
            "DropKick" => ("DROP KICK", "AIR / RUN L"), "PalmStrike1" => ("PALM STRIKE", "L"),
            "PalmStrike2" => ("CROSS PALM", "L L"), "ShadowPalmBurst" => ("SHADOW PALM BURST", "O"),
            SpriteClips.HitRecoil => ("HIT TAKEN", null), SpriteClips.Death => ("DOWN", null),
            _ => ("READY", null)
        };

        /// <summary>Show the active move by clip id. null means ready.</summary>
        public void ShowMove(string id)
        {
            id ??= SpriteClips.Idle;
            if (id == shown) return;
            shown = id;
            var (label, key) = Title(id);
            moveName.text = key == null ? label : $"{label}   <color=#F0605A>{key}</color>";
            if (row >= 0) rows[row].enabled = false;
            row = Array.FindIndex(Moves, m => Array.IndexOf(m.ids.Split(' '), id) >= 0);
            if (row >= 0) rows[row].enabled = true;
        }

        /// <summary>Total hits and the current combo count (0 when the combo dropped).</summary>
        public void ShowHits(int total, int count)
        {
            if (total != shownTotal)
            {
                shownTotal = total;
                hits.text = $"{total:D3} HITS";
            }
            if (count == shownCombo) return;
            if (count > 1)
            {
                combo.text = $"{count} HIT COMBO";
                combo.canvasRenderer.SetAlpha(1);
                comboLeft = 0; // Solid until the combo drops.
                if (count > shownCombo) pop = PopTime;
            }
            else if (shownCombo > 1) comboLeft = ComboFade;
            shownCombo = count;
        }

        /// <summary>Short-lived note such as PARRY, GUARD, or INCOMING.</summary>
        public void Note(string text)
        {
            note.text = text;
            note.canvasRenderer.SetAlpha(1);
            noteLeft = NoteTime;
        }

        /// <summary>F1 overlay.</summary>
        public void ToggleMoves() => moves.SetActive(!moves.activeSelf);

        void Update()
        {
            if (Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame) ToggleMoves();
            float dt = Time.unscaledDeltaTime;
            if (pop > 0)
            {
                pop = Mathf.Max(0, pop - dt);
                combo.transform.localScale = Vector3.one * (1 + .4f * pop / PopTime);
            }
            Fade(combo, ref comboLeft, ComboFade, dt);
            Fade(note, ref noteLeft, NoteFade, dt);
        }

        static void Fade(Text text, ref float left, float tail, float dt)
        {
            if (left <= 0) return;
            left = Mathf.Max(0, left - dt);
            text.canvasRenderer.SetAlpha(Mathf.Clamp01(left / tail));
        }
    }
}
