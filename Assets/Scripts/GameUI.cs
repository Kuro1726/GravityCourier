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
        Sprite starSprite, packageSprite, parcelSprite;

        public PanelSettings Settings => settings;

        public void Init(Game owner)
        {
            game = owner;
            starSprite = Art.Star();
            packageSprite = Art.Package();
            parcelSprite = ToonArt.Parcel();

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
            root.style.unityFontDefinition = new StyleFontDefinition(Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));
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

        /// Đổi phong cách của cả giao diện theo màn đang nạp.
        public void SetToon(bool toon)
        {
            root.EnableInClassList("toon", toon);
            foreach (Image icon in packageIcons) icon.sprite = toon ? parcelSprite : packageSprite;
        }

        public void ShowGame(int index)
        {
            overlay.Clear();
            hud.style.display = DisplayStyle.Flex;
            levelLabel.text = $"Màn {index + 1} · {Level.All[index].Name}";
        }

        public void ShowMenu()
        {
            hud.style.display = DisplayStyle.None;
            VisualElement screen = NewScreen(true);
            Text(screen, "BƯU TÁ TRỌNG LỰC", "title");
            Text(screen, "Giao hàng giữa các vì sao", "subtitle");
            Button(screen, "CHƠI", () => game.PlayNext(), true);
            Button(screen, "Chọn màn", ShowLevels);
            Button(screen, "Thoát", () => game.Quit());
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
                else Text(card, "Chưa mở", "level-name");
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
            else Text(card, result == FlightResult.Crashed ? "Tránh các hành tinh đỏ nhé." : "Thử giảm lực phóng xem sao.", "body");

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
            for (int i = 0; i < packageIcons.Length; i++) packageIcons[i] = Icon(bag, packageSprite, "icon");
            VisualElement gauge = Element(left, "pill");
            Text(gauge, "Phản lực", null);
            fuelFill = Element(Element(gauge, "fuel"), "fuel-fill");

            VisualElement right = Element(bar, "row");
            Button(right, "R", () => game.Restart()).AddToClassList("button--round");
            Button(right, "II", () => game.Pause()).AddToClassList("button--round");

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
                Image image = Icon(row, starSprite, small ? "star--small" : "star");
                if (!small && i == 1) image.AddToClassList("star--middle");
                image.tintColor = i < earned ? new Color(1f, 0.8f, 0.2f) : new Color(0.25f, 0.28f, 0.45f);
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

        static Button Button(VisualElement parent, string text, System.Action clicked, bool primary = false)
        {
            var button = new Button(clicked) { text = text, focusable = false };
            button.RemoveFromClassList("unity-button");
            button.AddToClassList("button");
            if (primary) button.AddToClassList("button--primary");
            parent.Add(button);
            return button;
        }
    }
}
