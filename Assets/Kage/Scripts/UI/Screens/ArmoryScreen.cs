using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Kage.Rules;

namespace Kage
{
    /// <summary>
    /// Draws the weapon shop, the five hairstyle profiles, the helmets and the armor gallery.
    /// The camera-space backdrop sits behind the live fighters and the selectable cards sit in front.
    /// </summary>
    public sealed class ArmoryScreen : FlowPanel
    {
        const float TileW = 127f, TileGap = 10f, GridX = 40f, GridY = 748f, GridW = 950f, GridH = 112f;

        float scroll, cardScroll, cardMax;
        // what the last build showed: the entrances (tiles rising, the details fading in) play when the tab, the row or the item changes, like the JS render
        ArmoryTab? builtTab;
        WeaponPhase builtPhase;
        string builtSelection;
        bool enterTiles, enterDetail;
        RectTransform tileContent, cardsFront, cardsBack;
        float tileMax, tileWidth;
        int tileIndex;
        string pendingBurstId;
        static readonly Color Violet = Ui.Hex("#A855F7"), Blue = Ui.Hex("#38BDF8"), Lit = Ui.Hex("#EAB308");
        static readonly Color SteelGray = Ui.Hex("#9CA3AF"), FlameOrange = Ui.Hex("#F97316"), LabelLight = Ui.Hex("#F3F4F6");

        public ArmoryScreen(GameFlow flow, RectTransform stage) : base(flow, stage, "Armory") { }

        ArmoryController A { get { return C.Armory; } }

        protected override string DefaultFocus => A?.SelectedId is string id ? "tile:" + id : "phase:" + A?.Phase;

        bool focusTile;

        public override bool Handle(MenuCommand cmd)
        {
            // Q / E and the shoulder buttons turn the tabs; the focus follows to the new tab's selected item
            if (A != null && (cmd == MenuCommand.Prev || cmd == MenuCommand.Next))
            {
                focusTile = true;
                A.StepTab(cmd == MenuCommand.Prev ? -1 : 1);
                focusTile = false;
                return true;
            }
            return base.Handle(cmd);
        }

        protected override string FocusAfterBuild(string key)
        {
            // Restoring the previous tile after a new selection can pan the selected armor offscreen.
            bool armorSelection = builtTab == ArmoryTab.Armor && enterDetail &&
                                  (key == null || key.StartsWith("tile:"));
            return (focusTile || armorSelection) && A != null ? DefaultFocus : key;
        }

        // Asking about an empty-handed departure and dismissing that question leave the rack and its focus alone.
        protected override bool TryUpdate() => C.AtMerchant && (C.LeaveMerchantPending || flow.Confirm.Visible);

        // ---------------- build ----------------

        protected override void Build()
        {
            var a = A;
            if (a == null) return;
            var v = a.View;
            var save = C.Save;
            bool armor = v.Tab == ArmoryTab.Armor;
            bool headwear = v.Kind == GearKind.Hairstyles;
            var world = flow.ArmoryWorld;
            RectTransform back = world != null ? world.BackRoot : null;
            if (back != null)
            {
                for (int i = back.childCount - 1; i >= 0; i--)
                {
                    back.GetChild(i).gameObject.SetActive(false);
                    Object.Destroy(back.GetChild(i).gameObject);
                }
                if (armor) ArmorBackdrop(back);
                else if (headwear) HairBackdrop(back);
                else Backdrop(back);
            }

            enterTiles = Fresh || builtTab != v.Tab || builtPhase != v.Phase;
            enterDetail = enterTiles || builtSelection != v.SelectedId;
            builtTab = v.Tab; builtSelection = v.SelectedId; builtPhase = v.Phase;
            if (!headwear && !v.PhaseClosed)
                Ui.Label(Root, v.Kanji, UiFont.Brush, armor ? 34 : 64, Ui.A(Ui.Bone, 0.85f), armor ? 44 : 64, armor ? 92 : 150, 400, armor ? 60 : 80, TextAnchor.UpperLeft);
            if (!string.IsNullOrEmpty(v.PreviewKey)) Preview(v, back);
            if (armor) ArmorBody(v, save, back);
            else if (headwear) HeadwearGallery(v);
            else if (v.PhaseClosed) ClosedWeapons(v);
            else
            {
                Detail(v);
                Actions(v, Root, 1020, 752, 540);
                Ui.Label(Root, v.Phase == WeaponPhase.First ? "First Phase weapons are for the acts before Act III." : "Second Phase weapons are for Acts III and IV.", UiFont.Body, 18,
                    v.PhaseRestricted ? Ui.Gold : Ui.Bone, 1020, 824, 540, 36, TextAnchor.MiddleCenter);
                Tiles(v);
            }
            Header(v);
            if (world != null && Application.isPlaying)
            {
                Fighters(world, v, save);
                // the row of ten takes a moment to stand up, and a weapon's sheet one to be read
                if (!world.Settled) LoadingBar.Build(Root, armor ? 560f : 300f, armor ? 470f : 610f, armor ? 480f : 360f).Follow(() => world == null || world.Settled ? 1f : world.Progress);
            }
            if (back != null) SetLayer(back, 0);
        }

        static void SetLayer(Transform t, int layer)
        {
            foreach (var c in t.GetComponentsInChildren<Transform>(true)) c.gameObject.layer = layer;
        }

        void Fighters(ArmoryWorld world, ArmoryView v, SaveData save)
        {
            if (v.Tab == ArmoryTab.Weapons)
            {
                if (v.PhaseClosed) world.ShowNone();
                else world.ShowWeapon(ArmoryView.PreviewSave(save, ArmoryTab.Weapons, v.SelectedId));
                return;
            }
            if (v.Kind == GearKind.Hairstyles)
            {
                var preview = v.Equipped ? save : ArmoryView.PreviewSave(save, v.Tab, v.SelectedId);
                world.ShowHairstyle(preview, StudioWinds[windIndex]);
                return;
            }
            var saves = new List<SaveData>();
            var xs = new List<float>();
            var shown = new List<bool>();
            for (int i = 0; i < v.Tiles.Length; i++)
            {
                saves.Add(ArmoryView.PreviewSave(save, ArmoryTab.Armor, v.Tiles[i].Id));
                xs.Add(cardBounds[i].center.x);
                shown.Add(CardInWindow(i));
            }
            string key = "armor|" + KageCharacter.LoadoutKey(save) + "|" + string.Join(",", System.Array.ConvertAll(v.Tiles, tile => tile.Id));
            // the row scrolls by the camera panning with it, so each Kage stays in his card
            world.ShowRow(saves, xs, key, cardScroll, shown, CardW);
        }

        // ---------------- the Weapons tab's preview: weapon shadow silhouette behind the live sprite Kage ----------------

        void Preview(ArmoryView v, RectTransform back)
        {
            var art = Ui.Tex(v.PreviewKey);
            if (art == null) return;
            // Place on the backdrop canvas behind the live sprite Kage when the studio exists, so the weapon's cast shadow sways over the sun behind him.
            var parent = back != null ? back : Root;
            var holder = Ui.Node(parent, "Preview", 0, 96, ArmoryPreviewMotion.Width, ArmoryPreviewMotion.Height);
            holder.gameObject.AddComponent<RectMask2D>();
            var w = JsTables.Weapon(v.SelectedId);
            ArmoryBladeSway.Build(holder, art, w != null ? w.Len : 0, v.SelectedId);
            if (enterDetail) UiFx.In(holder, UiAnims.WFade(.35f));
        }

        // ---------------- the top bar ----------------

        void Header(ArmoryView v)
        {
            // Unified dark obsidian header band across all Armory tabs
            Ui.Box(Root, 0, 0, 1600, 96, Ui.PanelA(0.92f), "HeaderBand");
            Ui.Box(Root, 0, 95, 1600, 1, Ui.A(Ui.GoldDim, 0.45f), "HeaderRule");
            UiParts.Back(Root, Nav, () => C.Back(), 40, 19);
            if (C.AtMerchant)
            {
                var portrait = Ui.Node(Root, "Merchant", 118, 0, 80, 95).gameObject.AddComponent<RawImage>();
                PortraitCards.Bind(portrait, flow.ArmoryWorld.MerchantPortrait());
                portrait.raycastTarget = false;
                Ui.Label(Root, A.CatalogueTitle, UiFont.Title, 32, Ui.Bone, 220, 8, 1080, 44, TextAnchor.MiddleLeft);
                Ui.Label(Root, A.MerchantLine, UiFont.Mincho, 21, Ui.Gold, 220, 51, 1080, 34, TextAnchor.MiddleLeft);
                Coins(Root, C.Save.coins, 1560, 0, 96, 24, Ui.Bone);
                return;
            }
            UiParts.Pills(Root, C.Save, 1560f, 26f);
            if (A.CatalogueTitle != null)
            {
                Ui.Label(Root, A.CatalogueTitle, UiFont.Title, 36, Ui.Bone, 118, 0, 1080, 96, TextAnchor.MiddleLeft);
                return;
            }
            if (v.Tab == ArmoryTab.Weapons)
            {
                Ui.Box(Root, 1020, 108, 540, 52, Ui.PanelA(.9f));
                Tab("First Phase", "phase:First", 1026, 110, 260, v.Phase == WeaponPhase.First, () => A.SelectPhase(WeaponPhase.First));
                Tab("Second Phase", "phase:Second", 1294, 110, 260, v.Phase == WeaponPhase.Second, () => A.SelectPhase(WeaponPhase.Second));
            }
            var title = Ui.Label(Root, "ARMORY", UiFont.Title, 36, Ui.Bone, 118, 0, 300, 96, TextAnchor.MiddleLeft, 0f);
            float titleW = UiParts.Width(title);
            string[] names = { "Weapons", "Hairstyles", "Armor", "Helmets" };
            var widths = new float[names.Length];
            float total = 0f;
            for (int i = 0; i < names.Length; i++)
            {
                var probe = Ui.Label(Root, names[i].ToUpperInvariant(), UiFont.Title, 20, Color.white, 0, 0, 300, 48, TextAnchor.MiddleLeft, 2.4f);
                widths[i] = UiParts.Width(probe, 2.4f) + 2.4f + 44f;
                HomeKit.Kill(probe.gameObject);
                total += widths[i];
            }
            total += (names.Length - 1) * 32f;
            float grpW = 58f + 20f + titleW;
            float pillsW = UiParts.PillsWidth;
            float free = 1520f - grpW - total - pillsW;
            float x = 40f + grpW + free / 2f;
            for (int i = 0; i < names.Length; i++)
            {
                int idx = i;
                Tab(names[i], "tab:" + i, x, 24, widths[i], (int)v.Tab == i, () => A.SelectTab((ArmoryTab)idx));
                x += widths[i] + 32f;
            }
        }

