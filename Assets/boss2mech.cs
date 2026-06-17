using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

public class boss2 : MonoBehaviour
{
    [System.Serializable]
    public class Question
    {
        public string questionText;
        public string correctAnswer;
        public string[] options = new string[4];
        public bool enabled = true;
    }

    [Header("UI Elements")]
    public TMP_Text questionText;
    public Button[] answerButtons;
    public TMP_Text timerText;
    public TMP_Text youWinText;
    public TMP_Text gameOverText;
    public TMP_Text totalTimeText;
    public Button restartButton;
    public Button continueButton;
    public string nextSceneName;

    [Header("Countdown")]
    public TMP_Text countdownText;
    public float countdownTime = 5f;

    [Header("Cameras")]
    public Camera playerAttackCamera;
    public Camera enemyAttackCamera;
    public Camera mainCamera;

    [Header("Damage Flash")]
    public SpriteRenderer enemySpriteRenderer;
    public SpriteRenderer playerSpriteRenderer;
    public float flashDuration = 0.1f;

    [Header("Hit Animations")]
    public Animator enemyHitAnimator;
    public Animator playerHitAnimator;
    public string isHitParameter = "isHit";

    [Header("Death Animations")]
    public Animator playerAnimator;
    public Animator enemyAnimator;
    public string isDeadParameter = "isDead";

    [Header("Health UI per Target")]
    public GameObject[] enemyHealthImages;
    public GameObject[] playerHealthImages;

    [Header("Audio Sources")]
    public AudioSource playerSlashSource;
    public AudioSource enemySlashSource;
    public AudioSource playerDamagedSource;
    public AudioSource enemyDamagedSource;
    public AudioSource playerDeathSource;
    public AudioSource enemyDeathSource;

    [Header("Audio Timing Offsets (seconds)")]
    public float playerSlashOffset = 0f;
    public float enemySlashOffset = 0f;
    public float playerDamagedOffset = 0f;
    public float enemyDamagedOffset = 0f;
    public float playerDeathOffset = 0f;
    public float enemyDeathOffset = 0f;

    [Header("Leaderboard Texts")]
    public TMP_Text[] txtNames = new TMP_Text[10];
    public TMP_Text[] txtTimes = new TMP_Text[10];
    public Button resetLeaderboardButton;

    [Header("Star System for B10")]
    public GameObject[] B10Stars; // Assign 3 star images in inspector

    private int enemyHealthIndex = 0;
    private int playerHealthIndex = 0;

    private List<Question> questions = new List<Question>();
    private int currentQuestionIndex = 0;

    private Color enemyOriginalColor;
    private Color playerOriginalColor;

    private float questionTimer = 60f;
    private bool timerPaused = false;
    private bool gameOver = false;

    private float totalGameTimer = 0f;
    private bool totalTimerRunning = true;
    private bool gameStarted = false;

    private const string LeaderboardNameKey = "LeaderboardName_Boss2_";
    private const string LeaderboardTimeKey = "LeaderboardTime_Boss2_";
    private const string LevelId = "lvl10";
    private const int Stage = 2;

    private FirebaseManager firebaseManager;
    private FirebaseLeaderboardHelper leaderboardHelper;
    private FirebaseOfflineSyncManager offlineSyncManager;

    void Start()
    {
        // Set the next scene name for Continue button
        if (string.IsNullOrEmpty(nextSceneName))
            nextSceneName = "selectstage";

        // Initialize Firebase managers
        firebaseManager = FirebaseManager.Instance;
        offlineSyncManager = FirebaseOfflineSyncManager.Instance;
        
        if (leaderboardHelper == null)
            leaderboardHelper = gameObject.AddComponent<FirebaseLeaderboardHelper>();

        playerAttackCamera.gameObject.SetActive(false);
        enemyAttackCamera.gameObject.SetActive(false);
        if (mainCamera != null) mainCamera.gameObject.SetActive(true);

        // Store original sprite colors
        if (enemySpriteRenderer != null)
            enemyOriginalColor = enemySpriteRenderer.color;
        if (playerSpriteRenderer != null)
            playerOriginalColor = playerSpriteRenderer.color;

        questionText.gameObject.SetActive(false);
        timerText.gameObject.SetActive(false);
        foreach (Button btn in answerButtons)
            btn.gameObject.SetActive(false);

        if (youWinText != null) youWinText.gameObject.SetActive(false);
        if (gameOverText != null) gameOverText.gameObject.SetActive(false);
        if (totalTimeText != null) totalTimeText.gameObject.SetActive(false);
        if (restartButton != null) restartButton.gameObject.SetActive(false);
        if (continueButton != null) continueButton.gameObject.SetActive(false);

        // ⭐ Load player progress from Firebase FIRST before loading questions
        Debug.Log("[boss2mech] Loading player progress from Firebase...");
        LoadPlayerProgressData(() =>
        {
            LoadQuestionsFromFirebase(() =>
            {
                ShuffleQuestions();
                if (countdownText != null) countdownText.gameObject.SetActive(true);
                StartCoroutine(StartCountdown());
            });
        });

        ShowLoadingLeaderboard();
        LoadLeaderboard();
        StartCoroutine(AutoRefreshLeaderboard());

        if (resetLeaderboardButton != null)
            resetLeaderboardButton.onClick.AddListener(ResetLeaderboard);
    }

