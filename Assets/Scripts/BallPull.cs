using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BallPull : MonoBehaviour
{
    [SerializeField] private GameObject ballPrefab;
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private int ballCount = 1;
    [SerializeField] private float ballDelay = 0.1f;
    [SerializeField] private float pullSpeed = 10f;
    [SerializeField] private int previewCount = 10;
    [SerializeField] private float previewSpacing = 0.5f;
    [SerializeField] private int maxPreviewBounces = 2;
    [SerializeField] private float noHitDelay = 7f;
    [SerializeField] private float maxTimeScale = 3f;
    [SerializeField] private float speedUpRate = 0.5f;
    [SerializeField] private BlockRowSpawner blockRowSpawner;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip hitClip;
    [SerializeField] private AudioClip blockDeathClip;

    private class BallData
    {
        public Transform transform;
        public Vector2 velocity;
        public float radius;
        public bool isMini;
        public int miniHits;
        public int damage = 1;
    }

    private readonly List<BallData> activeBalls = new List<BallData>();
    private readonly List<Transform> previewBalls = new List<Transform>();
    private float ballRadius;
    private bool isLaunching;
    private GameObject idleBall;
    private float noHitTimer;
    private int initialBallCount;
    private float initialBallDelay;

    public int BallCount => ballCount;

    public void ReduceBallDelay(float amount)
    {
        ballDelay = Mathf.Max(0.01f, ballDelay - amount);
    }

    public void ResetGame()
    {
        StopAllCoroutines();
        isLaunching = false;
        noHitTimer = 0f;
        Time.timeScale = 1f;
        ballCount = initialBallCount;
        ballDelay = initialBallDelay;

        for (int i = activeBalls.Count - 1; i >= 0; i--)
        {
            Destroy(activeBalls[i].transform.gameObject);
        }
        activeBalls.Clear();

        idleBall = Instantiate(ballPrefab, spawnPoint.position, Quaternion.identity);
    }

    private void Start()
    {
        initialBallCount = ballCount;
        initialBallDelay = ballDelay;
        idleBall = Instantiate(ballPrefab, spawnPoint.position, Quaternion.identity);
        ballRadius = idleBall.GetComponentInChildren<Renderer>().bounds.extents.x;
        for (int i = 0; i < previewCount; i++)
        {
            Transform p = Instantiate(ballPrefab, spawnPoint.position, Quaternion.identity).transform;
            p.localScale *= 0.4f;
            SpriteRenderer sr = p.GetComponentInChildren<SpriteRenderer>();
            Color c = sr.color;
            c.a = 0.35f;
            sr.color = c;
            p.gameObject.SetActive(false);
            previewBalls.Add(p);
        }
    }

    private void Update()
    {
        if (!isLaunching && activeBalls.Count == 0)
        {
            Vector3 mouseWorld = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            mouseWorld.z = 0f;
            Vector2 dir = ((Vector2)mouseWorld - (Vector2)spawnPoint.position).normalized;
            if (dir.sqrMagnitude < 0.0001f)
            {
                dir = Vector2.up;
            }
            UpdatePreviewBalls(dir);

            if (Input.GetMouseButtonDown(0))
            {
                SetPreviewActive(false);
                StartCoroutine(LaunchBalls(dir));
            }
        }
        else
        {
            SetPreviewActive(false);
        }

        Camera cam = Camera.main;
        float z = -cam.transform.position.z;
        Vector3 min = cam.ViewportToWorldPoint(new Vector3(0f, 0f, z));
        Vector3 max = cam.ViewportToWorldPoint(new Vector3(1f, 1f, z));
        List<Transform> blocks = blockRowSpawner.SpawnedBlocks;

        if (activeBalls.Count > 0)
        {
            noHitTimer += Time.unscaledDeltaTime;
            if (noHitTimer >= noHitDelay)
            {
                Time.timeScale = Mathf.MoveTowards(Time.timeScale, maxTimeScale, speedUpRate * Time.unscaledDeltaTime);
            }
        }
        else
        {
            noHitTimer = 0f;
            Time.timeScale = 1f;
        }

        for (int bIdx = activeBalls.Count - 1; bIdx >= 0; bIdx--)
        {
            BallData ball = activeBalls[bIdx];
            float r = ball.radius;
            float stepDist = ball.velocity.magnitude * Time.deltaTime;
            int subSteps = Mathf.Max(1, Mathf.CeilToInt(stepDist / (r * 0.5f)));
            float subDt = Time.deltaTime / subSteps;
            bool destroyed = false;

            for (int s = 0; s < subSteps; s++)
            {
                Vector3 pos = ball.transform.position + (Vector3)(ball.velocity * subDt);

                if (pos.x - r < min.x)
                {
                    pos.x = min.x + r;
                    ball.velocity.x = Mathf.Abs(ball.velocity.x);
                }
                else if (pos.x + r > max.x)
                {
                    pos.x = max.x - r;
                    ball.velocity.x = -Mathf.Abs(ball.velocity.x);
                }

                if (pos.y + r > max.y)
                {
                    pos.y = max.y - r;
                    ball.velocity.y = -Mathf.Abs(ball.velocity.y);
                }
                else if (pos.y - r < min.y)
                {
                    Destroy(ball.transform.gameObject);
                    activeBalls.RemoveAt(bIdx);
                    if (activeBalls.Count == 0 && !isLaunching)
                    {
                        idleBall = Instantiate(ballPrefab, spawnPoint.position, Quaternion.identity);
                        blockRowSpawner.OnBallPull();
                    }
                    destroyed = true;
                    break;
                }

                for (int i = blocks.Count - 1; i >= 0; i--)
                {
                    Bounds b = blocks[i].GetComponentInChildren<Renderer>().bounds;
                    Vector2 closest = new Vector2(Mathf.Clamp(pos.x, b.min.x, b.max.x), Mathf.Clamp(pos.y, b.min.y, b.max.y));
                    Vector2 diff = (Vector2)pos - closest;

                    if (diff.sqrMagnitude <= r * r)
                    {
                        if (Mathf.Abs(diff.x) > Mathf.Abs(diff.y))
                        {
                            ball.velocity.x = -ball.velocity.x;
                        }
                        else
                        {
                            ball.velocity.y = -ball.velocity.y;
                        }

                        Block block = blocks[i].GetComponent<Block>();
                        bool dealDamage = !ball.isMini;
                        if (ball.isMini)
                        {
                            ball.miniHits++;
                            dealDamage = ball.miniHits % 2 == 0;
                        }

                        if (dealDamage && block.Hit(ball.damage))
                        {
                            if (block.IsSpecial)
                            {
                                ballCount++;
                            }

                            Vector3 tntPos = blocks[i].position;
                            float explosionRadius = blocks[i].GetComponentInChildren<Renderer>().bounds.size.x * 1.6f;
                            bool isTnt = block.IsTnt;

                            Destroy(blocks[i].gameObject);
                            blocks.RemoveAt(i);
                            audioSource.pitch = Random.Range(0.8f, 1.2f);
                            audioSource.PlayOneShot(blockDeathClip);

                            if (isTnt)
                            {
                                for (int k = blocks.Count - 1; k >= 0; k--)
                                {
                                    if (Vector2.Distance(blocks[k].position, tntPos) <= explosionRadius)
                                    {
                                        if (blocks[k].GetComponent<Block>().IsSpecial)
                                        {
                                            ballCount++;
                                        }
                                        Destroy(blocks[k].gameObject);
                                        blocks.RemoveAt(k);
                                    }
                                }
                            }
                        }

                        if (block.IsHeavy && ball.damage == 1)
                        {
                            ball.damage = 2;
                            ball.isMini = false;
                            ball.velocity *= 0.5f;
                        }

                        if (!ball.isMini && block.IsSplitter)
                        {
                            SpawnMiniBall(pos, Quaternion.Euler(0f, 0f, 20f) * ball.velocity.normalized * (pullSpeed * 2f));
                            SpawnMiniBall(pos, Quaternion.Euler(0f, 0f, -20f) * ball.velocity.normalized * (pullSpeed * 2f));
                            Destroy(ball.transform.gameObject);
                            activeBalls.RemoveAt(bIdx);
                            destroyed = true;
                        }

                        noHitTimer = 0f;
                        Time.timeScale = 1f;
                        audioSource.pitch = Random.Range(0.8f, 1.2f);
                        audioSource.PlayOneShot(hitClip);
                        break;
                    }
                    if (destroyed)
                    {
                        break;
                    }
                }

                if (destroyed)
                {
                    break;
                }

                if (Mathf.Abs(ball.velocity.y) < 0.2f)
                {
                    ball.velocity.y = (ball.velocity.y >= 0f ? 1f : -1f) * 0.5f;
                }

                ball.transform.position = pos;
            }

            if (destroyed)
            {
                continue;
            }
        }
    }

    private void SetPreviewActive(bool active)
    {
        for (int i = 0; i < previewBalls.Count; i++)
        {
            previewBalls[i].gameObject.SetActive(active);
        }
    }

    private void UpdatePreviewBalls(Vector2 dir)
    {
        Camera cam = Camera.main;
        float z = -cam.transform.position.z;
        Vector3 min = cam.ViewportToWorldPoint(new Vector3(0f, 0f, z));
        Vector3 max = cam.ViewportToWorldPoint(new Vector3(1f, 1f, z));

        float left = min.x + ballRadius;
        float right = max.x - ballRadius;
        float top = max.y - ballRadius;
        float bottom = min.y + ballRadius;

        Vector2 pos = spawnPoint.position;
        List<Transform> blocks = blockRowSpawner.SpawnedBlocks;
        float step = ballRadius * 0.5f;
        int bounces = 0;
        bool stopped = false;

        for (int i = 0; i < previewBalls.Count; i++)
        {
            if (stopped)
            {
                previewBalls[i].gameObject.SetActive(false);
                continue;
            }

            float remaining = previewSpacing;
            while (remaining > 0f)
            {
                float move = Mathf.Min(step, remaining);
                pos += dir * move;
                remaining -= move;

                if (pos.x < left)
                {
                    pos.x = left;
                    dir.x = Mathf.Abs(dir.x);
                    bounces++;
                }
                else if (pos.x > right)
                {
                    pos.x = right;
                    dir.x = -Mathf.Abs(dir.x);
                    bounces++;
                }

                if (pos.y > top)
                {
                    pos.y = top;
                    dir.y = -Mathf.Abs(dir.y);
                    bounces++;
                }
                else if (pos.y < bottom)
                {
                    stopped = true;
                    break;
                }

                for (int j = 0; j < blocks.Count; j++)
                {
                    Bounds b = blocks[j].GetComponentInChildren<Renderer>().bounds;
                    Vector2 closest = new Vector2(Mathf.Clamp(pos.x, b.min.x, b.max.x), Mathf.Clamp(pos.y, b.min.y, b.max.y));
                    Vector2 diff = pos - closest;

                    if (diff.sqrMagnitude <= ballRadius * ballRadius)
                    {
                        if (Mathf.Abs(diff.x) > Mathf.Abs(diff.y))
                        {
                            dir.x = -dir.x;
                        }
                        else
                        {
                            dir.y = -dir.y;
                        }
                        bounces++;
                        break;
                    }
                }

                if (bounces > maxPreviewBounces)
                {
                    stopped = true;
                    break;
                }
            }

            if (stopped)
            {
                previewBalls[i].gameObject.SetActive(false);
            }
            else
            {
                previewBalls[i].position = pos;
                previewBalls[i].gameObject.SetActive(true);
            }
        }
    }

    private void SpawnMiniBall(Vector3 pos, Vector2 vel)
    {
        Transform tr = Instantiate(ballPrefab, pos, Quaternion.identity).transform;
        tr.localScale *= 0.5f;
        activeBalls.Add(new BallData
        {
            transform = tr,
            velocity = vel,
            radius = ballRadius * 0.5f,
            isMini = true
        });
    }

    private IEnumerator LaunchBalls(Vector2 dir)
    {
        isLaunching = true;
        Destroy(idleBall);
        for (int i = 0; i < ballCount; i++)
        {
            Transform tr = Instantiate(ballPrefab, spawnPoint.position, Quaternion.identity).transform;
            activeBalls.Add(new BallData { transform = tr, velocity = dir * pullSpeed, radius = ballRadius });
            if (i < ballCount - 1)
            {
                yield return new WaitForSeconds(ballDelay);
            }
        }
        isLaunching = false;
        if (activeBalls.Count == 0)
        {
            idleBall = Instantiate(ballPrefab, spawnPoint.position, Quaternion.identity);
        }
    }
}