        void Tab(string name, string key, float x, float y, float width, bool on, System.Action select)
        {
            var rt = Ui.Node(Root, "Tab_" + name, x, y, width, 48);
            var tabPlate = Ui.Chamfer(0, 4, width, 40, 6f);
            if (on)
            {
                Ui.Shape(rt, 0, 0, width, 48, tabPlate, Ui.A(Ui.Acc, 0.34f), Ui.A(Ui.Deep, 0.16f), null, false, "TabBg");
                Ui.Stroke(rt, 0, 0, width, 48, tabPlate, 1.2f, Ui.A(Ui.Gold, 0.65f), -1.2f, "TabBorder");
                Ui.Box(rt, 12f, 42f, width - 24f, 2f, Ui.Gold, "TabRule");
            }
            var hoverBar = Ui.Box(rt, 14f, 42f, width - 28f, 2f, Color.clear, "TabHover");
            var t = Ui.Label(rt, name.ToUpperInvariant(), UiFont.Title, 20, on ? Ui.Bone : Ui.Muted, 0, 0, width, 48, TextAnchor.MiddleCenter, 2.4f);
            var tabRing = Ui.Ring(rt, width, 48, tabPlate, 2f, 1.5f);
            var tabTween = UiFocusTween.On(rt, .16f, k =>
            {
                tabRing.color = Ui.A(Ui.Gold, 0.85f * k);
                t.color = on ? Ui.Bone : Color.Lerp(Ui.Muted, Ui.Bone, k);
                if (!on) hoverBar.color = Ui.A(Ui.Gold, 0.65f * k);
            });
            UiParts.Make(rt, Nav, key, select, f => tabTween.Set(f));
            if (on && enterTiles) UiFx.In(rt, UiAnims.WFade(.25f));
        }

        // ---------------- weapons: the detail panel ----------------

        static Color TierColor(string tier)
        {
            switch (tier)
            {
                case "rare": return Blue;
                case "epic": return Violet;
                case "trophy": return Lit;
                case "boss": return Ui.Hot;
                case "legendary": return FlameOrange;
                case "common":
                case "starter": return SteelGray;
                default: return Ui.Gold;
            }
        }

        // a wrapped paragraph with a CSS-like line height; returns its height
        static float Para(Transform p, string text, UiFont font, int size, Color c, float x, float y, float w, float lineH, int maxLines = 0)
        {
            var t = Ui.Label(p, text, font, size, c, x, y, w, lineH, TextAnchor.UpperLeft, 0f, true, 1f);
            float ph = t.preferredHeight;
            int lines = Mathf.Max(1, t.cachedTextGeneratorForLayout.lineCount);
            float natural = ph / lines;
            t.lineSpacing = natural > 0.01f ? lineH / natural : 1f;
            if (maxLines > 0 && lines > maxLines)
            {
                t.verticalOverflow = VerticalWrapMode.Truncate;
                lines = maxLines;
            }
            t.rectTransform.sizeDelta = new Vector2(w, lines * lineH);
            return lines * lineH;
        }

        float Rarity(Transform p, float x, float y, ArmoryView v)
        {
            var c = TierColor(v.TierId);
            if (v.TierId == JsTables.Legendary.Id)
            {
                if (v.Tab == ArmoryTab.Armor)
                {
                    var st = ArmorTierStyle.Legendary;
                    Ui.Diamond(p, x + 6f, y + 11f, 10f, st.Highlight, st.Secondary, 1.4f);
                    Ui.Label(p, v.TierLine.ToUpperInvariant(), UiFont.TitleHeavy, 17, st.Primary, x + 22f, y, 460f, 22f, TextAnchor.MiddleLeft, 4.4f);
                    return 22f;
                }
                var gem = Ui.Diamond(p, x + 6f, y + 11f, 11f, Color.white, Color.white, 0f);
                gem.gameObject.AddComponent<Rainbow>();
                var t = Ui.Label(p, v.TierLine.ToUpperInvariant(), UiFont.Title, 19, Color.white, x + 24f, y, 460f, 22f, TextAnchor.MiddleLeft, 5.2f);
                t.gameObject.AddComponent<Rainbow>();
                return 22f;
            }
            Ui.Diamond(p, x + 4.5f, y + 10f, 9f, c, c, 0f);
            Ui.Label(p, v.TierLine.ToUpperInvariant(), UiFont.Title, 14, c, x + 19f, y, 460f, 20f, TextAnchor.MiddleLeft, 4.0f);
            return 20f;
        }

        float NameRow(Transform p, float x, float y, ArmoryView v, int size, bool kanji)
        {
            var n = Ui.Label(p, v.Name, UiFont.Mincho, size, Ui.Bone, x, y, 460f, size, TextAnchor.MiddleLeft);
            float w = UiParts.Width(n);
            string k = v.Tab == ArmoryTab.Weapons && kanji ? ArmoryText.NameKanji(v.SelectedId) : null;
            if (k != null) Ui.Label(p, k, UiFont.Mincho, 22, Ui.Gold, x + w + 16f, y + size * 0.62f - 14f, 200f, 28f, TextAnchor.MiddleLeft);
            return size;
        }

        float Level(Transform p, float x, float y, float w, ArmoryView v)
        {
            Ui.Label(p, "LEVEL", UiFont.Title, 14, Ui.Muted, x, y, 120f, 22f, TextAnchor.MiddleLeft, 4.2f);
            if (v.Equipped) Ui.Label(p, "◆ EQUIPPED", UiFont.Title, 14, Ui.Gold, x + 94f, y, 200f, 22f, TextAnchor.MiddleLeft, 2.4f);
            Ui.Label(p, v.LevelText, UiFont.Title, 18, Ui.Bone, x, y, w, 22f, TextAnchor.MiddleRight);
            float sy = y + 22f + 10f;
            int n = Mathf.Max(1, v.MaxLevel);
            float sw = (w - 6f * (n - 1)) / n;
            for (int i = 0; i < n; i++)
            {
                float sx = x + i * (sw + 6f);
                if (i < v.Level) Ui.Box(p, sx, sy, sw, 5f, Ui.Gold, "Seg");
                else if (i == v.Level && v.Owned) Ui.Frame(p, sx, sy, sw, 5f, 1f, Ui.Gold);
                else Ui.Box(p, sx, sy, sw, 5f, Ui.Hair, "Seg");
            }
            return 22f + 10f + 5f;
        }

        float Stats(Transform p, float x, float y, float w, ArmoryView v)
        {
            float cy = y;
            for (int i = 0; i < v.Stats.Length; i++)
            {
                var s = v.Stats[i];
                Ui.Label(p, s.Label.ToUpperInvariant(), UiFont.Title, 15, Ui.Bone, x, cy, 300f, 22f, TextAnchor.MiddleLeft, 3f);
                var val = Ui.Label(p, s.Value, UiFont.Title, 18, Ui.Bone, x, cy, w, 22f, TextAnchor.MiddleRight);
                if (!string.IsNullOrEmpty(s.Preview))
                {
                    float vw = UiParts.Width(val);
                    Ui.Label(p, s.Preview, UiFont.Title, 14, Ui.Gold, x, cy, w - vw - 8f, 22f, TextAnchor.MiddleRight);
                }
                float by = cy + 22f + 8f;
                Ui.Box(p, x, by, w, 4f, Ui.A(Ui.Bone, 0.12f), "Track");
                float fill = (float)s.Pct / 100f * w;
                if (fill > 0.5f) Ui.Grad(p, x, by, fill, 4f, Ui.Deep, Ui.Hot, true);
                if (s.PreviewPct > 0) Ui.Box(p, x + fill, by, (float)s.PreviewPct / 100f * w, 4f, Ui.Gold, "Preview");
                cy += 34f + 14f;
            }
            return v.Stats.Length * 34f + (v.Stats.Length - 1) * 14f;
        }

        // the gold perks box and the red locked box
        float Box(Transform p, float x, float y, float w, ArmoryBox b, float pad, bool compact = false)
        {
            float icon = compact ? 36f : 40f, titleH = compact ? 18f : 22f, lineH = compact ? 19f : 21f, gap = compact ? 2f : 4f;
            var edge = b.Warn ? Ui.A(Ui.Acc, 0.45f) : Ui.A(Ui.Gold, 0.3f);
            float textW = w - 2f * pad - icon - 14f;
            float tx = x + pad + icon + 14f;
            // measure first, then draw behind
            var head = Ui.Label(p, b.Title, UiFont.Title, 15, b.Warn ? Ui.Hot : Ui.Gold, tx, y + pad, textW, titleH, TextAnchor.MiddleLeft, 1.2f);
            float bodyH = Para(p, b.Text, UiFont.Body, 14, Ui.Muted, tx, y + pad + titleH + gap, textW, lineH);
            float inner = Mathf.Max(icon, titleH + gap + bodyH);
            float h = pad * 2f + inner;
            var bg = Ui.Grad(p, x, y, w, h, b.Warn ? Ui.A(Ui.Acc, 0.14f) : Ui.A(Ui.Gold, 0.1f), Color.clear, true);
            bg.transform.SetAsFirstSibling();
            Ui.Frame(p, x, y, w, h, 1f, edge);
            var ic = Ui.Node(p, "Icon", x + pad, y + pad, icon, icon);
            Ui.Box(ic, 0, 0, icon, icon, b.Warn ? Ui.Acc : Ui.Gold);
            string glyph = b.Warn ? "鎖" : "護";
            Ui.Label(ic, glyph, UiFont.Mincho, compact ? 20 : 22, b.Warn ? Ui.Bone : Ui.InkOnGold, 0, 0, icon, icon, TextAnchor.MiddleCenter);
            return h;
        }