    void LoadPlayerProgressData(System.Action onComplete = null)
    {
        // Try CurrentUsername (from login), fall back to PlayerName, then Unknown
        string playerName = PlayerPrefs.GetString("CurrentUsername");
        if (string.IsNullOrEmpty(playerName))
            playerName = PlayerPrefs.HasKey("PlayerName") ? PlayerPrefs.GetString("PlayerName") : "Unknown";
        
        Debug.Log($"[boss2mech] Loading player progress from Firebase for: {playerName}");
        
        PlayerProgressManager progressManager = PlayerProgressManager.Instance;
        if (progressManager != null)
        {
            progressManager.LoadPlayerProgress(playerName, (progress) =>
            {
                if (progress != null)
                {
                    Debug.Log($"[boss2mech] ✓ Loaded progress: {progress.GetProgressString()}");
                }
                else
                {
                    Debug.Log($"[boss2mech] No progress found for player {playerName} on Firebase");
                }
                
                onComplete?.Invoke();
            });
        }
        else
        {
            Debug.LogWarning("[boss2mech] PlayerProgressManager not found, creating dynamically...");
            
            GameObject progressGO = new GameObject("PlayerProgressManager");
            progressManager = progressGO.AddComponent<PlayerProgressManager>();
            
            StartCoroutine(LoadProgressWithDelay(progressManager, playerName, onComplete));
        }
    }

    IEnumerator LoadProgressWithDelay(PlayerProgressManager progressManager, string playerName, System.Action onComplete)
    {
        yield return null; // Wait one frame for initialization
        
        progressManager.LoadPlayerProgress(playerName, (progress) =>
        {
            if (progress != null)
            {
                Debug.Log($"[boss2mech] ✓ Loaded progress (created instance): {progress.GetProgressString()}");
            }
            else
            {
                Debug.Log($"[boss2mech] No Firebase progress found for {playerName}");
            }
            
            onComplete?.Invoke();
        });
    }

    void Update()
    {
        if (!gameStarted || gameOver) return;

        if (!timerPaused)
        {
            questionTimer -= Time.deltaTime;
            if (questionTimer <= 0f)
            {
                questionTimer = 0f;
                CheckAnswer(string.Empty, questions[currentQuestionIndex].correctAnswer);
            }
            UpdateTimerUI();
        }

        if (totalTimerRunning && !gameOver)
            totalGameTimer += Time.deltaTime;
    }

    IEnumerator StartCountdown()
    {
        if (countdownText == null) yield break;

        countdownText.text = "Get Ready!";
        yield return new WaitForSeconds(1f);

        float timer = countdownTime;
        while (timer > 0f)
        {
            countdownText.text = Mathf.Ceil(timer).ToString();
            yield return new WaitForSeconds(1f);
            timer -= 1f;
        }

        countdownText.text = "GO!";
        yield return new WaitForSeconds(1f);
        countdownText.gameObject.SetActive(false);

        gameStarted = true;
        ShowQuestion();
    }

    void UpdateTimerUI()
    {
        if (timerText != null)
            timerText.text = $"Time: {Mathf.Ceil(questionTimer)}s";
    }

