using UnityEngine;
using UnityEngine.UIElements;

namespace GravityCourier
{
    /// Toàn bộ giao diện (UI Toolkit). Chỉ hiển thị và báo lại cho Game khi bấm nút.
    public sealed class GameUI : MonoBehaviour
    {
        Game game;
        PanelSettings settings;
        VisualElement root, hud, overlay, hint;
        VisualElement fuelFill;
        Label levelLabel;
        Image[] packageIcons;
        Sprite star, starEmpty;

        public PanelSettings Settings => settings;

        public void Init(Game owner)
        {
            game = owner;
            star = ToonStage.Load("star");
            starEmpty = ToonStage.Load("star_empty");

            settings = ScriptableObject.CreateInstance<PanelSettings>();
            settings.themeStyleSheet = Resources.Load<ThemeStyleSheet>("UITheme");
            settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            settings.referenceResolution = new Vector2Int(1920, 1080);
            settings.match = 0.5f;

            var holder = new GameObject("UI");
            holder.SetActive(false);
            var document = holder.AddComponent<UIDocument>();
            document.panelSettings = settings;
            holder.SetActive(true);

            root = document.rootVisualElement;
            root.styleSheets.Add(Resources.Load<StyleSheet>("GameUI"));
            root.style.unityFontDefinition = new StyleFontDefinition(Resources.Load<Font>("Toon/Nunito-Black"));
            root.pickingMode = PickingMode.Ignore;

            BuildHud();
            overlay = Element(root, "screen");
            overlay.pickingMode = PickingMode.Ignore;
        }

        /// Chuột đang nằm trên nút hay bảng thì không tính là bắt đầu ngắm.
        public bool PointerOverUI(Vector2 screenPosition)
        {
            var flipped = new Vector2(screenPosition.x, Screen.height - screenPosition.y);
            return root.panel.Pick(RuntimePanelUtils.ScreenToPanel(root.panel, flipped)) != null;
        }

        public void UpdateHud(int collected, float fuel)
        {
            for (int i = 0; i < packageIcons.Length; i++)
                packageIcons[i].EnableInClassList("icon--empty", (collected & (1 << i)) == 0);
            fuelFill.style.width = Length.Percent(fuel * 100f);
        }

        public void ShowHint(bool visible) => hint.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;

        public void ShowGame(int index)
        {
            overlay.Clear();
            hud.style.display = DisplayStyle.Flex;
            levelLabel.text = $"Màn {index + 1} · {Level.All[index].Name}";
        }

        public void ShowMenu()
        {
            hud.style.display = DisplayStyle.None;
            VisualElement screen = NewScreen(false);
            Icon(screen, ToonStage.Load("logo"), "logo");
            Text(screen, "Giao hàng giữa các vì sao", "subtitle");
            Button(screen, "CHƠI", () => game.PlayNext(), true);
            Button(screen, "Chọn màn", ShowLevels);
            Button(screen, "Thoát", () => game.Quit());
            VisualElement corner = Element(screen, "corner");
            SoundButtons(corner);
        }

        public void ShowLevels()
        {
            hud.style.display = DisplayStyle.None;
            VisualElement screen = NewScreen(true);
            Text(screen, "Chọn màn", "heading");
            VisualElement row = Element(screen, "row");
            for (int i = 0; i < Level.All.Length; i++)
            {
                int index = i;
                Button card = Button(row, "", () => game.StartLevel(index));
                card.AddToClassList("level-card");
                card.SetEnabled(Progress.Unlocked(i));
                Text(card, (i + 1).ToString(), "level-number");
                Text(card, Level.All[i].Name, "level-name");
                if (Progress.Unlocked(i)) Stars(card, Mathf.Max(0, Progress.Stars(i)), true);
                else Icon(card, ToonStage.Load("icon_lock"), "lock");
            }
            Button(screen, "Quay lại", ShowMenu);
        }

        public void ShowPause()
        {
            VisualElement card = Element(NewScreen(true), "card");
            Text(card, "Tạm dừng", "heading");
            Button(card, "Tiếp tục", () => game.Resume(), true);
            Button(card, "Chơi lại", () => game.Restart());
            Button(card, "Menu chính", () => game.ToMenu());
            SoundButtons(Element(card, "row"));
        }

