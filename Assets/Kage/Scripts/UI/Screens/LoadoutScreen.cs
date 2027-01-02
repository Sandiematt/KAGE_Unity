using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using Kage.Rules;

namespace Kage
{
    /// <summary>
    /// The pre-fight screen (JS "Pre Fight Screen", wonder.css .pf-*): Kage's loadout on the left, the foe on the right, the weapon
    /// row and the Fight button in the dock. The two fighters themselves are the live stage world behind this screen
    /// (<see cref="StageWorld"/> in its tableau phase). The hairstyle and armour are the equipped ones; Change gear opens the
    /// Armory (SAN-90).
    /// </summary>
    public sealed class LoadoutScreen : FlowPanel
    {
        const float RowX = 98f, RowW = 980f, CardW = 136f, CardGap = 10f;

        float scroll, maxScroll;
        RectTransform content;
        int cellIndex;
        ScrollArrow left, right;
        readonly List<(string id, Action<bool> select)> cards = new List<(string, Action<bool>)>();
        // what the screen was built from besides the weapon in his hands: while it stays the same, another weapon only moves the gold frame
        string builtFor;

        static readonly Dictionary<string, string> WeaponKanji = new Dictionary<string, string>
        {
            { "mumei", "無銘" }, { "kagetsu", "影月" }, { "tsubame", "燕" }, { "shizuka", "静" }, { "onikiri", "鬼斬" }, { "mizuchi", "蛟" }, { "nichirin", "槍" },
            { "yamigama", "闇鎌" }, { "iwakudaki", "岩砕き" }, { "shinsen", "神閃" }, { "raiko_no_tachi", "雷" },
            { "kannuki", "閂" }, { "hibari", "雲雀" }, { "tetsugan", "鉄眼" }, { "yamaneko", "山猫" }, { "shiranui", "不知火" }, { "kurokiba", "黒牙" },
            { "nisshoku", "日蝕" }, { "ryujin", "龍神" }, { "tenkai", "天開" },
        };

        public LoadoutScreen(GameFlow flow, RectTransform stage) : base(flow, stage, "Loadout") { }

        protected override string DefaultFocus { get { return "fight"; } }

        /// <summary>Everything on the screen that is worked out from the save and the stage, but for the weapon.</summary>
        string Contents()
        {
            var s = C.Save;
            var stage = GameRules.Stage(C.StageId);
            if (stage == null) return null;
            var ids = new StringBuilder();
            foreach (var w in OwnedWeapons(s, stage.Id)) ids.Append(w.Id).Append(',');
            return string.Join("|", stage.Id, s.level, GameRules.PlayerMaxHp(s), s.equipped.hairstyle, s.equipped.armor, s.coins, s.gems,
                GameRules.StageRewardPreview(s, stage.Id).Coins, ids);
        }

        protected override bool TryUpdate()
        {
            if (builtFor == null || builtFor != Contents()) return false;
            string held = GameRules.HeldWeapon(C.Save, C.StageId);
            foreach (var card in cards) card.select(card.id == held);
            return true;
        }