    void LoadQuestionsFromFirebase(System.Action onComplete)
    {
        string cacheKey = "Cached_Questions_Stage2_Lvl10";
        string versionKey = "Cached_Version_Stage2_Lvl10";
        string cachedJson = PlayerPrefs.GetString(cacheKey, "");
        string cachedVersion = PlayerPrefs.GetString(versionKey, "0");

        // Load from cache immediately if available
        if (!string.IsNullOrEmpty(cachedJson))
        {
            try
            {
                questions = new List<Question>(JsonHelper.FromJson<Question>(cachedJson));
                Debug.Log($"Loaded {questions.Count} questions from cache for lvl10");
            }
            catch
            {
                Debug.LogWarning("Failed to parse cached questions for lvl10, will use fallback");
                GenerateBoss1QuestionsFallback();
            }
        }
        else
        {
            GenerateBoss1QuestionsFallback();
        }

        // Always invoke callback for cached/fallback
        if (onComplete != null)
            onComplete.Invoke();

#if FIREBASE_INSTALLED
        if (firebaseManager != null && firebaseManager.IsInitialized)
        {
            firebaseManager.ReadData("stage2/lvl10_version", (versionSnapshot) =>
            {
                string serverVersion = versionSnapshot != null && versionSnapshot.Exists 
                    ? versionSnapshot.Value.ToString() 
                    : "0";

                if (serverVersion == cachedVersion && !string.IsNullOrEmpty(cachedJson))
                {
                    Debug.Log($"[lvl10] Questions up to date (version {serverVersion})");
                    return;
                }

                Debug.Log($"[lvl10] Fetching updated questions (server: {serverVersion}, cached: {cachedVersion})");
                firebaseManager.ReadData("stage2/lvl10", (snapshot) =>
                {
                    if (snapshot != null && snapshot.Exists)
                    {
                        List<Question> newQuestions = new List<Question>();
                        foreach (var child in snapshot.Children)
                        {
                            var data = child.Value as Dictionary<string, object>;
                            if (data != null)
                            {
                                Question q = new Question
                                {
                                    questionText = data.ContainsKey("questionText") ? data["questionText"].ToString() : "",
                                    correctAnswer = data.ContainsKey("correctAnswer") ? data["correctAnswer"].ToString() : "",
                                    options = new string[4]
                                };

                                if (data.ContainsKey("options") && data["options"] is List<object> optList)
                                {
                                    for (int i = 0; i < Mathf.Min(optList.Count, 4); i++)
                                        q.options[i] = optList[i].ToString();
                                }

                                newQuestions.Add(q);
                            }
                        }

                        if (newQuestions.Count > 0)
                        {
                            questions = newQuestions;
                            string json = JsonHelper.ToJson(questions.ToArray());
                            PlayerPrefs.SetString(cacheKey, json);
                            PlayerPrefs.SetString(versionKey, serverVersion);
                            PlayerPrefs.Save();
                            Debug.Log($"[lvl10] Updated to {questions.Count} questions (version {serverVersion})");
                        }
                    }
                });
            });
        }
#endif
    }

    void GenerateBoss1QuestionsFallback()
    {
        questions.Clear();

        questions.Add(new Question
        {
            questionText = "Two-Step LCM: Light A = 8s, Light B = 12s → Sync?",
            correctAnswer = "24",
            options = new string[] { "4", "16", "24", "48" }
        });

        questions.Add(new Question
        {
            questionText = "Two-Step GCF: 36 red, 48 blue → largest equal groups?",
            correctAnswer = "12",
            options = new string[] { "6", "12", "8", "18" }
        });

        questions.Add(new Question
        {
            questionText = "Multiple Purchases: 5 candies (0.50) + 2 waters (1.25)",
            correctAnswer = "5.00",
            options = new string[] { "3.75", "5.00", "4.75", "7.00" }
        });

        questions.Add(new Question
        {
            questionText = "Dividing Primes: 2 ÷ 3 rounded to nearest hundredth",
            correctAnswer = "0.67",
            options = new string[] { "0.6", "0.67", "1.5", "0.66" }
        });

        questions.Add(new Question
        {
            questionText = "Comparing Costs: Wall A is 8 sq m at P150/sq m. Wall B is 10 sq m at P100/sq m. Which wall costs more?",
            correctAnswer = "Wall A",
            options = new string[] { "Wall A", "Wall B", "They cost the same", "Wall B costs P500 more" }
        });

        questions.Add(new Question
        {
            questionText = "A wall is 12 m² and paint costs P120/m². Total cost?",
            correctAnswer = "P1,440",
            options = new string[] { "P1,200", "P1,440", "P960", "P2,000" }
        });

        questions.Add(new Question
        {
            questionText = "A runner travels at 8 km/h for 1.5 hours. Distance?",
            correctAnswer = "12 km",
            options = new string[] { "8 km", "10 km", "12 km", "6 km" }
        });

        questions.Add(new Question
        {
            questionText = "A garden is 12 sq m. Sandbox is 1/4 of area. How big?",
            correctAnswer = "3",
            options = new string[] { "3", "4", "6", "12" }
        });

        questions.Add(new Question
        {
            questionText = "A car travels 70 km/h for 3 hours. Distance?",
            correctAnswer = "210 km",
            options = new string[] { "140 km", "100 km", "200 km", "210 km" }
        });

        questions.Add(new Question
        {
            questionText = "Which matches: “Divide the sum of 40 and 20 by 2”?",
            correctAnswer = "(40+20)/2",
            options = new string[] { "40+20÷2", "(40+20)/2", "40+(20/2)", "40÷20+2" }
        });

        questions.Add(new Question
        {
            questionText = "A room is 6 m by 5 m. Tiles cost P80/m². Total?",
            correctAnswer = "P2400",
            options = new string[] { "P480", "P2400", "P1800", "P3000" }
        });

        questions.Add(new Question
        {
            questionText = "A biker travels 18 km in 45 minutes. Speed km/h?",
            correctAnswer = "24",
            options = new string[] { "20", "24", "30", "36" }
        });

        questions.Add(new Question
        {
            questionText = "Wall A costs: 12×90 = 1080. Wall B costs: 14×80 = 1120. Which is more expensive?",
            correctAnswer = "Wall B",
            options = new string[] { "Wall A", "Wall B", "Same", "Wall A cheaper" }
        });

        questions.Add(new Question
        {
            questionText = "A rectangle has length 12 m and width 3 m. Fencing costs P50/m. Total cost?",
            correctAnswer = "P1,500",
            options = new string[] { "P900", "P1,200", "P1,500", "P2,000" }
        });

        questions.Add(new Question
        {
            questionText = "A delivery truck travels 150 km in 3 hours. If it continues for 2 more hours at same speed, distance?",
            correctAnswer = "350",
            options = new string[] { "200", "250", "350", "400" }
        });
    }