        float StatsCompact(Transform p, float x, float y, float w, ArmoryView v)
        {
            float cy = y;
            for (int i = 0; i < v.Stats.Length; i++)
            {
                var s = v.Stats[i];
                Ui.Label(p, s.Label.ToUpperInvariant(), UiFont.Title, 15, Ui.Bone, x, cy, 260f, 19f, TextAnchor.MiddleLeft, 2.4f);
                var val = Ui.Label(p, s.Value, UiFont.Title, 16, Ui.Bone, x, cy, w, 19f, TextAnchor.MiddleRight);
                if (!string.IsNullOrEmpty(s.Preview))
                {
                    float vw = UiParts.Width(val);
                    Ui.Label(p, s.Preview, UiFont.Title, 15, Ui.Gold, x, cy, w - vw - 8f, 19f, TextAnchor.MiddleRight);
                }
                float by = cy + 19f + 6f;
                Ui.Box(p, x, by, w, 4f, Ui.A(Ui.Bone, 0.12f), "Track");
                float fill = (float)s.Pct / 100f * w;
                if (fill > 0.5f) Ui.Grad(p, x, by, fill, 4f, Ui.Deep, Ui.Hot, true);
                if (s.PreviewPct > 0) Ui.Box(p, x + fill, by, (float)s.PreviewPct / 100f * w, 4f, Ui.Gold, "Preview");
                cy += 29f + 10f;
            }
            return v.Stats.Length * 29f + (v.Stats.Length - 1) * 10f;
        }

        void Detail(ArmoryView v)
        {
            const float PanelX = 1020f, PanelW = 540f;
            float PanelY = A.CatalogueTitle == null ? 172f : 108f, Max = 742f - PanelY;
            var det = Ui.Node(Root, "Detail", PanelX, PanelY, PanelW, Max);
            if (enterDetail) UiFx.In(det, UiAnims.WFade(.3f));
            var bg = Ui.Box(det, 0, 0, PanelW, Max, Ui.PanelA(0.90f));
            Ui.Grad(det, 0, 0, PanelW, 110f, Ui.A(TierColor(v.TierId), 0.08f), Color.clear, false);
            var clip = Ui.Node(det, "Clip", 0, 0, PanelW, Max);
            clip.gameObject.AddComponent<RectMask2D>();
            bool multiBox = v.Boxes.Length > 1;
            float x = 32f, w = PanelW - 64f, y = 22f;
            y += Rarity(clip, x, y, v) + 8f;
            NameRow(clip, x, y, v, multiBox ? 44 : 50, true); y += (multiBox ? 44f : 50f) + 10f;
            if (!string.IsNullOrEmpty(v.Lore)) y += Para(clip, v.Lore, UiFont.Mincho, multiBox ? 14 : 15, Ui.Muted, x, y, w, multiBox ? 20f : 23f, multiBox ? 2 : 3) + 10f;
            if (!string.IsNullOrEmpty(v.Desc)) y += Para(clip, v.Desc, UiFont.Body, multiBox ? 15 : 16, Ui.Bone, x, y, w, multiBox ? 21f : 23f, multiBox ? 3 : 4) + 12f;
            y += Level(clip, x, y, w, v) + 12f;
            y += multiBox ? StatsCompact(clip, x, y, w, v) : Stats(clip, x, y, w, v);
            for (int i = 0; i < v.Boxes.Length; i++)
            {
                y += multiBox ? 10f : 14f;
                y += Box(clip, x, y, w, v.Boxes[i], multiBox ? 11f : 14f, multiBox);
            }
            y += 22f;
            float h = Mathf.Min(Max, y);
            det.sizeDelta = new Vector2(PanelW, h);
            bg.rectTransform.sizeDelta = new Vector2(PanelW, h);
            clip.sizeDelta = new Vector2(PanelW, h);
            Ui.Box(det, 0, 0, PanelW, 2f, TierColor(v.TierId));
            Ui.Frame(det, 0, 0, PanelW, h, 1.5f, Ui.A(Ui.GoldDim, 0.85f));
        }

        // ---------------- buttons ----------------

        void Actions(ArmoryView v, Transform p, float x, float y, float w)
        {
            float bw = (w - 14f) / 2f;
            Button(p, "primary", x, y, bw, v.Primary, v.Primary.Action == ArmoryAction.None ? ButtonStyle.Plain : ButtonStyle.Buy, () =>
            {
                // Acquisitions and upgrades also raise the positive toast.
                bool buy = v.Primary.Action == ArmoryAction.Buy;
                bool ok = buy ? A.Buy() : v.Primary.Action == ArmoryAction.Upgrade && A.Upgrade();
                KageAudio.PlayUi(!ok ? "ui_toast_alert" : buy ? "ui_armory_buy" : "ui_armory_upgrade");
            });
            Button(p, "equip", x + bw + 14f, y, bw, v.Equip, v.Equipped && !v.Equip.Enabled && !v.PhaseRestricted ? ButtonStyle.Gold : ButtonStyle.Equip, () =>
            {
                KageAudio.PlayUi(!A.Equip() ? "ui_toast_alert" : v.Kind == GearKind.Weapons ? "ui_armory_equip_weapon" : "ui_armory_equip_armor");
            });
        }

        enum ButtonStyle { Plain, Buy, Gold, Equip }

        void Button(Transform p, string key, float x, float y, float w, ArmoryButton b, ButtonStyle style, System.Action onSubmit)
        {
            const float H = 62f;
            var rt = Ui.Node(p, "Btn_" + key, x, y, w, H);
            bool buy = style == ButtonStyle.Buy;
            bool on = b.Enabled;
            Color text, edge;
            float edgeW = 1f;
            if (buy)
            {
                var g0 = on ? Ui.Deep : Ui.Mix(Ui.Deep, Ui.Charcoal, 0.45f);
                var g1 = on ? Ui.Mix(Ui.Acc, Ui.Deep, .5f) : Ui.Mix(Ui.Acc, Ui.Charcoal, 0.45f);
                Ui.Grad(rt, 0, 0, w, H, g0, g1, true);
                text = on ? Ui.Bone : Ui.A(Ui.Bone, 0.55f);
                edge = on ? Ui.Hot : Ui.Mix(Ui.Hot, Ui.Charcoal, 0.4f);
                edgeW = 1.5f;
            }
            else if (style == ButtonStyle.Gold || style == ButtonStyle.Equip)
            {
                Ui.Box(rt, 0, 0, w, H, style == ButtonStyle.Gold ? Ui.A(Ui.Gold, 0.12f) : Ui.A(Ui.Gold, on ? 0.04f : 0f));
                text = on || style == ButtonStyle.Gold ? Ui.PaleGold : Ui.Gold;
                edge = on || style == ButtonStyle.Gold ? Ui.Gold : Ui.A(Ui.Gold, 0.45f);
                edgeW = 1.5f;
            }
            else
            {
                Ui.Box(rt, 0, 0, w, H, Ui.PanelA(0.8f));
                text = Ui.Muted;
                edge = Ui.Hair;
            }
            var hl = Ui.Box(rt, 0, 0, w, H, Color.clear, "Light");
            Ui.Frame(rt, 0, 0, w, H, edgeW, edge);
            var focusRing = Ui.Frame2(rt, w, H);

            string label = b.Label.ToUpperInvariant();
            float tracking = buy ? 3f : style == ButtonStyle.Equip ? 4.4f : 5.4f;
            var lb = Ui.Label(rt, label, UiFont.Title, 18, text, 0, 0, w, H, TextAnchor.MiddleLeft, tracking);
            float lw = UiParts.Width(lb, tracking);
            // the price: a coin or a jade and its number
            var price = new List<KeyValuePair<bool, int>>();
            if (buy && b.Coins > 0) price.Add(new KeyValuePair<bool, int>(true, b.Coins));
            if (buy && b.Gems > 0) price.Add(new KeyValuePair<bool, int>(false, b.Gems));
            if (b.Action == ArmoryAction.Upgrade && b.Coins > 0 && price.Count == 0) price.Add(new KeyValuePair<bool, int>(true, b.Coins));
            float group = lw + (style == ButtonStyle.Gold ? 18f : 0f);
            var numLabels = new List<Text>();
            foreach (var pr in price)
            {
                var n = Ui.Label(rt, UiParts.Num(pr.Value), UiFont.Title, 18, text, 0, 0, 160f, H, TextAnchor.MiddleLeft, 1f);
                numLabels.Add(n);
                group += 10f + 18f + 6f + UiParts.Width(n, 1f);
            }
            float cx = (w - group) / 2f;
            if (style == ButtonStyle.Gold)
            {
                Ui.Diamond(rt, cx + 4f, H / 2f, 8f, Ui.Gold, Ui.Gold, 0f);
                cx += 18f;
            }
            lb.rectTransform.anchoredPosition = new Vector2(cx, 0);
            cx += lw;
            for (int i = 0; i < price.Count; i++)
            {
                cx += 10f;
                // the coin and the jade are drawn in the button's text colour (JS currentColor)
                if (price[i].Key)
                {
                    Ui.Disc(rt, cx + 9f, H / 2f, 8f, text);
                    Ui.Disc(rt, cx + 9f, H / 2f, 4.6f, Ui.Mix(Ui.Deep, Ui.Acc, 0.5f));
                    Ui.Disc(rt, cx + 9f, H / 2f, 2.4f, text);
                }
                else Ui.Diamond(rt, cx + 9f, H / 2f, 10f, text, text, 0f);
                cx += 18f + 6f;
                numLabels[i].rectTransform.anchoredPosition = new Vector2(cx, 0);
                cx += UiParts.Width(numLabels[i], 1f);
            }
            var item = UiParts.Make(rt, Nav, key, onSubmit, f =>
            {
                rt.anchoredPosition = new Vector2(x, -(y - (f ? 2f : 0f)));
                hl.color = f ? Ui.A(Ui.Gold, 0.08f) : Color.clear;
                focusRing.color = f ? Ui.Gold : Color.clear;
            }, b.Enabled);
            item.handlesSubmitSound = true;
            item.press = 0.97f;
        }