        protected override void Build()
        {
            var save = C.Save;
            cards.Clear();
            left = right = null;
            builtFor = Contents();
            var stage = GameRules.Stage(C.StageId);
            if (stage == null) return;
            var ch = GameRules.Chapter(stage.Chapter);
            var foe = JsTables.Enemy(stage.Enemy);
            bool stretch = stage.Kind == "stretch";

            bool day = stage.Location is Location.Fortress or Location.HollowPoint;
            Color ink = day ? ActLook.SkyInk : Ui.Bone;
            Color detail = day ? ActLook.SkyInkSoft : Ui.PaleGold;
            // Keep a quiet field for both names, even as a fighter moves under one.
            Color wash = day ? ActLook.For(stage.Chapter).SkyMid : Ui.Sky3;
            Ui.Grad(Root, 0, 0, 1600, 448, Ui.A(wash, day ? .7f : .98f), Ui.A(wash, 0f), false, Ui.A(wash, day ? .6f : .97f));
            // the dividing line stops at the versus mark
            Ui.Grad(Root, 799, 120, 1.5f, 290, Color.clear, Ui.A(Ui.Bone, 0.30f));
            Ui.Grad(Root, 799, 550, 1.5f, 210, Ui.A(Ui.Bone, 0.30f), Color.clear);
            // the versus mark (grounded 3D contact shadows already anchor both fighters in StageWorld; no wireframe ripple crossing legs)
            var vs = Ui.Node(Root, "Vs", 720, 400, 160, 160);
            Enter(vs, UiAnims.VsPop(.7f, .15f, 2f, -12f));
            Ui.Glow(vs, 80, 80, 68, Ui.A(Ui.Acc, 0.22f), 1.6f);
            Ui.Diamond(vs, 80, 80, 92, Ui.PanelA(.98f), Ui.Gold, 2f);
            Ui.Diamond(vs, 80, 80, 80, Color.clear, Ui.A(Ui.Gold, 0.32f), 1f);
            Ui.Label(vs, "対", UiFont.Brush, 56, Ui.Coral, 0, 0, 160, 160, TextAnchor.MiddleCenter);

            // top bar
            UiParts.Back(Root, Nav, () => C.Back(), 40, 15);
            Ui.Label(Root, "PREPARE FOR BATTLE", UiFont.Title, 18, detail, 118, 24, 500, 40, TextAnchor.MiddleLeft, 4.8f);
            UiParts.Pills(Root, save, 1560f);

            // Kage
            Enter(Ui.Label(Root, "KAGE", UiFont.Title, 60, ink, 64, 104, 320, 70, TextAnchor.MiddleLeft, 2.4f).transform, UiAnims.WRise(.6f));
            var stats = Ui.Node(Root, "Stats", 64 + 210, 112, 220, 52);
            Enter(stats, UiAnims.WRise(.6f));
            Ui.Box(stats, 0, 0, 220, 52, Ui.PanelA(.98f));
            Ui.Frame(stats, 0, 0, 220, 52, 1, Ui.GoldDim);
            Ui.Label(stats, "LV", UiFont.Title, 14, Ui.Gold, 18, 0, 40, 52, TextAnchor.MiddleLeft, 2f);
            Ui.Label(stats, save.level.ToString(), UiFont.Title, 26, Ui.Bone, 48, 0, 50, 52, TextAnchor.MiddleLeft);
            Ui.Box(stats, 92, 12, 1, 28, Ui.GoldHair);
            Ui.Label(stats, "HP", UiFont.Title, 14, Ui.Gold, 110, 0, 40, 52, TextAnchor.MiddleLeft, 2f);
            Ui.Label(stats, GameRules.PlayerMaxHp(save).ToString(), UiFont.Title, 26, Ui.Mix(Ui.Hot, Ui.Bone, 0.7f), 140, 0, 80, 52, TextAnchor.MiddleLeft);

            string hair = Hairstyles.Name(save.equipped.hairstyle);
            var armor = JsTables.Armor(save.equipped.armor);
            float cx = 64;
            cellIndex = 0;
            cx += Cell(cx, 182, "Headwear", hair) + 10;
            cx += Cell(cx, 182, "Armor", armor != null ? armor.Name : "-") + 10;
            cx += Cell(cx, 182, "Mode", "Normal") + 10;
            ChangeGear(cx, 182);

            // the foe
            int dl = (int)Mathf.Clamp(ch.Diff + (foe != null && foe.Type == "boss" ? 1 : 0), 0, 4);
            int lit = Mathf.Clamp(dl, 1, 3);
            string[] labels = { "Calm", "Tense", "Fierce", "Brutal", "Mythic" };
            string kind = stretch ? "Stretch" : stage.Kind == "boss" ? "Boss" : "Sub-boss";
            string eyeText = (ch.Name + " · " + kind + " · " + labels[dl]).ToUpperInvariant();
            var eye = Ui.Label(Root, eyeText, UiFont.Title, 17, day ? ActLook.SkyInkSoft : Ui.Coral, 956, 108, 580, 24, TextAnchor.MiddleRight, 3.6f);
            if (!day) Soften(eye);
            Enter(eye.transform, UiAnims.WRise(.6f, .08f));
            var pipsHolder = Ui.Node(Root, "PipsRow", 0, 0, 1600, 900);
            UiParts.Pips(pipsHolder, 1536 - UiParts.Width(eye, 3.6f) - 14 - 76, 118, lit);
            Enter(pipsHolder, UiAnims.WRise(.6f, .08f));
            string title = stretch ? stage.Name : (stage.Foe ?? (foe != null ? foe.Name : stage.Name));
            // a stretch names where it is fought (the stage's location, not the chapter's region), a foe his title
            string sub = stretch ? (Screenplay.TryLocationOf(stage.Id, out var location) ? Screenplay.NameOf(location) : ch.Place) : (stage.FoeTitle ?? (foe != null ? foe.Title : ""));
            var titleLabel = Ui.Label(Root, title, UiFont.Mincho, 50, ink, 856, 136, 680, 66, TextAnchor.MiddleRight);
            if (!day) Soften(titleLabel);
            Enter(titleLabel.transform, UiAnims.WRise(.6f, .08f));
            var subLabel = Ui.Label(Root, sub, UiFont.Title, 18, ink, 956, 206, 580, 24, TextAnchor.MiddleRight, 1.28f);
            if (!day) Soften(subLabel);
            Enter(subLabel.transform, UiAnims.WRise(.6f, .08f));
            // chips, right aligned
            var reward = GameRules.StageRewardPreview(save, stage.Id);
            string kindChip = stretch ? (stage.Road.Encounters.Length + " encounter" + (stage.Road.Encounters.Length == 1 ? "" : "s")) : kind;
            var chipRow = Ui.Node(Root, "Chips", 956, 244, 580, 38);
            Enter(chipRow, UiAnims.WRise(.6f, .08f));
            string coinChip = "+" + reward.Coins;
            float w2 = UiParts.ChipWidth(null, coinChip, true);
            float w1 = UiParts.ChipWidth(null, kindChip, true);
            UiParts.Chip(chipRow, 580 - w2, 0, null, coinChip, true, true);
            UiParts.Chip(chipRow, 580 - w2 - 10 - w1, 0, null, kindChip, false, true);

            Dock(save, stage);
        }