    void ShuffleQuestions()
    {
        for (int i = questions.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            Question temp = questions[i];
            questions[i] = questions[j];
            questions[j] = temp;
        }
    }

    void ShowQuestion()
    {
        if (gameOver) return;

        // Skip disabled questions
        while (currentQuestionIndex < questions.Count && !questions[currentQuestionIndex].enabled)
        {
            Debug.Log($"[boss2] ⏭️ Skipping disabled question #{currentQuestionIndex}");
            currentQuestionIndex++;
        }

        if (currentQuestionIndex >= questions.Count)
        {
            Debug.LogWarning("[boss2] All questions exhausted!");
            return;
        }

        questionTimer = 60f;
        timerPaused = false;
        UpdateTimerUI();

        Question q = questions[currentQuestionIndex];

        questionText.text = q.questionText;
        questionText.gameObject.SetActive(true);
        timerText.gameObject.SetActive(true);

        foreach (Button btn in answerButtons)
            btn.gameObject.SetActive(true);

        List<int> order = new List<int> { 0, 1, 2, 3 };
        for (int i = order.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            int t = order[i];
            order[i] = order[j];
            order[j] = t;
        }

        for (int i = 0; i < answerButtons.Length; i++)
        {
            int optIndex = order[i];
            string optionText = q.options[optIndex];

            TMP_Text btnText = answerButtons[i].GetComponentInChildren<TMP_Text>();
            string displayText = optionText;
            if (!string.IsNullOrEmpty(displayText) && displayText.Length >= 3 && displayText[1] == '.' && displayText[2] == ' ' && char.IsLetter(displayText[0]))
            {
                displayText = displayText.Substring(3);
            }
            btnText.text = displayText;

            answerButtons[i].onClick.RemoveAllListeners();
            answerButtons[i].onClick.AddListener(() =>
                CheckAnswer(optionText, q.correctAnswer)
            );
        }
    }

    void CheckAnswer(string chosen, string correct)
    {
        if (gameOver) return;

        timerPaused = true;
        questionText.gameObject.SetActive(false);
        timerText.gameObject.SetActive(false);
        foreach (Button btn in answerButtons)
            btn.gameObject.SetActive(false);

        if (!string.IsNullOrEmpty(chosen) && chosen == correct)
        {
            PlaySFX(playerSlashSource, playerSlashOffset);
            PlaySFX(enemyDamagedSource, enemyDamagedOffset);

            playerAttackCamera.gameObject.SetActive(true);
            enemyAttackCamera.gameObject.SetActive(false);
            StartCoroutine(FlashDamage(enemySpriteRenderer, enemyOriginalColor, enemyHitAnimator, true));
        }
        else
        {
            PlaySFX(enemySlashSource, enemySlashOffset);
            PlaySFX(playerDamagedSource, playerDamagedOffset);

            playerAttackCamera.gameObject.SetActive(false);
            enemyAttackCamera.gameObject.SetActive(true);
            StartCoroutine(FlashDamage(playerSpriteRenderer, playerOriginalColor, playerHitAnimator, false));
        }
    }

