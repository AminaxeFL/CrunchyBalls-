using TMPro;
using UnityEngine;

public class Block : MonoBehaviour
{
    public bool IsSpecial { get; private set; }
    public bool IsSplitter { get; private set; }
    public bool IsHeavy { get; private set; }
    public bool IsTnt { get; private set; }

    private int hp;
    private TMP_Text hpText;

    private void Awake()
    {
        hpText = GetComponentInChildren<TMP_Text>();
    }

    public void SetHp(int value, bool isSpecial = false, bool isSplitter = false, bool isHeavy = false, bool isTnt = false, Sprite tntSprite = null)
    {
        hp = value;
        IsSpecial = isSpecial;
        IsSplitter = isSplitter;
        IsHeavy = isHeavy;
        IsTnt = isTnt;
        hpText.text = hp.ToString();
        if (isSpecial)
        {
            GetComponentInChildren<SpriteRenderer>().color = new Color(0.6f, 0.2f, 0.8f);
        }
        else if (isSplitter)
        {
            GetComponentInChildren<SpriteRenderer>().color = Color.cyan;
        }
        else if (isHeavy)
        {
            GetComponentInChildren<SpriteRenderer>().color = new Color(1f, 0.5f, 0f);
        }
        else if (isTnt)
        {
            hpText.gameObject.SetActive(false);
            SpriteRenderer sr = GetComponentInChildren<SpriteRenderer>();
            Vector2 targetSize = sr.bounds.size;
            sr.sprite = tntSprite;
            Vector2 newSize = sr.bounds.size;
            Vector3 scale = sr.transform.localScale;
            float rx = targetSize.x / newSize.x;
            float ry = targetSize.y / newSize.y;
            scale.x *= rx;
            scale.y *= ry;
            sr.transform.localScale = scale;

            if (hpText.transform != sr.transform)
            {
                Vector3 textScale = hpText.transform.localScale;
                textScale.x /= rx;
                textScale.y /= ry;
                hpText.transform.localScale = textScale;
            }
        }
    }

    public bool Hit(int damage = 1)
    {
        hp -= damage;
        hpText.text = hp.ToString();
        return hp <= 0;
    }
}
