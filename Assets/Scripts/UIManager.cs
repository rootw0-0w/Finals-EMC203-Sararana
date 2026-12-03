using TMPro;
using UnityEngine;
using UnityEngine.UI;

//shows the health bar + timer, and the win/lose panels
public class UIManager : MonoBehaviour
{
    [Header("Source")]
    public EnhancedMeshGenerator generator;

    [Header("Gameplay UI")]
    public Image healthBar;
    public int maxLives = 10;
    public float hpSmoothSpeed = 8f;

    public TMP_Text timerText;

    [Header("End Game Panels")]
    public GameObject winPanel;
    public GameObject losePanel;

    private float elapsed;
    private bool finished;
    private int lastTenths = -1;

    void Start()
    {
        if (generator == null) generator = FindFirstObjectByType<EnhancedMeshGenerator>();

        if (healthBar != null)
        {
            healthBar.fillMethod = Image.FillMethod.Horizontal;
            healthBar.fillOrigin = (int)Image.OriginHorizontal.Left;
            healthBar.fillAmount = 1f;
        }

        if (winPanel != null) winPanel.SetActive(false);
        if (losePanel != null) losePanel.SetActive(false);
    }

    void Update()
    {
        if (generator == null) return;

        PlayerController player = generator.Player;
        if (player == null) return;

        UpdateTimer(player);
        UpdateHealth(player);
        CheckEndGame(player);
    }

    private void UpdateTimer(PlayerController player)
    {
        //timers stops when game is over
        if (!finished && !player.IsDead && !player.ReachedGoal)
            elapsed += Time.deltaTime;

        if (timerText == null) return;

        //only rebuild the text when the number changes
        int tenths = (int)(elapsed * 10f);
        if (tenths == lastTenths) return;

        lastTenths = tenths;
        timerText.text = elapsed.ToString("0.0") + "s";
    }

    private void UpdateHealth(PlayerController player)
    {
        if (healthBar == null) return;

        float target = Mathf.Clamp01((float)player.Lives / Mathf.Max(1, maxLives));
        float t = 1f - Mathf.Exp(-hpSmoothSpeed * Time.deltaTime);
        healthBar.fillAmount = Mathf.Lerp(healthBar.fillAmount, target, t);
    }

    private void CheckEndGame(PlayerController player)
    {
        if (finished) return;

        if (player.IsDead)
        {
            finished = true;
            if (losePanel != null) losePanel.SetActive(true);
        }
        else if (player.ReachedGoal)
        {
            finished = true;
            if (winPanel != null) winPanel.SetActive(true);
        }
    }
}