    IEnumerator FlashDamage(SpriteRenderer sprite, Color originalColor, Animator targetAnimator, bool isPlayerHit)
    {
        if (targetAnimator != null)
            targetAnimator.SetBool(isHitParameter, true);

        // Blink red twice
        for (int i = 0; i < 2; i++)
        {
            if (sprite != null)
                sprite.color = Color.red;
            yield return new WaitForSeconds(flashDuration);

            if (sprite != null)
                sprite.color = originalColor;
            yield return new WaitForSeconds(flashDuration);
        }

        if (isPlayerHit)
        {
            enemyHealthImages[enemyHealthIndex].SetActive(false);
            enemyHealthIndex++;
            if (enemyHealthIndex >= enemyHealthImages.Length)
            {
                PlaySFX(enemyDeathSource, enemyDeathOffset);
                EndLevel(true);
            }
        }
        else
        {
            playerHealthImages[playerHealthIndex].SetActive(false);
            playerHealthIndex++;
            if (playerHealthIndex >= playerHealthImages.Length)
            {
                PlaySFX(playerDeathSource, playerDeathOffset);
                EndLevel(false);
            }
        }

        if (targetAnimator != null)
            targetAnimator.SetBool(isHitParameter, false);

        yield return new WaitForSeconds(0.2f);

        if (!gameOver)
            NextQuestion();
    }

    void EndLevel(bool playerWon)
    {
        gameOver = true;
        timerPaused = true;
        totalTimerRunning = false;

        if (playerWon)
            enemyAnimator.SetBool(isDeadParameter, true);
        else
            playerAnimator.SetBool(isDeadParameter, true);

        StartCoroutine(EndLevelSequence(playerWon));
    }

    IEnumerator EndLevelSequence(bool playerWon)
    {
        Debug.Log($"[boss2] EndLevelSequence started: playerWon={playerWon}");
        yield return new WaitForSeconds(2f);

        mainCamera.gameObject.SetActive(true);
        playerAttackCamera.gameObject.SetActive(false);
        enemyAttackCamera.gameObject.SetActive(false);

        if (playerWon)
            youWinText.gameObject.SetActive(true);
        else
            gameOverText.gameObject.SetActive(true);

        totalTimeText.gameObject.SetActive(true);
        totalTimeText.text = $"Total Time: {Mathf.Ceil(totalGameTimer)}s";

        if (playerWon)
        {
            Debug.Log("[boss2] Player won! Preparing leaderboard update...");
            // Get full name from Firebase for leaderboard, with fallbacks
            string playerName = "N/A";
            string username = "N/A";
            float finalGameTime = Mathf.Ceil(totalGameTimer);
            
            // Try CurrentUsername first (from login session)
            if (PlayerPrefs.HasKey("CurrentUsername"))
            {
                username = PlayerPrefs.GetString("CurrentUsername").Trim();
                Debug.Log($"[boss2] ✓ Got username from CurrentUsername: '{username}'");
            }
            // Fallback to legacy PlayerName
            else if (PlayerPrefs.HasKey("PlayerName"))
            {
                username = PlayerPrefs.GetString("PlayerName").Trim();
                Debug.Log($"[boss2] Got PlayerName from legacy key: '{username}'");
            }
            
            // If still empty, use fallback
            if (string.IsNullOrWhiteSpace(username))
            {
                username = "Player_" + System.DateTime.Now.Ticks;
                Debug.LogWarning($"[boss2] No username found, using fallback: {username}");
            }
            
            // Try to get full name from Firebase
            try
            {
                FirebaseAuthManager authManager = FirebaseAuthManager.Instance;
                if (authManager != null)
                {
                    // Query by username to get full name
                    authManager.GetFullNameByUsername(username, (fullName) =>
                    {
                        try
                        {
                            if (!string.IsNullOrWhiteSpace(fullName) && fullName != username)
                            {
                                playerName = fullName;
                                Debug.Log($"[boss2] ✓ Got full name from Firebase: '{playerName}'");
                            }
                            else
                            {
                                playerName = username;
                                Debug.Log($"[boss2] Using username as fallback: '{playerName}'");
                            }
                            
                            Debug.Log($"[boss2] ✓ Final playerName='{playerName}', time={finalGameTime}s");
                            
                            // Now do the star system and leaderboard update
                            int starsEarned = 3 - playerHealthIndex; // 3 hearts - hits taken
                            if (starsEarned < 1) starsEarned = 1;
                            if (starsEarned > 3) starsEarned = 3;
                            PlayerPrefs.SetInt("Stage2_Boss_Stars", starsEarned);
                            PlayerPrefs.SetInt("Unlocked_Stage3", 1);
                            PlayerPrefs.Save();
                            if (B10Stars != null && B10Stars.Length == 3)
                            {
                                for (int i = 0; i < B10Stars.Length; i++)
                                    B10Stars[i].SetActive(i < starsEarned);
                            }
                            
                            UpdateLeaderboard(playerName, finalGameTime);
                            CheckAchievements();
                        }
                        catch (System.Exception ex)
                        {
                            Debug.LogError($"[boss2] ❌ Error in GetFullNameByUsername callback: {ex.Message}\n{ex.StackTrace}");
                            playerName = username;
                            Debug.Log($"[boss2] ⚠ Using username fallback: '{playerName}'");
                            
                            int starsEarned = 3 - playerHealthIndex;
                            if (starsEarned < 1) starsEarned = 1;
                            if (starsEarned > 3) starsEarned = 3;
                            PlayerPrefs.SetInt("Stage2_Boss_Stars", starsEarned);
                            PlayerPrefs.SetInt("Unlocked_Stage3", 1);
                            PlayerPrefs.Save();
                            if (B10Stars != null && B10Stars.Length == 3)
                            {
                                for (int i = 0; i < B10Stars.Length; i++)
                                    B10Stars[i].SetActive(i < starsEarned);
                            }
                            
                            UpdateLeaderboard(playerName, finalGameTime);
                            CheckAchievements();
                        }
                    });
                }
                else
                {
                    playerName = username;
                    Debug.LogWarning($"[boss2] FirebaseAuthManager not available, using username: '{playerName}'");
                    Debug.Log($"[boss2] ✓ Final playerName='{playerName}', time={finalGameTime}s");
                    
                    int starsEarned = 3 - playerHealthIndex;
                    if (starsEarned < 1) starsEarned = 1;
                    if (starsEarned > 3) starsEarned = 3;
                    PlayerPrefs.SetInt("Stage2_Boss_Stars", starsEarned);
                    PlayerPrefs.SetInt("Unlocked_Stage3", 1);
                    PlayerPrefs.Save();
                    if (B10Stars != null && B10Stars.Length == 3)
                    {
                        for (int i = 0; i < B10Stars.Length; i++)
                            B10Stars[i].SetActive(i < starsEarned);
                    }
                    
                    UpdateLeaderboard(playerName, finalGameTime);
                    CheckAchievements();
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[boss2] ❌ Exception getting full name: {ex.Message}\n{ex.StackTrace}");
                playerName = username;
                
                int starsEarned = 3 - playerHealthIndex;
                if (starsEarned < 1) starsEarned = 1;
                if (starsEarned > 3) starsEarned = 3;
                PlayerPrefs.SetInt("Stage2_Boss_Stars", starsEarned);
                PlayerPrefs.SetInt("Unlocked_Stage3", 1);
                PlayerPrefs.Save();
                if (B10Stars != null && B10Stars.Length == 3)
                {
                    for (int i = 0; i < B10Stars.Length; i++)
                        B10Stars[i].SetActive(i < starsEarned);
                }
                
                UpdateLeaderboard(playerName, finalGameTime);
                CheckAchievements();
            }
        }

        if (playerWon && continueButton != null)
        {
            continueButton.gameObject.SetActive(true);
            continueButton.onClick.RemoveAllListeners();
            continueButton.onClick.AddListener(() =>
            {
                if (!string.IsNullOrEmpty(nextSceneName))
                    SceneManager.LoadScene(nextSceneName);
            });
        }
        else if (!playerWon && restartButton != null)
        {
            restartButton.gameObject.SetActive(true);
            restartButton.onClick.RemoveAllListeners();
            restartButton.onClick.AddListener(() =>
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            });
        }
    }

