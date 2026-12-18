using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class Game : MonoBehaviour
{
    public float moveSpeed = 6f;
    public float growthRate = 0.35f;
    public float maxSize = 3f;
    public float completedStayTime = 1.5f;
    public float shrinkDuration = 0.9f;
    public GameObject counterTextObject;

    public AudioClip pickupSfx;
    public AudioClip whileHoldingSfx;
    public AudioClip snowballDoneSfx;

    private int totalCompleted = 0;
    private Text uiText;
    private TMPro.TMP_Text tmpText;

    private float holdingSoundTimer = 0f;
    private float holdingSoundInterval = 0.5f;

    private class BallData
    {
        public Transform tr;
        public SpriteRenderer sr;
        public float size = 1f;
        public float velocity = 0f;
        public float pop = 0f;
        public bool isHeld = false;
        public bool completed = false;
        public float completedTimer = 0f;
        public bool shrinking = false;
        public float shrinkTimer = 0f;
        public float shrinkStartSize = 1f;
    }

    private List<BallData> balls = new List<BallData>();
    private BallData heldBall = null;
    private int ballCounter = 0;
    private Sprite defaultSprite;
    private GameObject rootObject;

    void Start()
    {
        rootObject = gameObject;
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            sr.sortingOrder = 1;
            defaultSprite = sr.sprite;
        }

        if (counterTextObject != null)
        {
            uiText = counterTextObject.GetComponent<Text>();
            tmpText = counterTextObject.GetComponent<TMPro.TMP_Text>();
        }

        balls.Clear();
        balls.Add(new BallData
        {
            tr = transform,
            sr = sr,
            size = 1f
        });
        transform.localScale = Vector3.one;
        ballCounter = 1;
        UpdateCounterUI();
    }

    void Update()
    {
        if (Mouse.current == null) return;

        Vector2 screenPos = Mouse.current.position.ReadValue();
        Vector3 mouseWorld = Camera.main.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, 0));
        mouseWorld.z = 0f;

        bool mouseDown = Mouse.current.leftButton.isPressed;
        bool mousePressedThisFrame = Mouse.current.leftButton.wasPressedThisFrame;
        bool mouseReleasedThisFrame = Mouse.current.leftButton.wasReleasedThisFrame;

        if (mousePressedThisFrame)
        {
            heldBall = FindBallAtPoint(mouseWorld);
            if (heldBall != null)
            {
                if (heldBall.completed || heldBall.shrinking)
                {
                    heldBall = null;
                }
                else
                {
                    heldBall.isHeld = true;
                    heldBall.pop = 0.06f;
                    PlaySfx(pickupSfx, 0.025f, false);
                    holdingSoundTimer = 0f;
                    holdingSoundInterval = Random.Range(0.5f, 2.5f);
                }
            }
        }

        if (mouseReleasedThisFrame && heldBall != null)
        {
            heldBall.isHeld = false;
            heldBall.pop = 0.05f;
            heldBall = null;
        }

        bool anyHeldAndMoving = false;
        for (int i = balls.Count - 1; i >= 0; i--)
        {
            BallData b = balls[i];

            if (b.shrinking)
            {
                b.shrinkTimer += Time.deltaTime;
                float t = Mathf.Clamp01(b.shrinkTimer / shrinkDuration);
                float scale = Mathf.Lerp(b.shrinkStartSize, 0f, t);
                b.tr.localScale = Vector3.one * scale;

                if (t >= 1f)
                {
                    if (b.tr.gameObject == rootObject)
                    {
                        b.sr.enabled = false;
                        b.tr.localScale = Vector3.zero;
                    }
                    else
                    {
                        Destroy(b.tr.gameObject);
                    }
                    balls.RemoveAt(i);
                }
                continue;
            }

            if (b.completed)
            {
                b.completedTimer += Time.deltaTime;
                if (b.completedTimer >= completedStayTime)
                {
                    b.shrinking = true;
                    b.shrinkTimer = 0f;
                    b.shrinkStartSize = b.size;
                }
            }

            if (b.isHeld && mouseDown && !b.completed)
            {
                Vector3 dir = mouseWorld - b.tr.position;
                dir.z = 0f;
                float dist = dir.magnitude;

                if (dist > b.size * 0.45f)
                {
                    anyHeldAndMoving = true;
                    b.velocity = Mathf.MoveTowards(b.velocity, moveSpeed, 25f * Time.deltaTime);
                    Vector3 step = dir.normalized * b.velocity * Time.deltaTime;
                    b.tr.position += step;

                    float deltaAngle = (step.magnitude / (b.size * 0.5f)) * Mathf.Rad2Deg;
                    b.tr.Rotate(0f, 0f, -deltaAngle);

                    if (b.size < maxSize)
                    {
                        b.size = Mathf.Min(b.size + growthRate * Time.deltaTime, maxSize);
                        if (b.size >= maxSize)
                        {
                            b.completed = true;
                            b.completedTimer = 0f;
                            b.isHeld = false;
                            b.velocity = 0f;
                            b.pop = 0.08f;
                            heldBall = null;
                            totalCompleted++;
                            UpdateCounterUI();
                            PlaySfx(snowballDoneSfx, 0f, false);
                            SpawnFlash(b.tr.position);
                            SpawnNewBall();
                        }
                    }
                }
                else
                {
                    b.velocity = Mathf.MoveTowards(b.velocity, 0f, 25f * Time.deltaTime);
                }
            }
            else
            {
                b.velocity = Mathf.MoveTowards(b.velocity, 0f, 15f * Time.deltaTime);
            }

            b.pop = Mathf.MoveTowards(b.pop, 0f, 0.4f * Time.deltaTime);
            b.tr.localScale = Vector3.one * (b.size + b.pop);
        }

        if (anyHeldAndMoving)
        {
            holdingSoundTimer += Time.deltaTime;
            if (holdingSoundTimer >= holdingSoundInterval)
            {
                holdingSoundTimer = 0f;
                holdingSoundInterval = Random.Range(0.5f, 2.5f);
                PlaySfx(whileHoldingSfx, 0.06f, true);
            }
        }
        else
        {
            holdingSoundTimer = 0f;
            holdingSoundInterval = 0.5f;
        }
    }

    void PlaySfx(AudioClip clip, float pitchJitter, bool randomPitch)
    {
        if (clip == null) return;

        GameObject sfxObj = new GameObject("SFX_" + clip.name);
        AudioSource source = sfxObj.AddComponent<AudioSource>();
        source.clip = clip;
        source.playOnAwake = false;

        if (randomPitch)
        {
            source.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
        }
        else if (pitchJitter > 0f)
        {
            source.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
        }
        else
        {
            source.pitch = 1f;
        }

        source.Play();
        Destroy(sfxObj, clip.length / Mathf.Max(source.pitch, 0.1f) + 0.1f);
    }

    void UpdateCounterUI()
    {
        if (uiText != null)
        {
            uiText.text = "Всего комков слеплено: " + totalCompleted;
        }
        else if (tmpText != null)
        {
            tmpText.text = "Всего комков слеплено: " + totalCompleted;
        }
    }

    BallData FindBallAtPoint(Vector3 worldPoint)
    {
        BallData best = null;
        float bestDist = float.MaxValue;

        for (int i = balls.Count - 1; i >= 0; i--)
        {
            if (balls[i].completed || balls[i].shrinking) continue;
            float radius = balls[i].size * 0.75f;
            float dist = Vector2.Distance(worldPoint, balls[i].tr.position);
            if (dist <= radius && dist < bestDist)
            {
                bestDist = dist;
                best = balls[i];
            }
        }

        return best;
    }

    void SpawnNewBall()
    {
        Vector3 spawnPos = FindFreeSpawnPosition();
        GameObject go = new GameObject("Snowball_" + ballCounter);
        go.transform.position = spawnPos;
        go.transform.localScale = Vector3.one;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = defaultSprite;
        sr.color = Color.white;
        sr.sortingOrder = 1 + ballCounter;

        ballCounter++;

        BallData data = new BallData
        {
            tr = go.transform,
            sr = sr,
            size = 1f,
            pop = 0.12f,
            completed = false
        };

        balls.Add(data);
    }

    Vector3 FindFreeSpawnPosition()
    {
        Vector3 basePos = transform.position;
        float minDistance = 1.2f;

        for (int attempt = 0; attempt < 30; attempt++)
        {
            Vector3 candidate = basePos + new Vector3(
                Random.Range(-2.5f, 2.5f),
                Random.Range(-1.8f, 1.8f),
                0f
            );

            bool tooClose = false;
            for (int i = 0; i < balls.Count; i++)
            {
                if (balls[i].shrinking) continue;
                float dist = Vector2.Distance(candidate, balls[i].tr.position);
                float minDist = (balls[i].size * 0.5f) + 0.5f + 0.4f;
                if (dist < minDist)
                {
                    tooClose = true;
                    break;
                }
            }

            if (!tooClose)
                return candidate;
        }

        return basePos + new Vector3(minDistance, 0f, 0f);
    }

    void SpawnFlash(Vector3 position)
    {
        GameObject flashObj = new GameObject("Flash");
        flashObj.transform.position = position;

        ParticleSystem ps = flashObj.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        Color mainColor = new Color(1f, 1f, 1f, 1f);
        ColorUtility.TryParseHtmlString("#9C6FC4", out mainColor);
        main.startColor = new Color(
            Mathf.Min(mainColor.r + 0.2f, 1f),
            Mathf.Min(mainColor.g + 0.2f, 1f),
            Mathf.Min(mainColor.b + 0.2f, 1f),
            1f
        );
        main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.30f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.8f, 3.6f);
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.7f);
        main.maxParticles = 40;
        main.gravityModifier = 0.1f;
        main.stopAction = ParticleSystemStopAction.Destroy;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.playOnAwake = false;

        var emission = ps.emission;
        emission.enabled = true;
        emission.SetBursts(new ParticleSystem.Burst[]
        {
            new ParticleSystem.Burst(0f, 28)
        });

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.2f;

        var colorOverLifetime = ps.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient grad = new Gradient();
        grad.SetKeys(
            new GradientColorKey[] {
                new GradientColorKey(Color.white, 0f),
                new GradientColorKey(mainColor, 0.4f),
                new GradientColorKey(new Color(1f, 0.9f, 1f), 1f)
            },
            new GradientAlphaKey[] {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(0.7f, 0.5f),
                new GradientAlphaKey(0f, 1f)
            }
        );
        colorOverLifetime.color = grad;

        var renderer = flashObj.GetComponent<ParticleSystemRenderer>();
        if (renderer != null)
        {
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sortingOrder = 100;
            renderer.material = new Material(Shader.Find("Sprites/Default"));
        }

        ps.Play();
        Destroy(flashObj, 1.5f);
    }
}