        // ---------------- weapons: the row of tiles ----------------

        void ClosedWeapons(ArmoryView v)
        {
            const float step = TileW + TileGap;
            float x = (1600 - v.Tiles.Length * step + TileGap) / 2;
            var panel = Ui.Node(Root, "ClosedWeapons", x - 24, 350, 1648 - 2 * x, 206);
            Ui.Box(panel, 0, 0, panel.sizeDelta.x, 206, Ui.PanelA(.94f));
            Ui.Frame(panel, 0, 0, panel.sizeDelta.x, 206, 1, Ui.GoldDim);
            Ui.Label(panel, "A merchant beyond Akari’s court sells these weapons.", UiFont.Mincho, 26,
                Ui.Bone, 0, 0, panel.sizeDelta.x, 72, TextAnchor.MiddleCenter);
            for (int i = 0; i < v.Tiles.Length; i++)
            {
                var tile = Ui.Node(panel, "Locked", 24 + i * step, 72, TileW, 110);
                Ui.Box(tile, 0, 0, TileW, 110, Ui.Panel);
                Ui.Frame(tile, 0, 0, TileW, 110, 1, Ui.GoldDim);
                GearArt.Silhouette(tile, v.Tiles[i].Id, 13.5f, 26, 100, 58);
                PadLock(tile, TileW - 22, 8, Ui.Muted);
            }
        }

        void Tiles(ArmoryView v)
        {
            tileIndex = 0;
            int n = v.Tiles.Length;
            // At the stall the whole rack fits, including the three most expensive weapons.
            tileWidth = TileW;
            if (C.AtMerchant && n > 0)
            {
                tileWidth = (GridW + TileGap) / n - TileGap;
                int best = System.Array.FindIndex(v.Tiles, t => t.TierId == JsTables.Legendary.Id);
                if (best >= 0)
                {
                    float x = best * (tileWidth + TileGap);
                    HomeKit.Section(Root, GridX + x, GridY - 30, GridW - x, "My finest");
                }
            }
            var viewport = Ui.Node(Root, "Tiles", GridX, GridY - 6f, GridW, GridH + 6f);
            viewport.gameObject.AddComponent<RectMask2D>();
            float contentW = n * (tileWidth + TileGap) - TileGap;
            tileContent = Ui.Node(viewport, "Content", 0, 0, contentW, GridH + 6f);
            tileMax = Mathf.Max(0f, contentW - GridW);
            scroll = Mathf.Clamp(scroll, 0f, tileMax);
            for (int i = 0; i < n; i++)
                if (v.Tiles[i].Selected) KeepVisible(i * (tileWidth + TileGap));
            tileContent.anchoredPosition = new Vector2(-scroll, 0);
            for (int i = 0; i < n; i++) Tile(v, v.Tiles[i], i * (tileWidth + TileGap));
            if (tileMax > 2f)
            {
                if (scroll > 2f) ScrollIndicator(Root, GridX - 24f, GridY + 40f, false);
                if (scroll < tileMax - 2f) ScrollIndicator(Root, GridX + GridW + 4f, GridY + 40f, true);
            }
        }

        static void ScrollIndicator(Transform p, float x, float y, bool right)
        {
            var rt = Ui.Node(p, right ? "ScrollHintR" : "ScrollHintL", x, y, 20f, 32f);
            float s = right ? -1f : 1f;
            var chev = Ui.Line(rt, new[] { new Vector2(10f + 4.5f * s, 8f), new Vector2(10f - 4.5f * s, 16f), new Vector2(10f + 4.5f * s, 24f) }, 2f, Ui.A(Ui.Gold, 0.85f));
            chev.rectTransform.sizeDelta = new Vector2(20f, 32f);
        }

        void Tile(ArmoryView v, ArmoryTile t, float x)
        {
            const float Y = 6f, H = 110f;
            var rt = Ui.Node(tileContent, "Tile_" + t.Id, x, Y, tileWidth, H);
            rt.gameObject.AddComponent<RectMask2D>();
            if (enterTiles) UiFx.In(rt, UiAnims.WRise(.45f, tileIndex * 0.025f));
            tileIndex++;
            Ui.Box(rt, 0, 0, tileWidth, H, Ui.PanelA(0.92f));
            if (t.Selected)
            {
                Ui.Grad(rt, 0, 0, tileWidth, H, Ui.A(Ui.Acc, 0.24f), Ui.PanelA(0.94f), false);
                Ui.Box(rt, 0, 0, tileWidth, 2.5f, Ui.Gold);
                Ui.Frame(rt, 0, 0, tileWidth, H, 1.5f, Ui.Gold);
            }
            else Ui.Frame(rt, 0, 0, tileWidth, H, 1f, Ui.A(Ui.GoldDim, 0.8f));
            // hover and focus only highlight: a faint gold wash and the lift; the selection changes when the tile is pressed
            var wash = Ui.Box(rt, 0, 0, tileWidth, H, Color.clear, "Focus");

            bool drawn = t.Art.Source != ArtSource.WeaponRender;
            var tint = t.Owned ? Color.white : drawn ? new Color(0.8f, 0.8f, 0.8f, 0.7f) : new Color(0.5f, 0.5f, 0.5f, 0.45f);
            string picture = t.Art.WeaponPicture(t.Id);
            if (picture != null)
            {
                bool render = t.Art.Source == ArtSource.WeaponRender;
                float aw = Mathf.Min(render ? 96f : 100f, tileWidth - 8f), ah = 58f;
                var pic = Ui.Pic(rt, picture, (tileWidth - aw) / 2f, 10f, aw, ah, tint);
                FitPic(pic, aw, ah);
            }
            else
            {
                GearArt.Silhouette(rt, t.Id, (tileWidth - 86f) / 2f, t.Owned ? 14 : 6, 86, 50);
                if (!t.Owned) Ui.Label(rt, t.Name.ToUpperInvariant(), UiFont.Title, 13, t.Selected ? Ui.PaleGold : Ui.Bone,
                    0, 57, tileWidth, 20, TextAnchor.MiddleCenter, .6f);
            }
            if (t.Equipped) Ui.Diamond(rt, 14f, 14f, 8f, Ui.Gold, Ui.Gold, 0f);
            if (!t.Owned) PadLock(rt, tileWidth - 8f - 14f, 8f, Ui.Muted);

            // the name, the price or the lock label
            if (t.Owned)
            {
                Ui.Label(rt, Ellipsis(t.Name.ToUpperInvariant(), 14, 0.84f, tileWidth - 7f), UiFont.Title, 14, t.Selected ? Ui.PaleGold : Ui.Bone, 0, H - 10f - 20f, tileWidth, 20f, TextAnchor.MiddleCenter, 0.84f);
            }
            else if (t.LockLabel != null)
            {
                var lockText = Ui.Label(rt, t.LockLabel.ToUpperInvariant(), UiFont.Title, 13, Ui.Coral, 0, H - 10f - 18f, tileWidth, 18f, TextAnchor.MiddleCenter, 1.6f);
                if (t.LockLabel == JsTables.Legendary.Label) lockText.gameObject.AddComponent<Rainbow>();
            }
            else
            {
                bool gem = t.Gems > 0;
                string num = gem ? t.Gems.ToString() : UiParts.Num(t.Coins);
                var nl = Ui.Label(rt, num, UiFont.Title, 15, Ui.Bone, 0, H - 10f - 18f, 120f, 18f, TextAnchor.MiddleLeft);
                float w = 14f + 6f + UiParts.Width(nl);
                float sx = (tileWidth - w) / 2f;
                if (gem) Ui.Diamond(rt, sx + 7f, H - 10f - 9f, 9f, Ui.Ruby, Ui.Ruby, 0f);
                else
                {
                    Ui.Disc(rt, sx + 7f, H - 10f - 9f, 6.5f, Ui.Gold);
                    Ui.Disc(rt, sx + 7f, H - 10f - 9f, 3.8f, Ui.Mix(Ui.Gold, Ui.Panel, 0.45f));
                    Ui.Disc(rt, sx + 7f, H - 10f - 9f, 2f, Ui.Gold);
                }
                nl.rectTransform.anchoredPosition = new Vector2(sx + 20f, -(H - 10f - 18f));
            }

            string id = t.Id;
            float tx = x;
            var lift = UiFocusTween.On(rt, .16f, k =>
            {
                UiOffsets.Of(rt).SetFocus(new Vector2(0f, 3f * k));
                wash.color = Ui.A(Ui.Gold, 0.07f * k);
            });
            var item = UiParts.Make(rt, Nav, "tile:" + id, null, f =>
            {
                lift.Set(f);
                if (f) KeepVisible(tx);
            });
            ArmoryTilePick.Bind(item, id, A.Select);
        }

        void KeepVisible(float tileX)
        {
            if (tileContent == null) return;
            float lo = tileX - 24f, hi = tileX + tileWidth + 24f;
            if (lo < scroll) scroll = Mathf.Clamp(lo, 0f, tileMax);
            else if (hi > scroll + GridW) scroll = Mathf.Clamp(hi - GridW, 0f, tileMax);
            tileContent.anchoredPosition = new Vector2(-scroll, 0);
        }

        static void FitPic(RawImage pic, float w, float h)
        {
            var t = pic.texture;
            if (t == null) return;
            float k = Mathf.Min(w / t.width, h / t.height);
            float iw = t.width * k, ih = t.height * k;
            pic.rectTransform.anchoredPosition += new Vector2((w - iw) / 2f, -(h - ih) / 2f);
            pic.rectTransform.sizeDelta = new Vector2(iw, ih);
        }

        // the text cut with an ellipsis to fit a width (CSS text-overflow)
        static string Ellipsis(string s, int size, float tracking, float maxW)
        {
            var probe = Ui.Label(null, s, UiFont.Title, size, Color.white, 0, 0, 600f, 24f, TextAnchor.MiddleLeft, tracking);
            string r = s;
            try
            {
                int guard = 40;
                while (r.Length > 1 && UiParts.Width(probe, tracking) > maxW && guard-- > 0)
                {
                    r = r.Substring(0, r.Length - 1);
                    probe.text = r.TrimEnd() + "…";
                }
                return r == s ? s : r.TrimEnd() + "…";
            }
            finally { Object.DestroyImmediate(probe.gameObject); }
        }