    void NextQuestion()
    {
        if (gameOver) return;

        playerAttackCamera.gameObject.SetActive(false);
        enemyAttackCamera.gameObject.SetActive(false);

        questionTimer = 60f;
        timerPaused = false;
        UpdateTimerUI();

        currentQuestionIndex++;
        if (currentQuestionIndex < questions.Count)
            ShowQuestion();
    }

    void LoadLeaderboard()
    {
        Debug.Log("[boss2mech] LoadLeaderboard() called for leaderboards/boss/boss2");
        
        if (leaderboardHelper == null)
        {
            Debug.LogWarning("[boss2mech] leaderboardHelper is null! Cannot load leaderboard.");
            return;
        }

        leaderboardHelper.GetLeaderboard(LevelId, (leaderboardEntries) =>
        {
            if (leaderboardEntries == null)
            {
                Debug.LogWarning("[boss2mech] leaderboardEntries is null");
                return;
            }
            
            Debug.Log($"[boss2mech] LoadLeaderboard received {leaderboardEntries.Count} entries");
            DisplayLeaderboard(leaderboardEntries);
        }, Stage);
    }

    void UpdateLeaderboard(string playerName, float totalTime)
    {
        Debug.Log($"[boss2] UpdateLeaderboard called: playerName={playerName}, totalTime={totalTime}");
        if (leaderboardHelper == null)
        {
            Debug.LogWarning("[boss2] Leaderboard helper not initialized!");
            return;
        }

        // Calculate stars earned
        int starsEarned = 3 - playerHealthIndex;
        if (starsEarned < 1) starsEarned = 1;
        if (starsEarned > 3) starsEarned = 3;

        Debug.Log($"[boss2] Calling SubmitScoreWithProgress with levelId={LevelId}, name={playerName}, time={totalTime}, stars={starsEarned}, stage={Stage}");
        
        // Submit score AND stars to Firebase
        leaderboardHelper.SubmitScoreWithProgress(LevelId, playerName, totalTime, starsEarned, (success, rank) =>
        {
            Debug.Log($"[boss2] SubmitScoreWithProgress callback: success={success}, rank={rank}");
            if (success)
            {
                Debug.Log($"[boss2] ✓ Score and stars saved! {playerName} ranked #{rank} with {starsEarned} stars");
                
                // Save level completion data
                leaderboardHelper.SaveLevelCompletion(playerName, LevelId, starsEarned, Stage);
                                // ✅ IMPORTANT: Also save stars to PlayerPrefs for unlocking system
                string stageStarsKey = $"Stage{Stage}_Stars";
                int existingStars = PlayerPrefs.GetInt(stageStarsKey, 0);
                int bestStars = Mathf.Max(existingStars, starsEarned);
                PlayerPrefs.SetInt(stageStarsKey, bestStars);
                PlayerPrefs.Save();
                Debug.Log($"[boss2] ✅ Saved to PlayerPrefs: {stageStarsKey} = {bestStars}⭐");
                
                // ✅ AUTO-UNLOCK: Unlock next level/stage based on stars earned
                UnlockNextLevelOrStage(bestStars);
                                // Check if this stage is now complete (all 5 levels in stage have stars)
                CheckAndSaveStageCompletion(playerName, starsEarned);
                
                // If offline, queue it for sync
                if (!firebaseManager.IsOnline)
                {
                    offlineSyncManager.QueueScore(LevelId, playerName, totalTime);
                    Debug.Log($"[boss2] ℹ Offline - score queued for sync");
                }
            }

            // Reload leaderboard display
            LoadLeaderboard();
        }, Stage);
    }

