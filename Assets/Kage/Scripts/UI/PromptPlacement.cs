using System.Collections.Generic;
using UnityEngine;

namespace Kage
{
    /// <summary>
    /// Places an in-world prompt slip or small key hint in HUD root coordinates so it stays on screen, below the top HUD panels,
    /// above the boss bar (when shown), and never overlaps Kage or any active telegraph (SAN-354).
    /// </summary>
    public static class PromptPlacement
    {
        const float JsScale = 1.5f;
        const float EdgeMargin = 24f;
        const float Gap = 14f;

        /// <summary>Safe HUD root rectangle: inside screen margins, below the top panels/road strip, and above the boss bar when visible.</summary>
        public static Rect SafeRect(RectTransform root, bool bossBarVisible)
        {
            var r = root.rect;
            float topClear = (HudLayoutRects.PanelTop + HudLayoutRects.Medal + HudLayoutRects.FightLineMargin) * JsScale;
            float bottomClear = bossBarVisible
                ? (HudLayoutRects.StageH - HudLayoutRects.BossBarTop + HudLayoutRects.FightLineMargin) * JsScale
                : EdgeMargin;
            float yMin = r.yMin + bottomClear;
            float yMax = Mathf.Max(yMin, r.yMax - topClear);
            return Rect.MinMaxRect(r.xMin + EdgeMargin, yMin, r.xMax - EdgeMargin, yMax);
        }

        /// <summary>Projects a world point into the HUD canvas root's local coordinates (y up).</summary>
        public static Vector2 WorldToRoot(Camera cam, Canvas canvas, RectTransform root, Vector2 world)
        {
            Camera uiCam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            Vector3 sp = cam.WorldToScreenPoint(world);
            if (cam.targetTexture != null && uiCam == null)
                sp = new Vector3(sp.x / cam.targetTexture.width * Screen.width, sp.y / cam.targetTexture.height * Screen.height, sp.z);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, sp, uiCam, out var lp);
            return lp;
        }

        /// <summary>Collects the HUD-root keep-out rectangles for Kage, every active hazard telegraph/strike, every attacking foe, and live enemy projectiles.</summary>
        public static void CollectAvoidRects(FightContext ctx, Fighter kage, Camera cam, Canvas canvas, RectTransform root, List<Rect> outRects)
        {
            outRects.Clear();
            if (cam == null || root == null) return;

            if (kage != null && kage.isActiveAndEnabled)
            {
                Vector2 p = kage.Pos;
                outRects.Add(WorldRect(cam, canvas, root, p.x - 0.55f, p.y, p.x + 0.55f, p.y + 1.95f, 14f));
            }
            if (ctx == null) return;

            var hazards = ctx.Hazards;
            for (int i = 0; i < hazards.Count; i++)
            {
                var h = hazards[i];
                if (h == null || !h.Alive || h.Def == null) continue;
                Vector2 c = h.Centre, half = h.Def.size * 0.5f;
                outRects.Add(WorldRect(cam, canvas, root, c.x - half.x, c.y - half.y, c.x + half.x, c.y + half.y, 18f));
            }

            var fighters = ctx.Fighters;
            for (int i = 0; i < fighters.Count; i++)
            {
                var f = fighters[i];
                if (f == null || f == kage || !f.isActiveAndEnabled || f.state == FState.KO) continue;
                if (kage != null && f.team == kage.team) continue;
                if (!(f.InAttackMove || f.PendingBlow || f.state == FState.Ultimate)) continue;
                Vector2 p = f.Pos;
                float reach = f.facing * 1.6f;
                float x0 = Mathf.Min(p.x - 0.6f, p.x + reach);
                float x1 = Mathf.Max(p.x + 0.6f, p.x + reach);
                outRects.Add(WorldRect(cam, canvas, root, x0, p.y, x1, p.y + 2.25f, 16f));
            }

            var projectiles = ctx.Projectiles;
            for (int i = 0; i < projectiles.Count; i++)
            {
                var pr = projectiles[i];
                if (pr == null || !pr.Alive || pr.Harmless) continue;
                if (kage != null && pr.Owner != null && pr.Owner.team == kage.team) continue;
                Vector2 p = pr.Position;
                float r = Mathf.Max(0.35f, pr.Def != null ? pr.Def.radius : 0.35f);
                outRects.Add(WorldRect(cam, canvas, root, p.x - r, p.y - r, p.x + r, p.y + r, 14f));
            }
        }

