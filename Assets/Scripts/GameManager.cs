using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class GameManager : MonoBehaviour
{
    [SerializeField] GameObject gameOverScreen;
    public KillerDollAI killerDoll;
    private PlayerCam playerCam;
    private PlayerMovement playerMovement;
    private TMP_Text endGameText;
    private bool gameEnded;

    void Start()
    {
        TMP_Text[] screenTexts = gameOverScreen.GetComponentsInChildren<TMP_Text>(true);
        for (int i = 0; i < screenTexts.Length; i++)
        {
            if (screenTexts[i].gameObject.name == "GameOverText")
            {
                endGameText = screenTexts[i];
                break;
            }
        }

        if (endGameText == null)
        {
            Debug.LogError("GameOverScreen must contain a TMP_Text named GameOverText.", this);
        }

        gameOverScreen.SetActive(false);
        killerDoll = GameObject.FindGameObjectWithTag("TheDoll").GetComponent<KillerDollAI>();
        playerCam = FindFirstObjectByType<PlayerCam>();
        playerMovement = FindFirstObjectByType<PlayerMovement>();
    }

    void Update()
    {
        if (killerDoll.isPlayerDead && !gameEnded)
        {
            ShowGameOver();
        }
    }

    void ShowGameOver()
    {
        ShowEndScreen("GAME OVER");
    }

    public void ShowVictory()
    {
        if (gameEnded)
        {
            return;
        }

        if (killerDoll != null)
        {
            killerDoll.enabled = false;
        }

        ShowEndScreen("YOU WIN!");
    }

    private void ShowEndScreen(string message)
    {
        if (gameEnded)
        {
            return;
        }

        gameEnded = true;
        if (endGameText != null)
        {
            endGameText.text = message;
        }

        gameOverScreen.SetActive(true);
        if (playerCam != null)
        {
            playerCam.enabled = false;
        }

        if (playerMovement != null)
        {
            playerMovement.enabled = false;
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void Restart()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        SceneManager.LoadScene("FinalScene");
    }
}