        // JS .pf-gear: a gold-edged button that opens the Armory (a Change gear tile after the Mode cell)
        void ChangeGear(float x, float y)
        {
            var label = Ui.Label(Root, "CHANGE GEAR", UiFont.Title, 14, Ui.Gold, 0, 0, 300, 58, TextAnchor.MiddleLeft, 1.68f);
            float w = 18f + 20f + 10f + UiParts.Width(label, 1.68f) + 1.68f + 18f;
            var rt = Ui.Node(Root, "ChangeGear", x, y, w, 58);
            Enter(rt, UiAnims.WRise(.6f));
            Ui.Box(rt, 0, 0, w, 58, Ui.PanelA(.98f)).transform.SetAsFirstSibling();
            var hl = Ui.Box(rt, 0, 0, w, 58, Color.clear, "Light");
            Ui.Frame(rt, 0, 0, w, 58, 1.2f, Ui.Gold);
            var ring = Ui.Frame2(rt, w, 58);
            // a small breastplate for the icon
            Ui.Shape(rt, 18, 19, 20, 20, Ui.Poly(20, 20, 0, 0, 30, 14, 50, 0, 70, 14, 100, 0, 100, 60, 70, 100, 30, 100, 0, 60), Ui.Gold, null, null, false, "Icon");
            label.transform.SetParent(rt, false);
            label.rectTransform.anchoredPosition = new Vector2(18 + 20 + 10, 0);
            UiParts.Make(rt, Nav, "gear", () => C.OpenArmory(), f =>
            {
                hl.color = f ? Ui.A(Ui.Gold, 0.14f) : Color.clear;
                ring.color = f ? Ui.Gold : Color.clear;
            });
        }

        // Clean single tight drop shadow over the dark scrim (eliminates muddy double-shadow blur)
        static void Soften(Text t)
        {
            var sh = t.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.9f);
            sh.effectDistance = new Vector2(0f, -2f);
        }

