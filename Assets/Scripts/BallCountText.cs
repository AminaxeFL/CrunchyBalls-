using TMPro;
using UnityEngine;

public class BallCountText : MonoBehaviour
{
    [SerializeField] private BallPull ballPull;
    private TMP_Text text;

    private void Awake()
    {
        text = GetComponent<TMP_Text>();
    }

    private void Update()
    {
        text.text = "Balls count: " + ballPull.BallCount;
    }
}
