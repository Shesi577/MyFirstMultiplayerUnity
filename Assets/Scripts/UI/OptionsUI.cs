using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;

public class OptionsUI : MonoBehaviour
{
    public static OptionsUI Instance { get; private set; }

    [Header("Tabs")]
    [SerializeField] private Button audioTabButton;
    [SerializeField] private Button otherTabButton;
    [SerializeField] private GameObject audioPanel;
    [SerializeField] private GameObject otherPanel;
    [SerializeField] private Color tabActiveColor = Color.white;
    [SerializeField] private Color tabInactiveColor = new Color(0.6f, 0.6f, 0.6f);

    [Header("Audio")]
    [SerializeField] private Slider soundSlider;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private TextMeshProUGUI soundText;
    [SerializeField] private TextMeshProUGUI musicText;

    [Header("Other / Keybindings")]
    [SerializeField] private Button closeButton;
    [SerializeField] private Button moveUpButton;
    [SerializeField] private Button moveDownButton;
    [SerializeField] private Button moveRightButton;
    [SerializeField] private Button moveLeftButton;
    [SerializeField] private Button interactButton;
    [SerializeField] private Button interactALTButton;
    [SerializeField] private Button pauseButton;
    [SerializeField] private TextMeshProUGUI moveUpText;
    [SerializeField] private TextMeshProUGUI moveDownText;
    [SerializeField] private TextMeshProUGUI moveRightText;
    [SerializeField] private TextMeshProUGUI moveLeftText;
    [SerializeField] private TextMeshProUGUI interactText;
    [SerializeField] private TextMeshProUGUI interactALTText;
    [SerializeField] private TextMeshProUGUI pauseText;
    [SerializeField] private Transform pressToRebindKeyTransform;
    [SerializeField] private GamePauseUI gamePauseUI;

    private Action onCloseButtonAction;

    private enum TabType { Audio, Other }

    private void Awake()
    {
        Instance = this;

        // Вкладки
        audioTabButton.onClick.AddListener(() => ShowTab(TabType.Audio));
        otherTabButton.onClick.AddListener(() => ShowTab(TabType.Other));

        // Other / Keybindings
        closeButton.onClick.AddListener(() =>
        {
            Hide();
            gamePauseUI.Show();
            onCloseButtonAction();
        });

        moveUpButton.onClick.AddListener(() => { RebindBinding(GameInput.Binding.Move_Up); });
        moveDownButton.onClick.AddListener(() => { RebindBinding(GameInput.Binding.Move_Down); });
        moveRightButton.onClick.AddListener(() => { RebindBinding(GameInput.Binding.Move_Right); });
        moveLeftButton.onClick.AddListener(() => { RebindBinding(GameInput.Binding.Move_Left); });
        interactButton.onClick.AddListener(() => { RebindBinding(GameInput.Binding.Interact); });
        interactALTButton.onClick.AddListener(() => { RebindBinding(GameInput.Binding.InteractALT); });
        pauseButton.onClick.AddListener(() => { RebindBinding(GameInput.Binding.Pause); });
    }

    private void Start()
    {
        soundSlider.value = 5;
        musicSlider.value = 5;

        SetupSliders();
        UpdateVisual();
        ShowTab(TabType.Audio); // при открытии сразу Audio
        Hide();
        HidePressToRebindKey();
    }

    // ======================== TABS ========================
    private void ShowTab(TabType tab)
    {
        audioPanel.SetActive(tab == TabType.Audio);
        otherPanel.SetActive(tab == TabType.Other);

        SetTabColor(audioTabButton, tab == TabType.Audio);
        SetTabColor(otherTabButton, tab == TabType.Other);
    }

    private void SetTabColor(Button button, bool active)
    {
        if (button == null) return;
        var colors = button.colors;
        colors.normalColor = active ? tabActiveColor : tabInactiveColor;
        button.colors = colors;
    }

    // ======================== AUDIO ========================
    private void SetupSliders()
    {
        soundSlider.onValueChanged.AddListener(_ => UpdateVisual());
        musicSlider.onValueChanged.AddListener(_ => UpdateVisual());
    }

    // ======================== VISUAL ========================
    public void UpdateVisual()
    {
        soundText.text = $"Sound volume: {soundSlider.value}";
        musicText.text = $"Music volume: {musicSlider.value}";

        moveUpText.text = GameInput.Instance.GetBindingText(GameInput.Binding.Move_Up);
        moveDownText.text = GameInput.Instance.GetBindingText(GameInput.Binding.Move_Down);
        moveRightText.text = GameInput.Instance.GetBindingText(GameInput.Binding.Move_Right);
        moveLeftText.text = GameInput.Instance.GetBindingText(GameInput.Binding.Move_Left);
        interactText.text = GameInput.Instance.GetBindingText(GameInput.Binding.Interact);
        interactALTText.text = GameInput.Instance.GetBindingText(GameInput.Binding.InteractALT);
        pauseText.text = GameInput.Instance.GetBindingText(GameInput.Binding.Pause);
    }

    // ======================== SHOW / HIDE ========================
    public void Show(Action onCloseButtonAction)
    {
        this.onCloseButtonAction = onCloseButtonAction;
        ShowTab(TabType.Audio); // при открытии всегда Audio
        gameObject.SetActive(true);
    }

    private void Hide()
    {
        gameObject.SetActive(false);
    }

    // ======================== KEYBINDING ========================
    private void RebindBinding(GameInput.Binding binding)
    {
        ShowPressToRebindKey();
        GameInput.Instance.RebindingBinding(binding, () =>
        {
            HidePressToRebindKey();
            UpdateVisual();
        });
    }

    private void ShowPressToRebindKey()
    {
        pressToRebindKeyTransform.gameObject.SetActive(true);
    }

    private void HidePressToRebindKey()
    {
        pressToRebindKeyTransform.gameObject.SetActive(false);
    }
}