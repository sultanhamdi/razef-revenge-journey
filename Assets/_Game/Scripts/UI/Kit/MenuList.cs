using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Razef.UI
{
    /// <summary>
    /// Keyboard + mouse selection over <see cref="items"/>: the main axis moves (wrapping, skipping hidden or disabled
    /// rows), the other axis adjusts the selected row (steppers, sliders), Submit activates it, hover selects.
    /// The owner calls <see cref="Tick"/> with its <see cref="UiInput"/>, so only the top-most list reacts.
    /// </summary>
    public class MenuList : MonoBehaviour
    {
        public List<MenuItemView> items = new List<MenuItemView>();
        public bool horizontal;
        public bool selectFirstOnEnable = true;

        MenuCursor cursor;
        int cursorCount = -1;
        readonly HashSet<MenuItemView> hooked = new HashSet<MenuItemView>();

        public MenuItemView Selected
        {
            get
            {
                Ensure();
                int i = cursor.Index;
                return i >= 0 && i < items.Count ? items[i] : null;
            }
        }

        void OnEnable()
        {
            if (selectFirstOnEnable) SelectFirst();
        }

        void OnDestroy()
        {
            foreach (var item in hooked)
                if (item != null) item.Hovered -= OnHovered;
            hooked.Clear();
        }

        public void SelectFirst()
        {
            Ensure();
            cursor.First();
            Refresh();
        }

        public void Select(MenuItemView item)
        {
            Ensure();
            int before = cursor.Index;
            cursor.Set(items.IndexOf(item));
            Refresh();
            if (cursor.Index != before) PlaySound(l => l.uiMove);
        }

        /// <summary>Moves along the list: +1 = next row (down, or right when horizontal).</summary>
        public void Step(int delta)
        {
            Ensure();
            int before = cursor.Index;
            cursor.Move(delta);
            Refresh();
            if (cursor.Index != before) PlaySound(l => l.uiMove);
        }

        public void Adjust(int dir)
        {
            var item = Selected;
            if (item == null || !item.Available) return;
            item.Adjust(dir);
            PlaySound(l => l.uiMove);
        }

        public void Submit()
        {
            var item = Selected;
            if (item == null || !item.Available) return;
            PlaySubmitSound();
            item.Activate();
        }

        /// <summary>Also played by a row clicked with the mouse (that path skips <see cref="Submit"/>).</summary>
        public static void PlaySubmitSound() => PlaySound(l => l.uiSubmit);

        static void PlaySound(System.Func<Razef.Audio.AudioLibrary, Razef.Audio.SoundSet> pick)
        {
            var lib = Razef.Audio.GameAudio.Library;
            if (lib != null) Razef.Audio.GameAudio.Play(pick(lib));
        }

        public void Tick(UiInput input)
        {
            if (input == null) return;
            // A clicked slider/arrow becomes uGUI's selection, and the input module would then move it on the
            // same arrow press this list handles. Keep uGUI's selection empty so each press counts once.
            var es = EventSystem.current;
            if (es != null && es.currentSelectedGameObject != null) es.SetSelectedGameObject(null);
            int main = horizontal ? input.NavigateX() : -input.NavigateY();
            int cross = horizontal ? input.NavigateY() : input.NavigateX();
            if (main != 0) Step(main);
            else if (cross != 0) Adjust(cross);
            if (input.SubmitPressed) Submit();
        }

        /// <summary>Restyles every row (call after showing/hiding rows).</summary>
        public void Refresh()
        {
            Ensure();
            if (cursor.Index >= 0 && !items[cursor.Index].Available) cursor.First();
            for (int i = 0; i < items.Count; i++)
                if (items[i] != null) items[i].SetSelected(i == cursor.Index);
        }

        void OnHovered(MenuItemView item) => Select(item);

        void Ensure()
        {
            if (cursor == null || cursorCount != items.Count)
            {
                cursor = new MenuCursor(items.Count, i => items[i] != null && items[i].Available);
                cursorCount = items.Count;
            }
            foreach (var item in items)
                if (item != null && hooked.Add(item)) item.Hovered += OnHovered;
        }
    }
}
