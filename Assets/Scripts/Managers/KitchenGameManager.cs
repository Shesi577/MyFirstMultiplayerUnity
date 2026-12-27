using System;
using UnityEngine;

public class KitchenGameManager : MonoBehaviour
{

    public static KitchenGameManager Instance { get; private set; }

    public EventHandler OnStateChanged;
    public EventHandler OnGamePaused;
    public EventHandler OnGameUnpaused;

    private enum State
    {
        WaitingToStart,
        CountdownToStart,
        GamePlaying,
        GameOver,
    }

    private State state;
    private float waitingToStartTimer = 1f;
    private float countdownToStartTimer = 3f;
    private float gamePlayingTimerMax = 30f;
    public float gamePlayingTimer;
    private bool isGamePaused = false;
    private bool rearranging;


    private void Awake()
    {
        // Every round is a little longer, so the rising targets stay fair.
        gamePlayingTimerMax = KitchenProgress.ShiftSeconds;
        gamePlayingTimer = gamePlayingTimerMax;

        KitchenProgress.ResetScore();

        Instance = this;
        state = State.WaitingToStart;
    }

    private void Start()
    {
        GameInput.Instance.OnPauseAction += GameInput_Instance_OnPauseAction;
    }

    /// <summary>True while the counter screen is open and the shift clock is frozen.</summary>
    public bool IsRearranging => rearranging;

    /// <summary>
    /// The clock stops while the player rearranges the kitchen, so planning never costs a round.
    /// Only the shift timer freezes - the world keeps rendering, so dragging stays smooth.
    /// </summary>
    public void SetRearranging(bool value)
    {
        rearranging = value;
        if (!value) return;

        // Leaving the panel open into the last second would soft-lock the round.
        if (gamePlayingTimer < 0.05f) gamePlayingTimer = 0.05f;
    }

    private void GameInput_Instance_OnPauseAction(object sender, EventArgs e)
    {
        TogglePauseGame();
    }

    private void Update()
    {
        switch (state)
        {
            case State.WaitingToStart:
                waitingToStartTimer -= Time.deltaTime;
                if(waitingToStartTimer < 0f)
                {
                    state = State.CountdownToStart;
                    OnStateChanged?.Invoke(this, EventArgs.Empty);
                }
                break;
            case State.CountdownToStart:
                countdownToStartTimer -= Time.deltaTime;
                if (countdownToStartTimer < 0f)
                {
                    state = State.GamePlaying;
                    OnStateChanged?.Invoke(this, EventArgs.Empty);
                }
                break;
            case State.GamePlaying:
                // Rearranging does not burn shift time.
                if (rearranging) break;

                gamePlayingTimer -= Time.deltaTime;
                if (gamePlayingTimer < 0f)
                {
                    state = State.GameOver;
                    // Bank the result before the UI reacts, so the card reads the finished round.
                    KitchenProgress.FinishRound();
                    OnStateChanged?.Invoke(this, EventArgs.Empty);
                }
                break;
        }
    }

    public bool IsGamePLaying()
    {
        return state == State.GamePlaying;
    }
    public bool IsCountDownToStartActive()
    {
        return state == State.CountdownToStart;
    }
    public bool IsGameOver()
    {
        return state == State.GameOver;
    }

    public float GetCountdownToStartTimer()
    {
        return countdownToStartTimer;
    }

    public float GetGamePlayingTimerMax()
    {
        return gamePlayingTimerMax;
    }

    public float GetGamePlayingTimerNormalized()
    {
        return 1 - (gamePlayingTimer / gamePlayingTimerMax);
    }

    public void TogglePauseGame()
    {
        isGamePaused = !isGamePaused;
        if (isGamePaused)
        {
            Time.timeScale = 0f;
            OnGamePaused?.Invoke(this, EventArgs.Empty);
        }
        else
        {
            Time.timeScale = 1f;
            OnGameUnpaused?.Invoke(this, EventArgs.Empty);
        }
    }
}