        static void PadLock(Transform p, float x, float y, Color c)
        {
            var rt = Ui.Node(p, "Lock", x, y, 14f, 14f);
            Ui.Box(rt, 2.5f, 6.5f, 9f, 7f, c);
            Ui.Line(rt, new[] { new Vector2(4.5f, 6.5f), new Vector2(4.5f, 4f), new Vector2(5.5f, 2.5f), new Vector2(8.5f, 2.5f), new Vector2(9.5f, 4f), new Vector2(9.5f, 6.5f) }, 1.4f, c);
        }

        static readonly Wind[] StudioWinds =
        {
            Wind.Calm,
            Wind.Blowing(new Vector2(-1.5f, .25f), gust: 1.25f, seed: 47, gustRate: .48f),
            Wind.Blowing(new Vector2(-3.4f, .95f), gust: 3.5f, seed: 47, gustRate: 1.1f),
        };
        static readonly string[] WindLabels = { "Calm", "Breeze", "Gust" };
        int windIndex = 1;

        static void HairBackdrop(Transform p)
        {
            // Indigo sky and a lantern moon behind the actual head rig.
            Ui.Box(p, 0, 96, 1600, 804, Ui.Hex("#14191B"));
            Ui.Grad(p, 0, 96, 884, 804, Ui.Hex("#293C40"), Ui.Hex("#101719"), false);
            Ui.Glow(p, 440, 379, 446, Ui.Hex("#485750"), 1.4f);
            Ui.Disc(p, 438, 380, 216, Ui.Hex("#B7AD8E"));
            Ui.Line(p, Ui.Circle(438, 380, 231, 96).Close(), 1f, Ui.A(Ui.Hex("#CDC6A7"), .37f));
            // Low banks of mist break the disc and lead into the distant ridges.
            Ui.Shape(p, 0, 96, 884, 804, Poly(0,281, 178,273, 294,280, 544,275, 627,280,
                455,286, 352,285, 204,291, 0,295), Ui.Hex("#87938A"), null, null, false);
            Ui.Shape(p, 0, 96, 884, 804, Poly(0,407, 96,372, 172,383, 282,324, 322,332, 391,315,
                468,355, 552,348, 648,393, 757,370, 884,404, 884,804, 0,804), Ui.Hex("#556863"), null, null, false);
            Ui.Shape(p, 0, 96, 884, 804, Poly(0,476, 90,442, 145,447, 227,405, 320,433,
                445,411, 518,439, 602,424, 704,466, 810,430, 884,454, 884,804, 0,804), Ui.Hex("#384C4C"), null, null, false);
            Ui.Shape(p, 0, 96, 884, 804, Poly(0,490, 65,476, 182,516, 249,507, 349,553, 430,545,
                535,591, 673,562, 745,583, 884,534, 884,804, 0,804), Ui.Hex("#203235"), null, null, false);
        }

        void HeadwearGallery(ArmoryView v)
        {
            // Foreground caption overlaps the lower coat while leaving the head and trailing locks clear.
            Ui.Grad(Root, 0, 550, 884, 223, Color.clear, Ui.Hex("#101614"), false);
            Ui.Box(Root, 0, 773, 884, 127, Ui.Hex("#101614"));
            bool helmet = v.Tab == ArmoryTab.Helmets;
            float captionY = helmet ? 646 : 716;
            Ui.Box(Root, 54, captionY, 38, 3, Ui.Hot);
            string caption = v.Equipped ? "EQUIPPED" : v.Owned ? "OWNED" : "TRYING ON";
            if (v.TierId != null) caption += $"   /   {v.TierId.ToUpperInvariant()}   /   {v.TierLine.ToUpperInvariant()}";
            Ui.Label(Root, caption, UiFont.Title, 14, v.TierId == null ? Ui.Gold : TierColor(v.TierId), 54, captionY + 18, 790, 24, TextAnchor.MiddleLeft, 2.4f);
            Ui.Label(Root, v.Name, UiFont.Mincho, 58, Ui.Bone, 52, captionY + 48, 804, 77, TextAnchor.MiddleLeft);
            if (helmet)
            {
                var benefits = Hairstyles.Benefits(v.SelectedId);
                Ui.Label(Root, benefits.StatLine(), UiFont.Cond, 25, Ui.Bone, 54, 769, 790, 38, TextAnchor.MiddleLeft);
                if (benefits.RegenPerSecond > 0f)
                {
                    string regen = $"Recover {benefits.RegenPerSecond:0.#}% of your max HP each second in combat.";
                    string decay = $"On a crit or parry, the enemy loses {benefits.DecayPerSecond:0.#}% of max HP/s for {HelmetBenefits.DecaySeconds}s. Repeat to refresh.";
                    Ui.Label(Root, regen, UiFont.Cond, 22, Ui.Gold, 54, 809, 790, 34, TextAnchor.MiddleLeft);
                    Ui.Label(Root, decay, UiFont.Cond, 22, Ui.Gold, 54, 845, 790, 34, TextAnchor.MiddleLeft);
                }
            }

            // a helmet he does not own is on his head to try; the button takes its price and keeps it there
            if (v.Primary != null)
                Button(Root, "primary", 588, captionY + 52, 264, v.Primary, ButtonStyle.Buy, () => KageAudio.PlayUi(A.Buy() ? "ui_armory_buy" : "ui_toast_alert"));

            var panel = Ui.Node(Root, "StyleSelection", 884, 96, 716, 804);
            Ui.Box(panel, 0, 0, 716, 804, Ui.Hex("#171819"));
            Ui.Box(panel, 0, 0, 2, 804, Ui.Hex("#73654F"));
            if (v.Tab == ArmoryTab.Helmets)
            {
                HelmetGallery(panel, v);
                return;
            }
            Ui.Label(panel, "Hairstyles", UiFont.Mincho, 40, Ui.Bone, 44, 20, 600, 60, TextAnchor.MiddleLeft);
            for (int i = 0; i < v.Tiles.Length; i++)
                StyleCard(panel, v.Tiles[i], 44 + i % 2 * 318, 97 + i / 2 * 172, 303, 152);

            Ui.Box(panel, 44, 650, 624, 1, Ui.Hex("#49423C"));
            Ui.Label(panel, "Preview wind", UiFont.Mincho, 23, Ui.Bone, 44, 659, 300, 38, TextAnchor.MiddleLeft);
            for (int i = 0; i < StudioWinds.Length; i++)
            {
                int choice = i;
                var button = Ui.Node(panel, "Wind_" + WindLabels[i], 44 + i * 210, 710, 201, 48);
                bool active = windIndex == i;
                Ui.Box(button, 0, 0, 201, 48, active ? Ui.Hex("#574737") : Ui.Hex("#222426"));
                Ui.Frame(button, 0, 0, 201, 48, 1, active ? Ui.Gold : Ui.Hex("#4B4943"));
                Ui.Label(button, WindLabels[i], UiFont.Cond, 20, active ? Ui.Bone : Ui.Muted, 0, 0, 201, 48, TextAnchor.MiddleCenter);
                var focus = Ui.Box(button, 0, 45, 201, 3, Color.clear);
                UiParts.Make(button, Nav, "wind:" + i, () =>
                {
                    if (choice == windIndex) return;
                    windIndex = choice;
                    Rebuild("wind:" + choice);
                }, on => focus.color = on ? Ui.Bone : Color.clear);
            }
        }

        void HelmetGallery(Transform panel, ArmoryView view)
        {
            Ui.Label(panel, "Helmets", UiFont.Mincho, 40, Ui.Bone, 40, 6, 600, 57, TextAnchor.MiddleLeft);
            string tier = null;
            float top = 62f;
            int column = 0;
            foreach (var tile in view.Tiles)
            {
                if (tile.TierId != tier)
                {
                    if (tier != null) top += 146f;
                    tier = tile.TierId;
                    column = 0;
                    var ink = TierColor(tier);
                    Ui.Label(panel, tier.ToUpperInvariant(), UiFont.Title, 15, ink, 40, top, 150, 23, TextAnchor.MiddleLeft, 1.8f);
                    Ui.Box(panel, 171, top + 12, 420, 1, Ui.A(ink, .35f));
                    Coins(panel, tile.Coins, 674, top + 1, 22, 15, Ui.Gold);        // what every helmet of the tier costs
                }
                StyleCard(panel, tile, 40 + column * 161, top + 26, 151, 108);
                column++;
            }
        }

        /// <summary>A coin and an amount ending at <paramref name="right"/>. Returns how wide it is; only measured when <paramref name="draw"/> is false.</summary>
        static float Coins(Transform p, int amount, float right, float y, float h, int size, Color ink, bool draw = true)
        {
            var label = Ui.Label(p, UiParts.Num(amount), UiFont.Title, size, ink, 0, y, 120, h, TextAnchor.MiddleLeft);
            float text = UiParts.Width(label), r = size * .46f, wide = text + r * 2f + 6f;
            if (!draw) { Object.DestroyImmediate(label.gameObject); return wide; }
            label.rectTransform.anchoredPosition = new Vector2(right - text, -y);
            float cx = right - text - 6f - r, cy = y + h / 2f;
            Ui.Disc(p, cx, cy, r, Ui.Gold);
            Ui.Disc(p, cx, cy, r * .6f, Ui.Mix(Ui.Gold, Ui.Panel, .45f));
            Ui.Disc(p, cx, cy, r * .32f, Ui.Gold);
            return wide;
        }

