using UnityEngine;

namespace Kage
{
    /// <summary>Where a fight line's speaker is, as the HUD reads it each tick (<see cref="HudReader.FightLineAnchor"/>): the point just over its head.</summary>
    public struct HudSpeakerAnchor
    {
        public bool On;
        public Vector2 World;
    }

    /// <summary>
    /// A fight line's popup as the view draws it (SAN-140, Hud.FightLine.cs): the speaker's small portrait and the line, anchored over the
    /// speaker's head. It is opened by <see cref="CombatEventType.FightLineSaid"/> and runs the combat callouts' model (<see cref="HudCalloutEntry"/>:
    /// pop-in, hold, fade-out) with a hold of about two seconds, in the HUD's unscaled time, so hitstop and slow motion never hold it up and it
    /// never holds them. A new line takes the place of the one on screen. It follows the speaker while it shows, and stays where it was
    /// when the speaker can no longer be read.
    /// </summary>
    public sealed class HudFightLineView
    {
        public const float PopIn = 0.12f, Hold = 2.0f, FadeOut = 0.5f;

        HudCalloutEntry _t;
        bool _on;

        /// <summary>The speaker id (GLOSSARY: speaker), the line's text and its reserved voice clip id.</summary>
        public string Speaker { get; private set; }
        public string Text { get; private set; }
        public string Voice { get; private set; }
        /// <summary>Lines said since the reset; each one (re)binds the view.</summary>
        public int Count { get; private set; }
        /// <summary>The point over the speaker's head the popup points at.</summary>
        public Vector2 World { get; private set; }
        public bool HasWorld { get; private set; }

        public bool Visible => _on;
        public float Age => _on ? _t.Age : 0f;
        public float Duration => PopIn + Hold + FadeOut;
        /// <summary>0..1: popping in, held at 1, fading out (the callouts' curve).</summary>
        public float Alpha => _on ? _t.Alpha : 0f;
        /// <summary>The pop-in's overshoot, settling to 1 and easing a little smaller as it fades (the callouts' curve).</summary>
        public float Scale => _on ? _t.Scale : 1f;

        /// <summary>A fight line said: the popup opens for it (or starts again with it).</summary>
        public void Say(string speaker, string text, string voice)
        {
            Speaker = speaker;
            Text = text ?? "";
            Voice = voice;
            Count++;
            _on = true;
            _t = new HudCalloutEntry { Id = Count, Label = Text, PopIn = PopIn, Hold = Hold, FadeOut = FadeOut, Age = 0f };
        }

        public void Step(float dt, in HudSpeakerAnchor anchor)
        {
            if (!_on) return;
            if (anchor.On) { World = anchor.World; HasWorld = true; _t.WorldPos = anchor.World; _t.HasWorldPos = true; }
            if (dt <= 0f) return;
            _t.Age += dt;
            if (_t.Age >= _t.Duration) _on = false;
        }

        public void Reset()
        {
            _on = false;
            HasWorld = false;
            Speaker = Text = Voice = null;
            Count = 0;
        }
    }
}