    void CheckAndSaveStageCompletion(string playerName, int starsEarned)
    {
        // Stage 2: Check if all 5 levels (lvl6-10) are completed
        if (Stage == 2)
        {
            int totalStars = 0;
            for (int lvl = 6; lvl <= 10; lvl++)
            {
                totalStars += PlayerPrefs.GetInt($"Stage2_lvl{lvl}_Stars", 0);
            }

            Debug.Log($"[boss2] Stage 2 Check: {totalStars}/15 stars earned");

            if (totalStars >= 15)  // Need 15 stars to complete Stage 2
            {
                Debug.Log($"[boss2] ✓ Stage 2 Complete! {totalStars} stars");
                leaderboardHelper.SaveStageCompletion(playerName, Stage, totalStars);
                PlayerPrefs.SetInt("Stage2_Complete", 1);
                PlayerPrefs.Save();
            }
        }
    }

    private void DisplayLeaderboard(List<FirebaseLeaderboardHelper.LeaderboardEntry> leaderboardEntries)
    {
        if (leaderboardEntries == null)
        {
            Debug.LogWarning("[boss2mech] DisplayLeaderboard: leaderboardEntries is null");
            return;
        }
        
        Debug.Log($"[boss2mech] DisplayLeaderboard: array length = {leaderboardEntries.Count}");
        
        for (int i = 0; i < 10; i++)
        {
            string name = i < leaderboardEntries.Count ? AbbreviateName(leaderboardEntries[i].playerName) : "---";
            string time = i < leaderboardEntries.Count ? SecondsToHHMMSS(leaderboardEntries[i].time) : "---";
            
            Debug.Log($"[boss2mech] Row {i}: {name} - {time}");
            
            if (txtNames[i] != null)
                txtNames[i].text = name;
            if (txtTimes[i] != null)
                txtTimes[i].text = time;
        }
    }

    private string SecondsToHHMMSS(float seconds)
    {
        int h = (int)(seconds / 3600);
        int m = (int)((seconds % 3600) / 60);
        int s = (int)(seconds % 60);
        return string.Format("{0:00}:{1:00}:{2:00}", h, m, s);
    }

    void ShowLoadingLeaderboard()
    {
        Debug.Log("[boss2mech] ShowLoadingLeaderboard() - displaying loading state");
        for (int i = 0; i < 10; i++)
        {
            if (txtNames[i] != null)
                txtNames[i].text = "Loading...";
            if (txtTimes[i] != null)
                txtTimes[i].text = "Loading...";
        }
    }

