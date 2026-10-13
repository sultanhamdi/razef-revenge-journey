using System;
using System.Collections.Generic;
using System.Linq;
using Razef.Core;
using Razef.Progression;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Razef.UI
{
    /// <summary>Safe Room / MathGate panel (design doc §5): pauses the game, shows the threat estimate and up to four
    /// cards (keys 1–4 or click) plus the "Tetap Tangan Kosong" button while unarmed.</summary>
    public class ChoicePanelView : MonoBehaviour
    {
        public GameObject root;
        public TMP_Text titleText;
        public TMP_Text threatText;
        public ChoiceCardView[] cards = new ChoiceCardView[0];
        public Button keepUnarmedButton;

        readonly List<ChoiceOption> cardOptions = new List<ChoiceOption>();
        ChoiceOption keepOption;
        Action<ChoiceOption> onPick;
        ModalStack modals;

        public bool IsOpen => root.activeSelf;

        public void Bind(ModalStack modalStack) => modals = modalStack;

        /// <summary>Keys only reach the panel while it is the top modal (not under the pause menu).</summary>
        bool HasFocus => IsOpen && (modals == null || modals.Top == (object)this);

        void Awake()
        {
            keepUnarmedButton.onClick.AddListener(() => { if (keepOption != null) Pick(keepOption); });
            root.SetActive(false);
        }

        public void Show(ChoiceRequest request, PlayerBuild build, Action<ChoiceOption> pick)
        {
            onPick = pick;
            titleText.text = request.Title;
            threatText.text = request.Threat;
            threatText.gameObject.SetActive(!string.IsNullOrEmpty(request.Threat));

            cardOptions.Clear();
            cardOptions.AddRange(request.Options.Where(o => o.Kind != ChoiceKind.KeepUnarmed).Take(cards.Length));
            keepOption = request.Options.FirstOrDefault(o => o.Kind == ChoiceKind.KeepUnarmed);

            for (int i = 0; i < cards.Length; i++)
            {
                bool used = i < cardOptions.Count;
                cards[i].gameObject.SetActive(used);
                if (used)
                {
                    var option = cardOptions[i];
                    cards[i].Set(i, option, build, () => Pick(option));
                }
            }
            keepUnarmedButton.gameObject.SetActive(keepOption != null);

            root.SetActive(true);
            if (modals != null) modals.Open(this);
            else Time.timeScale = 0f;
        }

        /// <summary>Same as pressing key <paramref name="index"/> + 1; used by scripted checks.</summary>
        public void DebugPick(int index)
        {
            if (HasFocus && index >= 0 && index < cardOptions.Count) Pick(cardOptions[index]);
        }

        void Update()
        {
            if (!HasFocus) return;
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame) DebugPick(0);
            else if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame) DebugPick(1);
            else if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame) DebugPick(2);
            else if (keyboard.digit4Key.wasPressedThisFrame || keyboard.numpad4Key.wasPressedThisFrame) DebugPick(3);
        }

        void Pick(ChoiceOption option)
        {
            if (!HasFocus) return;
            root.SetActive(false);
            if (modals != null) modals.Close(this);
            else Time.timeScale = 1f;
            var callback = onPick;
            onPick = null;
            callback?.Invoke(option);
        }
    }
}