        /// <summary>
        /// Chooses a centre inside <paramref name="safe"/> for a box of <paramref name="size"/> near <paramref name="desiredCenter"/>
        /// that overlaps none of <paramref name="avoid"/>. Returns false when no unobstructed spot fits (the caller hides the prompt for that frame).
        /// </summary>
        public static bool TryPlace(Vector2 desiredCenter, Vector2 size, Rect safe, IReadOnlyList<Rect> avoid, out Vector2 placedCenter)
        {
            placedCenter = desiredCenter;
            if (safe.width < size.x || safe.height < size.y) return false;
            float hw = size.x * 0.5f, hh = size.y * 0.5f;

            Vector2 Clamp(Vector2 c) => new Vector2(
                Mathf.Clamp(c.x, safe.xMin + hw, safe.xMax - hw),
                Mathf.Clamp(c.y, safe.yMin + hh, safe.yMax - hh));

            bool Try(Vector2 candidate, out Vector2 chosen)
            {
                chosen = Clamp(candidate);
                var box = new Rect(chosen.x - hw, chosen.y - hh, size.x, size.y);
                for (int i = 0; i < avoid.Count; i++)
                    if (box.Overlaps(avoid[i])) return false;
                return true;
            }

            if (Try(desiredCenter, out placedCenter)) return true;

            // Find the first obstacle intersecting the clamped desired box and test clean offsets around it.
            Vector2 baseC = Clamp(desiredCenter);
            var baseBox = new Rect(baseC.x - hw, baseC.y - hh, size.x, size.y);
            Rect hit = default;
            for (int i = 0; i < avoid.Count; i++)
                if (baseBox.Overlaps(avoid[i])) { hit = avoid[i]; break; }

            // 1. Higher above the obstacle, then beside it (favouring the side closer to the centre of safe), then below, then diagonals.
            bool preferRight = hit.center.x <= safe.center.x;
            float rightX = hit.xMax + Gap + hw;
            float leftX = hit.xMin - Gap - hw;
            float aboveY = hit.yMax + Gap + hh;
            float belowY = hit.yMin - Gap - hh;

            if (Try(new Vector2(baseC.x, aboveY), out placedCenter)) return true;
            if (Try(new Vector2(preferRight ? rightX : leftX, baseC.y), out placedCenter)) return true;
            if (Try(new Vector2(preferRight ? leftX : rightX, baseC.y), out placedCenter)) return true;
            if (Try(new Vector2(baseC.x, belowY), out placedCenter)) return true;
            if (Try(new Vector2(preferRight ? rightX : leftX, aboveY), out placedCenter)) return true;
            if (Try(new Vector2(preferRight ? leftX : rightX, aboveY), out placedCenter)) return true;

            // 2. Fallback slots along the top safe band (clear of top panels and combat centre).
            float topY = safe.yMax - hh;
            if (Try(new Vector2(safe.center.x, topY), out placedCenter)) return true;
            if (Try(new Vector2(safe.xMin + hw, topY), out placedCenter)) return true;
            if (Try(new Vector2(safe.xMax - hw, topY), out placedCenter)) return true;

            return false;
        }

        static Rect WorldRect(Camera cam, Canvas canvas, RectTransform root, float minX, float minY, float maxX, float maxY, float pad)
        {
            Vector2 a = WorldToRoot(cam, canvas, root, new Vector2(minX, minY));
            Vector2 b = WorldToRoot(cam, canvas, root, new Vector2(maxX, maxY));
            return Rect.MinMaxRect(
                Mathf.Min(a.x, b.x) - pad,
                Mathf.Min(a.y, b.y) - pad,
                Mathf.Max(a.x, b.x) + pad,
                Mathf.Max(a.y, b.y) + pad);
        }
    }
}
