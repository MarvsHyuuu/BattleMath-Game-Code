using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

public class lvl18mech : MonoBehaviour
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

    [Header("Star System for B18")]
    public GameObject[] B18Stars; // Assign 3 star images in inspector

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

    private const string LevelId = "lvl18";
    private const int Stage = 4;
    private const string LeaderboardNameKey = "LeaderboardName_Lvl18_";
    private const string LeaderboardTimeKey = "LeaderboardTime_Lvl18_";

    private FirebaseManager firebaseManager;
    private FirebaseLeaderboardHelper leaderboardHelper;
    private FirebaseOfflineSyncManager offlineSyncManager;

    void Start()
    {
        // Set the next scene name for Continue button
        if (string.IsNullOrEmpty(nextSceneName))
            nextSceneName = "stage4";

        Debug.Log("[lvl18mech] Start() called");
        
        // Initialize Firebase managers first
        firebaseManager = FirebaseManager.Instance;
        offlineSyncManager = FirebaseOfflineSyncManager.Instance;
        if (leaderboardHelper == null)
        {
            leaderboardHelper = gameObject.AddComponent<FirebaseLeaderboardHelper>();
            Debug.Log("[lvl18mech] ✓ Created FirebaseLeaderboardHelper component");
        }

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
                    
                    // Ensure leaderboard is visible during gameplay
                    if (leaderboardContainer != null)
                    {
                        leaderboardContainer.SetActive(true);
                        Debug.Log("[lvl18mech] ✓ Leaderboard container is visible");
                    }
                    
                    if (resetLeaderboardButton != null)
                        resetLeaderboardButton.onClick.AddListener(ResetLeaderboard);
                    
                    // Initialize leaderboard after all other setup
                    ShowLoadingLeaderboard();
                    LoadLeaderboard();
                    LoadUserStarsFromFirebase();
                    StartCoroutine(AutoRefreshLeaderboard());
                    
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

    void GenerateQuestionsFallback()
    {
        questions.Clear();

        questions.Add(new Question
        {
            questionText = "Survey Results: In a survey, 12 students like basketball, 8 like soccer, and 5 like volleyball. What is the total number of students surveyed?",
            correctAnswer = "25",
            options = new string[] { "25", "20", "12", "5" }
        });

        questions.Add(new Question
        {
            questionText = "Bar Graph: A bar graph shows 15 apples, 10 bananas, and 5 oranges. Which fruit is the least popular?",
            correctAnswer = "Oranges",
            options = new string[] { "Apples", "Bananas", "Oranges", "All are equal" }
        });

        questions.Add(new Question
        {
            questionText = "Pictograph: If each symbol represents 2 students and there are 6 symbols for 'Books', how many students chose 'Books'?",
            correctAnswer = "12",
            options = new string[] { "6", "12", "2", "8" }
        });

        questions.Add(new Question
        {
            questionText = "Pie Graph: A pie graph shows 1/2 of the circle shaded for 'Math'. What percent does this represent?",
            correctAnswer = "50%",
            options = new string[] { "25%", "75%", "50%", "100%" }
        });

        questions.Add(new Question
        {
            questionText = "Line Graph: A line graph shows a temperature increase from 20°C to 30°C over 5 hours. What is the total increase?",
            correctAnswer = "10°C",
            options = new string[] { "5°C", "10°C", "20°C", "30°C" }
        });

        questions.Add(new Question
        {
            questionText = "Mean: The scores are 6, 8, 10, and 6. What is the mean?",
            correctAnswer = "7.5",
            options = new string[] { "6", "7.5", "8", "10" }
        });

        questions.Add(new Question
        {
            questionText = "Median: Find the median of 3, 7, 9, 11, 13.",
            correctAnswer = "9",
            options = new string[] { "7", "9", "9", "11" }
        });

        questions.Add(new Question
        {
            questionText = "Mode: What is the mode of 2, 4, 4, 6, 8?",
            correctAnswer = "4",
            options = new string[] { "2", "4", "6", "8" }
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

        questionTimer = 60f;
        timerPaused = false;
        UpdateTimerUI();

        if (questions == null || questions.Count == 0) return;

        // Skip disabled questions
        while (currentQuestionIndex < questions.Count && !questions[currentQuestionIndex].enabled)
        {
            Debug.Log($"[lvl18] ⏭️ Skipping disabled question #{currentQuestionIndex}");
            currentQuestionIndex++;
        }

        if (currentQuestionIndex >= questions.Count)
        {
            Debug.LogWarning("[lvl18] All questions exhausted!");
            return;
        }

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
            string optionText = optIndex < q.options.Length ? q.options[optIndex] : "";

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
        Debug.Log($"[lvl18] EndLevelSequence started: playerWon={playerWon}");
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
            Debug.Log("[lvl18] Player won! Preparing leaderboard update...");
            int starsEarned = 3 - playerHealthIndex;
            if (starsEarned < 1) starsEarned = 1;
            if (starsEarned > 3) starsEarned = 3;

            PlayerPrefs.SetInt("Stage4_Stars", starsEarned);
            PlayerPrefs.Save();

            if (B18Stars != null && B18Stars.Length == 3)
            {
                for (int i = 0; i < B18Stars.Length; i++)
                    B18Stars[i].SetActive(i < starsEarned);
            }

            // Get full name from Firebase for leaderboard, with fallbacks
            string playerName = "N/A";
            string username = "N/A";
            float finalGameTime = Mathf.Ceil(totalGameTimer);
            
            // Try CurrentUsername first (from login session)
            if (PlayerPrefs.HasKey("CurrentUsername"))
            {
                username = PlayerPrefs.GetString("CurrentUsername").Trim();
                Debug.Log($"[lvl18] ✓ Got username from CurrentUsername: '{username}'");
            }
            // Fallback to legacy PlayerName
            else if (PlayerPrefs.HasKey("PlayerName"))
            {
                username = PlayerPrefs.GetString("PlayerName").Trim();
                Debug.Log($"[lvl18] Got PlayerName from legacy key: '{username}'");
            }
            
            // If still empty, use fallback
            if (string.IsNullOrWhiteSpace(username))
            {
                username = "Player_" + System.DateTime.Now.Ticks;
                Debug.LogWarning($"[lvl18] No username found, using fallback: {username}");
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
                                Debug.Log($"[lvl18] ✓ Got full name from Firebase: '{playerName}'");
                            }
                            else
                            {
                                playerName = username;
                                Debug.Log($"[lvl18] Using username as fallback: '{playerName}'");
                            }
                            
                            Debug.Log($"[lvl18] ✓ Final playerName='{playerName}', time={finalGameTime}s");
                            UpdateLeaderboard(playerName, finalGameTime);
                            CheckAchievements();
                        }
                        catch (System.Exception ex)
                        {
                            Debug.LogError($"[lvl18] ❌ Error in GetFullNameByUsername callback: {ex.Message}\n{ex.StackTrace}");
                            // Fallback: use username
                            playerName = username;
                            Debug.Log($"[lvl18] ⚠ Using username fallback: '{playerName}'");
                            UpdateLeaderboard(playerName, finalGameTime);
                            CheckAchievements();
                        }
                    });
                }
                else
                {
                    playerName = username;
                    Debug.LogWarning($"[lvl18] FirebaseAuthManager not available, using username: '{playerName}'");
                    Debug.Log($"[lvl18] ✓ Final playerName='{playerName}', time={finalGameTime}s");
                    UpdateLeaderboard(playerName, finalGameTime);
                    CheckAchievements();
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[lvl18] ❌ Exception getting full name: {ex.Message}\n{ex.StackTrace}");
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
                PlayerPrefs.SetInt("Unlocked_B5", 1);
                PlayerPrefs.Save();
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

    void LoadQuestionsFromFirebase(System.Action onComplete)
    {
        // Load cached questions as fallback only
        string cacheKey = $"CachedQuestions_Stage{Stage}_{LevelId}";
        string versionKey = $"CachedQuestionsVersion_Stage{Stage}_{LevelId}";
        string cachedJson = PlayerPrefs.GetString(cacheKey, "");
        
        List<Question> cachedQuestionsList = new List<Question>();
        bool hasCache = false;

        if (!string.IsNullOrEmpty(cachedJson))
        {
            try
            {
                cachedQuestionsList = new List<Question>(JsonHelper.FromJson<Question>(cachedJson));
                if (cachedQuestionsList.Count > 0)
                {
                    hasCache = true;
                    Debug.Log($"[lvl18] Cached questions available as fallback: {cachedQuestionsList.Count} questions");
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[lvl18] Cache parse failed: {e.Message}");
            }
        }


        // PRIORITY: ALWAYS fetch from Firebase first when available
        // (Removed #if FIREBASE_INSTALLED check - always attempt Firebase loading)
        if (firebaseManager != null && firebaseManager.IsInitialized)
        {
            Debug.Log("[lvl18] ⭐⭐⭐ PRIORITY: Fetching FIREBASE questions (ignoring cache)...");
            firebaseManager.ReadData("stage4/lvl18", (snapshot) =>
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
                                // gather choices from different possible keys
                                List<string> choiceList = new List<string>();
                                if (data.ContainsKey("options") && data["options"] is List<object> optList)
                                {
                                    for (int i = 0; i < optList.Count; i++)
                                        choiceList.Add(optList[i].ToString());
                                }
                                else if (data.ContainsKey("choices") && data["choices"] is List<object> choiceObjList)
                                {
                                    for (int i = 0; i < choiceObjList.Count; i++)
                                        choiceList.Add(choiceObjList[i].ToString());
                                }

                                string qText = data.ContainsKey("questionText") ? data["questionText"].ToString() : (data.ContainsKey("question") ? data["question"].ToString() : "");

                                string correctStr = "";
                                if (data.ContainsKey("answerIndex"))
                                {
                                    int idx;
                                    if (int.TryParse(data["answerIndex"].ToString(), out idx) && idx >= 0 && idx < choiceList.Count)
                                        correctStr = choiceList[idx];
                                }
                                else if (data.ContainsKey("correctAnswer"))
                                {
                                    correctStr = data["correctAnswer"].ToString();
                                }
                                else if (data.ContainsKey("answer"))
                                {
                                    correctStr = data["answer"].ToString();
                                }

                                Question q = new Question
                                {
                                    questionText = qText,
                                    correctAnswer = correctStr,
                                    options = new string[4]
                                };

                                for (int i = 0; i < Mathf.Min(choiceList.Count, 4); i++)
                                    q.options[i] = choiceList[i];

                                firebaseQuestions.Add(q);
                            }
                        }

                        if (firebaseQuestions.Count > 0)
                        {
                            questions = firebaseQuestions;
                            string json = JsonHelper.ToJson(questions.ToArray());
                            PlayerPrefs.SetString(cacheKey, json);
                            PlayerPrefs.SetString(versionKey, System.DateTime.Now.Ticks.ToString());
                            PlayerPrefs.Save();
                            
                            Debug.Log($"[lvl18] ✅ SUCCESS: Loaded {questions.Count} FRESH questions from FIREBASE! (cache updated)");
                            onComplete?.Invoke();
                            return;
                        }
                        else
                        {
                            Debug.LogWarning("[lvl18] Firebase snapshot exists but no questions found");
                        }
                    }
                    catch (System.Exception ex)
                    {
                        Debug.LogError($"[lvl18] ❌ ERROR parsing Firebase questions: {ex.Message}");
                    }
                }
                else
                {
                    Debug.LogWarning("[lvl18] Firebase snapshot is null or doesn't exist");
                }

                // Firebase fetch failed or returned no data
                if (hasCache && cachedQuestionsList.Count > 0)
                {
                    questions = cachedQuestionsList;
                    Debug.LogWarning($"[lvl18] ⚠️  Firebase unavailable, falling back to {cachedQuestionsList.Count} cached questions");
                    onComplete?.Invoke();
                }
                else
                {
                    Debug.LogWarning("[lvl18] ❌ No Firebase data and no cache, using fallback");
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
            Debug.Log($"[lvl18] Firebase not available, using {cachedQuestionsList.Count} cached questions");
            onComplete?.Invoke();
        }
        else
        {
            Debug.Log("[lvl18] No Firebase and no cache, using fallback questions");
            GenerateQuestionsFallback();
            onComplete?.Invoke();
        }
    }

    void LoadLeaderboard()
    {
        if (leaderboardHelper == null)
        {
            Debug.LogError("[lvl18mech] ✗ leaderboardHelper is null! Cannot load leaderboard.");
            return;
        }

        Debug.Log("[lvl18mech] Loading leaderboard from: leaderboards/stage3/lvl18");
        leaderboardHelper.GetLeaderboard(LevelId, (entries) =>
        {
            DisplayLeaderboard(entries);
        }, Stage);
    }

    private void DisplayLeaderboard(List<FirebaseLeaderboardHelper.LeaderboardEntry> leaderboardEntries)
    {
        if (leaderboardEntries == null)
        {
            Debug.LogWarning("[lvl18mech] ⚠ Leaderboard entries list is null!");
            return;
        }

        Debug.Log($"[lvl18mech] Displaying {leaderboardEntries.Count} leaderboard entries. txtNames length: {txtNames.Length}, txtTimes length: {txtTimes.Length}");
        for (int i = 0; i < 10; i++)
        {
            if (txtNames[i] != null)
                txtNames[i].text = i < leaderboardEntries.Count ? AbbreviateName(leaderboardEntries[i].playerName) : "---";
            if (txtTimes[i] != null)
                txtTimes[i].text = i < leaderboardEntries.Count ? SecondsToHHMMSS(leaderboardEntries[i].time) : "---";
            
            if (i < leaderboardEntries.Count)
                Debug.Log($"[lvl18mech] Row {i}: {leaderboardEntries[i].playerName} - {SecondsToHHMMSS(leaderboardEntries[i].time)}");
        }
    }

    void UpdateLeaderboard(string playerName, float totalTime)
    {
        Debug.Log($"[lvl18] UpdateLeaderboard called: playerName={playerName}, totalTime={totalTime}");
        if (leaderboardHelper == null)
        {
            Debug.LogWarning("[lvl18] Leaderboard helper not initialized!");
            return;
        }

        // Calculate stars earned
        int starsEarned = 3 - playerHealthIndex;
        if (starsEarned < 1) starsEarned = 1;
        if (starsEarned > 3) starsEarned = 3;

        Debug.Log($"[lvl18] Calling SubmitScoreWithProgress with levelId={LevelId}, name={playerName}, time={totalTime}, stars={starsEarned}, stage={Stage}");
        
        try
        {
            // Submit score AND stars to Firebase
            leaderboardHelper.SubmitScoreWithProgress(LevelId, playerName, totalTime, starsEarned, (success, rank) =>
            {
                try
                {
                    Debug.Log($"[lvl18] SubmitScoreWithProgress callback: success={success}, rank={rank}");
                    if (success)
                    {
                        Debug.Log($"[lvl18] ✓ Score and stars saved! {playerName} ranked #{rank} with {starsEarned} stars");
                        
                        // Save level completion data
                        leaderboardHelper.SaveLevelCompletion(playerName, LevelId, starsEarned, Stage);
                        
                        // Check if this stage is now complete (all 5 levels in stage have stars)
                        CheckAndSaveStageCompletion(playerName, starsEarned);
                        
                        // If offline, queue it for sync
                        if (!firebaseManager.IsOnline)
                        {
                            offlineSyncManager.QueueScore(LevelId, playerName, totalTime);
                            Debug.Log($"[lvl18] ℹ Offline - score queued for sync");
                        }
                    }

                    // Reload leaderboard display
                    LoadLeaderboard();
                }
                catch (System.Exception ex)
                {
                    Debug.LogError($"[lvl18] ✗ Error in SubmitScoreWithProgress callback: {ex.Message}\n{ex.StackTrace}");
                    LoadLeaderboard();
                }
            }, Stage);
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[lvl18] ✗ Error calling SubmitScoreWithProgress: {ex.Message}\n{ex.StackTrace}");
            LoadLeaderboard();
        }
    }

    void CheckAndSaveStageCompletion(string playerName, int starsEarned)
    {
        // Stage 4: Check if all 5 levels (lvl16-20) are completed
        if (Stage == 4)
        {
            int totalStars = 0;
            for (int lvl = 16; lvl <= 20; lvl++)
            {
                totalStars += PlayerPrefs.GetInt($"Stage4_lvl{lvl}_Stars", 0);
            }

            Debug.Log($"[lvl18] Stage 4 Check: {totalStars}/15 stars earned");

            if (totalStars >= 15)  // Need 15 stars to complete Stage 4
            {
                Debug.Log($"[lvl18] ✓ Stage 4 Complete! {totalStars} stars");
                leaderboardHelper.SaveStageCompletion(playerName, Stage, totalStars);
                PlayerPrefs.SetInt("Stage4_Complete", 1);
                PlayerPrefs.Save();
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

    void ShowLoadingLeaderboard()
    {
        if (txtNames.Length > 0 && txtNames[0] != null)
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
        float timeSinceGameOver = 0f;
        
        while (timeSinceGameOver < 20f)
        {
            yield return new WaitForSeconds(10f);
            if (gameOver)
            {
                timeSinceGameOver += 10f;
                Debug.Log($"[lvl18mech] Auto-refreshing leaderboard (elapsed: {timeSinceGameOver}s)");
                LoadLeaderboard();
            }
        }
        
        Debug.Log("[lvl18mech] Auto-refresh stopped after 20 seconds");
    }

    void ResetLeaderboard()
    {
        if (leaderboardHelper == null) return;
        leaderboardHelper.ClearLeaderboard(LevelId);
        for (int i = 0; i < 10; i++)
        {
            if (txtNames[i] != null) txtNames[i].text = "---";
            if (txtTimes[i] != null) txtTimes[i].text = "---";
        }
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
                Debug.Log("[lvl18] ✓ Achievements refreshed");
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning($"[lvl18] Could not refresh achievements: {ex.Message}");
        }
    }

    void LoadPlayerProgressData(System.Action onComplete = null)
    {
        string playerName = PlayerPrefs.GetString("CurrentUsername");
        if (string.IsNullOrEmpty(playerName))
            playerName = PlayerPrefs.HasKey("PlayerName") ? PlayerPrefs.GetString("PlayerName") : "Unknown";
        
        Debug.Log($"[lvl18] Loading player progress from Firebase for: {playerName}");
        
        PlayerProgressManager progressManager = PlayerProgressManager.Instance;
        if (progressManager != null)
        {
            progressManager.LoadPlayerProgress(playerName, (progress) =>
            {
                if (progress != null)
                {
                    Debug.Log($"[lvl18] ✓ Loaded progress: {progress.GetProgressString()}");
                }
                else
                {
                    Debug.Log($"[lvl18] No progress found for player {playerName} on Firebase");
                }
                
                onComplete?.Invoke();
            });
        }
        else
        {
            Debug.LogWarning("[lvl18] PlayerProgressManager not found, skipping progress load");
            onComplete?.Invoke();
        }
    }

    void CheckLevelUnlock(System.Action onComplete)
    {
        string playerName = PlayerPrefs.GetString("CurrentUsername");
        if (string.IsNullOrEmpty(playerName))
            playerName = PlayerPrefs.HasKey("PlayerName") ? PlayerPrefs.GetString("PlayerName") : "Unknown";

        string unlockKey = $"Unlocked_B18";
        bool isUnlocked = PlayerPrefs.GetInt(unlockKey, 0) == 1;

        if (isUnlocked)
        {
            Debug.Log($"[lvl18] ✓ B18 is UNLOCKED for {playerName}");
            onComplete?.Invoke();
        }
        else
        {
            Debug.LogWarning($"[lvl18] ❌ B18 is LOCKED for {playerName}! Loading main menu...");
            StartCoroutine(ReturnToMainMenu());
        }
    }

    void DisplaySavedStars()
    {
        int savedStars = PlayerPrefs.GetInt("Stage4_Stars_Lvl18", 0);
        
        if (savedStars > 0)
        {
            Debug.Log($"[lvl18] ⭐ Displaying {savedStars} saved stars for this level");
            
            if (B18Stars != null && B18Stars.Length == 3)
            {
                for (int i = 0; i < B18Stars.Length; i++)
                {
                    bool shouldShow = i < savedStars;
                    B18Stars[i].SetActive(shouldShow);
                    Debug.Log($"[lvl18] Star {i + 1}: {(shouldShow ? "✓ VISIBLE" : "✗ hidden")}");
                }
            }
            else
            {
                Debug.LogWarning("[lvl18] B18Stars array not properly assigned in Inspector!");
            }
        }
        else
        {
            Debug.Log("[lvl18] No saved stars for this level yet");
            
            if (B18Stars != null && B18Stars.Length == 3)
            {
                for (int i = 0; i < B18Stars.Length; i++)
                    B18Stars[i].SetActive(false);
            }
        }
    }

    void LoadUserStarsFromFirebase()
    {
        if (leaderboardHelper == null) return;

        string playerName = PlayerPrefs.GetString("CurrentUsername");
        if (string.IsNullOrEmpty(playerName))
            playerName = PlayerPrefs.HasKey("PlayerName") ? PlayerPrefs.GetString("PlayerName") : "Unknown";
        
        Debug.Log($"[lvl18] Loading stars from Firebase for {playerName}...");
        leaderboardHelper.GetUserStars(playerName, LevelId, (stars) =>
        {
            Debug.Log($"[lvl18] ✓ Retrieved {stars} stars for {LevelId} from Firebase");
            
            if (stars > 0)
            {
                PlayerPrefs.SetInt("Stage4_Stars_Lvl18", stars);
                PlayerPrefs.Save();
                Debug.Log($"[lvl18] Synced {stars} stars to local storage");
                
                DisplaySavedStars();
            }
        }, Stage);
    }

    IEnumerator ReturnToMainMenu()
    {
        yield return new WaitForSeconds(2f);
        SceneManager.LoadScene("MainMenu");
    }
}