        float Cell(float x, float y, string k, string v)
        {
            var val = Ui.Label(Root, v, UiFont.Title, 17, Ui.Bone, 0, 0, 400, 26, TextAnchor.MiddleLeft);
            float w = Mathf.Max(128f, UiParts.Width(val) + 16 + 16 + 3);
            var rt = Ui.Node(Root, "Cell_" + k, x, y + 0, w, 58);
            Enter(rt, UiAnims.WRise(.6f));
            cellIndex++;
            Ui.Box(rt, 0, 0, w, 58, Ui.PanelA(.98f)).transform.SetAsFirstSibling();
            Ui.Frame(rt, 0, 0, w, 58, 1, Ui.Hair);
            Ui.Box(rt, 0, 0, 3, 58, Ui.Acc);
            Ui.Label(rt, k.ToUpperInvariant(), UiFont.Title, 14, Ui.PaleGold, 19, 8, 200, 18, TextAnchor.MiddleLeft, 2.4f);
            val.transform.SetParent(rt, false);
            val.rectTransform.anchoredPosition = new Vector2(19, -28);
            val.rectTransform.sizeDelta = new Vector2(w - 24, 26);
            return w;
        }

        // ---------------- dock ----------------

        /// <summary>
        /// The weapons the row offers, in the Armory's order (<see cref="ArmoryView.OrderWeapons"/>): the starter first, then tier by
        /// tier from common to legendary, so the legendary weapons are always the last cards. Only the phases the stage allows; null is every weapon he owns.
        /// </summary>
        public static List<JsWeapon> OwnedWeapons(SaveData save, string stageId = null)
        {
            var items = new List<GearItem>();
            foreach (var w in JsTables.AllWeapons)
            {
                if (w.Enemy || GameRules.IsWithheld(GearKind.Weapons, w.Id) || !save.owned.weapons.ContainsKey(w.Id)
                    || !GameRules.StageAllows(stageId, GameRules.PhaseOf(w.Id))) continue;
                var it = GameRules.Item(GearKind.Weapons, w.Id);
                if (it != null) items.Add(it);
            }
            var owned = new List<JsWeapon>();
            foreach (var it in ArmoryView.OrderWeapons(items)) owned.Add(it.Weapon);
            return owned;
        }

        void Dock(SaveData save, CampaignStage stage)
        {
            Ui.Grad(Root, 0, 706, 1600, 194, Color.clear, Ui.Sky3, false, Ui.A(Ui.Sky3, .95f));
            Ui.Box(Root, 0, 836, 1600, 64, Ui.A(Ui.Sky3, 0.5f));

            var owned = OwnedWeapons(save, stage.Id);
            string held = GameRules.HeldWeapon(save, stage.Id);

            var head = Ui.Label(Root, owned.Count > 0 ? "CHOOSE WEAPON" : "BARE HANDS", UiFont.Title, 15, Ui.Bone, 56, 788, 300, 18, TextAnchor.MiddleLeft, 4.42f);
            if (owned.Count == 0) BareHands();
            else Weapons(owned, held, UiParts.Width(head, 4.42f));

            UiParts.Brush(Root, Nav, "fight", 1204, 801, 340, 78, "戦", "FIGHT", 30, 34, 10.2f, false, () => C.StartStage());
        }

        /// <summary>Act III with no weapon of the second phase: the row says why there is nothing to choose.</summary>
        void BareHands()
        {
            content = null;
            maxScroll = scroll = 0f;
            var line = Ui.Label(Root, "Your weapons were taken at the toll. You fight with bare hands until you buy a new one.", UiFont.Body, 21, Ui.Bone, 76, 812, 980, 70, TextAnchor.MiddleLeft);
            var plate = Ui.Node(Root, "BareHands", 56, 812, UiParts.Width(line) + 40, 70);
            Ui.Box(plate, 0, 0, plate.sizeDelta.x, 70, Ui.PanelA(0.92f));
            Ui.Frame(plate, 0, 0, plate.sizeDelta.x, 70, 1, Ui.Hair);
            line.transform.SetAsLastSibling();
        }