        void StyleCard(Transform panel, ArmoryTile style, float x, float y, float w, float h)
        {
            var card = Ui.Node(panel, "Style_" + style.Id, x, y, w, h);
            Color edge = style.Equipped ? Ui.Hex("#AF7D51") : Ui.Hex("#47433D");
            Ui.Grad(card, 0, 0, w, h, style.Equipped ? Ui.Hex("#4C3830") : Ui.Hex("#302F2C"),
                style.Equipped ? Ui.Hex("#2E2322") : Ui.Hex("#242526"), true);
            Ui.Frame(card, 0, 0, w, h, 1, edge);
            bool helmet = style.TierId != null;
            float artH = helmet ? 64 : 111;
            float artW = artH * (helmet ? 480f / 464f : 1.25f);
            Ui.Pic(card, style.Art.Key, (w - artW) / 2, 3, artW, artH);
            Ui.Label(card, style.Name, UiFont.Mincho, helmet ? 17 : 21, Ui.Bone, 4, artH + 1, w - 8, helmet ? 21 : h - artH - 2, TextAnchor.MiddleCenter);
            if (helmet)
            {
                if (style.Owned) Ui.Label(card, style.Equipped ? "Worn" : "Owned", UiFont.Cond, 14, Ui.Muted, 4, h - 20, w - 8, 17, TextAnchor.MiddleCenter);
                else
                {
                    float wide = Coins(card, style.Coins, 0, h - 20, 17, 13, Ui.Gold, false);
                    Coins(card, style.Coins, (w + wide) / 2f, h - 20, 17, 13, Ui.Gold);
                }
            }
            if (style.Equipped)
            {
                Ui.Box(card, 0, 0, 4, h, Ui.Hot);
                Ui.Disc(card, w - 23, 22, 10, Ui.Hex("#A53D35"));
                Ui.Line(card, Poly(w-28,22, w-24,26, w-18,18), 2f, Ui.Bone);
            }
            var line = Ui.Box(card, 0, h - 3, w, 3, Color.clear);
            var item = UiParts.Make(card, Nav, "tile:" + style.Id, null, on => line.color = on ? Ui.Gold : Color.clear);
            ArmoryTilePick.Bind(item, style.Id, A.Select);
        }

        // ---------------- the Armor tab ----------------

        const float RowX = 40f, RowW = 1520f;
        // Kage with his scarf is as wide as he is tall. The window holds six cards, or three and the two Legendary ones, which have room for a halo.
        const float CardW = 240f, LegendaryW = 370f, CardGap = 14f;
        // The front frames, preview camera and focus scrolling share these stage-space bounds.
        readonly List<Rect> cardBounds = new();

        /// <summary>True when armour card i lies inside the row's clipped window at the current scroll.</summary>
        bool CardInWindow(int i) { return Whole(i, cardScroll); }

        bool Whole(int i, float at)
        {
            float left = cardBounds[i].xMin - at, right = cardBounds[i].xMax - at;
            return left >= RowX - 2f && right <= RowX + RowW + 2f;
        }

        /// <summary>True when the window's edge would cut a card in two: its Kage is hidden then, and it stands there empty.</summary>
        bool Cuts(float at)
        {
            for (int i = 0; i < cardBounds.Count; i++)
                if (cardBounds[i].xMax - at > RowX + 2f && cardBounds[i].xMin - at < RowX + RowW - 2f && !Whole(i, at)) return true;
            return false;
        }

        // returns true when the row scrolled
        bool KeepCardVisible(int i)
        {
            float before = cardScroll;
            if (CardInWindow(i) && !Cuts(cardScroll)) return false;
            // the nearest place that shows this card and cuts none
            float best = float.MaxValue;
            for (int j = 0; j <= cardBounds.Count; j++)
            {
                float at = j < cardBounds.Count ? Mathf.Min(cardMax, cardBounds[j].xMin - RowX - 2f) : cardMax;
                if (Whole(i, at) && !Cuts(at) && Mathf.Abs(at - before) < Mathf.Abs(best - before)) best = at;
            }
            if (best < float.MaxValue) cardScroll = best;
            else
            {
                float lo = cardBounds[i].xMin - RowX - 4f, hi = cardBounds[i].xMax - RowX + 4f;
                if (lo < cardScroll) cardScroll = Mathf.Clamp(lo, 0f, cardMax);
                else if (hi > cardScroll + RowW) cardScroll = Mathf.Clamp(hi - RowW, 0f, cardMax);
            }
            return Mathf.Abs(cardScroll - before) > 0.01f;
        }

        int scrollRebuilds;
        RectTransform armorBurstLayer;

        void ArmorBody(ArmoryView v, SaveData save, RectTransform back)
        {
            // the cards, in a row that is clipped to its window and scrolls
            int n = v.Tiles.Length;
            cardBounds.Clear();
            float left = RowX + 2f;
            foreach (var tile in v.Tiles)
            {
                float width = tile.TierId == "legendary" ? LegendaryW : CardW;
                cardBounds.Add(new Rect(left, 154f, width, 420f));
                left += width + CardGap;
            }
            cardMax = Mathf.Max(0f, left - CardGap + 4f - RowX - RowW);
            cardScroll = Mathf.Clamp(cardScroll, 0f, cardMax);
            // the row follows the selection when it changes; a redraw for the focus scrolling the row must not pull it back to the selected card
            if (enterDetail)
                for (int i = 0; i < n; i++)
                    if (v.Tiles[i].Selected) KeepCardVisible(i);
            const float MaskPad = 5f;
            cardsFront = Ui.Node(Root, "Cards", RowX - MaskPad, 0, RowW + MaskPad * 2f, 900);
            cardsFront.gameObject.AddComponent<RectMask2D>();
            armorBurstLayer = Ui.Node(Root, "ArmorBurstLayer", RowX - MaskPad, 0, RowW + MaskPad * 2f, 900);
            cardsBack = null;
            if (back != null)
            {
                cardsBack = Ui.Node(back, "Cards", RowX - MaskPad, 0, RowW + MaskPad * 2f, 900);
                cardsBack.gameObject.AddComponent<RectMask2D>();
            }
            for (int i = 0; i < n; i++)
                Card(v, v.Tiles[i], i, cardBounds[i].xMin - (RowX - MaskPad) - cardScroll, cardBounds[i].width);
            if (cardMax > 2f)
            {
                if (cardScroll > 2f) ScrollIndicator(Root, RowX - 24f, 348f, false);
                if (cardScroll < cardMax - 2f) ScrollIndicator(Root, RowX + RowW + 4f, 348f, true);
            }

            ArmorDetail(v);
        }

        static Color HueOf(string id)
        {
            var g = JsTables.Armor(id);
            if (g != null && !string.IsNullOrEmpty(g.Hue)) return Ui.Hex(g.Hue);
            return g != null && g.Tier == "trophy" ? Lit : Ui.Gold;
        }

        static Vector2[] Octagon(float x, float y, float w, float h, float c)
        {
            return Ui.Chamfer(x, y, w, h, c);
        }

