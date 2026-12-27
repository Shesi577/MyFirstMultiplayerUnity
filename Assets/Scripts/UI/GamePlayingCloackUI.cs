using UnityEngine;
using UnityEngine.UI;

public class GamePlayingCloackUI : MonoBehaviour
{
    [SerializeField] private Image timerImage;

    private float shownFill = -1f;

    private void Update()
    {
        if (timerImage == null || KitchenGameManager.Instance == null) return;

        // The clock freezes while the kitchen is rearranged, so only touch the image when it moves:
        // every fillAmount write dirties the canvas and forces a rebuild.
        float fill = KitchenGameManager.Instance.GetGamePlayingTimerNormalized();
        if (Mathf.Abs(fill - shownFill) < 0.0005f) return;

        shownFill = fill;
        timerImage.fillAmount = fill;
    }
}
