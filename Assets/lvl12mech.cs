using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

public class lvl12 : MonoBehaviour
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

    [Header("Star System for B12")]
    public GameObject[] B12Stars; // Assign 3 star images in inspector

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

    private const string LeaderboardNameKey = "Leaderboard_Lvl12_Name_";
    private const string LeaderboardTimeKey = "Leaderboard_Lvl12_Time_";
    private const string LevelId = "lvl12";
    private const int Stage = 3;

    private FirebaseManager firebaseManager;
    private FirebaseLeaderboardHelper leaderboardHelper;
    private FirebaseOfflineSyncManager offlineSyncManager;

    void Start()
    {
        // Set the next scene name for Continue button (Stage 3 menu)
        nextSceneName = "Stage3OPTIONS";

        // Initialize Firebase managers first
        firebaseManager = FirebaseManager.Instance;
        offlineSyncManager = FirebaseOfflineSyncManager.Instance;
        
        if (leaderboardHelper == null)
            leaderboardHelper = gameObject.AddComponent<FirebaseLeaderboardHelper>();

        // Store original sprite colors
        if (enemySpriteRenderer != null)
            enemyOriginalColor = enemySpriteRenderer.color;
        if (playerSpriteRenderer != null)
            playerOriginalColor = playerSpriteRenderer.color;

        // Hide UI initially
        questionText.gameObject.SetActive(false);
        timerText.gameObject.SetActive(false);
        foreach (Button btn in answerButtons)
            btn.gameObject.SetActive(false);

        if (youWinText != null) youWinText.gameObject.SetActive(false);
        if (gameOverText != null) gameOverText.gameObject.SetActive(false);
        if (totalTimeText != null) totalTimeText.gameObject.SetActive(false);
        if (restartButton != null) restartButton.gameObject.SetActive(false);
        if (continueButton != null) continueButton.gameObject.SetActive(false);

        // Initialize cameras
        playerAttackCamera.gameObject.SetActive(false);
        enemyAttackCamera.gameObject.SetActive(false);
        if (mainCamera != null) mainCamera.gameObject.SetActive(true);

        // 5-STEP INITIALIZATION SEQUENCE
        LoadPlayerProgressData(() => {
            CheckLevelUnlock(() => {
                DisplaySavedStars();
                LoadQuestionsFromFirebase(() => {
                    ShuffleQuestions();
                    if (countdownText != null) countdownText.gameObject.SetActive(true);
                    ShowLoadingLeaderboard();
                    LoadLeaderboard();
                    StartCoroutine(AutoRefreshLeaderboardCoroutine());
                    if (resetLeaderboardButton != null)
                        resetLeaderboardButton.onClick.AddListener(ResetLeaderboard);
                    StartCoroutine(StartCountdown());
                });
            });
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

   // Fallback questions used if Firebase unavailable or empty
   void GenerateLvl12Questions()
{
    questions.Clear();

    questions.Add(new Question
    {
        questionText = "Radius Finder: The distance across a circular table (the diameter) is 80 cm. What is the radius?",
        correctAnswer = "40 cm",
        options = new string[] { "160 cm", "40 cm", "80 cm", "20 cm" }
    });

    questions.Add(new Question
    {
        questionText = "Diameter Finder: The radius of a circular path is 15 meters. How long is the distance straight across the path (the diameter)?",
        correctAnswer = "30 meters",
        options = new string[] { "7.5 meters", "30 meters", "45 meters", "15 meters" }
    });

    questions.Add(new Question
    {
        questionText = "Circumference Code (Estimation): If the diameter of a wheel is 10 cm, about how long is the circumference? (Use π ≈ 3)",
        correctAnswer = "30 cm",
        options = new string[] { "10 cm", "30 cm", "50 cm", "100 cm" }
    });

    questions.Add(new Question
    {
        questionText = "Area of a Circle (Estimation): A circular rug has a radius of 2 meters. Estimate the area of the rug. (Area = π r^2, use π ≈ 3)",
        correctAnswer = "12 sq meters",
        options = new string[] { "6 sq meters", "12 sq meters", "4 sq meters", "36 sq meters" }
    });

    questions.Add(new Question
    {
        questionText = "Center Point: Which part of a circle is the line segment from the center to any point on the boundary?",
        correctAnswer = "Radius",
        options = new string[] { "Diameter", "Arc", "Chord", "Radius" }
    });

    questions.Add(new Question
    {
        questionText = "Half the Distance: A circle has a diameter of 18 cm. What is its radius?",
        correctAnswer = "9 cm",
        options = new string[] { "6 cm", "9 cm", "12 cm", "18 cm" }
    });

    questions.Add(new Question
    {
        questionText = "Curvy Distance: A circle has a radius of 3 cm. Estimate its circumference using π ≈ 3.",
        correctAnswer = "18 cm",
        options = new string[] { "9 cm", "12 cm", "18 cm", "27 cm" }
    });

    questions.Add(new Question
    {
        questionText = "Flat Area: A circle has a diameter of 10 cm. Estimate its area (π ≈ 3).",
        correctAnswer = "50 sq cm",
        options = new string[] { "25 sq cm", "50 sq cm", "75 sq cm", "100 sq cm" }
    });
}

    void LoadQuestionsFromFirebase(System.Action onComplete)
    {
        // Load cached questions as fallback only
        string cacheKey = $"questions_cache_stage{Stage}_{LevelId}";
        string versionKey = $"questions_cache_stage{Stage}_{LevelId}_version";
        string cachedJson = PlayerPrefs.GetString(cacheKey, "");
        int cachedVersion = PlayerPrefs.GetInt(versionKey, 0);
        
        List<Question> cachedQuestionsList = new List<Question>();
        bool hasCache = false;
        
        if (!string.IsNullOrEmpty(cachedJson))
        {
            try
            {
                var wrapper = JsonUtility.FromJson<QuestionListWrapper>(cachedJson);
                if (wrapper != null && wrapper.items != null && wrapper.items.Length > 0)
                {
                    cachedQuestionsList = new List<Question>(wrapper.items);
                    hasCache = true;
                    Debug.Log($"[{LevelId}] Cached questions available as fallback: {cachedQuestionsList.Count} questions");
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[{LevelId}] Cache parse failed: {e.Message}");
            }
        }

        // PRIORITY: ALWAYS fetch from Firebase first when available
        // (Removed #if FIREBASE_INSTALLED check - always attempt Firebase loading)
        if (firebaseManager != null && firebaseManager.IsOnline)
        {
            Debug.Log($"[{LevelId}] ⭐⭐⭐ PRIORITY: Fetching FIREBASE questions (ignoring cache)...");
            
            firebaseManager.ReadData("stage3/lvl12", (snapshot) =>
            {
                if (snapshot != null && snapshot.Exists)
                {
                    try
                    {
                        List<Question> firebaseQuestions = new List<Question>();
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

                                firebaseQuestions.Add(q);
                            }
                        }

                        if (firebaseQuestions.Count > 0)
                        {
                            questions = firebaseQuestions;
                            
                            // Update cache with Firebase data
                            var w = new QuestionListWrapper { items = questions.ToArray() };
                            string json = JsonUtility.ToJson(w);
                            PlayerPrefs.SetString(cacheKey, json);
                            PlayerPrefs.SetInt(versionKey, System.DateTime.Now.GetHashCode());
                            PlayerPrefs.Save();
                            
                            Debug.Log($"[{LevelId}] ✅ SUCCESS: Loaded {questions.Count} FRESH questions from FIREBASE! (cache updated)");
                            onComplete?.Invoke();
                            return;
                        }
                        else
                        {
                            Debug.LogWarning($"[{LevelId}] Firebase snapshot exists but no questions found");
                        }
                    }
                    catch (System.Exception ex)
                    {
                        Debug.LogError($"[{LevelId}] ❌ ERROR parsing Firebase questions: {ex.Message}");
                    }
                }
                else
                {
                    Debug.LogWarning($"[{LevelId}] Firebase snapshot is null or doesn't exist");
                }

                // Firebase fetch failed or returned no data
                if (hasCache && cachedQuestionsList.Count > 0)
                {
                    questions = cachedQuestionsList;
                    Debug.LogWarning($"[{LevelId}] ⚠️  Firebase unavailable, falling back to {cachedQuestionsList.Count} cached questions");
                    onComplete?.Invoke();
                }
                else
                {
                    Debug.LogWarning($"[{LevelId}] ❌ No Firebase data and no cache, using fallback");
                    GenerateLvl12Questions();
                    onComplete?.Invoke();
                }
            });

            return;
        }

        // Firebase not available - use cache or fallback
        if (hasCache && cachedQuestionsList.Count > 0)
        {
            questions = cachedQuestionsList;
            Debug.Log($"[{LevelId}] Firebase not available, using {cachedQuestionsList.Count} cached questions");
            onComplete?.Invoke();
        }
        else
        {
            Debug.Log($"[{LevelId}] No Firebase and no cache, using fallback questions");
            GenerateLvl12Questions();
            onComplete?.Invoke();
        }
    }

    [System.Serializable]
    private class QuestionListWrapper
    {
        public Question[] items;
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
            Debug.Log($"[lvl12mech] ⏭️ Skipping disabled question #{currentQuestionIndex}");
            currentQuestionIndex++;
        }

        if (currentQuestionIndex >= questions.Count)
        {
            Debug.LogWarning("[lvl12mech] All questions exhausted!");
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
            // Strip any legacy "X. " prefixes if present
            string displayText = optionText;
            if (!string.IsNullOrEmpty(displayText) && displayText.Length >= 3 && displayText[1] == '.' && displayText[2] == ' ' && char.IsLetter(displayText[0]))
            {
                displayText = displayText.Substring(3);
            }
            btnText.text = displayText;

            answerButtons[i].onClick.RemoveAllListeners();
            answerButtons[i].onClick.AddListener(() =>
                CheckAnswer(displayText, q.correctAnswer)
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
        Debug.Log($"[lvl12mech] EndLevelSequence started: playerWon={playerWon}");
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

        // ---------------- STAR SYSTEM ----------------
        if (playerWon)
        {
            Debug.Log("[lvl12mech] Player won! Preparing leaderboard update...");
            int starsEarned = 3 - playerHealthIndex;
            if (starsEarned < 1) starsEarned = 1;
            if (starsEarned > 3) starsEarned = 3;

            PlayerPrefs.SetInt("Stage12_Stars", starsEarned);
            PlayerPrefs.Save();
            ProgressManager.Instance.SaveProgressToFirebase();

            if (B12Stars != null && B12Stars.Length == 3)
            {
                for (int i = 0; i < B12Stars.Length; i++)
                    B12Stars[i].SetActive(i < starsEarned);
            }

            // Get full name from Firebase for leaderboard, with fallbacks
            string playerName = "N/A";
            string username = "N/A";
            float finalGameTime = Mathf.Ceil(totalGameTimer);
            
            // Try CurrentUsername first (from login session)
            if (PlayerPrefs.HasKey("CurrentUsername"))
            {
                username = PlayerPrefs.GetString("CurrentUsername").Trim();
                Debug.Log($"[lvl12mech] ✓ Got username from CurrentUsername: '{username}'");
            }
            // Fallback to legacy PlayerName
            else if (PlayerPrefs.HasKey("PlayerName"))
            {
                username = PlayerPrefs.GetString("PlayerName").Trim();
                Debug.Log($"[lvl12mech] Got PlayerName from legacy key: '{username}'");
            }
            
            // If still empty, use fallback
            if (string.IsNullOrWhiteSpace(username))
            {
                username = "Player_" + System.DateTime.Now.Ticks;
                Debug.LogWarning($"[lvl12mech] No username found, using fallback: {username}");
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
                                Debug.Log($"[lvl12mech] ✓ Got full name from Firebase: '{playerName}'");
                            }
                            else
                            {
                                playerName = username;
                                Debug.Log($"[lvl12mech] Using username as fallback: '{playerName}'");
                            }
                            
                            Debug.Log($"[lvl12mech] ✓ Final playerName='{playerName}', time={finalGameTime}s");
                            UpdateLeaderboard(playerName, finalGameTime);
                            CheckAchievements();
                        }
                        catch (System.Exception ex)
                        {
                            Debug.LogError($"[lvl12mech] ❌ Error in GetFullNameByUsername callback: {ex.Message}\n{ex.StackTrace}");
                            // Fallback: use username
                            playerName = username;
                            Debug.Log($"[lvl12mech] ⚠ Using username fallback: '{playerName}'");
                            UpdateLeaderboard(playerName, finalGameTime);
                            CheckAchievements();
                        }
                    });
                }
                else
                {
                    playerName = username;
                    Debug.LogWarning($"[lvl12mech] FirebaseAuthManager not available, using username: '{playerName}'");
                    Debug.Log($"[lvl12mech] ✓ Final playerName='{playerName}', time={finalGameTime}s");
                    UpdateLeaderboard(playerName, finalGameTime);
                    CheckAchievements();
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[lvl12mech] ❌ Exception getting full name: {ex.Message}\n{ex.StackTrace}");
                playerName = username;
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
                // Simply load next scene (unlocking already happened automatically after score submission)
                if (!string.IsNullOrEmpty(nextSceneName))
                {
                    Debug.Log($"[lvl12mech] Continue button: Loading next scene '{nextSceneName}'");
                    SceneManager.LoadScene(nextSceneName);
                }
                else
                {
                    Debug.LogWarning("[lvl12mech] ⚠️ nextSceneName is not set in Inspector");
                    SceneManager.LoadScene(SceneManager.GetActiveScene().name);
                }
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
        if (leaderboardHelper == null)
        {
            Debug.LogWarning("[lvl12mech] Leaderboard helper is null!");
            return;
        }

        Debug.Log("[lvl12mech] Loading leaderboard from leaderboards/stage3/lvl12");
        leaderboardHelper.GetLeaderboard(LevelId, (leaderboardEntries) =>
        {
            Debug.Log($"[lvl12mech] Received {leaderboardEntries.Count} leaderboard entries");
            DisplayLeaderboard(leaderboardEntries);
        }, Stage);
    }

    private void DisplayLeaderboard(List<FirebaseLeaderboardHelper.LeaderboardEntry> leaderboardEntries)
    {
        Debug.Log($"[lvl12mech] DisplayLeaderboard called with {leaderboardEntries?.Count ?? 0} entries");
        
        // Check if arrays are assigned
        if (txtNames == null || txtNames.Length == 0)
        {
            Debug.LogError("[lvl12mech] ❌ ERROR: txtNames array is not assigned or is empty! Please assign TMP_Text elements in Inspector.");
            return;
        }
        if (txtTimes == null || txtTimes.Length == 0)
        {
            Debug.LogError("[lvl12mech] ❌ ERROR: txtTimes array is not assigned or is empty! Please assign TMP_Text elements in Inspector.");
            return;
        }
        
        Debug.Log($"[lvl12mech] ✓ txtNames array length: {txtNames.Length}");
        Debug.Log($"[lvl12mech] ✓ txtTimes array length: {txtTimes.Length}");
        
        if (leaderboardEntries == null)
        {
            Debug.LogWarning("[lvl12mech] Leaderboard entries is null!");
            leaderboardEntries = new List<FirebaseLeaderboardHelper.LeaderboardEntry>();
        }
        
        Debug.Log($"[lvl12mech] Populating {txtNames.Length} text elements with {leaderboardEntries.Count} leaderboard entries...");
        
        for (int i = 0; i < 10; i++)
        {
            if (i >= txtNames.Length || i >= txtTimes.Length)
            {
                Debug.LogWarning($"[lvl12mech] ⚠️  Index {i} exceeds array length (txtNames: {txtNames.Length}, txtTimes: {txtTimes.Length})");
                break;
            }
            
            string displayName = i < leaderboardEntries.Count ? AbbreviateName(leaderboardEntries[i].playerName) : "---";
            string displayTime = i < leaderboardEntries.Count ? SecondsToHHMMSS(leaderboardEntries[i].time) : "---";
            
            if (txtNames[i] != null)
            {
                txtNames[i].text = displayName;
                Debug.Log($"[lvl12mech] Row {i}: '{displayName}' - {displayTime}");
            }
            else
            {
                Debug.LogWarning($"[lvl12mech] txtNames[{i}] is null!");
            }
            
            if (txtTimes[i] != null)
            {
                txtTimes[i].text = displayTime;
            }
            else
            {
                Debug.LogWarning($"[lvl12mech] txtTimes[{i}] is null!");
            }
        }
    }

    void UpdateLeaderboard(string playerName, float totalTime)
    {
        Debug.Log($"[lvl12mech] UpdateLeaderboard called: playerName={playerName}, totalTime={totalTime}");
        if (leaderboardHelper == null)
        {
            Debug.LogWarning("[lvl12mech] Leaderboard helper not initialized!");
            return;
        }

        // Calculate stars earned
        int starsEarned = 3 - playerHealthIndex;
        if (starsEarned < 1) starsEarned = 1;
        if (starsEarned > 3) starsEarned = 3;

        Debug.Log($"[lvl12mech] ✓ Calling SubmitScoreWithProgress with levelId={LevelId}, name={playerName}, time={totalTime}, stars={starsEarned}, stage={Stage}");
        
        // Submit score AND stars to Firebase (via REST API or SDK fallback)
        // Wrap entire call in try-catch to prevent DllNotFoundException from crashing
        try
        {
            leaderboardHelper.SubmitScoreWithProgress(LevelId, playerName, totalTime, starsEarned, (success, rank) =>
            {
                try
                {
                    Debug.Log($"[lvl12mech] SubmitScoreWithProgress callback: success={success}, rank={rank}");
                    if (success)
                    {
                        Debug.Log($"[lvl12mech] ✓ Score and stars saved! {playerName} ranked #{rank} with {starsEarned} stars");
                        
                        // ✅ IMPORTANT: Also save stars to PlayerPrefs for unlocking system
                        string stageStarsKey = $"Stage{Stage}_Stars";
                        int existingStars = PlayerPrefs.GetInt(stageStarsKey, 0);
                        int bestStars = Mathf.Max(existingStars, starsEarned);
                        PlayerPrefs.SetInt(stageStarsKey, bestStars);
                        PlayerPrefs.Save();
                        Debug.Log($"[lvl12mech] ✅ Saved to PlayerPrefs: {stageStarsKey} = {bestStars}⭐");
                        
                        // ✅ AUTO-UNLOCK: Unlock next level/stage based on stars earned
                        UnlockNextLevelOrStage(bestStars);
                        
                        // Save level completion data (safe now with error handling)
                        leaderboardHelper.SaveLevelCompletion(playerName, LevelId, starsEarned, Stage);
                        
                        // Check if this stage is now complete (all 5 levels in stage have stars)
                        CheckAndSaveStageCompletion(playerName, starsEarned);
                        
                        // If offline, queue it for sync
                        if (firebaseManager != null)
                        {
                            try
                            {
                                if (!firebaseManager.IsOnline)
                                {
                                    offlineSyncManager.QueueScore(LevelId, playerName, totalTime);
                                    Debug.Log($"[lvl12mech] ℹ Offline - score queued for sync");
                                }
                            }
                            catch { } // Silently continue if offline check fails
                        }
                    }

                    // Reload leaderboard display
                    LoadLeaderboard();
                }
                catch (System.Exception ex)
                {
                    Debug.LogError($"[lvl12mech] Error in SubmitScoreWithProgress callback: {ex.Message}\n{ex.StackTrace}");
                    // Still reload leaderboard even if there was an error
                    LoadLeaderboard();
                }
            }, Stage);
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[lvl12mech] Exception calling SubmitScoreWithProgress: {ex.GetType().Name}: {ex.Message}");
            Debug.Log($"[lvl12mech] Stack trace: {ex.StackTrace}");
            // Still try to reload leaderboard
            LoadLeaderboard();
        }
    }

    private string SecondsToHHMMSS(float seconds)
    {
        int h = (int)(seconds / 3600);
        int m = (int)((seconds % 3600) / 60);
        int s = (int)(seconds % 60);
        return string.Format("{0:00}:{1:00}:{2:00}", h, m, s);
    }

    void CheckAndSaveStageCompletion(string playerName, int starsEarned)
    {
        // For Stage 3 (lvl11-lvl15), check if all 5 levels are completed
        if (Stage == 3)
        {
            int totalStars = 0;
            for (int lvl = 11; lvl <= 15; lvl++)
            {
                totalStars += PlayerPrefs.GetInt($"Stage3_lvl{lvl}_Stars", 0);
            }

            Debug.Log($"[lvl12] Stage 3 Check: {totalStars}/15 stars earned");

            if (totalStars >= 15)  // Need 15 stars to complete Stage 3
            {
                Debug.Log($"[lvl12] ✓ Stage 3 Complete! {totalStars} stars");
                leaderboardHelper.SaveStageCompletion(playerName, Stage, totalStars);
                PlayerPrefs.SetInt("Stage3_Complete", 1);
                PlayerPrefs.Save();
            }
        }
    }

    void ShowLoadingLeaderboard()
    {
        if (txtNames == null || txtNames.Length == 0) return;
        
        // Show "Loading leaderboard..." in first row
        if (txtNames[0] != null)
            txtNames[0].text = "Loading leaderboard...";
        
        // Fill remaining 9 rows with "---"
        for (int i = 1; i < 10; i++)
        {
            if (txtNames[i] != null)
                txtNames[i].text = "---";
            if (txtTimes[i] != null)
                txtTimes[i].text = "---";
        }
        
        Debug.Log("[lvl12mech] Showing loading leaderboard display");
    }

    void AutoRefreshLeaderboard()
    {
        Debug.Log("[lvl12mech] Starting auto-refresh leaderboard loop (10 second interval, 20 second max)");
        StartCoroutine(AutoRefreshLeaderboardCoroutine());
    }

    private IEnumerator AutoRefreshLeaderboardCoroutine()
    {
        float timeAfterGameOver = 0f;
        
        while (timeAfterGameOver <= 20f)
        {
            yield return new WaitForSeconds(10f);
            
            if (gameOver)
            {
                timeAfterGameOver += 10f;
            }
            
            if (timeAfterGameOver <= 20f && leaderboardHelper != null)
            {
                Debug.Log("[lvl12mech] 🔄 Auto-refreshing leaderboard...");
                LoadLeaderboard();
            }
        }
        
        Debug.Log("[lvl12mech] Leaderboard auto-refresh stopped (20s after game end)");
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

        Debug.Log("[lvl12mech] ✓ Leaderboard reset!");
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

    private void CheckAchievements()
    {
        try
        {
            AchievementManager achievementManager = AchievementManager.Instance;
            if (achievementManager != null)
            {
                achievementManager.RefreshAchievements();
                Debug.Log("[lvl12mech] ✓ Achievements refreshed");
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning($"[lvl12mech] Could not refresh achievements: {ex.Message}");
        }
    }

    void LoadPlayerProgressData(System.Action onComplete = null)
    {
        string playerName = PlayerPrefs.GetString("CurrentUsername");
        if (string.IsNullOrEmpty(playerName))
            playerName = PlayerPrefs.HasKey("PlayerName") ? PlayerPrefs.GetString("PlayerName") : "Unknown";
        
        Debug.Log($"[lvl12mech] Loading player progress from Firebase for: {playerName}");
        
        PlayerProgressManager progressManager = PlayerProgressManager.Instance;
        if (progressManager != null)
        {
            progressManager.LoadPlayerProgress(playerName, (progress) =>
            {
                if (progress != null)
                {
                    Debug.Log($"[lvl12mech] ✓ Loaded progress: {progress.GetProgressString()}");
                }
                else
                {
                    Debug.Log($"[lvl12mech] No progress found for player {playerName} on Firebase");
                }
                
                onComplete?.Invoke();
            });
        }
        else
        {
            Debug.LogWarning("[lvl12mech] PlayerProgressManager not found, skipping progress load");
            onComplete?.Invoke();
        }
    }

    void CheckLevelUnlock(System.Action onComplete)
    {
        string playerName = PlayerPrefs.GetString("CurrentUsername");
        if (string.IsNullOrEmpty(playerName))
            playerName = PlayerPrefs.HasKey("PlayerName") ? PlayerPrefs.GetString("PlayerName") : "Unknown";

        string unlockKey = $"Unlocked_B12";
        bool isUnlocked = PlayerPrefs.GetInt(unlockKey, 0) == 1;

        if (isUnlocked)
        {
            Debug.Log($"[lvl12mech] ✓ B12 is UNLOCKED for {playerName}");
            onComplete?.Invoke();
        }
        else
        {
            Debug.LogWarning($"[lvl12mech] ❌ B12 is LOCKED for {playerName}! Loading main menu...");
            StartCoroutine(ReturnToMainMenu());
        }
    }

    void DisplaySavedStars()
    {
        int savedStars = PlayerPrefs.GetInt("Stage3_Stars_Lvl12", 0);
        
        if (savedStars > 0)
        {
            Debug.Log($"[lvl12mech] ⭐ Displaying {savedStars} saved stars for this level");
            
            if (B12Stars != null && B12Stars.Length == 3)
            {
                for (int i = 0; i < B12Stars.Length; i++)
                {
                    bool shouldShow = i < savedStars;
                    B12Stars[i].SetActive(shouldShow);
                    Debug.Log($"[lvl12mech] Star {i + 1}: {(shouldShow ? "✓ VISIBLE" : "✗ hidden")}");
                }
            }
            else
            {
                Debug.LogWarning("[lvl12mech] B12Stars array not properly assigned in Inspector!");
            }
        }
        else
        {
            Debug.Log("[lvl12mech] No saved stars for this level yet");
            
            if (B12Stars != null && B12Stars.Length == 3)
            {
                for (int i = 0; i < B12Stars.Length; i++)
                    B12Stars[i].SetActive(false);
            }
        }
    }

    void LoadUserStarsFromFirebase()
    {
        if (leaderboardHelper == null) return;

        string playerName = PlayerPrefs.GetString("CurrentUsername");
        if (string.IsNullOrEmpty(playerName))
            playerName = PlayerPrefs.HasKey("PlayerName") ? PlayerPrefs.GetString("PlayerName") : "Unknown";
        
        Debug.Log($"[lvl12mech] Loading stars from Firebase for {playerName}...");
        leaderboardHelper.GetUserStars(playerName, LevelId, (stars) =>
        {
            Debug.Log($"[lvl12mech] ✓ Retrieved {stars} stars for {LevelId} from Firebase");
            
            if (stars > 0)
            {
                PlayerPrefs.SetInt("Stage3_Stars_Lvl12", stars);
                PlayerPrefs.Save();
                Debug.Log($"[lvl12mech] Synced {stars} stars to local storage");
                
                DisplaySavedStars();
            }
        }, Stage);
    }

    IEnumerator ReturnToMainMenu()
    {
        yield return new WaitForSeconds(2f);
        SceneManager.LoadScene("MainMenu");
    }

    /// <summary>
    /// Automatically unlocks the next level or stage based on stars earned.
    /// Called immediately after score submission succeeds.
    /// </summary>
    void UnlockNextLevelOrStage(int bestStars)
    {
        if (bestStars < 1)
        {
            Debug.Log($"[lvl12mech] ℹ No unlock - need at least 1⭐ to unlock next level (earned {bestStars})");
            return;
        }

        // First, unlock the NEXT LEVEL in same stage
        int nextLevelNumber = (LevelId == "lvl1") ? 2 : 
                             (LevelId == "lvl2") ? 3 :
                             (LevelId == "lvl3") ? 4 :
                             (LevelId == "lvl4") ? 5 :
                             (LevelId == "lvl5") ? 6 :  // Cross-stage unlock
                             (LevelId == "lvl6") ? 7 :
                             (LevelId == "lvl7") ? 8 :
                             (LevelId == "lvl8") ? 9 :
                             (LevelId == "lvl9") ? 10 : // Next level in Stage 2
                             (LevelId == "lvl11") ? 12 :
                             (LevelId == "lvl12") ? 13 :
                             (LevelId == "lvl13") ? 14 : // Next level in Stage 3
                             -1;

        if (nextLevelNumber > 0)
        {
            string nextUnlockKey = $"Unlocked_B{nextLevelNumber}";
            PlayerPrefs.SetInt(nextUnlockKey, 1);
            PlayerPrefs.Save();
            Debug.Log($"[lvl12mech] ✅ AUTO-UNLOCK: {nextUnlockKey} = 1 (earned {bestStars}⭐)");
        }

        // Then, check if entire stage is complete (15 stars = all 5 levels with at least 1 star)
        if (Stage < 4) // Only Stages 1-3 have multiple levels
        {
            // Calculate stars for THIS STAGE only
            int stageStars = 0;
            int stageLevelStart = (Stage - 1) * 5 + 1;  // Stage 1: 1, Stage 2: 6, Stage 3: 11
            int stageLevelEnd = Stage * 5;               // Stage 1: 5, Stage 2: 10, Stage 3: 15
            
            for (int i = stageLevelStart; i <= stageLevelEnd; i++)
            {
                stageStars += PlayerPrefs.GetInt($"Stage{i}_Stars", 0);
            }

            if (stageStars >= 15)
            {
                int nextStageNumber = Stage + 1;
                string stageUnlockKey = $"Unlocked_Stage{nextStageNumber}";
                PlayerPrefs.SetInt(stageUnlockKey, 1);
                PlayerPrefs.Save();
                Debug.Log($"[lvl12mech] ✅ AUTO-UNLOCK STAGE: {stageUnlockKey} = 1 (earned 15⭐ total in Stage {Stage})");
            }
        }
    }}