        void Card(ArmoryView v, ArmoryTile t, int index, float x, float w)
        {
            const float Y = 154f, H = 420f;
            var style = ArmorTierStyle.For(t.TierId);
            var hue = HueOf(t.Id);
            bool leg = style.Tier == ArmorTier.Legendary;
            bool sel = t.Selected;
            float bevel = leg ? 11f : 9f;
            var outerPoly = Octagon(0f, 0f, w, H, bevel);
            var innerPoly = Octagon(5f, 5f, w - 10f, H - 10f, bevel - 2.5f);

            // 1. Behind the live Kage: tier-styled dark obsidian backdrop, clipped subtle studio spotlight & crisp ambient motes
            if (cardsBack != null)
            {
                var bg = Ui.Node(cardsBack, "Card_" + t.Id, x, Y, w, H);
                bg.gameObject.AddComponent<RectMask2D>();
                Ui.Shape(bg, 0, 0, w, H, outerPoly, Ui.A(style.BgTop, 0.94f), Ui.A(style.BgBottom, 0.98f), null, false);
                float gr = 0.50f * w;
                if (style.Tier == ArmorTier.Common)
                {
                    var glow = Ui.Glow(bg, 0, 0, gr, Ui.A(Ui.Acc, 0.16f), 1.6f);
                    glow.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                    glow.rectTransform.anchoredPosition = new Vector2(w * 0.50f, -H * 0.42f);
                    glow.rectTransform.localScale = new Vector3(1f, 0.38f * H / gr, 1f);
                }
                else
                {
                    float ga = leg ? 0.30f : style.Tier == ArmorTier.Trophy ? 0.24f : style.Tier == ArmorTier.Epic ? 0.22f : 0.16f;
                    var glowColor = t.Id == "mugen_yoroi" ? Violet : style.GlowColor;
                    var glow = Ui.Glow(bg, 0, 0, gr, Ui.A(glowColor, ga), 1.6f);
                    glow.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                    glow.rectTransform.anchoredPosition = new Vector2(w * 0.50f, -H * 0.42f);
                    glow.rectTransform.localScale = new Vector3(1f, 0.40f * H / gr, 1f);
                }
                // Grounded floor tint band inside the card behind Kage's boots and footer
                Ui.Grad(bg, 2f, 444f - Y, w - 4f, H - (444f - Y) - 2f, Color.clear, Ui.PanelA(0.88f), false);
                ArmorCardAmbient.Attach(bg, style, w, H, index + 101);
            }

            // 2. Front card frame: crisp mitered PolyRing borders (zero corner cracks or stacked blurry glow halos)
            var rt = Ui.Node(cardsFront, "Card_" + t.Id, x, Y, w, H);
            if (enterTiles) UiFx.In(rt, UiAnims.WRise(.5f, index * 0.04f));

            var edge = sel ? style.Highlight : style.Primary;
            Ui.Stroke(rt, 0f, 0f, w, H, outerPoly, sel ? 2.2f : 1.8f, edge, sel ? -2.2f : -1.8f, "OuterBorder");
            Ui.Stroke(rt, 0f, 0f, w, H, innerPoly, 1.0f, sel ? Ui.A(style.Highlight, 0.55f) : style.InnerBorder, -1.0f, "InnerBorder");
            if (leg || style.Tier == ArmorTier.Trophy)
            {
                foreach (var pt in new[] { new Vector2(10f, 10f), new Vector2(w - 10f, 10f), new Vector2(10f, H - 10f), new Vector2(w - 10f, H - 10f) })
                    Ui.Diamond(rt, pt.x, pt.y, leg ? 5.2f : 4.4f, style.Highlight, style.Primary, 0.8f);
            }

            // 3. Top status tags (Equipped badge / Level / Price / Lock)
            if (t.Equipped)
            {
                var badge = Ui.Node(rt, "EquippedBadge", 10f, 10f, 80f, 20f);
                Ui.Box(badge, 0f, 0f, 80f, 20f, Ui.PanelA(0.94f));
                Ui.Frame(badge, 0f, 0f, 80f, 20f, 1f, Ui.Hex("#EAB308"));
                Ui.Label(badge, "◆ EQUIPPED", UiFont.Cond, 14, Ui.Hex("#FDE047"), 0f, 0f, 80f, 20f, TextAnchor.MiddleCenter, 0.9f);
            }
            else if (t.Owned)
            {
                var lvPill = Ui.Node(rt, "LvPill", w - 52f, 10f, 42f, 20f);
                Ui.Box(lvPill, 0f, 0f, 42f, 20f, Ui.PanelA(0.90f));
                Ui.Frame(lvPill, 0f, 0f, 42f, 20f, 1f, Ui.A(style.Primary, 0.65f));
                Ui.Label(lvPill, "Lv " + t.Level, UiFont.Cond, 14, LabelLight, 0f, 0f, 42f, 20f, TextAnchor.MiddleCenter, 0.6f);
            }
            else if (t.LockLabel != null)
            {
                var lk = Ui.Node(rt, "LockPill", w - 30f, 10f, 20f, 20f);
                Ui.Box(lk, 0f, 0f, 20f, 20f, Ui.PanelA(0.90f));
                Ui.Frame(lk, 0f, 0f, 20f, 20f, 1f, Ui.A(style.Primary, 0.65f));
                PadLock(lk, 3f, 3f, style.Primary);
            }
            else
            {
                // Structured dark price pill so costs stay legible over every armor backdrop
                float pillW = 10f;
                if (t.Gems > 0) pillW += 22f + t.Gems.ToString().Length * 10f;
                if (t.Coins > 0) pillW += 22f + UiParts.Num(t.Coins).Length * 9.8f;
                if (t.Gems > 0 && t.Coins > 0) pillW += 6f;
                pillW = Mathf.Clamp(pillW, 56f, w - 20f);
                var pill = Ui.Node(rt, "PricePill", w - 10f - pillW, 10f, pillW, 22f);
                Ui.Box(pill, 0f, 0f, pillW, 22f, Ui.PanelA(0.90f));
                Ui.Frame(pill, 0f, 0f, pillW, 22f, 1f, Ui.A(style.Primary, 0.55f));
                float rx = pillW - 7f;
                if (t.Gems > 0)
                {
                    var gl = Ui.Label(pill, t.Gems.ToString(), UiFont.Title, 14, LabelLight, 0, 1f, pillW, 20f, TextAnchor.MiddleLeft, 0.6f);
                    float gw = UiParts.Width(gl, 0.6f);
                    gl.rectTransform.anchoredPosition = new Vector2(rx - gw, -1f);
                    Ui.Diamond(pill, rx - gw - 9f, 11f, 7.5f, Ui.Ruby, Ui.Ruby, 0f);
                    rx -= gw + 19f;
                }
                if (t.Coins > 0)
                {
                    var cl = Ui.Label(pill, UiParts.Num(t.Coins), UiFont.Title, 14, LabelLight, 0, 1f, pillW, 20f, TextAnchor.MiddleLeft, 0.6f);
                    float cw = UiParts.Width(cl, 0.6f);
                    cl.rectTransform.anchoredPosition = new Vector2(rx - cw, -1f);
                    Ui.Disc(pill, rx - cw - 8.5f, 11f, 5.2f, Ui.Gold);
                    Ui.Disc(pill, rx - cw - 8.5f, 11f, 2.8f, Ui.Mix(Ui.Gold, Ui.Panel, 0.45f));
                    Ui.Disc(pill, rx - cw - 8.5f, 11f, 1.5f, Ui.Gold);
                }
            }

            // 4. Structured footer: crisp tier tag, divider, Armor name & refined diamond ornament
            float divY = 492f - Y;
            string tierTag = t.TierId == "starter" ? "STARTER" : style.Label;
            var tierLbl = Ui.Label(rt, tierTag, UiFont.TitleHeavy, 14, style.Primary, 0f, divY - 20f, w, 17f, TextAnchor.MiddleCenter, leg ? 2.4f : 2.0f);
            var tShadow = tierLbl.gameObject.AddComponent<Shadow>();
            tShadow.effectColor = new Color(0f, 0f, 0f, 0.9f);
            tShadow.effectDistance = new Vector2(0f, -1.2f);

            Ui.Box(rt, 14f, divY, w - 28f, 1f, Ui.A(style.Primary, 0.55f));
            var nm = Ui.Label(rt, Ellipsis(t.Name.ToUpperInvariant(), 16, 0f, w - 16f), UiFont.Mincho, 16, sel ? style.Highlight : LabelLight, 0, 502f - Y, w, 26f, TextAnchor.MiddleCenter);
            var nShadow = nm.gameObject.AddComponent<Shadow>();
            nShadow.effectColor = new Color(0f, 0f, 0f, 0.9f);
            nShadow.effectDistance = new Vector2(0f, -1.5f);

            float oy = 548f - Y;
            Color orn = style.Tier == ArmorTier.Common ? hue : style.Primary;
            Ui.Grad(rt, w / 2f - 58f, oy - 0.5f, 48f, 1f, Color.clear, Ui.A(orn, 0.85f), true);
            Ui.Grad(rt, w / 2f + 10f, oy - 0.5f, 48f, 1f, Ui.A(orn, 0.85f), Color.clear, true);
            Ui.Diamond(rt, w / 2f, oy, 11f, Color.clear, orn, 1.4f);
            Ui.Diamond(rt, w / 2f, oy, 4.5f, style.Highlight, style.Highlight, 0f);
            Ui.Diamond(rt, w / 2f - 17f, oy, 3.6f, orn, orn, 0f);
            Ui.Diamond(rt, w / 2f + 17f, oy, 3.6f, orn, orn, 0f);

            // 5. Crisp mitered outer selection ring + Legendary pulse
            var selectRing = Ui.Ring(rt, w, H, outerPoly, 2f, 2f);
            selectRing.color = sel ? style.Highlight : Color.clear;
            ArmorCardPulse legendPulse = leg ? ArmorCardPulse.Attach(selectRing, style.Highlight, 0.92f, sel) : null;

            if (pendingBurstId == t.Id && armorBurstLayer != null)
            {
                pendingBurstId = null;
                ArmorSelectBurst.Spawn(armorBurstLayer, new Vector2(x + w * 0.5f, Y + H * 0.5f), style);
            }

            string id = t.Id;
            int idx = index;
            var lift = UiFocusTween.On(rt, .18f, k =>
            {
                UiOffsets.Of(rt).SetFocus(new Vector2(0f, 4f * k));
                if (legendPulse == null)
                    selectRing.color = sel ? style.Highlight : Ui.A(style.Highlight, 0.72f * k);
            });
            var item = UiParts.Make(rt, Nav, "tile:" + id, null, f =>
            {
                lift.Set(f);
                if (legendPulse != null) legendPulse.SetActive(sel || f);
                // moving the focus along a row of more than six cards turns its page; the Kages in the cards follow when the screen is drawn
                // again (it used to happen because focusing selected, which redraws). One redraw at most per focus move.
                if (f && KeepCardVisible(idx) && scrollRebuilds == 0)
                {
                    scrollRebuilds++;
                    try { Rebuild(); }
                    finally { scrollRebuilds--; }
                }
            });
            ArmoryTilePick.Bind(item, id, pickedId =>
            {
                pendingBurstId = pickedId;
                ArmorSelectSfx.Play(style.Tier);
                A.Select(pickedId);
            });
        }

        void ArmorDetail(ArmoryView v)
        {
            var style = ArmorTierStyle.For(v.TierId);
            var tint = style.Tier == ArmorTier.Common ? HueOf(v.SelectedId) : style.Primary;
            Color frameCol = style.Tier == ArmorTier.Common ? Ui.A(Ui.GoldDim, 0.85f) : Ui.A(style.Primary, 0.78f);
            // the details under the row
            var det = Ui.Node(Root, "Detail", 40f, 600f, 1040f, 262f);
            if (enterDetail) UiFx.In(det, UiAnims.WFade(.3f));
            Ui.Box(det, 0, 0, 1040f, 262f, Ui.PanelA(0.92f));
            Ui.Grad(det, 0, 0, 440f, 262f, Ui.A(tint, style.Tier == ArmorTier.Legendary ? 0.12f : 0.08f), Color.clear, true);
            Ui.Box(det, 0, 0, 1040f, 2f, tint);
            Ui.Box(det, 484f, 24f, 1f, 214f, Ui.Hair);
            Ui.Frame(det, 0, 0, 1040f, 262f, 1.5f, frameCol);
            float x = 34f, y = 24f;
            y += Rarity(det, x, y, v) + 8f;
            NameRow(det, x, y, v, 42, false);
            y += 44f + 10f;
            if (!string.IsNullOrEmpty(v.Lore)) Para(det, v.Lore, UiFont.Mincho, 14, Ui.Muted, x, y, 426f, 21.7f, 4);
            // the stats, centred on the right
            float statsH = v.Stats.Length * 34f + (v.Stats.Length - 1) * 14f;
            Stats(det, 514f, (262f - statsH) / 2f, 492f, v);

            // Structured side panel: matching obsidian top card for Level + Perks above the action buttons
            var side = Ui.Node(Root, "Side", 1100f, 600f, 460f, 262f);
            var sideTop = Ui.Node(side, "SideCard", 0, 0, 460f, 188f);
            Ui.Box(sideTop, 0, 0, 460f, 188f, Ui.PanelA(0.92f));
            Ui.Box(sideTop, 0, 0, 460f, 2f, frameCol);
            Ui.Frame(sideTop, 0, 0, 460f, 188f, 1f, Ui.A(Ui.GoldDim, 0.7f));
            float sy = 18f;
            sy += Level(sideTop, 20f, sy, 420f, v) + 14f;
            foreach (var b in v.Boxes) sy += Box(sideTop, 20f, sy, 420f, b, 10f, true) + 10f;
            Actions(v, side, 0, 262f - 62f, 460f);
        }

        // ---------------- backdrops (drawn behind the fighters) ----------------

