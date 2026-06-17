using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

public class lvl1mech : MonoBehaviour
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
    public GameObject leaderboardContainer; // Container that holds leaderboard UI

    [Header("Star System for B1")]
    public GameObject[] B1Stars;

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

    private const string LeaderboardNameKey = "LeaderboardName_Lvl1_";
    private const string LeaderboardTimeKey = "LeaderboardTime_Lvl1_";
    private const string LevelId = "lvl1";
    private const int Stage = 1;

    private FirebaseManager firebaseManager;
    private FirebaseLeaderboardHelper leaderboardHelper;
    private FirebaseOfflineSyncManager offlineSyncManager;

    void Start()
    {
        // Set the next scene name for Continue button
        if (string.IsNullOrEmpty(nextSceneName))
            nextSceneName = "stage1";

        Debug.Log("[lvl1mech] Start() called");
        
        // Initialize Firebase managers
        firebaseManager = FirebaseManager.Instance;
        offlineSyncManager = FirebaseOfflineSyncManager.Instance;
        
        if (leaderboardHelper == null)
        {
            leaderboardHelper = gameObject.AddComponent<FirebaseLeaderboardHelper>();
            Debug.Log("[lvl1mech] ✓ Created FirebaseLeaderboardHelper component");
        }
        else
        {
            Debug.Log("[lvl1mech] ✓ FirebaseLeaderboardHelper already exists");
        }

        playerAttackCamera.gameObject.SetActive(false);
        enemyAttackCamera.gameObject.SetActive(false);
        if (mainCamera != null) mainCamera.gameObject.SetActive(true);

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

        // ⭐ FIRST: Load player progress from Firebase to check unlock status BEFORE loading questions
        Debug.Log("[lvl1mech] ⭐ STEP 1: Loading player progress from Firebase...");
        LoadPlayerProgressData(() =>
        {
            Debug.Log("[lvl1mech] ✓ STEP 2: Player progress loaded, now checking level unlock...");
            CheckLevelUnlock(() =>
            {
                Debug.Log("[lvl1mech] ✓ STEP 3: Level unlock checked, displaying saved stars...");
                DisplaySavedStars();
                Debug.Log("[lvl1mech] ✓ STEP 4: Now loading questions...");
                LoadQuestionsFromFirebase(() =>
                {
                    Debug.Log("[lvl1mech] ✓ STEP 5: Questions loaded, starting countdown...");
                    ShuffleQuestions();
                    if (countdownText != null) countdownText.gameObject.SetActive(true);
                    StartCoroutine(StartCountdown());
                });
            });
        });

        // Ensure leaderboard is visible during gameplay for player to see their ranking
        if (leaderboardContainer != null)
        {
            leaderboardContainer.SetActive(true);
            Debug.Log("[lvl1mech] ✓ Leaderboard container is visible");
        }
        else
        {
            Debug.LogWarning("[lvl1mech] ⚠ leaderboardContainer not assigned in Inspector! Leaderboard may not be visible. Please assign in Inspector for best experience.");
            // Try to find leaderboard container automatically as fallback
            Transform leaderboardTransform = transform.Find("LeaderboardPanel") ?? transform.Find("Leaderboard") ?? transform.Find("LeaderboardContainer");
            if (leaderboardTransform != null)
            {
                leaderboardTransform.gameObject.SetActive(true);
                Debug.Log("[lvl1mech] ✓ Found and activated leaderboard panel automatically");
            }
        }
        
        // Diagnostic: Check text array assignments
        if (txtNames == null || txtNames.Length == 0)
        {
            Debug.LogError("[lvl1mech] ❌ CRITICAL: txtNames array not assigned or empty! Leaderboard will not display.");
        }
        else
        {
            Debug.Log($"[lvl1mech] ✓ txtNames array assigned with {txtNames.Length} elements");
        }
        
        if (txtTimes == null || txtTimes.Length == 0)
        {
            Debug.LogError("[lvl1mech] ❌ CRITICAL: txtTimes array not assigned or empty! Leaderboard will not display.");
        }
        else
        {
            Debug.Log($"[lvl1mech] ✓ txtTimes array assigned with {txtTimes.Length} elements");
        }

        // Show "Loading..." in leaderboard while fetching data
        ShowLoadingLeaderboard();

        LoadLeaderboard();
        LoadUserStarsFromFirebase();

        if (resetLeaderboardButton != null)
            resetLeaderboardButton.onClick.AddListener(ResetLeaderboard);
        
        // Start auto-refresh of leaderboard every 10 seconds
        StartCoroutine(AutoRefreshLeaderboard());
        
        Debug.Log("[lvl1mech] Start() complete");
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
        // Load cached questions as fallback only
        string cachedQuestions = PlayerPrefs.GetString("CachedQuestions_Stage1_Lvl1", "");
        List<Question> cachedQuestionsList = new List<Question>();
        bool hasCache = false;
        
        if (!string.IsNullOrEmpty(cachedQuestions))
        {
            try
            {
                cachedQuestionsList = new List<Question>(JsonHelper.FromJson<Question>(cachedQuestions));
                if (cachedQuestionsList.Count > 0)
                {
                    hasCache = true;
                    Debug.Log($"[lvl1] Cached questions available as fallback: {cachedQuestionsList.Count} questions");
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[lvl1] Cache parse failed: {e.Message}");
            }
        }

        // PRIORITY: ALWAYS fetch from Firebase first when available
        // (Removed #if FIREBASE_INSTALLED check - always attempt Firebase loading)
        if (firebaseManager != null && firebaseManager.IsInitialized)
        {
            Debug.Log("[lvl1] ⭐⭐⭐ PRIORITY: Fetching FIREBASE questions (ignoring cache)...");
            
            firebaseManager.ReadData("stage1/lvl1", (snapshot) =>
            {
                if (snapshot != null && snapshot.Exists)
                {
                    try
                    {
                        List<Question> firebaseQuestions = new List<Question>();
                        
                        // Handle both array format [{}] and object format {key: {}}
                        if (snapshot.Value is List<object> arrayData)
                        {
                            // Questions stored as array: [{question1}, {question2}, ...]
                            foreach (var item in arrayData)
                            {
                                var data = item as Dictionary<string, object>;
                                if (data != null)
                                {
                                    Question q = ParseQuestionFromData(data);
                                    firebaseQuestions.Add(q);
                                }
                            }
                        }
                        else
                        {
                            // Questions stored as object: {0: {question1}, 1: {question2}, ...}
                            foreach (var child in snapshot.Children)
                            {
                                var data = child.Value as Dictionary<string, object>;
                                if (data != null)
                                {
                                    Question q = ParseQuestionFromData(data);
                                    firebaseQuestions.Add(q);
                                }
                            }
                        }
                        
                        if (firebaseQuestions.Count > 0)
                        {
                            questions = firebaseQuestions;
                            
                            // Update cache with Firebase data for offline use
                            string json = JsonHelper.ToJson(questions.ToArray());
                            PlayerPrefs.SetString("CachedQuestions_Stage1_Lvl1", json);
                            PlayerPrefs.SetString("CachedQuestionsVersion_Stage1_Lvl1", System.DateTime.Now.Ticks.ToString());
                            PlayerPrefs.Save();
                            
                            Debug.Log($"[lvl1] ✅ SUCCESS: Loaded {questions.Count} FRESH questions from FIREBASE! (cache updated)");
                            onComplete?.Invoke();
                            return;
                        }
                        else
                        {
                            Debug.LogWarning("[lvl1] Firebase snapshot exists but no questions found");
                        }
                    }
                    catch (System.Exception ex)
                    {
                        Debug.LogError($"[lvl1] ❌ ERROR parsing Firebase questions: {ex.Message}");
                    }
                }
                else
                {
                    Debug.LogWarning("[lvl1] Firebase snapshot is null or doesn't exist");
                }

                // Firebase fetch failed or returned no data
                if (hasCache && cachedQuestionsList.Count > 0)
                {
                    questions = cachedQuestionsList;
                    Debug.LogWarning($"[lvl1] ⚠️  Firebase unavailable, falling back to {cachedQuestionsList.Count} cached questions");
                    onComplete?.Invoke();
                }
                else
                {
                    Debug.LogWarning("[lvl1] ❌ No Firebase data and no cache, using fallback");
                    GenerateQuestionsFallback();
                    onComplete?.Invoke();
                }
            });

            return;
        }

        // Firebase not available - use cache or fallback
        if (hasCache && cachedQuestionsList.Count > 0)
        {
            questions = cachedQuestionsList;
            Debug.Log($"[lvl1] Firebase not available, using {cachedQuestionsList.Count} cached questions");
            onComplete?.Invoke();
        }
        else
        {
            Debug.Log("[lvl1] No Firebase and no cache, using fallback questions");
            GenerateQuestionsFallback();
            onComplete?.Invoke();
        }
    }

    /// <summary>
    /// Helper to parse a question from Firebase data dictionary
    /// </summary>
    private Question ParseQuestionFromData(Dictionary<string, object> data)
    {
        Question q = new Question
        {
            questionText = data.ContainsKey("questionText") ? data["questionText"].ToString() : "",
            correctAnswer = data.ContainsKey("correctAnswer") ? data["correctAnswer"].ToString() : "",
            options = new string[4],
            enabled = data.ContainsKey("enabled") ? bool.Parse(data["enabled"].ToString()) : true
        };

        if (data.ContainsKey("options") && data["options"] is List<object> optList)
        {
            for (int i = 0; i < Mathf.Min(optList.Count, 4); i++)
            {
                if (optList[i] != null)
                    q.options[i] = optList[i].ToString();
            }
        }

        return q;
    }

    void GenerateQuestionsFallback()
    {
        // ❌ TEMPORARILY DISABLED FALLBACK QUESTIONS FOR DEBUGGING
        // This forces us to see if/when Firebase questions load
        // If you see no questions, it means Firebase path is wrong
        
        Debug.LogError("[lvl1] ❌❌❌ FALLBACK QUESTIONS DISABLED - NO DATA AVAILABLE ❌❌❌");
        Debug.LogError("[lvl1] Check Firebase path: questions/stage1/lvl1 - is it correct?");
        Debug.LogError("[lvl1] Check database export file to verify actual path where questions are stored");
        
        questions.Clear();
        // All hardcoded questions commented out for debugging
        /*
        questions.Add(new Question
        {
            questionText = "The Morning Alarm: Your class starts at 7:30 AM. How do you write this time using the 24-hour clock?",
            correctAnswer = "07:30",
            options = new string[] { "07:30", "19:30", "7300", "17:30" }
        });
        questions.Add(new Question
        {
            questionText = "Movie Night: The movie starts at 20:15 on the 24-hour clock. What time is this using AM/PM?",
            correctAnswer = "8:15 PM",
            options = new string[] { "8:15 AM", "10:15 PM", "8:15 PM", "7:15 PM" }
        });
        questions.Add(new Question
        {
            questionText = "Late Lunch: You finished eating lunch at 1:45 PM. What is this time in 24-hour format?",
            correctAnswer = "13:45",
            options = new string[] { "01:45", "13:45", "11:45", "14:45" }
        });
        questions.Add(new Question
        {
            questionText = "Midnight Call: Your online class starts right at 00:00. What is this time in 12-hour format?",
            correctAnswer = "12:00 AM",
            options = new string[] { "12:00 PM", "12:00 AM", "11:59 PM", "1:00 AM" }
        });
        questions.Add(new Question
        {
            questionText = "Time Jump: If the time is 11:59 PM, what will the time be in two minutes?",
            correctAnswer = "12:01 AM",
            options = new string[] { "12:01 PM", "12:01 AM", "00:01", "1:01 AM" }
        });
        questions.Add(new Question
        {
            questionText = "The train leaves at 14:20. What is this in 12-hour format?",
            correctAnswer = "2:20 PM",
            options = new string[] { "2:20 PM", "4:20 AM", "12:20 PM", "12:20 AM" }
        });
        questions.Add(new Question
        {
            questionText = "It is 9:50 PM right now. What will the time be after 30 minutes?",
            correctAnswer = "10:20 PM",
            options = new string[] { "10:10 PM", "10:20 PM", "9:20 PM", "9:10 PM" }
        });
        questions.Add(new Question
        {
            questionText = "What is 6:45 PM in 24-hour format?",
            correctAnswer = "18:45",
            options = new string[] { "06:45", "16:45", "18:45", "19:45" }
        });
        */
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
            Debug.Log($"[lvl1mech] ⏭️ Skipping disabled question #{currentQuestionIndex}");
            currentQuestionIndex++;
        }

        if (currentQuestionIndex >= questions.Count)
        {
            Debug.LogWarning("[lvl1mech] All questions exhausted!");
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
        Debug.Log($"[lvl1mech] EndLevelSequence started: playerWon={playerWon}");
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
            Debug.Log("[lvl1mech] Player won! Preparing leaderboard update...");
            int starsEarned = 3 - playerHealthIndex;
            if (starsEarned < 1) starsEarned = 1;
            if (starsEarned > 3) starsEarned = 3;

            PlayerPrefs.SetInt("Stage1_Stars", starsEarned);
            PlayerPrefs.Save();
            ProgressManager.Instance.SaveProgressToFirebase();

            if (B1Stars != null && B1Stars.Length == 3)
            {
                for (int i = 0; i < B1Stars.Length; i++)
                    B1Stars[i].SetActive(i < starsEarned);
            }

            // Get full name from Firebase for leaderboard, with fallbacks
            string playerName = "N/A";
            string username = "N/A";
            float finalGameTime = Mathf.Ceil(totalGameTimer);
            
            // Try CurrentUsername first (from login session)
            if (PlayerPrefs.HasKey("CurrentUsername"))
            {
                username = PlayerPrefs.GetString("CurrentUsername").Trim();
                Debug.Log($"[lvl1mech] ✓ Got username from CurrentUsername: '{username}'");
            }
            // Fallback to legacy PlayerName
            else if (PlayerPrefs.HasKey("PlayerName"))
            {
                username = PlayerPrefs.GetString("PlayerName").Trim();
                Debug.Log($"[lvl1mech] Got PlayerName from legacy key: '{username}'");
            }
            
            // If still empty, use fallback
            if (string.IsNullOrWhiteSpace(username))
            {
                username = "Player_" + System.DateTime.Now.Ticks;
                Debug.LogWarning($"[lvl1mech] No username found, using fallback: {username}");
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
                                Debug.Log($"[lvl1mech] ✓ Got full name from Firebase: '{playerName}'");
                            }
                            else
                            {
                                playerName = username;
                                Debug.Log($"[lvl1mech] Using username as fallback: '{playerName}'");
                            }
                            
                            Debug.Log($"[lvl1mech] ✓ Final playerName='{playerName}', time={finalGameTime}s");
                            UpdateLeaderboard(playerName, finalGameTime);
                            CheckAchievements();
                        }
                        catch (System.Exception ex)
                        {
                            Debug.LogError($"[lvl1mech] ❌ Error in GetFullNameByUsername callback: {ex.Message}\n{ex.StackTrace}");
                            // Fallback: use username
                            playerName = username;
                            Debug.Log($"[lvl1mech] ⚠ Using username fallback: '{playerName}'");
                            UpdateLeaderboard(playerName, finalGameTime);
                            CheckAchievements();
                        }
                    });
                }
                else
                {
                    playerName = username;
                    Debug.LogWarning($"[lvl1mech] FirebaseAuthManager not available, using username: '{playerName}'");
                    Debug.Log($"[lvl1mech] ✓ Final playerName='{playerName}', time={finalGameTime}s");
                    UpdateLeaderboard(playerName, finalGameTime);
                    CheckAchievements();
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[lvl1mech] ❌ Exception getting full name: {ex.Message}\n{ex.StackTrace}");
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
                    Debug.Log($"[lvl1mech] Continue button: Loading next scene '{nextSceneName}'");
                    SceneManager.LoadScene(nextSceneName);
                }
                else
                {
                    Debug.LogWarning("[lvl1mech] ⚠️ nextSceneName is not set in Inspector");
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
            Debug.LogError("[lvl1mech] LoadLeaderboard: helper is null! Cannot load leaderboard.");
            return;
        }

        Debug.Log($"[lvl1mech] Loading leaderboard for {LevelId} (Stage {Stage})...");
        Debug.Log($"[lvl1mech] Will read from: leaderboards/{(Stage > 0 ? $"stage{Stage}/" : "")}{LevelId}");
        
        // Try to load from Firebase first (will fallback to local if offline)
        leaderboardHelper.GetLeaderboard(LevelId, (leaderboardEntries) =>
        {
            if (leaderboardEntries == null)
            {
                Debug.LogError("[lvl1mech] Received NULL leaderboard entries from GetLeaderboard!");
                return;
            }
            
            Debug.Log($"[lvl1mech] ✓ Received {leaderboardEntries.Count} entries from leaderboard");
            if (leaderboardEntries.Count == 0)
            {
                Debug.Log("[lvl1mech] Leaderboard is empty - no entries available yet");
            }
            else
            {
                for (int i = 0; i < leaderboardEntries.Count; i++)
                {
                    Debug.Log($"[lvl1mech] Entry {i}: {leaderboardEntries[i].playerName} - {SecondsToHHMMSS(leaderboardEntries[i].time)}");
                }
            }
            DisplayLeaderboard(leaderboardEntries);
        }, Stage);
    }

    void ShowLoadingLeaderboard()
    {
        if (txtNames == null || txtNames.Length == 0) return;
        
        // Show "Loading..." in first row, rest empty
        if (txtNames[0] != null)
            txtNames[0].text = "Loading leaderboard...";
        
        for (int i = 1; i < 10; i++)
        {
            if (txtNames[i] != null)
                txtNames[i].text = "---";
            if (txtTimes[i] != null)
                txtTimes[i].text = "---";
        }
    }

    IEnumerator AutoRefreshLeaderboard()
    {
        float timeAfterGameOver = 0f;
        
        while (true)
        {
            yield return new WaitForSeconds(10f);
            
            if (gameOver)
            {
                timeAfterGameOver += 10f;
                if (timeAfterGameOver > 20f)
                {
                    Debug.Log("[lvl1mech] Leaderboard auto-refresh stopped (20s after game end)");
                    yield break;
                }
            }
            
            if (leaderboardHelper != null)
            {
                Debug.Log("[lvl1mech] 🔄 Auto-refreshing leaderboard...");
                LoadLeaderboard();
            }
        }
    }

    private void DisplayLeaderboard(List<FirebaseLeaderboardHelper.LeaderboardEntry> leaderboardEntries)
    {
        Debug.Log($"[lvl1mech] DisplayLeaderboard called with {leaderboardEntries?.Count ?? 0} entries");
        
        // Check if arrays are assigned
        if (txtNames == null || txtNames.Length == 0)
        {
            Debug.LogError("[lvl1mech] ❌ FATAL: txtNames array is not assigned or is empty! Please assign TMP_Text elements in Inspector. Leaderboard will NOT display.");
            return;
        }
        if (txtTimes == null || txtTimes.Length == 0)
        {
            Debug.LogError("[lvl1mech] ❌ FATAL: txtTimes array is not assigned or is empty! Please assign TMP_Text elements in Inspector. Leaderboard will NOT display.");
            return;
        }
        
        Debug.Log($"[lvl1mech] ✓ Arrays ready - txtNames: {txtNames.Length}, txtTimes: {txtTimes.Length}");
        
        if (leaderboardEntries == null)
        {
            Debug.LogWarning("[lvl1mech] Leaderboard entries is null!");
            leaderboardEntries = new List<FirebaseLeaderboardHelper.LeaderboardEntry>();
        }
        
        Debug.Log($"[lvl1mech] Populating {txtNames.Length} text elements with {leaderboardEntries.Count} leaderboard entries...");
        
        for (int i = 0; i < 10; i++)
        {
            if (i >= txtNames.Length || i >= txtTimes.Length)
            {
                Debug.LogWarning($"[lvl1mech] ⚠️  Index {i} exceeds array length (txtNames: {txtNames.Length}, txtTimes: {txtTimes.Length})");
                break;
            }
            
            string displayName = i < leaderboardEntries.Count ? AbbreviateName(leaderboardEntries[i].playerName) : "---";
            string displayTime = i < leaderboardEntries.Count ? SecondsToHHMMSS(leaderboardEntries[i].time) : "---";
            
            if (txtNames[i] != null)
            {
                txtNames[i].text = displayName;
                Debug.Log($"[lvl1mech] Row {i}: '{displayName}' - {displayTime}");
            }
            else
            {
                Debug.LogError($"[lvl1mech] ❌ txtNames[{i}] is NULL - this text element is not assigned in Inspector!");
            }
            
            if (txtTimes[i] != null)
            {
                txtTimes[i].text = displayTime;
            }
            else
            {
                Debug.LogError($"[lvl1mech] ❌ txtTimes[{i}] is NULL - this text element is not assigned in Inspector!");
            }
        }
    }

    private string AbbreviateName(string fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            return "---";
        
        string[] nameParts = fullName.Trim().Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
        
        if (nameParts.Length == 0)
            return "---";
        
        if (nameParts.Length == 1)
            return nameParts[0]; // Single name, return as-is
        
        // Create abbreviation: first letters of all names except last, then full last name
        // Example: "John Alexander Smith" -> "J. A. Smith"
        string abbreviated = "";
        for (int i = 0; i < nameParts.Length - 1; i++)
        {
            if (nameParts[i].Length > 0)
                abbreviated += nameParts[i][0] + ". ";
        }
        abbreviated += nameParts[nameParts.Length - 1];
        
        return abbreviated;
    }

    void UpdateLeaderboard(string playerName, float totalTime)
    {
        Debug.Log($"[lvl1mech] UpdateLeaderboard called: playerName={playerName}, totalTime={totalTime}");
        if (leaderboardHelper == null)
        {
            Debug.LogWarning("[lvl1mech] Leaderboard helper not initialized!");
            return;
        }

        // Calculate stars earned
        int starsEarned = 3 - playerHealthIndex;
        if (starsEarned < 1) starsEarned = 1;
        if (starsEarned > 3) starsEarned = 3;

        Debug.Log($"[lvl1mech] ✓ Calling SubmitScoreWithProgress with levelId={LevelId}, name={playerName}, time={totalTime}, stars={starsEarned}, stage={Stage}");
        
        // Submit score AND stars to Firebase (via REST API or SDK fallback)
        // Wrap entire call in try-catch to prevent DllNotFoundException from crashing
        try
        {
            leaderboardHelper.SubmitScoreWithProgress(LevelId, playerName, totalTime, starsEarned, (success, rank) =>
            {
                try
                {
                    Debug.Log($"[lvl1mech] SubmitScoreWithProgress callback: success={success}, rank={rank}");
                    if (success)
                    {
                        Debug.Log($"[lvl1mech] ✓ Score and stars saved! {playerName} ranked #{rank} with {starsEarned} stars");
                        
                        // ✅ IMPORTANT: Also save stars to PlayerPrefs for unlocking system
                        // The unlocking system checks PlayerPrefs keys like "Stage1_Stars", "Stage2_Stars", etc.
                        string stageStarsKey = $"Stage{Stage}_Stars";
                        int existingStars = PlayerPrefs.GetInt(stageStarsKey, 0);
                        int bestStars = Mathf.Max(existingStars, starsEarned);
                        PlayerPrefs.SetInt(stageStarsKey, bestStars);
                        PlayerPrefs.Save();
                        Debug.Log($"[lvl1mech] ✅ Saved to PlayerPrefs: {stageStarsKey} = {bestStars}⭐");
                        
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
                                    Debug.Log($"[lvl1mech] ℹ Offline - score queued for sync");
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
                    Debug.LogError($"[lvl1mech] Error in SubmitScoreWithProgress callback: {ex.Message}\n{ex.StackTrace}");
                    // Still reload leaderboard even if there was an error
                    LoadLeaderboard();
                }
            }, Stage);
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[lvl1mech] Exception calling SubmitScoreWithProgress: {ex.GetType().Name}: {ex.Message}");
            Debug.Log($"[lvl1mech] Stack trace: {ex.StackTrace}");
            // Still try to reload leaderboard
            LoadLeaderboard();
        }
    }

    void CheckAndSaveStageCompletion(string playerName, int starsEarned)
    {
        // For Stage 1 (lvl1-lvl5), check if all 5 levels are completed
        if (Stage == 1)
        {
            int totalStars = 0;
            for (int i = 1; i <= 5; i++)
            {
                totalStars += PlayerPrefs.GetInt($"Stage{i}_Stars", 0);
            }

            if (totalStars >= 15)  // All 5 levels completed with at least 1 star each
            {
                Debug.Log($"[lvl1mech] Stage {Stage} is now complete! Total stars: {totalStars}");
                leaderboardHelper.SaveStageCompletion(playerName, Stage, totalStars);
            }
        }
    }

    private string SecondsToHHMMSS(float seconds)
    {
        int h = (int)(seconds / 3600);
        int m = (int)((seconds % 3600) / 60);
        int s = (int)(seconds % 60);
        return string.Format("{0:00}:{1:00}:{2:00}", h, m, s);
    }

    void ResetLeaderboard()
    {
        if (leaderboardHelper == null)
            return;

        // Clear from Firebase
        leaderboardHelper.ClearLeaderboard(LevelId);

        // Clear UI
        for (int i = 0; i < 10; i++)
        {
            if (txtNames[i] != null)
                txtNames[i].text = "---";
            if (txtTimes[i] != null)
                txtTimes[i].text = "---";
        }

        Debug.Log("[lvl1mech] ✓ Leaderboard reset!");
    }

    void LoadUserStarsFromFirebase()
    {
        if (leaderboardHelper == null) return;

        // Try CurrentUsername (from login), fall back to PlayerName, then Unknown
        string playerName = PlayerPrefs.GetString("CurrentUsername");
        if (string.IsNullOrEmpty(playerName))
            playerName = PlayerPrefs.HasKey("PlayerName") ? PlayerPrefs.GetString("PlayerName") : "Unknown";
        
        Debug.Log($"[lvl1mech] Loading stars from Firebase for {playerName}...");
        leaderboardHelper.GetUserStars(playerName, LevelId, (stars) =>
        {
            Debug.Log($"[lvl1mech] ✓ Retrieved {stars} stars for {LevelId} from Firebase");
            
            // Update local PlayerPrefs with Firebase data
            if (stars > 0)
            {
                PlayerPrefs.SetInt("Stage1_Stars", stars);
                PlayerPrefs.Save();
                Debug.Log($"[lvl1mech] Synced {stars} stars to local storage");
                
                // Update star display immediately
                DisplaySavedStars();
            }
        }, Stage);
    }

    void LoadPlayerProgressData(System.Action onComplete = null)
    {
        // Try CurrentUsername (from login), fall back to PlayerName, then Unknown
        string playerName = PlayerPrefs.GetString("CurrentUsername");
        if (string.IsNullOrEmpty(playerName))
            playerName = PlayerPrefs.HasKey("PlayerName") ? PlayerPrefs.GetString("PlayerName") : "Unknown";
        
        Debug.Log($"[lvl1mech] Loading player progress from Firebase for: {playerName}");
        
        PlayerProgressManager progressManager = PlayerProgressManager.Instance;
        if (progressManager != null)
        {
            progressManager.LoadPlayerProgress(playerName, (progress) =>
            {
                if (progress != null)
                {
                    Debug.Log($"[lvl1mech] ✓ Loaded progress: {progress.GetProgressString()}");
                }
                else
                {
                    Debug.Log($"[lvl1mech] No progress found for player {playerName} on Firebase");
                }
                
                onComplete?.Invoke();
            });
        }
        else
        {
            Debug.LogWarning("[lvl1mech] PlayerProgressManager not found, skipping progress load");
            onComplete?.Invoke();
        }
    }

    void CheckLevelUnlock(System.Action onComplete)
    {
        // Check if this level is unlocked for current player
        string playerName = PlayerPrefs.GetString("CurrentUsername");
        if (string.IsNullOrEmpty(playerName))
            playerName = PlayerPrefs.HasKey("PlayerName") ? PlayerPrefs.GetString("PlayerName") : "Unknown";

        // For lvl1 (B1), always unlocked
        if (Stage == 1)
        {
            Debug.Log("[lvl1mech] ✓ Stage 1 Level 1 is always unlocked");
            onComplete?.Invoke();
            return;
        }

        // For other levels, check if unlocked via PlayerPrefs
        string unlockKey = $"Unlocked_{GetLevelId()}";
        bool isUnlocked = PlayerPrefs.GetInt(unlockKey, 0) == 1;

        if (isUnlocked)
        {
            Debug.Log($"[lvl1mech] ✓ {GetLevelId()} is UNLOCKED for {playerName}");
            onComplete?.Invoke();
        }
        else
        {
            Debug.LogWarning($"[lvl1mech] ❌ {GetLevelId()} is LOCKED for {playerName}! Loading main menu...");
            // Redirect back to main menu
            StartCoroutine(ReturnToMainMenu());
        }
    }

    IEnumerator ReturnToMainMenu()
    {
        yield return new WaitForSeconds(2f);
        SceneManager.LoadScene("MainMenu");
    }

    string GetLevelId()
    {
        if (Stage == 1) return $"B{1}";  // Stage 1 = B1, B2, B3, B4, B5
        if (Stage == 2) return $"B{5 + currentQuestionIndex}";
        if (Stage == 3) return $"B{10 + currentQuestionIndex}";
        return $"Boss";  // Stage 4
    }

    void DisplaySavedStars()
    {
        // Load and display stars earned on THIS level from Firebase/PlayerPrefs
        int savedStars = PlayerPrefs.GetInt("Stage1_Stars", 0);
        
        if (savedStars > 0)
        {
            Debug.Log($"[lvl1mech] ⭐ Displaying {savedStars} saved stars for this level");
            
            // Update star UI display
            if (B1Stars != null && B1Stars.Length == 3)
            {
                for (int i = 0; i < B1Stars.Length; i++)
                {
                    bool shouldShow = i < savedStars;
                    B1Stars[i].SetActive(shouldShow);
                    Debug.Log($"[lvl1mech] Star {i + 1}: {(shouldShow ? "✓ VISIBLE" : "✗ hidden")}");
                }
            }
            else
            {
                Debug.LogWarning("[lvl1mech] B1Stars array not properly assigned in Inspector!");
            }
        }
        else
        {
            Debug.Log("[lvl1mech] No saved stars for this level yet");
            
            // Hide all stars if none earned
            if (B1Stars != null && B1Stars.Length == 3)
            {
                for (int i = 0; i < B1Stars.Length; i++)
                    B1Stars[i].SetActive(false);
            }
        }
    }

    void CheckAchievements()
    {
        AchievementManager achievementManager = AchievementManager.Instance;
        if (achievementManager != null)
        {
            Debug.Log("[lvl1mech] Checking achievements...");
            achievementManager.RefreshAchievements();
        }
    }

    void PlaySFX(AudioSource source, float offset)
    {
        if (source == null) return;
        StartCoroutine(PlaySFXOffset(source, offset));
    }

    /// <summary>
    /// Automatically unlocks the next level or stage based on stars earned.
    /// Called immediately after score submission succeeds.
    /// </summary>
    void UnlockNextLevelOrStage(int bestStars)
    {
        if (bestStars < 1)
        {
            Debug.Log($"[lvl1mech] ℹ No unlock - need at least 1⭐ to unlock next level (earned {bestStars})");
            return;
        }

        // Calculate total stars in current stage
        int totalStarsInStage = 0;
        int levelsInStage = (Stage == 4) ? 1 : 5; // Stage 4 (Boss) has only 1 level
        
        for (int i = 1; i <= levelsInStage; i++)
        {
            totalStarsInStage += PlayerPrefs.GetInt($"Stage{Stage}_Lvl{i}_Stars", 0);
        }

        // First, unlock the NEXT LEVEL in same stage
        int nextLevelNumber = 2; // lvl1 always unlocks lvl2

        if (nextLevelNumber > 0)
        {
            string nextUnlockKey = $"Unlocked_B{nextLevelNumber}";
            PlayerPrefs.SetInt(nextUnlockKey, 1);
            PlayerPrefs.Save();
            Debug.Log($"[lvl1mech] ✅ AUTO-UNLOCK: {nextUnlockKey} = 1 (earned {bestStars}⭐)");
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
                Debug.Log($"[lvl1mech] ✅ AUTO-UNLOCK STAGE: {stageUnlockKey} = 1 (earned 15⭐ total in Stage {Stage})");
            }
        }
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
}
