using System;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class LightseedCourierGame : MonoBehaviour
{
    [Header("플레이어와 카메라")]
    public Rigidbody2D player;
    public CapsuleCollider2D playerCollider;
    public Transform playerArt;
    public Transform leftLeg;
    public Transform rightLeg;
    public Camera gameCamera;
    public Font interfaceFont;

    [Header("레벨 오브젝트")]
    public Transform[] seeds;
    public Collider2D[] spikes;
    public Transform[] enemies;
    public Vector2[] patrolRanges;
    public Transform[] backgroundLayers;
    public SpriteRenderer checkpointLight;
    public Transform goal;
    public int requiredSeeds = 6;

    private const float RunSpeed = 6.6f;
    private const float JumpSpeed = 10.8f;
    private readonly Color ink = new Color32(230, 246, 239, 255);
    private readonly Color accent = new Color32(255, 185, 111, 255);
    private Vector3[] seedOrigins;
    private SpriteRenderer[] playerGraphics;
    private Vector2 respawn = new Vector2(2, 0.8f);
    private float moveInput;
    private float jumpBuffer;
    private float coyoteTime;
    private float immunity;
    private float worldTime;
    private float elapsed;
    private float hintTimer = 5;
    private string hint = "빛씨앗을 6개 모아 오른쪽 보관소에 전달하세요.";
    private int seedCount;
    private int lives = 3;
    private bool checkpointReached;
    private bool paused;
    private bool won;
    private bool gameOver;
    private bool grounded;
    private GUIStyle titleStyle;
    private GUIStyle labelStyle;
    private GUIStyle smallStyle;
    private GUIStyle buttonStyle;
    private GUIStyle panelTitle;

    public int CollectedSeeds => seedCount;
    public int Lives => lives;
    public bool Won => won;

    private void Awake()
    {
        Physics2D.gravity = new Vector2(0, -24);
        playerGraphics = playerArt.GetComponentsInChildren<SpriteRenderer>();
        seedOrigins = new Vector3[seeds.Length];
        for (int i = 0; i < seeds.Length; i++)
            seedOrigins[i] = seeds[i].position;
        player.position = respawn;
        ShowHint($"빛씨앗을 {requiredSeeds}개 모아 오른쪽 보관소에 전달하세요.", 5);
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.rKey.wasPressedThisFrame)
                Restart();
            if ((keyboard.pKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame) && !won && !gameOver)
                TogglePause();
        }

        if (paused || won || gameOver)
            return;

        float dt = Time.deltaTime;
        worldTime += dt;
        elapsed += dt;
        hintTimer = Mathf.Max(0, hintTimer - dt);
        immunity = Mathf.Max(0, immunity - dt);
        jumpBuffer = Mathf.Max(0, jumpBuffer - dt);
        moveInput = 0;
        if (keyboard != null)
        {
            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed)
                moveInput -= 1;
            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed)
                moveInput += 1;
            if (keyboard.spaceKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame)
                jumpBuffer = 0.14f;
            if ((keyboard.spaceKey.wasReleasedThisFrame || keyboard.wKey.wasReleasedThisFrame || keyboard.upArrowKey.wasReleasedThisFrame) && player.linearVelocity.y > 0)
                player.linearVelocity = new Vector2(player.linearVelocity.x, player.linearVelocity.y * 0.52f);
        }

        for (int i = 0; i < seeds.Length; i++)
        {
            Transform seed = seeds[i];
            if (!seed.gameObject.activeSelf)
                continue;
            seed.position = seedOrigins[i] + Vector3.up * (Mathf.Sin(worldTime * 2.6f + i) * 0.12f);
            seed.GetChild(0).localRotation = Quaternion.Euler(0, 0, worldTime * 36);
            if (Vector2.Distance(player.position, seed.position) < 0.78f)
            {
                seed.gameObject.SetActive(false);
                seedCount++;
                ShowHint(seedCount >= requiredSeeds ? "전달 준비 완료! 오른쪽 보관소로 가세요." : $"빛씨앗 {seedCount}개 수집 · 목표 {requiredSeeds}개", 2);
            }
        }

        for (int i = 0; i < enemies.Length; i++)
        {
            Transform enemy = enemies[i];
            if (!enemy.gameObject.activeSelf)
                continue;
            Vector3 position = enemy.position;
            position.x = patrolRanges[i].x + Mathf.PingPong(worldTime * 1.5f + i, patrolRanges[i].y - patrolRanges[i].x);
            enemy.position = position;
            enemy.GetChild(0).localScale = new Vector3(1, 1 + Mathf.Sin(worldTime * 5 + i) * 0.08f, 1);
            Vector2 offset = player.position - (Vector2)position;
            if (Mathf.Abs(offset.x) < 0.64f && Mathf.Abs(offset.y) < 0.87f)
            {
                if (player.linearVelocity.y < -1 && offset.y > 0.55f)
                {
                    enemy.gameObject.SetActive(false);
                    player.linearVelocity = new Vector2(player.linearVelocity.x, 7.5f);
                }
                else
                    Hurt();
            }
        }

        foreach (Collider2D spike in spikes)
            if (playerCollider.bounds.Intersects(spike.bounds))
                Hurt();

        if (player.position.y < -5)
            Hurt(true);

        if (!checkpointReached && player.position.x > 37 && player.position.x < 40 && player.position.y < 2)
        {
            checkpointReached = true;
            respawn = new Vector2(37.5f, 0.8f);
            checkpointLight.color = accent;
            lives = 3;
            ShowHint("쉼터 도착 · 생명 회복 · 이곳에서 다시 시작해요.", 3);
        }

        if (Vector2.Distance(player.position, (Vector2)goal.position + Vector2.up * 0.7f) < 1.5f)
        {
            if (seedCount >= requiredSeeds)
            {
                won = true;
                player.linearVelocity = Vector2.zero;
                player.simulated = false;
            }
            else
                ShowHint($"보관소를 열려면 빛씨앗 {requiredSeeds - seedCount}개가 더 필요해요.", 1);
        }

        if (Mathf.Abs(moveInput) > 0.1f)
            playerArt.localScale = new Vector3(Mathf.Sign(moveInput), 1, 1);
        float stride = grounded ? Mathf.Sin(worldTime * 17) * Mathf.Abs(moveInput) : 0;
        leftLeg.localRotation = Quaternion.Euler(0, 0, stride * 22);
        rightLeg.localRotation = Quaternion.Euler(0, 0, -stride * 22);
        playerArt.localPosition = new Vector3(0, Mathf.Abs(stride) * 0.025f, 0);
        foreach (SpriteRenderer graphic in playerGraphics)
            graphic.enabled = immunity <= 0 || Mathf.FloorToInt(immunity * 12) % 2 == 0;
    }

    private void FixedUpdate()
    {
        if (paused || won || gameOver)
            return;

        grounded = Physics2D.OverlapBox(player.position + Vector2.down * 0.64f, new Vector2(0.46f, 0.12f), 0, 1 << 6) != null;
        coyoteTime = grounded ? 0.11f : Mathf.Max(0, coyoteTime - Time.fixedDeltaTime);
        float horizontal = Mathf.MoveTowards(player.linearVelocity.x, moveInput * RunSpeed, 45 * Time.fixedDeltaTime);
        player.linearVelocity = new Vector2(horizontal, player.linearVelocity.y);
        if (jumpBuffer > 0 && coyoteTime > 0)
        {
            player.linearVelocity = new Vector2(horizontal, JumpSpeed);
            coyoteTime = 0;
            jumpBuffer = 0;
        }
        if (player.position.x < 0.3f || player.position.x > 82)
            player.position = new Vector2(Mathf.Clamp(player.position.x, 0.3f, 82), player.position.y);
    }

    private void LateUpdate()
    {
        UpdateCamera(false);
        for (int i = 0; i < backgroundLayers.Length; i++)
            backgroundLayers[i].position = new Vector3(gameCamera.transform.position.x * (0.78f - i * 0.22f), 0, 0);
    }

    private void UpdateCamera(bool snap)
    {
        float halfWidth = gameCamera.orthographicSize * gameCamera.aspect;
        float target = Mathf.Clamp(player.position.x + 2.3f, halfWidth - 1, 84 - halfWidth);
        Vector3 cameraPosition = gameCamera.transform.position;
        cameraPosition.x = Mathf.Lerp(cameraPosition.x, target, snap ? 1 : 1 - Mathf.Exp(-4 * Time.unscaledDeltaTime));
        gameCamera.transform.position = cameraPosition;
    }

    private void Hurt(bool fell = false)
    {
        if (won || gameOver || (immunity > 0 && !fell))
            return;
        lives--;
        player.linearVelocity = Vector2.zero;
        jumpBuffer = 0;
        coyoteTime = 0;
        if (lives <= 0)
        {
            gameOver = true;
            player.simulated = false;
            return;
        }
        player.position = respawn;
        UpdateCamera(true);
        immunity = 1.6f;
        ShowHint("쉼터에서 다시 출발! 가시와 숲의 정령을 조심하세요.", 3);
    }

    private void ShowHint(string message, float duration)
    {
        hint = message;
        hintTimer = duration;
    }

    private void TogglePause()
    {
        paused = !paused;
        player.simulated = !paused;
    }

    public void Restart()
    {
        respawn = new Vector2(2, 0.8f);
        player.position = respawn;
        UpdateCamera(true);
        player.linearVelocity = Vector2.zero;
        player.simulated = true;
        foreach (Transform seed in seeds)
            seed.gameObject.SetActive(true);
        foreach (Transform enemy in enemies)
            enemy.gameObject.SetActive(true);
        checkpointReached = false;
        checkpointLight.color = new Color32(96, 150, 157, 255);
        paused = won = gameOver = false;
        immunity = 0;
        seedCount = 0;
        lives = 3;
        elapsed = worldTime = jumpBuffer = coyoteTime = moveInput = 0;
        ShowHint($"빛씨앗을 {requiredSeeds}개 모아 오른쪽 보관소에 전달하세요.", 5);
    }

    private void OnGUI()
    {
        InitializeStyles();
        Matrix4x4 oldMatrix = GUI.matrix;
        Color oldColor = GUI.color;
        float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
        float width = Screen.width / scale;
        float height = Screen.height / scale;
        Panel(new Rect(28, 25, 286, 84), new Color(0.025f, 0.08f, 0.12f, 0.84f));
        GUI.Label(new Rect(45, 33, 260, 35), "빛씨앗 배달부", titleStyle);
        GUI.Label(new Rect(47, 74, 255, 24), "달빛 숲을 건너 빛을 전달하세요", smallStyle);
        Panel(new Rect(width - 345, 25, 317, 84), new Color(0.025f, 0.08f, 0.12f, 0.84f));
        GUI.Label(new Rect(width - 323, 35, 206, 30), $"빛씨앗  {seedCount:00} / {seeds.Length:00}", labelStyle);
        GUI.Label(new Rect(width - 322, 76, 60, 25), "생명", smallStyle);
        for (int i = 0; i < 3; i++)
            Panel(new Rect(width - 270 + i * 27, 82, 18, 8), i < lives ? accent : new Color32(41, 66, 76, 255));
        GUI.Label(new Rect(width - 145, 76, 100, 25), TimeSpan.FromSeconds(elapsed).ToString(@"mm\:ss"), smallStyle);

        if (hintTimer > 0 && !won && !gameOver)
        {
            Panel(new Rect(width / 2 - 300, 128, 600, 42), new Color(0.025f, 0.08f, 0.12f, 0.82f));
            GUI.Label(new Rect(width / 2 - 286, 136, 572, 27), hint, smallStyle);
        }

        Panel(new Rect(0, height - 54, width, 54), new Color(0.02f, 0.07f, 0.105f, 0.93f));
        GUI.Label(new Rect(30, height - 40, 810, 30), "A / D · 방향키  이동        SPACE · W  점프        P  일시 정지        R  다시 시작", smallStyle);
        GUI.Label(new Rect(width - 235, height - 40, 210, 27), $"전달 목표  {requiredSeeds}개의 빛씨앗", smallStyle);

        if (paused || won || gameOver)
        {
            Panel(new Rect(0, 0, width, height), new Color(0.015f, 0.04f, 0.07f, 0.79f));
            var box = new Rect(width / 2 - 250, height / 2 - 135, 500, 270);
            Panel(box, new Color32(15, 40, 51, 255));
            GUI.Label(new Rect(box.x + 32, box.y + 30, 440, 55), won ? "숲에 빛이 돌아왔어요!" : gameOver ? "잠시 쉬어 가도 괜찮아요" : "잠시 쉬는 중", panelTitle);
            string message = won ? $"빛씨앗 {seedCount}개 전달 완료 · 기록 {elapsed:0.0}초" : gameOver ? "처음부터 다시 도전해 보세요." : "준비되면 배달을 계속하세요.";
            GUI.Label(new Rect(box.x + 32, box.y + 100, 440, 34), message, smallStyle);
            if (GUI.Button(new Rect(box.x + 32, box.y + 170, paused ? 210 : 436, 52), paused ? "계속하기" : "다시 시작", buttonStyle))
            {
                if (paused)
                    TogglePause();
                else
                    Restart();
            }
            if (paused && GUI.Button(new Rect(box.x + 258, box.y + 170, 210, 52), "처음부터", buttonStyle))
                Restart();
        }
        GUI.color = oldColor;
        GUI.matrix = oldMatrix;
    }

    private void InitializeStyles()
    {
        if (titleStyle != null)
            return;
        titleStyle = new GUIStyle(GUI.skin.label) { font = interfaceFont, fontSize = 28, fontStyle = FontStyle.Bold, normal = { textColor = ink } };
        labelStyle = new GUIStyle(titleStyle) { fontSize = 22 };
        smallStyle = new GUIStyle(GUI.skin.label) { font = interfaceFont, fontSize = 15, normal = { textColor = new Color32(178, 207, 203, 255) } };
        panelTitle = new GUIStyle(titleStyle) { fontSize = 30 };
        buttonStyle = new GUIStyle(GUI.skin.button) { font = interfaceFont, fontSize = 19 };
    }

    private static void Panel(Rect rectangle, Color color)
    {
        GUI.color = color;
        GUI.DrawTexture(rectangle, Texture2D.whiteTexture);
        GUI.color = Color.white;
    }
}