        static Color Ground(float k) { return Ui.Mix(Ui.Ground, Color.black, k); }

        static Vector2[] Bezier(Vector2 a, Vector2 b, Vector2 c, Vector2 d, int n = 16)
        {
            var r = new Vector2[n + 1];
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n, u = 1 - t;
                r[i] = u * u * u * a + 3 * u * u * t * b + 3 * u * t * t * c + t * t * t * d;
            }
            return r;
        }

        static Vector2[] Quad(Vector2 a, Vector2 b, Vector2 c, int n = 10)
        {
            var r = new Vector2[n + 1];
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n, u = 1 - t;
                r[i] = u * u * a + 2 * u * t * b + t * t * c;
            }
            return r;
        }

        static Vector2[] Poly(params float[] xy)
        {
            var r = new Vector2[xy.Length / 2];
            for (int i = 0; i < r.Length; i++) r[i] = new Vector2(xy[i * 2], xy[i * 2 + 1]);
            return r;
        }

        static readonly float[] Leaf =
        {
            0, -10, 2, -4, 7, -7, 5, -1, 10, 0, 5, 2, 7, 7, 1, 4, 0.6f, 10, -0.6f, 10, -1, 4, -7, 7, -5, 2, -10, 0, -5, -1, -7, -7, -2, -4,
        };

        internal static void Leaves(Transform p, float[][] pts)
        {
            var c = Ui.A(Ui.Mix(Ui.Hot, Ui.Acc, 0.5f), 0.9f);
            int n = 0;
            foreach (var l in pts)
            {
                float s = l[2], r = l[3] * Mathf.Deg2Rad, cs = Mathf.Cos(r), sn = Mathf.Sin(r);
                var poly = new Vector2[Leaf.Length / 2];
                float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
                for (int i = 0; i < poly.Length; i++)
                {
                    float px = Leaf[i * 2] * s, py = Leaf[i * 2 + 1] * s;
                    poly[i] = new Vector2(l[0] + px * cs - py * sn, l[1] + px * sn + py * cs);
                    x0 = Mathf.Min(x0, poly[i].x); y0 = Mathf.Min(y0, poly[i].y); x1 = Mathf.Max(x1, poly[i].x); y1 = Mathf.Max(y1, poly[i].y);
                }
                // a node of its own, so the leaf turns about its centre
                for (int i = 0; i < poly.Length; i++) poly[i] -= new Vector2(x0, y0);
                var shape = Ui.Shape(p, x0, y0, x1 - x0, y1 - y0, poly, c, null, null, false, "Leaf");
                // JS wLeaf: 5.5 s, every second leaf 7 s and every third 6.2 s, back and forth by (6, 10) px and 14 degrees
                float period = n % 3 == 2 ? 6.2f : n % 2 == 1 ? 7f : 5.5f;
                UiFx.Loop(shape.transform, new UiAnim("wLeaf", period / 2f).Eased(UiEase.EaseInOut).FromTo(UiProp.X, 0, 6).FromTo(UiProp.Y, 0, 10).FromTo(UiProp.Rot, 0, 14).Repeat(true));
                n++;
            }
        }

        // the Weapons backdrop: crimson sky, sun, hills, trees and branch (clean without milky beam or stray floor ring bleeding through tiles)
        static void Backdrop(Transform p)
        {
            Ui.Grad(p, 0, 0, 1600, 540, Ui.Sky1, Ui.Sky2, false);
            Ui.Grad(p, 0, 540, 1600, 360, Ui.Sky2, Ui.Sky3, false);
            Ui.Glow(p, 500, 430, 380, Ui.A(Ui.Acc, 0.34f), 1.25f);
            Ui.Disc(p, 500, 430, 264, Ui.Mix(Ui.Deep, Ui.Sun2, 0.55f));
            Ui.Glow(p, 457, 365, 180, Ui.A(Ui.Sun1, 0.72f), 1.4f);
            UiFx.Loop(Ui.Line(p, Ui.Circle(500, 430, 294, 72).Close(), 1.5f, Ui.A(Ui.Gold, 0.28f)).transform, UiAnims.WGlow(4f));
            Ui.Shape(p, 0, 0, 1600, 900, Poly(0, 700, 160, 650, 320, 680, 480, 630, 640, 670, 820, 640, 1000, 670, 1000, 900, 0, 900), Ground(0.85f), null, null, false, "Hills");
            Ui.Box(p, 20, 96, 12, 804, Ground(0.65f), "Trunk");
            Ui.Box(p, 46, 96, 9, 804, Ground(0.65f), "Trunk");
            Ui.Line(p, Bezier(new Vector2(1000, 110), new Vector2(940, 130), new Vector2(900, 150), new Vector2(850, 190)), 5f, Ground(0.85f));
            Ui.Box(p, 0, 800, 1000, 100, Ground(0.45f), "Floor");
            Leaves(p, new[] { new[] { 960f, 132f, 1.5f, 10f }, new[] { 930f, 154f, 1.2f, -25f }, new[] { 890f, 168f, 1.3f, 35f }, new[] { 856f, 196f, 1.1f, -15f }, new[] { 984f, 116f, 1f, 50f } });
        }

        static Vector2[] Ellipse(float cx, float cy, float rx, float ry, int n = 64)
        {
            var r = new Vector2[n + 1];
            for (int i = 0; i <= n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2f;
                r[i] = new Vector2(cx + Mathf.Cos(a) * rx, cy + Mathf.Sin(a) * ry);
            }
            return r;
        }

        // the Armor tab backdrop (JS armorScreenHTML): a moonlit torii over hills
        static void ArmorBackdrop(Transform p)
        {
            Ui.Grad(p, 0, 0, 1600, 540, Ui.Sky1, Ui.Sky2, false);
            Ui.Grad(p, 0, 540, 1600, 360, Ui.Sky2, Ui.Sky3, false);
            Ui.Glow(p, 800, 250, 380, Ui.A(Ui.Acc, 0.5f), 1f);
            Ui.Disc(p, 800, 250, 230, Ui.A(Ui.Mix(Ui.Acc, Ui.Deep, 0.6f), 0.92f));
            Ui.Glow(p, 760, 215, 150, Ui.A(Ui.Sun1, 0.8f), 1.3f);
            UiFx.Loop(Ui.Line(p, Ellipse(800, 250, 262, 262, 72), 1.5f, Ui.A(Ui.Bone, 0.12f)).transform, UiAnims.WGlow(4f));
            Ui.Shape(p, 0, 0, 1600, 900, Poly(0, 330, 130, 270, 250, 300, 420, 220, 560, 300, 700, 280, 800, 330, 930, 270, 1080, 300, 1220, 230, 1380, 290, 1600, 250, 1600, 900, 0, 900), Ui.A(Ground(0.55f), 0.8f), null, null, false, "Mountains");
            var torii = Ground(0.72f);
            var beam = new List<Vector2>();
            beam.AddRange(Quad(new Vector2(702, 112), new Vector2(800, 96), new Vector2(898, 112)));
            beam.Add(new Vector2(903, 128));
            var low = Quad(new Vector2(903, 128), new Vector2(800, 114), new Vector2(697, 128));
            beam.AddRange(low);
            Ui.Shape(p, 0, 0, 1600, 900, beam.ToArray(), torii, null, null, false, "Torii");
            Ui.Box(p, 712, 134, 176, 11, torii, "Torii");
            Ui.Box(p, 736, 124, 13, 196, torii, "Torii");
            Ui.Box(p, 851, 124, 13, 196, torii, "Torii");
            Ui.Box(p, 794, 134, 12, 24, torii, "Torii");
            var small = new List<Vector2>();
            small.AddRange(Quad(new Vector2(890, 238), new Vector2(922, 232), new Vector2(954, 238)));
            small.Add(new Vector2(956, 244));
            small.AddRange(Quad(new Vector2(956, 244), new Vector2(922, 239), new Vector2(888, 244)));
            Ui.Shape(p, 0, 0, 1600, 900, small.ToArray(), torii, null, null, false, "Torii");
            Ui.Box(p, 898, 244, 6, 66, torii, "Torii");
            Ui.Box(p, 940, 244, 6, 66, torii, "Torii");
            var field = new List<Vector2>();
            field.AddRange(Bezier(new Vector2(0, 312), new Vector2(260, 292), new Vector2(520, 336), new Vector2(800, 318)));
            field.AddRange(Bezier(new Vector2(800, 318), new Vector2(1080, 300), new Vector2(1340, 330), new Vector2(1600, 306)));
            field.Add(new Vector2(1600, 900));
            field.Add(new Vector2(0, 900));
            Ui.Shape(p, 0, 0, 1600, 900, field.ToArray(), Ground(0.45f), null, null, false, "Field");
            Ui.Line(p, Bezier(new Vector2(1600, 92), new Vector2(1540, 102), new Vector2(1500, 126), new Vector2(1440, 140)), 5f, Ground(0.85f));
            Ui.Line(p, Bezier(new Vector2(1440, 140), new Vector2(1400, 150), new Vector2(1370, 166), new Vector2(1330, 190)), 5f, Ground(0.85f));
            Ui.Line(p, Bezier(new Vector2(1504, 116), new Vector2(1484, 136), new Vector2(1474, 148), new Vector2(1456, 166)), 3f, Ground(0.85f));
            Leaves(p, new[]
            {
                new[] { 1560f, 100f, 1.5f, 10f }, new[] { 1520f, 114f, 1.2f, -25f }, new[] { 1478f, 130f, 1.4f, 35f }, new[] { 1440f, 144f, 1.1f, -15f },
                new[] { 1404f, 158f, 1.3f, 50f }, new[] { 1366f, 176f, 1f, 20f }, new[] { 1458f, 168f, 1f, -40f }, new[] { 1338f, 192f, 1.2f, 5f },
            });
        }
    }

    static class Vec2Extensions
    {
        /// <summary>The same points with the first repeated at the end, so a line closes.</summary>
        public static Vector2[] Close(this Vector2[] pts)
        {
            var r = new Vector2[pts.Length + 1];
            pts.CopyTo(r, 0);
            r[pts.Length] = pts[0];
            return r;
        }
    }
}
