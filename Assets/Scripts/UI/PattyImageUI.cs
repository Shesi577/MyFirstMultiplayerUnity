
using UnityEngine;
using UnityEngine.UI;

public class PattyImageUI : MonoBehaviour
{
    [SerializeField] private GameObject stoveCounterGameObject;
    [SerializeField] private Image pattyImage;

    [Header("Patty Sprites")]
    [SerializeField] private Sprite friedSprite;
    [SerializeField] private Sprite rawSprite;
    [SerializeField] private Sprite burnedSprite;

    private StoveCounter stoveCounter;

    private void Start()
    {
        stoveCounter = stoveCounterGameObject.GetComponent<StoveCounter>();

        stoveCounter.OnStateChanged += StoveCounter_OnStateChanged;

        pattyImage.gameObject.SetActive(false);
    }

    private void StoveCounter_OnStateChanged(object sender, StoveCounter.OnStateChangedEventArgs e)
    {
        switch (e.state)
        {
            case StoveCounter.State.Idle:
                pattyImage.gameObject.SetActive(false);
                break;

            case StoveCounter.State.Frying:
                pattyImage.sprite = rawSprite;
                pattyImage.gameObject.SetActive(true);
                break;

            case StoveCounter.State.Fried:
                pattyImage.sprite = friedSprite;
                pattyImage.gameObject.SetActive(true);
                break;

            case StoveCounter.State.Burned:
                pattyImage.sprite = burnedSprite;
                pattyImage.gameObject.SetActive(true);
                break;
        }
    }

    private void OnDestroy()
    {
        if (stoveCounter != null)
        {
            stoveCounter.OnStateChanged -= StoveCounter_OnStateChanged;
        }
    }
}