        public void ShowResult(FlightResult result, int packages, bool lastLevel)
        {
            bool won = result == FlightResult.Delivered;
            VisualElement card = Element(NewScreen(true), "card");
            string title = !won ? (result == FlightResult.Crashed ? "Rơi mất hàng!" : "Lạc trong vũ trụ!")
                : packages == 3 ? (lastLevel ? "Hoàn thành mọi đơn!" : "Hoàn hảo!") : "Đã giao hàng!";
            Text(card, title, "heading");
            if (won)
            {
                Stars(card, packages, false);
                Text(card, $"Nhặt được {packages}/3 bưu kiện", "body");
            }
            else Text(card, result == FlightResult.Crashed ? "Canh lại góc phóng rồi thử lần nữa nhé." : "Thử giảm lực phóng xem sao.", "body");

            VisualElement row = Element(card, "row");
            Button(row, "Chơi lại", () => game.Restart(), !won);
            if (won && !lastLevel) Button(row, "Màn tiếp", () => game.NextLevel(), true);
            Button(card, "Menu chính", () => game.ToMenu());
        }

        void BuildHud()
        {
            hud = Element(root, "screen");
            hud.pickingMode = PickingMode.Ignore;
            VisualElement bar = Element(hud, "topbar");
            bar.pickingMode = PickingMode.Ignore;

            VisualElement left = Element(bar, "row");
            levelLabel = Text(Element(left, "pill"), "", null);
            VisualElement bag = Element(left, "pill");
            packageIcons = new Image[3];
            for (int i = 0; i < packageIcons.Length; i++) packageIcons[i] = Icon(bag, ToonStage.Load("parcel"), "icon");
            VisualElement gauge = Element(left, "pill");
            Text(gauge, "Phản lực", null);
            fuelFill = Element(Element(gauge, "fuel"), "fuel-fill");

            VisualElement right = Element(bar, "row");
            RoundButton(right, "icon_replay", () => game.Restart());
            RoundButton(right, "icon_pause", () => game.Pause());

            hint = Text(hud, "Kéo ngược như bắn ná rồi thả  ·  A/D: phản lực  ·  R: chơi lại  ·  Esc: tạm dừng", "hint");
        }

        VisualElement NewScreen(bool dim)
        {
            overlay.Clear();
            VisualElement screen = Element(overlay, "screen");
            screen.AddToClassList("center");
            if (dim) screen.AddToClassList("dim");
            screen.AddToClassList("screen--enter");
            screen.schedule.Execute(() => screen.RemoveFromClassList("screen--enter")).StartingIn(20);
            return screen;
        }

        void Stars(VisualElement parent, int earned, bool small)
        {
            VisualElement row = Element(parent, "row");
            for (int i = 0; i < 3; i++)
            {
                bool lit = i < earned;
                Image image = Icon(row, lit && small ? star : starEmpty, small ? "star--small" : "star");
                if (small) continue;
                if (i == 1) image.AddToClassList("star--middle");
                if (!lit) continue;
                // sao sáng lần lượt, mỗi sao một nốt cao dần
                int order = i;
                image.schedule.Execute(() =>
                {
                    image.sprite = star;
                    image.AddToClassList("star--pop");
                    image.schedule.Execute(() => image.RemoveFromClassList("star--pop")).StartingIn(140);
                    Sound.Play("star", 0.6f, 0f, order * 2f);
                }).StartingIn(350 + 300 * i);
            }
        }

        static VisualElement Element(VisualElement parent, string className)
        {
            var element = new VisualElement();
            element.AddToClassList(className);
            parent.Add(element);
            return element;
        }

        static Label Text(VisualElement parent, string text, string className)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            if (className != null) label.AddToClassList(className);
            parent.Add(label);
            return label;
        }

        static Image Icon(VisualElement parent, Sprite sprite, string className)
        {
            var image = new Image { sprite = sprite, pickingMode = PickingMode.Ignore };
            image.AddToClassList(className);
            parent.Add(image);
            return image;
        }

        static void SoundButtons(VisualElement parent)
        {
            Toggle(parent, "icon_music", () => Sound.MusicOn, on => Sound.MusicOn = on);
            Toggle(parent, "icon_sound", () => Sound.EffectsOn, on => Sound.EffectsOn = on);
        }

        static void Toggle(VisualElement parent, string icon, System.Func<bool> get, System.Action<bool> set)
        {
            Image image = null;
            void Refresh() => image.sprite = ToonStage.Load(get() ? icon : icon + "_off");
            image = RoundButton(parent, icon, () => { set(!get()); Refresh(); });
            Refresh();
        }

        static Image RoundButton(VisualElement parent, string icon, System.Action clicked)
        {
            Button button = Button(parent, "", clicked);
            button.AddToClassList("button--round");
            return Icon(button, ToonStage.Load(icon), "button-icon");
        }

        static Button Button(VisualElement parent, string text, System.Action clicked, bool primary = false)
        {
            var button = new Button(() => { clicked(); Sound.Play("click", 0.6f); }) { text = text, focusable = false };
            button.RemoveFromClassList("unity-button");
            button.AddToClassList("button");
            if (primary) button.AddToClassList("button--primary");
            parent.Add(button);
            return button;
        }
    }
}
