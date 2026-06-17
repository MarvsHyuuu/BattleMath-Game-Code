using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

public class lvl16mech : MonoBehaviour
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

    [Header("Star System for B16")]
    public GameObject[] B16Stars; // Assign 3 star images in inspector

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

    private const string LevelId = "lvl16";
    private const int Stage = 4;
    private const string LeaderboardNameKey = "LeaderboardName_Lvl16_";

    private FirebaseLeaderboardHelper leaderboardHelper;
    private FirebaseManager firebaseManager;
    private FirebaseOfflineSyncManager offlineSyncManager;
    private const string LeaderboardTimeKey = "LeaderboardTime_Lvl16_";

    void Start()
    {
        // Set the next scene name for Continue button
        if (string.IsNullOrEmpty(nextSceneName))
            nextSceneName = "stage4";

        // Initialize Firebase managers first
        if (leaderboardHelper == null)
        {
            leaderboardHelper = gameObject.AddComponent<FirebaseLeaderboardHelper>();
            Debug.Log("[lvl16] ✓ Created FirebaseLeaderboardHelper component");
        }

        firebaseManager = FirebaseManager.Instance;
        offlineSyncManager = FirebaseOfflineSyncManager.Instance;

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
                        Debug.Log("[lvl16] ✓ Leaderboard container is visible");
                    }
                    
                    if (resetLeaderboardButton != null)
                        resetLeaderboardButton.onClick.AddListener(ResetLeaderboard);
                    
                    StartCoroutine(StartCountdown());
                });
            });
        });

        // Load leaderboard
        Debug.Log($"[lvl16] Loading leaderboard with loading display...");
        ShowLoadingLeaderboard();
        LoadLeaderboard();
        LoadUserStarsFromFirebase();
        
        // Start auto-refresh leaderboard every 10 seconds
        StartCoroutine(AutoRefreshLeaderboard());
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


    void GenerateLvl16Questions()
    {
        questions.Clear();

        questions.Add(new Question
        {
            questionText = "Bar Graph Reading: A bar graph shows the favorite fruits of students. If the count for 'Mango' is 15, and the count for 'Banana' is 10, how many more students like Mango than Banana?",
            correctAnswer = "5",
            options = new string[] { "5", "10", "25", "15" }
        });

        questions.Add(new Question
        {
            questionText = "Pictograph Interpretation: A pictograph uses one symbol to represent 4 students. If the row for 'Apple' shows 3 such symbols, how many students chose Apple?",
            correctAnswer = "12",
            options = new string[] { "3", "4", "7", "12" }
        });

        questions.Add(new Question
        {
            questionText = "Pie Graph Basic: A circle graph (pie graph) is divided into four equal sectors. What percent does each sector represent?",
            correctAnswer = "25%",
            options = new string[] { "50%", "25%", "10%", "100%" }
        });

        questions.Add(new Question
        {
            questionText = "Choosing the Best Graph: To clearly show how the temperature changed over 10 hours, which type of graph is best?",
            correctAnswer = "Line Graph",
            options = new string[] { "Bar Graph", "Line Graph", "Pie Graph", "Pictograph" }
        });

        questions.Add(new Question
        {
            questionText = "Frequency Calculation: A data set recorded 5 instances of 'Cat' and 2 instances of 'Dog.' What is the total frequency recorded?",
            correctAnswer = "7",
            options = new string[] { "5", "7", "2", "10" }
        });

        questions.Add(new Question
        {
            questionText = "Mean (Average) Score: A student scored 8, 9, 7, and 10 on four quizzes. What is the mean (average) score?",
            correctAnswer = "8.5",
            options = new string[] { "8", "9", "8.5", "7.5" }
        });

        questions.Add(new Question
        {
            questionText = "Median (Middle Value): Find the median of the following set of ages: 12, 15, 11, 13, 14.",
            correctAnswer = "13",
            options = new string[] { "11", "12", "13", "15" }
        });

        questions.Add(new Question
        {
            questionText = "Mode (Most Frequent): What is the mode of the following shoe sizes: 5, 6, 6, 7, 7, 7, 8?",
            correctAnswer = "7",
            options = new string[] { "5", "6", "7", "8" }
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
        var firebaseManager = FirebaseManager.Instance;
        if (firebaseManager != null && firebaseManager.IsOnline)
        {
            Debug.Log($"[{LevelId}] ⭐⭐⭐ PRIORITY: Fetching FIREBASE questions (ignoring cache)...");
            
            firebaseManager.ReadData("stage4/lvl16", (snapshot) =>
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
                                string qText = data.ContainsKey("question") ? data["question"].ToString() : (data.ContainsKey("questionText") ? data["questionText"].ToString() : "");

                                List<string> choiceList = new List<string>();
                                if (data.ContainsKey("choices") && data["choices"] is List<object> optList)
                                {
                                    for (int i = 0; i < optList.Count; i++)
                                        choiceList.Add(optList[i].ToString());
                                }

                                string correctStr = string.Empty;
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

                                firebaseQuestions.Add(new Question
                                {
                                    questionText = qText,
                                    correctAnswer = correctStr,
                                    options = choiceList.ToArray()
                                });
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
                    GenerateLvl16Questions();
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
            GenerateLvl16Questions();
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
            Debug.Log($"[lvl16] ⏭️ Skipping disabled question #{currentQuestionIndex}");
            currentQuestionIndex++;
        }

        if (currentQuestionIndex >= questions.Count)
        {
            Debug.LogWarning("[lvl16] All questions exhausted!");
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
        Debug.Log($"[lvl16] EndLevelSequence started: playerWon={playerWon}");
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
            Debug.Log("[lvl16] Player won! Preparing leaderboard update...");
            int starsEarned = 3 - playerHealthIndex;
            if (starsEarned < 1) starsEarned = 1;
            if (starsEarned > 3) starsEarned = 3;

            PlayerPrefs.SetInt("Stage16_Stars", starsEarned);
            PlayerPrefs.Save();

            if (B16Stars != null && B16Stars.Length == 3)
            {
                for (int i = 0; i < B16Stars.Length; i++)
                    B16Stars[i].SetActive(i < starsEarned);
            }

            // Get full name from Firebase for leaderboard, with fallbacks
            string playerName = "N/A";
            string username = "N/A";
            float finalGameTime = Mathf.Ceil(totalGameTimer);
            
            // Try CurrentUsername first (from login session)
            if (PlayerPrefs.HasKey("CurrentUsername"))
            {
                username = PlayerPrefs.GetString("CurrentUsername").Trim();
                Debug.Log($"[lvl16] ✓ Got username from CurrentUsername: '{username}'");
            }
            // Fallback to legacy PlayerName
            else if (PlayerPrefs.HasKey("PlayerName"))
            {
                username = PlayerPrefs.GetString("PlayerName").Trim();
                Debug.Log($"[lvl16] Got PlayerName from legacy key: '{username}'");
            }
            
            // If still empty, use fallback
            if (string.IsNullOrWhiteSpace(username))
            {
                username = "Player_" + System.DateTime.Now.Ticks;
                Debug.LogWarning($"[lvl16] No username found, using fallback: {username}");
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
                                Debug.Log($"[lvl16] ✓ Got full name from Firebase: '{playerName}'");
                            }
                            else
                            {
                                playerName = username;
                                Debug.Log($"[lvl16] Using username as fallback: '{playerName}'");
                            }
                            
                            Debug.Log($"[lvl16] ✓ Final playerName='{playerName}', time={finalGameTime}s");
                            UpdateLeaderboard(playerName, finalGameTime);
                            CheckAchievements();
                        }
                        catch (System.Exception ex)
                        {
                            Debug.LogError($"[lvl16] ❌ Error in GetFullNameByUsername callback: {ex.Message}\n{ex.StackTrace}");
                            // Fallback: use username
                            playerName = username;
                            Debug.Log($"[lvl16] ⚠ Using username fallback: '{playerName}'");
                            UpdateLeaderboard(playerName, finalGameTime);
                            CheckAchievements();
                        }
                    });
                }
                else
                {
                    playerName = username;
                    Debug.LogWarning($"[lvl16] FirebaseAuthManager not available, using username: '{playerName}'");
                    Debug.Log($"[lvl16] ✓ Final playerName='{playerName}', time={finalGameTime}s");
                    UpdateLeaderboard(playerName, finalGameTime);
                    CheckAchievements();
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[lvl16] ❌ Exception getting full name: {ex.Message}\n{ex.StackTrace}");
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
                PlayerPrefs.SetInt("Unlocked_B17", 1);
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

    void LoadLeaderboard()
    {
        Debug.Log("[lvl16mech] Loading leaderboard from: leaderboards/stage4/lvl16");
        
        if (leaderboardHelper == null)
        {
            Debug.LogError("[lvl16mech] ❌ Leaderboard helper is null!");
            return;
        }

        leaderboardHelper.GetLeaderboard(LevelId, (leaderboardEntries) =>
        {
            Debug.Log($"[lvl16mech] ✓ Received {leaderboardEntries.Count} entries from Firebase");
            foreach (var entry in leaderboardEntries)
            {
                Debug.Log($"[lvl16mech]   • {entry.playerName}: {entry.time}s");
            }
            DisplayLeaderboard(leaderboardEntries);
        }, Stage);
    }

    private void DisplayLeaderboard(List<FirebaseLeaderboardHelper.LeaderboardEntry> leaderboardEntries)
    {
        Debug.Log($"[lvl16] DisplayLeaderboard called with {leaderboardEntries?.Count ?? 0} entries");
        
        // Check if arrays are assigned
        if (txtNames == null || txtNames.Length == 0)
        {
            Debug.LogError("[lvl16] ❌ ERROR: txtNames array is not assigned or is empty! Please assign TMP_Text elements in Inspector.");
            return;
        }
        if (txtTimes == null || txtTimes.Length == 0)
        {
            Debug.LogError("[lvl16] ❌ ERROR: txtTimes array is not assigned or is empty! Please assign TMP_Text elements in Inspector.");
            return;
        }
        
        Debug.Log($"[lvl16] ✓ txtNames array length: {txtNames.Length}");
        Debug.Log($"[lvl16] ✓ txtTimes array length: {txtTimes.Length}");
        
        if (leaderboardEntries == null)
        {
            Debug.LogWarning("[lvl16] Leaderboard entries is null!");
            leaderboardEntries = new List<FirebaseLeaderboardHelper.LeaderboardEntry>();
        }
        
        Debug.Log($"[lvl16] Populating {txtNames.Length} text elements with {leaderboardEntries.Count} leaderboard entries...");
        
        for (int i = 0; i < 10; i++)
        {
            if (i >= txtNames.Length || i >= txtTimes.Length)
            {
                Debug.LogWarning($"[lvl16] ⚠️  Index {i} exceeds array length (txtNames: {txtNames.Length}, txtTimes: {txtTimes.Length})");
                break;
            }
            
            string displayName = i < leaderboardEntries.Count ? AbbreviateName(leaderboardEntries[i].playerName) : "---";
            string displayTime = i < leaderboardEntries.Count ? SecondsToHHMMSS(leaderboardEntries[i].time) : "---";
            
            if (txtNames[i] != null)
            {
                txtNames[i].text = displayName;
                Debug.Log($"[lvl16] Row {i}: '{displayName}' - {displayTime}");
            }
            else
            {
                Debug.LogWarning($"[lvl16] txtNames[{i}] is null!");
            }
            
            if (txtTimes[i] != null)
            {
                txtTimes[i].text = displayTime;
            }
            else
            {
                Debug.LogWarning($"[lvl16] txtTimes[{i}] is null!");
            }
        }
    }

    void UpdateLeaderboard(string playerName, float totalTime)
    {
        Debug.Log($"[lvl16] UpdateLeaderboard called: playerName={playerName}, totalTime={totalTime}");
        if (leaderboardHelper == null)
        {
            Debug.LogWarning("[lvl16] Leaderboard helper not initialized!");
            return;
        }

        // Calculate stars earned
        int starsEarned = 3 - playerHealthIndex;
        if (starsEarned < 1) starsEarned = 1;
        if (starsEarned > 3) starsEarned = 3;

        Debug.Log($"[lvl16] ✓ Calling SubmitScoreWithProgress with levelId={LevelId}, name={playerName}, time={totalTime}, stars={starsEarned}, stage={Stage}");
        
        // Submit score AND stars to Firebase (via REST API or SDK fallback)
        // Wrap entire call in try-catch to prevent DllNotFoundException from crashing
        try
        {
            leaderboardHelper.SubmitScoreWithProgress(LevelId, playerName, totalTime, starsEarned, (success, rank) =>
            {
                try
                {
                    Debug.Log($"[lvl16] SubmitScoreWithProgress callback: success={success}, rank={rank}");
                    if (success)
                    {
                        Debug.Log($"[lvl16] ✓ Score and stars saved! {playerName} ranked #{rank} with {starsEarned} stars");
                        
                        // Save level completion data (safe now with error handling)
                        leaderboardHelper.SaveLevelCompletion(playerName, LevelId, starsEarned, Stage);
                        
                        // Check if this stage is now complete (all 6 levels in stage have stars)
                        CheckAndSaveStageCompletion(playerName, starsEarned);
                        
                        // If offline, queue it for sync
                        if (firebaseManager != null)
                        {
                            try
                            {
                                if (!firebaseManager.IsOnline)
                                {
                                    offlineSyncManager.QueueScore(LevelId, playerName, totalTime);
                                    Debug.Log($"[lvl16] ℹ Offline - score queued for sync");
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
                    Debug.LogError($"[lvl16] Error in SubmitScoreWithProgress callback: {ex.Message}\n{ex.StackTrace}");
                    // Still reload leaderboard even if there was an error
                    LoadLeaderboard();
                }
            }, Stage);
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[lvl16] Exception calling SubmitScoreWithProgress: {ex.GetType().Name}: {ex.Message}");
            Debug.Log($"[lvl16] Stack trace: {ex.StackTrace}");
            // Still try to reload leaderboard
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

            Debug.Log($"[lvl16] Stage 4 Check: {totalStars}/15 stars earned");

            if (totalStars >= 15)  // Need 15 stars to complete Stage 4
            {
                Debug.Log($"[lvl16] ✓ Stage 4 Complete! {totalStars} stars");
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
                Debug.Log($"[lvl16mech] Auto-refreshing leaderboard (elapsed: {timeSinceGameOver}s)");
                LoadLeaderboard();
            }
        }
        
        Debug.Log("[lvl16mech] Auto-refresh stopped after 20 seconds");
    }

    void ResetLeaderboard()
    {
        for (int i = 0; i < 10; i++)
        {
            PlayerPrefs.DeleteKey(LeaderboardNameKey + i);
            PlayerPrefs.DeleteKey(LeaderboardTimeKey + i);

            if (txtNames[i] != null)
                txtNames[i].text = "---";

            if (txtTimes[i] != null)
                txtTimes[i].text = "---";
        }

        PlayerPrefs.Save();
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
                Debug.Log("[lvl16] ✓ Achievements refreshed");
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning($"[lvl16] Could not refresh achievements: {ex.Message}");
        }
    }

    void LoadPlayerProgressData(System.Action onComplete = null)
    {
        string playerName = PlayerPrefs.GetString("CurrentUsername");
        if (string.IsNullOrEmpty(playerName))
            playerName = PlayerPrefs.HasKey("PlayerName") ? PlayerPrefs.GetString("PlayerName") : "Unknown";
        
        Debug.Log($"[lvl16] Loading player progress from Firebase for: {playerName}");
        
        PlayerProgressManager progressManager = PlayerProgressManager.Instance;
        if (progressManager != null)
        {
            progressManager.LoadPlayerProgress(playerName, (progress) =>
            {
                if (progress != null)
                {
                    Debug.Log($"[lvl16] ✓ Loaded progress: {progress.GetProgressString()}");
                }
                else
                {
                    Debug.Log($"[lvl16] No progress found for player {playerName} on Firebase");
                }
                
                onComplete?.Invoke();
            });
        }
        else
        {
            Debug.LogWarning("[lvl16] PlayerProgressManager not found, skipping progress load");
            onComplete?.Invoke();
        }
    }

    void CheckLevelUnlock(System.Action onComplete)
    {
        string playerName = PlayerPrefs.GetString("CurrentUsername");
        if (string.IsNullOrEmpty(playerName))
            playerName = PlayerPrefs.HasKey("PlayerName") ? PlayerPrefs.GetString("PlayerName") : "Unknown";

        string unlockKey = $"Unlocked_B16";
        bool isUnlocked = PlayerPrefs.GetInt(unlockKey, 0) == 1;

        if (isUnlocked)
        {
            Debug.Log($"[lvl16] ✓ B16 is UNLOCKED for {playerName}");
            onComplete?.Invoke();
        }
        else
        {
            Debug.LogWarning($"[lvl16] ❌ B16 is LOCKED for {playerName}! Loading main menu...");
            StartCoroutine(ReturnToMainMenu());
        }
    }

    void DisplaySavedStars()
    {
        int savedStars = PlayerPrefs.GetInt("Stage4_Stars_Lvl16", 0);
        
        if (savedStars > 0)
        {
            Debug.Log($"[lvl16] ⭐ Displaying {savedStars} saved stars for this level");
            
            if (B16Stars != null && B16Stars.Length == 3)
            {
                for (int i = 0; i < B16Stars.Length; i++)
                {
                    bool shouldShow = i < savedStars;
                    B16Stars[i].SetActive(shouldShow);
                    Debug.Log($"[lvl16] Star {i + 1}: {(shouldShow ? "✓ VISIBLE" : "✗ hidden")}");
                }
            }
            else
            {
                Debug.LogWarning("[lvl16] B16Stars array not properly assigned in Inspector!");
            }
        }
        else
        {
            Debug.Log("[lvl16] No saved stars for this level yet");
            
            if (B16Stars != null && B16Stars.Length == 3)
            {
                for (int i = 0; i < B16Stars.Length; i++)
                    B16Stars[i].SetActive(false);
            }
        }
    }

    void LoadUserStarsFromFirebase()
    {
        if (leaderboardHelper == null) return;

        string playerName = PlayerPrefs.GetString("CurrentUsername");
        if (string.IsNullOrEmpty(playerName))
            playerName = PlayerPrefs.HasKey("PlayerName") ? PlayerPrefs.GetString("PlayerName") : "Unknown";
        
        Debug.Log($"[lvl16] Loading stars from Firebase for {playerName}...");
        leaderboardHelper.GetUserStars(playerName, LevelId, (stars) =>
        {
            Debug.Log($"[lvl16] ✓ Retrieved {stars} stars for {LevelId} from Firebase");
            
            if (stars > 0)
            {
                PlayerPrefs.SetInt("Stage4_Stars_Lvl16", stars);
                PlayerPrefs.Save();
                Debug.Log($"[lvl16] Synced {stars} stars to local storage");
                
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
