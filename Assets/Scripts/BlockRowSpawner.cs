using System.Collections.Generic;
using UnityEngine;

public class BlockRowSpawner : MonoBehaviour
{
    [SerializeField] private GameObject[] blockPrefabs;
    [SerializeField] private Sprite tntSprite;
    [SerializeField] private float topViewportY = 0.9f;
    [SerializeField] private float cameraSizeStep = 1.5f;
    [SerializeField] private float zoomDuration = 0.6f;
    [SerializeField] private BallPull ballPull;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip deathClip;
    [SerializeField] private AudioClip newLevelClip;

    private readonly List<Transform> spawnedBlocks = new List<Transform>();
    public List<Transform> SpawnedBlocks => spawnedBlocks;
    public int Level => level;
    private int pullCount;
    private int level = 1;
    private float blockHeight;
    private float initialCameraSize;
    private bool isResetting;

    private void Start()
    {
        initialCameraSize = Camera.main.orthographicSize;
        SpawnRow();
    }

    public void OnBallPull()
    {
        if (isResetting)
        {
            return;
        }
        pullCount++;
        if (pullCount >= 2)
        {
            pullCount = 0;
            MoveBlocksDown();
            if (!isResetting)
            {
                SpawnRow();
            }
        }
    }

    private void MoveBlocksDown()
    {
        Camera cam = Camera.main;
        float z = -cam.transform.position.z;
        float bottomY = cam.ViewportToWorldPoint(new Vector3(0f, 0f, z)).y;

        for (int i = 0; i < spawnedBlocks.Count; i++)
        {
            spawnedBlocks[i].position += Vector3.down * blockHeight;
            if (spawnedBlocks[i].position.y - blockHeight * 0.5f <= bottomY)
            {
                StartCoroutine(RewindAndReset());
                return;
            }
        }
    }

    private System.Collections.IEnumerator RewindAndReset()
    {
        isResetting = true;
        audioSource.pitch = 1f;
        audioSource.PlayOneShot(deathClip);
        Camera cam = Camera.main;
        float startCamSize = cam.orthographicSize;
        Vector3[] startPos = new Vector3[spawnedBlocks.Count];
        Vector3[] startScale = new Vector3[spawnedBlocks.Count];
        for (int i = 0; i < spawnedBlocks.Count; i++)
        {
            startPos[i] = spawnedBlocks[i].position;
            startScale[i] = spawnedBlocks[i].localScale;
        }

        float elapsed = 0f;
        float duration = 0.6f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);
            cam.orthographicSize = Mathf.Lerp(startCamSize, initialCameraSize, t);
            for (int i = 0; i < spawnedBlocks.Count; i++)
            {
                spawnedBlocks[i].position = Vector3.Lerp(startPos[i], startPos[i] + Vector3.up * 3f, t);
                spawnedBlocks[i].localScale = Vector3.Lerp(startScale[i], Vector3.zero, t);
            }
            yield return null;
        }

        for (int i = 0; i < spawnedBlocks.Count; i++)
        {
            Destroy(spawnedBlocks[i].gameObject);
        }
        spawnedBlocks.Clear();
        cam.orthographicSize = initialCameraSize;
        level = 1;
        pullCount = 0;
        ballPull.ResetGame();
        isResetting = false;
        SpawnRow();
    }

    private void SpawnRow()
    {
        Camera cam = Camera.main;
        float z = -cam.transform.position.z;
        Vector3 left = cam.ViewportToWorldPoint(new Vector3(0f, 1f, z));
        Vector3 right = cam.ViewportToWorldPoint(new Vector3(1f, 1f, z));

        float blockWidth = blockPrefabs[0].GetComponentInChildren<Renderer>().bounds.size.x;
        if (blockHeight == 0f)
        {
            blockHeight = blockPrefabs[0].GetComponentInChildren<Renderer>().bounds.size.y;
        }
        float spawnY = left.y - blockHeight * 0.5f;
        int columns = Mathf.Max(1, Mathf.RoundToInt((right.x - left.x) / blockWidth));
        float cellWidth = (right.x - left.x) / columns;
        float scaleX = cellWidth / blockWidth;
        int count = Random.Range(1, columns - 1);
        List<int> availableCols = new List<int>(columns);
        for (int i = 0; i < columns; i++)
        {
            availableCols.Add(i);
        }

        for (int i = 0; i < count; i++)
        {
            int idx = Random.Range(0, availableCols.Count);
            int col = availableCols[idx];
            availableCols.RemoveAt(idx);
            Vector3 pos = new Vector3(left.x + cellWidth * 0.5f + col * cellWidth, spawnY, 0f);
            GameObject prefab = blockPrefabs[Random.Range(0, blockPrefabs.Length)];
            GameObject instance = Instantiate(prefab, pos, Quaternion.identity);
            Vector3 scale = instance.transform.localScale;
            scale.x *= scaleX;
            instance.transform.localScale = scale;
            bool isSpecial = Random.value < 0.25f;
            bool isSplitter = !isSpecial && Random.value < 0.2f;
            bool isHeavy = !isSpecial && !isSplitter && Random.value < 0.1f;
            bool isTnt = !isSpecial && !isSplitter && !isHeavy && Random.value < 0.1f;
            int hp = isSpecial ? 5 + (level - 1) : (isTnt ? 1 : Random.Range(level, level + 3));
            instance.GetComponent<Block>().SetHp(hp, isSpecial, isSplitter, isHeavy, isTnt, tntSprite);
            spawnedBlocks.Add(instance.transform);
        }

        level++;
        if (level > 1)
        {
            audioSource.pitch = 1f;
            audioSource.PlayOneShot(newLevelClip);
        }
        if (level % 5 == 0)
        {
            StartCoroutine(SmoothZoomCamera(cameraSizeStep));
        }
        if (level % 10 == 0)
        {
            ballPull.ReduceBallDelay(0.1f);
        }
    }

    private System.Collections.IEnumerator SmoothZoomCamera(float addSize)
    {
        Camera cam = Camera.main;
        float startSize = cam.orthographicSize;
        float targetSize = startSize + addSize;
        float elapsed = 0f;

        while (elapsed < zoomDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / zoomDuration);
            cam.orthographicSize = Mathf.Lerp(startSize, targetSize, t);
            yield return null;
        }

        cam.orthographicSize = targetSize;
    }
}