    IEnumerator AutoRefreshLeaderboard()
    {
        Debug.Log("[boss2mech] AutoRefreshLeaderboard() started - will refresh every 10 seconds");
        while (!gameOver)
        {
            yield return new WaitForSeconds(10f);
            if (!gameOver)
            {
                Debug.Log("[boss2mech] AutoRefreshLeaderboard() - refreshing");
                LoadLeaderboard();
            }
        }
        Debug.Log("[boss2mech] AutoRefreshLeaderboard() ended");
    }

    void ResetLeaderboard()
    {
        if (leaderboardHelper == null)
            return;

        leaderboardHelper.ClearLeaderboard(LevelId);

        for (int i = 0; i < 10; i++)
        {
            if (txtNames[i] != null)
                txtNames[i].text = "---";
            if (txtTimes[i] != null)
                txtTimes[i].text = "---";
        }

        Debug.Log("[boss2mech] ✓ Leaderboard reset!");
    }

    void PlaySFX(AudioSource source, float offset)
    {
        if (source == null) return;
        StartCoroutine(PlaySFXOffset(source, offset));
    }

    IEnumerator PlaySFXOffset(AudioSource source, float offset)
    {
        if (offset < 0f)
        {
            float cutTime = Mathf.Abs(offset);
            if (cutTime < source.clip.length)
                source.time = cutTime;
            else
                source.time = source.clip.length - 0.01f;
            source.Play();
        }
        else
        {
            yield return new WaitForSeconds(offset);
            source.Play();
        }
    }

    private string AbbreviateName(string fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            return "N/A";

        string[] parts = fullName.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
        
        if (parts.Length == 0)
            return "N/A";
        
        if (parts.Length == 1)
            return parts[0];
        
        // Multiple words: "John Alexander Smith" → "J. A. Smith"
        string abbreviated = "";
        for (int i = 0; i < parts.Length - 1; i++)
        {
            abbreviated += parts[i][0] + ". ";
        }
        abbreviated += parts[parts.Length - 1];
        
        return abbreviated;
    }

    void UnlockNextLevelOrStage(int bestStars)
    {
        if (bestStars < 1) return; // Need at least 1 star
        
        // Map LevelId to next unlock (boss2 is lvl10, unlocks lvl11)
        string nextLevel = (LevelId == "lvl1") ? "lvl2" :
                          (LevelId == "lvl2") ? "lvl3" :
                          (LevelId == "lvl3") ? "lvl4" :
                          (LevelId == "lvl4") ? "lvl5" :
                          (LevelId == "lvl5") ? "lvl6" :
                          (LevelId == "lvl6") ? "lvl7" :
                          (LevelId == "lvl7") ? "lvl8" :
                          (LevelId == "lvl8") ? "lvl9" :
                          (LevelId == "lvl9") ? "lvl10" :
                          (LevelId == "lvl10") ? "lvl11" :
                          (LevelId == "lvl11") ? "lvl12" :
                          (LevelId == "lvl12") ? "lvl13" :
                          (LevelId == "lvl13") ? "lvl14" :
                          (LevelId == "lvl14") ? "lvl21" : "";
        
        if (!string.IsNullOrEmpty(nextLevel))
        {
            int nextLevelNumber = int.Parse(nextLevel.Substring(3));
            PlayerPrefs.SetInt($"Unlocked_B{nextLevelNumber}", 1);
            PlayerPrefs.Save();
            Debug.Log($"[boss2] ✅ Unlocked next level: {nextLevel}");
        }
        
        // Check if stage is complete (needs 15 total stars)
        if (Stage < 4)
        {
            int stageStars = 0;
            int levelsInStage = (Stage == 1) ? 5 : (Stage == 2) ? 5 : (Stage == 3) ? 4 : 0;
            
            for (int i = 0; i < levelsInStage; i++)
            {
                stageStars += PlayerPrefs.GetInt($"B{(Stage * 5 - 4) + i}_Stars", 0);
            }
            
            if (stageStars >= 15 && Stage < 4)
            {
                PlayerPrefs.SetInt($"Unlocked_Stage{Stage + 1}", 1);
                PlayerPrefs.Save();
                Debug.Log($"[boss2] ✅ Stage {Stage} complete! Unlocked Stage {Stage + 1}");
            }
        }
    }

    private void CheckAchievements()
    {
        try
        {
            AchievementManager achievementManager = AchievementManager.Instance;
            if (achievementManager != null)
            {
                achievementManager.RefreshAchievements();
                Debug.Log("[boss2] ✓ Achievements refreshed");
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning($"[boss2] Could not refresh achievements: {ex.Message}");
        }
    }
}