        void Weapons(List<JsWeapon> owned, string held, float hw)
        {
            var badge = Ui.Node(Root, "Count", 56 + hw + 8, 788, 40, 18);
            Ui.Box(badge, 0, 0, 40, 18, Ui.A(Ui.Acc, 0.3f));
            Ui.Label(badge, owned.Count.ToString(), UiFont.Title, 13, Ui.Bone, 0, 0, 40, 18, TextAnchor.MiddleCenter, 1f);

            float rowY = 812f;
            float contentW = owned.Count * (CardW + CardGap) - CardGap + 4;
            maxScroll = Mathf.Max(0f, contentW - RowW);
            scroll = Mathf.Clamp(scroll, 0f, maxScroll);
            // arrows only when there is something to scroll to
            bool scrolls = maxScroll > 0f;
            left = scrolls ? Arrow(56, rowY, false, () => ScrollBy(-RowW * 0.7f)) : null;
            var viewport = Ui.Node(Root, "Weapons", scrolls ? RowX : 54f, rowY - 6, RowW, 82);
            viewport.gameObject.AddComponent<RectMask2D>();
            content = Ui.Node(viewport, "Content", 0, 0, owned.Count * (CardW + CardGap), 82);
            right = scrolls ? Arrow(RowX + RowW + 8, rowY, true, () => ScrollBy(RowW * 0.7f)) : null;
            for (int i = 0; i < owned.Count; i++) Card(content, owned[i], 2 + i * (CardW + CardGap), 6, held == owned[i].Id);
            ShowScroll();
        }

        void ScrollBy(float dx)
        {
            scroll = Mathf.Clamp(scroll + dx, 0f, maxScroll);
            ShowScroll();
        }

        /// <summary>Puts the row where <see cref="scroll"/> says, and lights the arrows that still have somewhere to go.</summary>
        void ShowScroll()
        {
            if (content != null) content.anchoredPosition = new Vector2(-scroll, 0);
            if (left == null || right == null) return;
            left.Set(scroll > 2f);
            right.Set(scroll < maxScroll - 2f);
            // the arrow just pressed has reached its end: the focus goes to the one that leads back
            if (Nav.Focus == left.Item && !left.Item.interactable) Nav.SetFocus(right.Item.key);
            else if (Nav.Focus == right.Item && !right.Item.interactable) Nav.SetFocus(left.Item.key);
        }

        /// <summary>One end of the weapon row, lit while the row goes on that way.</summary>
        sealed class ScrollArrow
        {
            public NavItem Item;
            public Image Plate;
            public Image[] Edge;
            public PolyLine Chevron;

            public void Set(bool on)
            {
                Item.interactable = on;
                Plate.color = Ui.PanelA(on ? 0.90f : 0.55f);
                foreach (var side in Edge) side.color = on ? Ui.GoldDim : Ui.Hair;
                Chevron.color = on ? Ui.Gold : Ui.A(Ui.Muted, 0.35f);
            }
        }

        ScrollArrow Arrow(float x, float y, bool rightSide, Action onSubmit)
        {
            var rt = Ui.Node(Root, rightSide ? "ArrowR" : "ArrowL", x, y, 34, 70);
            var plate = Ui.Box(rt, 0, 0, 34, 70, Ui.PanelA(0.90f));
            var hl = Ui.Box(rt, 0, 0, 34, 70, Color.clear, "Focus");
            var edge = Ui.Node(rt, "Edge", 0, 0, 34, 70);
            Ui.Frame(edge, 0, 0, 34, 70, 1, Ui.GoldDim);
            float s = rightSide ? -1f : 1f;
            var chev = Ui.Line(rt, new[] { new Vector2(17 + 4 * s, 28), new Vector2(17 - 4 * s, 35), new Vector2(17 + 4 * s, 42) }, 2f, Ui.Gold);
            chev.rectTransform.sizeDelta = new Vector2(34, 70);
            var item = UiParts.Make(rt, Nav, rightSide ? "arrow-r" : "arrow-l", onSubmit, f => hl.color = f ? Ui.A(Ui.Gold, 0.14f) : Color.clear);
            return new ScrollArrow { Item = item, Plate = plate, Edge = edge.GetComponentsInChildren<Image>(), Chevron = chev };
        }

