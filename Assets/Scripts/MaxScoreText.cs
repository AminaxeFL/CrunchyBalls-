using TMPro;
using UnityEngine;

public class MaxScoreText : MonoBehaviour
{
    [SerializeField] private BlockRowSpawner spawner;
    private TMP_Text text;
    private int maxScore;

    private void Awake()
    {
        text = GetComponent<TMP_Text>();
        maxScore = PlayerPrefs.GetInt("MaxScore", 0);
        text.text = "Max score: " + maxScore;
    }

    private void Update()
    {
        int score = spawner.Level - 1;
        if (score > maxScore)
        {
            maxScore = score;
            PlayerPrefs.SetInt("MaxScore", maxScore);
            text.text = "Max score: " + maxScore;
        }
    }
}
