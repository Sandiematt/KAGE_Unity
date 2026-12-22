using UnityEngine;

namespace Kage
{
    public partial class Hud
    {
        public const string SparLine = "Enough! Both of you. Inside, now.";
        RectTransform _sparCall;
        CanvasGroup _sparGroup;
        const float CallWidth = 608f, CallHeight = 94f;

        // The wooden swords have no Rage or kunai row. Align the two bars and keep
        // Kage's timing dots directly below his posture strip. Restore the duel layout on reuse.
        static void SetSparPanel(JsPanel p, bool spar)
        {
            p.spar = spar;
            bool right = p.right;
            float radius = Medal * .5f;
            float scale = spar ? 1.18f : 1f;
            float shift = radius * (1f - scale);
            p.medal.localScale = Vector3.one * scale;
            p.medal.anchoredPosition = new Vector2((right ? PanelW - Medal : 0f) + shift, -shift);
            p.medalRim.color = spar ? Hex("#f2cf85") : right ? Hex("#d84a3c") : PlayerHpFrame;
            if (p.innerFace != null) p.innerFace.gameObject.SetActive(!spar);
            if (right)
            {
                float inset = spar ? 4f : 3f;
                float side = Medal - inset * 2f;
                Ui.Place((RectTransform)p.portrait.transform.parent, inset, inset, side, side);
                Ui.Place(p.portrait.rectTransform, 0f, 0f, side, side);
            }
            p.diamond.gameObject.SetActive(!spar);
            if (spar && p.sparCrest == null)
            {
                // The embroidered crescent on each brother's sleeve, set into the rim.
                var seal = Ui.Node(p.medal, "FamilySeal", right ? 2.5f : Medal - 19.5f, Medal - 19.5f, 17, 17);
                Color lacquer = right ? Hex("#4b2586") : Hex("#91152d");
                Ui.Disc(seal, 8.5f, 8.5f, 8.5f, Hex("#170f1c"));
                Ui.Disc(seal, 8.5f, 8.5f, 7.6f, PlayerHpFrame);
                Ui.Disc(seal, 8.5f, 8.5f, 6.6f, lacquer);
                Ui.Disc(seal, 8.5f, 8.5f, 4.9f, Cream);
                Ui.Disc(seal, right ? 10f : 7f, 7f, 4f, lacquer);
                Ui.Disc(seal, right ? 9f : 8f, 6.6f, 1.4f, Cream);
                p.sparCrest = seal.gameObject;
            }
            if (p.sparCrest != null) p.sparCrest.SetActive(spar);
            float y = spar ? 6f : (Medal - (right ? HudLayoutRects.FoeBodyH : HudLayoutRects.KageBodyH)) * .5f;
            p.body.anchoredPosition = new Vector2(p.body.anchoredPosition.x, -y);
            p.name.fontSize = spar ? 24 : 21;
            if (!right)
            {
                p.rageRow.SetActive(!spar);
                p.timingRow.anchoredPosition = new Vector2(2f, spar ? -56f : -77f);
            }
        }

        // Both brothers earn the same impact wordmarks in the practice fight.
        // A slide has no blade contact, so anchor it where the fighter evaded.
        bool ShowSparImpact(CombatEvent e)
        {
            if (_format != FightFormat.Spar) return false;
            Fighter actor = e.Target;
            CombatCalloutKind kind;
            switch (e.Type)
            {
                case CombatEventType.Parried: kind = CombatCalloutKind.Parry; break;
                case CombatEventType.PerfectDodged: kind = CombatCalloutKind.Dodge; break;
                case CombatEventType.MoveStarted when e.MoveId == "roll" || e.MoveId == "backflip":
                    actor = e.Source;
                    kind = CombatCalloutKind.Dodge;
                    break;
                case CombatEventType.CounterHit:
                    actor = e.Source;
                    kind = CombatCalloutKind.Counter;
                    break;
                case CombatEventType.Countered: kind = CombatCalloutKind.Counter; break;
                default: return false;
            }

            if (actor == _lFighter && actor != null &&
                (e.Type == CombatEventType.Parried || e.Type == CombatEventType.PerfectDodged))
                _model.Player.TimingPulse = 1f;

            if (e.Contact != Vector2.zero) ShowCallout(kind, e.Contact);
            else if (actor != null) ShowCallout(kind, actor.rig.Bone(B.Hips).position);
            else return false;
            return true;
        }

        void BuildSparCall()
        {
            _sparCall = Ui.Node(_js, "TakashiCall", 0, 0, CallWidth, CallHeight);
            _sparCall.anchorMin = _sparCall.anchorMax = _sparCall.pivot = new Vector2(.5f, 0f);
            _sparGroup = _sparCall.gameObject.AddComponent<CanvasGroup>();
            _sparGroup.blocksRaycasts = _sparGroup.interactable = false;

            var edge = Ui.Chamfer(0, 0, CallWidth, CallHeight, 10f);
            Ui.Shape(_sparCall, 0, 4, CallWidth, CallHeight, edge, Ui.A(Color.black, .4f));
            Ui.Shape(_sparCall, 0, 0, CallWidth, CallHeight, edge, KMath.Hex("#30212a"), KMath.Hex("#130f19"));
            Ui.Stroke(_sparCall, 0, 0, CallWidth, CallHeight, edge, 1.5f, Ui.Gold);
            var seal = Ui.Node(_sparCall, "Seal", 21, 18, 58, 58);
            var cut = Ui.Chamfer(0, 0, 58, 58, 5);
            Ui.Shape(seal, 0, 0, 58, 58, cut, KMath.Hex("#be392e"), KMath.Hex("#7a211f"));
            Ui.Stroke(seal, 0, 0, 58, 58, cut, 1f, Ui.A(Ui.Gold, .78f));
            Ui.Label(seal, "父", UiFont.Brush, 40, Ui.Bone, 0, -2, 58, 58, TextAnchor.MiddleCenter);
            Ui.Label(_sparCall, "TAKASHI", UiFont.Title, 16, Ui.Gold, 100, 13, 148, 24, TextAnchor.MiddleLeft, 3f);
            Ui.Box(_sparCall, 222, 25, 360, 1, Ui.A(Ui.Gold, .43f));
            Ui.Label(_sparCall, SparLine, UiFont.Mincho, 26, Ui.Bone, 99, 35, 495, 44, TextAnchor.MiddleLeft);
        }

        // RoundOver's unscaled clock stops with the pause menu. Re-evaluating the same
        // time is harmless, including on the very first frame and when replaying the stage.
        public void SetSparCall(float elapsed)
        {
            if (elapsed < 0f || elapsed >= FightSession.RoundOverTime)
            {
                if (_sparCall != null) _sparCall.gameObject.SetActive(false);
                return;
            }
            if (_model.Callouts.HasAny)
            {
                _model.Callouts.Clear();
                ApplyCallouts(_model.Callouts);
            }
            if (_sparCall == null) BuildSparCall();
            if (!_sparCall.gameObject.activeSelf) _sparCall.gameObject.SetActive(true);
            float enter = 1f - Mathf.Pow(1f - Mathf.Clamp01(elapsed / .26f), 3f);
            float exit = Mathf.Clamp01((FightSession.RoundOverTime - elapsed) / .19f);
            float scale = Mathf.Clamp01((_js.rect.width - 36f) / CallWidth);
            _sparCall.localScale = Vector3.one * scale;
            float y = UiClock.Animate ? Mathf.Lerp(-CallHeight - 6f, 24f, enter) : 24f;
            _sparCall.anchoredPosition = new Vector2(0f, y * scale);
            _sparGroup.alpha = enter * exit;
        }
    }
}