        void Card(Transform parent, JsWeapon w, float x, float y, bool selected)
        {
            var rt = Ui.Node(parent, "Weapon_" + w.Id, x, y, CardW, 70);
            rt.gameObject.AddComponent<RectMask2D>();
            Ui.Box(rt, 0, 0, CardW, 70, Ui.PanelA(0.92f));
            // both looks are there, and one of them shows: equipping another weapon swaps them
            var chosen = Ui.Node(rt, "Chosen", 0, 0, CardW, 70);
            Ui.Grad(chosen, 0, 0, CardW, 70, Ui.A(Ui.Acc, 0.26f), Ui.PanelA(0.94f), false);
            Ui.Diamond(chosen, CardW - 11f, 11f, 7f, Ui.Gold, Ui.Gold, 0f);
            Ui.Frame(chosen, 0, 0, CardW, 70, 1.5f, Ui.Gold);
            var plain = Ui.Node(rt, "Plain", 0, 0, CardW, 70);
            Ui.Frame(plain, 0, 0, CardW, 70, 1, Ui.A(Ui.GoldDim, 0.8f));
            var wash = Ui.Box(rt, 0, 0, CardW, 70, Color.clear, "Focus");
            // the Armory's own picture of the weapon: its render, or the JS drawing for the weapons without one (Shinsen, Raikō no Tachi, ...)
            string tex = GearArt.For(GearKind.Weapons, w.Id).WeaponPicture(w.Id);
            if (tex != null)
            {
                var pic = Ui.Pic(rt, tex, 24, 7, CardW - 48, 33);
                Fit(pic, CardW - 48, 33);
            }
            else if (GameRules.PhaseOf(w.Id) == WeaponPhase.Second)
                GearArt.Silhouette(rt, w.Id, 24, 7, CardW - 48, 33);
            else
            {
                string k;
                if (!WeaponKanji.TryGetValue(w.Id, out k)) k = w.Name.Length > 0 ? w.Name.Substring(0, 1) : "?";
                Ui.Label(rt, k, k.Length > 0 && k[0] > 0x2E80 ? UiFont.Mincho : UiFont.Title, 26, Ui.Gold, 0, 2, CardW, 44, TextAnchor.MiddleCenter);
            }
            var rule = Ui.Box(rt, 10, 45, CardW - 20, 1, Ui.Hair);
            var name = Ui.Label(rt, Clean(w.Name).ToUpperInvariant(), UiFont.Title, 13, Ui.Bone, 4, 48, CardW - 8, 18, TextAnchor.MiddleCenter, 0.78f);
            void Select(bool on)
            {
                chosen.gameObject.SetActive(on);
                plain.gameObject.SetActive(!on);
                rule.color = on ? Ui.GoldDim : Ui.Hair;
                name.color = on ? Ui.Gold : Ui.Bone;
            }
            Select(selected);
            string id = w.Id;
            cards.Add((id, Select));
            float cardX = x;
            var lift = UiFocusTween.On(rt, .16f, v =>
            {
                UiOffsets.Of(rt).SetFocus(new Vector2(0f, 3f * v));
                wash.color = Ui.A(Ui.Gold, 0.10f * v);
            });
            UiParts.Make(rt, Nav, "weapon:" + id, () => C.EquipWeapon(id), f =>
            {
                lift.Set(f);
                if (f) KeepVisible(cardX);
            });
        }

        // the row scrolls so the focused card is always inside the window
        void KeepVisible(float cardX)
        {
            if (content == null) return;
            float lo = cardX - 24f, hi = cardX + CardW + 24f;
            if (lo < scroll) scroll = Mathf.Clamp(lo, 0f, maxScroll);
            else if (hi > scroll + RowW) scroll = Mathf.Clamp(hi - RowW, 0f, maxScroll);
            ShowScroll();
        }

        static void Fit(RawImage pic, float w, float h)
        {
            var t = pic.texture;
            if (t == null) return;
            float k = Mathf.Min(w / t.width, h / t.height);
            float iw = t.width * k, ih = t.height * k;
            pic.rectTransform.anchoredPosition += new Vector2((w - iw) / 2f, -(h - ih) / 2f);
            pic.rectTransform.sizeDelta = new Vector2(iw, ih);
        }

        static string Clean(string s)
        {
            var sb = new StringBuilder();
            foreach (char c in s) if (c >= 32) sb.Append(c);
            return sb.ToString();
        }
    }
}
