using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

public class lvl4 : MonoBehaviour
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

    [Header("Star System for B4")]
    public GameObject[] B4Stars;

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

    private const string LeaderboardNameKey = "LeaderboardName_Lvl4_";
    private const string LeaderboardTimeKey = "LeaderboardTime_Lvl4_";
    private const string LevelId = "lvl4";
    private const int Stage = 1;

    private FirebaseManager firebaseManager;
    private FirebaseLeaderboardHelper leaderboardHelper;
    private FirebaseOfflineSyncManager offlineSyncManager;

    void Start()
    {
        // Set the next scene name for Continue button
        if (string.IsNullOrEmpty(nextSceneName))
            nextSceneName = "stage1";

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

        // ⭐ STEP 1: Load player progress from Firebase
        Debug.Log("[lvl4mech] ⭐ STEP 1: Loading player progress from Firebase...");
        LoadPlayerProgressData(() =>
        {
            // ⭐ STEP 2: Check level unlock
            Debug.Log("[lvl4mech] ✓ STEP 2: Player progress loaded, checking level unlock...");
            CheckLevelUnlock(() =>
            {
                // ⭐ STEP 3: Display saved stars
                Debug.Log("[lvl4mech] ✓ STEP 3: Level unlocked, displaying saved stars...");
                DisplaySavedStars();
                
                // ⭐ STEP 4: Load questions
                Debug.Log("[lvl4mech] ✓ STEP 4: Loading questions from Firebase...");
                LoadQuestionsFromFirebase(() =>
                {
                    // ⭐ STEP 5: Start gameplay
                    Debug.Log("[lvl4mech] ✓ STEP 5: Questions loaded, starting countdown...");
                    ShuffleQuestions();
                    if (countdownText != null) countdownText.gameObject.SetActive(true);
                    StartCoroutine(StartCountdown());
                });
            });
        });

        ShowLoadingLeaderboard();
        LoadLeaderboard();
        LoadUserStarsFromFirebase();
        StartCoroutine(AutoRefreshLeaderboard());

        if (resetLeaderboardButton != null)
            resetLeaderboardButton.onClick.AddListener(ResetLeaderboard);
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
        string cachedQuestions = PlayerPrefs.GetString("CachedQuestions_Stage1_Lvl4", "");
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
                    Debug.Log($"[lvl4] Cached questions available as fallback: {cachedQuestionsList.Count} questions");
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[lvl4] Cache parse failed: {e.Message}");
            }
        }

        // PRIORITY: ALWAYS fetch from Firebase first when available
        // (Removed #if FIREBASE_INSTALLED check - always attempt Firebase loading)
        if (firebaseManager != null && firebaseManager.IsInitialized)
        {
            Debug.Log("[lvl4] ⭐⭐⭐ PRIORITY: Fetching FIREBASE questions (ignoring cache)...");
            
            firebaseManager.ReadData("stage1/lvl4", (snapshot) =>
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
                            
                            // Update cache with Firebase data for offline use
                            string json = JsonHelper.ToJson(questions.ToArray());
                            PlayerPrefs.SetString("CachedQuestions_Stage1_Lvl4", json);
                            PlayerPrefs.SetString("CachedQuestionsVersion_Stage1_Lvl4", System.DateTime.Now.Ticks.ToString());
                            PlayerPrefs.Save();
                            
                            Debug.Log($"[lvl4] ✅ SUCCESS: Loaded {questions.Count} FRESH questions from FIREBASE! (cache updated)");
                            onComplete?.Invoke();
                            return;
                        }
                        else
                        {
                            Debug.LogWarning("[lvl4] Firebase snapshot exists but no questions found");
                        }
                    }
                    catch (System.Exception ex)
                    {
                        Debug.LogError($"[lvl4] ❌ ERROR parsing Firebase questions: {ex.Message}");
                    }
                }
                else
                {
                    Debug.LogWarning("[lvl4] Firebase snapshot is null or doesn't exist");
                }

                // Firebase fetch failed or returned no data
                if (hasCache && cachedQuestionsList.Count > 0)
                {
                    questions = cachedQuestionsList;
                    Debug.LogWarning($"[lvl4] ⚠️  Firebase unavailable, falling back to {cachedQuestionsList.Count} cached questions");
                    onComplete?.Invoke();
                }
                else
                {
                    Debug.LogWarning("[lvl4] ❌ No Firebase data and no cache, using fallback");
                    GenerateFixedQuestionsFallback();
                    onComplete?.Invoke();
                }
            });

            return;
        }

        // Firebase not available - use cache or fallback
        if (hasCache && cachedQuestionsList.Count > 0)
        {
            questions = cachedQuestionsList;
            Debug.Log($"[lvl4] Firebase not available, using {cachedQuestionsList.Count} cached questions");
            onComplete?.Invoke();
        }
        else
        {
            Debug.Log("[lvl4] No Firebase and no cache, using fallback questions");
            GenerateFixedQuestionsFallback();
            onComplete?.Invoke();
        }
    }

    void GenerateFixedQuestionsFallback()
    {
        questions.Clear();

        questions.Add(new Question
        {
            questionText = "Parallelogram Flag: A flag is shaped like a parallelogram. Its base is 15 cm and its height is 10 cm. What is the area? (Area = base x height)",
            correctAnswer = "150 sq cm",
            options = new string[] { "25 sq cm", "50 sq cm", "150 sq cm", "1500 sq cm" }
        });

        questions.Add(new Question
        {
            questionText = "Triangle Banner: A triangular banner has a base of 12 meters and a height of 5 meters. What is the area? (Area = 1/2 x b x h)",
            correctAnswer = "30 sq meters",
            options = new string[] { "60 sq meters", "17 sq meters", "30 sq meters", "120 sq meters" }
        });

        questions.Add(new Question
        {
            questionText = "Trapezoid Field: A small field is a trapezoid. Its parallel sides are 8 meters and 10 meters, and its height is 4 meters. What is the area?",
            correctAnswer = "36 sq meters",
            options = new string[] { "36 sq meters", "72 sq meters", "22 sq meters", "144 sq meters" }
        });

        questions.Add(new Question
        {
            questionText = "Missing Base: A parallelogram has an area of 70 sq cm. If its height is 7 cm, what is the length of its base?",
            correctAnswer = "10 cm",
            options = new string[] { "10 cm", "5 cm", "490 cm", "63 cm" }
        });

        questions.Add(new Question
        {
            questionText = "Missing Height: A triangle has an area of 50 sq cm and a base of 20 cm. What is the height of the triangle?",
            correctAnswer = "5 cm",
            options = new string[] { "5 cm", "2.5 cm", "10 cm", "50 cm" }
        });

        questions.Add(new Question
        {
            questionText = "A triangle has base 14 cm and height 6 cm. Area?",
            correctAnswer = "42 sq cm",
            options = new string[] { "42 sq cm", "84 sq cm", "28 sq cm", "21 sq cm" }
        });

        questions.Add(new Question
        {
            questionText = "A trapezoid with bases 5 m & 11 m, height 4 m. Area?",
            correctAnswer = "32 sq m",
            options = new string[] { "32 sq m", "64 sq m", "40 sq m", "20 sq m" }
        });

        questions.Add(new Question
        {
            questionText = "A parallelogram with base 18 cm and height 7 cm. Area?",
            correctAnswer = "126",
            options = new string[] { "25", "126", "108", "180" }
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
            Debug.Log($"[lvl4mech] ⏭️ Skipping disabled question #{currentQuestionIndex}");
            currentQuestionIndex++;
        }

        if (currentQuestionIndex >= questions.Count)
        {
            Debug.LogWarning("[lvl4mech] All questions exhausted!");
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
        Debug.Log($"[lvl4mech] EndLevelSequence started: playerWon={playerWon}");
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
            Debug.Log("[lvl4mech] Player won! Preparing leaderboard update...");
            int starsEarned = 3 - playerHealthIndex;
            if (starsEarned < 1) starsEarned = 1;
            if (starsEarned > 3) starsEarned = 3;

            PlayerPrefs.SetInt("Stage4_Stars", starsEarned);
            PlayerPrefs.Save();
            ProgressManager.Instance.SaveProgressToFirebase();

            if (B4Stars != null && B4Stars.Length == 3)
            {
                for (int i = 0; i < B4Stars.Length; i++)
                    B4Stars[i].SetActive(i < starsEarned);
            }

            // Get full name from Firebase for leaderboard, with fallbacks
            string playerName = "N/A";
            string username = "N/A";
            float finalGameTime = Mathf.Ceil(totalGameTimer);
            
            // Try CurrentUsername first (from login session)
            if (PlayerPrefs.HasKey("CurrentUsername"))
            {
                username = PlayerPrefs.GetString("CurrentUsername").Trim();
                Debug.Log($"[lvl4mech] ✓ Got username from CurrentUsername: '{username}'");
            }
            // Fallback to legacy PlayerName
            else if (PlayerPrefs.HasKey("PlayerName"))
            {
                username = PlayerPrefs.GetString("PlayerName").Trim();
                Debug.Log($"[lvl4mech] Got PlayerName from legacy key: '{username}'");
            }
            
            // If still empty, use fallback
            if (string.IsNullOrWhiteSpace(username))
            {
                username = "Player_" + System.DateTime.Now.Ticks;
                Debug.LogWarning($"[lvl4mech] No username found, using fallback: {username}");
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
                                Debug.Log($"[lvl4mech] ✓ Got full name from Firebase: '{playerName}'");
                            }
                            else
                            {
                                playerName = username;
                                Debug.Log($"[lvl4mech] Using username as fallback: '{playerName}'");
                            }
                            
                            Debug.Log($"[lvl4mech] ✓ Final playerName='{playerName}', time={finalGameTime}s");
                            UpdateLeaderboard(playerName, finalGameTime);
                            CheckAchievements();
                        }
                        catch (System.Exception ex)
                        {
                            Debug.LogError($"[lvl4mech] ❌ Error in GetFullNameByUsername callback: {ex.Message}\n{ex.StackTrace}");
                            // Fallback: use username
                            playerName = username;
                            Debug.Log($"[lvl4mech] ⚠ Using username fallback: '{playerName}'");
                            UpdateLeaderboard(playerName, finalGameTime);
                            CheckAchievements();
                        }
                    });
                }
                else
                {
                    playerName = username;
                    Debug.LogWarning($"[lvl4mech] FirebaseAuthManager not available, using username: '{playerName}'");
                    Debug.Log($"[lvl4mech] ✓ Final playerName='{playerName}', time={finalGameTime}s");
                    UpdateLeaderboard(playerName, finalGameTime);
                    CheckAchievements();
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[lvl4mech] ❌ Exception getting full name: {ex.Message}\n{ex.StackTrace}");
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
                    Debug.Log($"[lvl4mech] Continue button: Loading next scene '{nextSceneName}'");
                    SceneManager.LoadScene(nextSceneName);
                }
                else
                {
                    Debug.LogWarning("[lvl4mech] ⚠️ nextSceneName is not set in Inspector");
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
        Debug.Log("[lvl4mech] 📥 Loading leaderboard from Firebase path: leaderboards/stage1/lvl4");
        
        if (leaderboardHelper == null)
        {
            Debug.LogError("[lvl4mech] ❌ Leaderboard helper is null!");
            return;
        }

        leaderboardHelper.GetLeaderboard(LevelId, (leaderboardEntries) =>
        {
            Debug.Log($"[lvl4mech] ✓ Received {leaderboardEntries.Count} entries from Firebase");
            foreach (var entry in leaderboardEntries)
            {
                Debug.Log($"[lvl4mech]   • {entry.playerName}: {entry.time}s");
            }
            DisplayLeaderboard(leaderboardEntries);
        }, Stage);
    }

    private void DisplayLeaderboard(List<FirebaseLeaderboardHelper.LeaderboardEntry> leaderboardEntries)
    {
        Debug.Log("[lvl4mech] 🎯 Displaying leaderboard on UI");
        
        if (txtNames == null || txtNames.Length == 0)
        {
            Debug.LogError("[lvl4mech] ❌ txtNames array is not assigned or is empty!");
            return;
        }
        
        if (txtTimes == null || txtTimes.Length == 0)
        {
            Debug.LogError("[lvl4mech] ❌ txtTimes array is not assigned or is empty!");
            return;
        }

        Debug.Log($"[lvl4mech] txtNames length: {txtNames.Length}, txtTimes length: {txtTimes.Length}");

        for (int i = 0; i < 10; i++)
        {
            if (txtNames[i] == null)
            {
                Debug.LogWarning($"[lvl4mech] ⚠ txtNames[{i}] is null!");
                continue;
            }
            
            if (txtTimes[i] == null)
            {
                Debug.LogWarning($"[lvl4mech] ⚠ txtTimes[{i}] is null!");
                continue;
            }

            if (i < leaderboardEntries.Count)
            {
                txtNames[i].text = AbbreviateName(leaderboardEntries[i].playerName);
                txtTimes[i].text = SecondsToHHMMSS(leaderboardEntries[i].time);
                Debug.Log($"[lvl4mech] Row {i}: {leaderboardEntries[i].playerName} - {SecondsToHHMMSS(leaderboardEntries[i].time)}");
            }
            else
            {
                txtNames[i].text = "---";
                txtTimes[i].text = "---";
            }
        }
    }

    void UpdateLeaderboard(string playerName, float totalTime)
    {
        Debug.Log($"[lvl4mech] UpdateLeaderboard called: playerName={playerName}, totalTime={totalTime}");
        if (leaderboardHelper == null)
        {
            Debug.LogWarning("[lvl4mech] Leaderboard helper not initialized!");
            return;
        }

        // Calculate stars earned
        int starsEarned = 3 - playerHealthIndex;
        if (starsEarned < 1) starsEarned = 1;
        if (starsEarned > 3) starsEarned = 3;

        Debug.Log($"[lvl4mech] Calling SubmitScoreWithProgress with levelId={LevelId}, name={playerName}, time={totalTime}, stars={starsEarned}, stage={Stage}");
        
        // Submit score AND stars to Firebase
        leaderboardHelper.SubmitScoreWithProgress(LevelId, playerName, totalTime, starsEarned, (success, rank) =>
        {
            Debug.Log($"[lvl4mech] SubmitScoreWithProgress callback: success={success}, rank={rank}");
            if (success)
            {
                Debug.Log($"[lvl4mech] ✓ Score and stars saved! {playerName} ranked #{rank} with {starsEarned} stars");
                
                // Save level completion data
                leaderboardHelper.SaveLevelCompletion(playerName, LevelId, starsEarned, Stage);
                
                // ✅ IMPORTANT: Also save stars to PlayerPrefs for unlocking system
                string stageStarsKey = $"Stage{Stage}_Stars";
                int existingStars = PlayerPrefs.GetInt(stageStarsKey, 0);
                int bestStars = Mathf.Max(existingStars, starsEarned);
                PlayerPrefs.SetInt(stageStarsKey, bestStars);
                PlayerPrefs.Save();
                Debug.Log($"[lvl4mech] ✅ Saved to PlayerPrefs: {stageStarsKey} = {bestStars}⭐");
                
                // ✅ AUTO-UNLOCK: Unlock next level/stage based on stars earned
                UnlockNextLevelOrStage(bestStars);
                
                // Check if this stage is now complete (all 5 levels in stage have stars)
                CheckAndSaveStageCompletion(playerName, starsEarned);
                
                // If offline, queue it for sync
                if (!firebaseManager.IsOnline)
                {
                    offlineSyncManager.QueueScore(LevelId, playerName, totalTime);
                    Debug.Log($"[lvl4mech] ℹ Offline - score queued for sync");
                }
            }

            // Reload leaderboard display
            LoadLeaderboard();
        }, Stage);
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
        // For Stage 1 (lvl1-lvl5), check if all 5 levels are completed
        if (Stage == 1)
        {
            int totalStars = 0;
            for (int lvl = 1; lvl <= 5; lvl++)
            {
                totalStars += PlayerPrefs.GetInt($"Stage1_lvl{lvl}_Stars", 0);
            }

            Debug.Log($"[lvl4] Stage 1 Check: {totalStars}/15 stars earned");

            if (totalStars >= 15)  // Need 15 stars to complete Stage 1
            {
                Debug.Log($"[lvl4] ✓ Stage 1 Complete! {totalStars} stars");
                leaderboardHelper.SaveStageCompletion(playerName, Stage, totalStars);
                PlayerPrefs.SetInt("Stage1_Complete", 1);
                PlayerPrefs.Save();
            }
        }
    }

    private void ShowLoadingLeaderboard()
    {
        if (txtNames == null || txtNames.Length == 0 || txtTimes == null || txtTimes.Length == 0)
            return;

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
        
        Debug.Log("[lvl4mech] Showing loading leaderboard display");
    }

    private IEnumerator AutoRefreshLeaderboard()
    {
        float timeAfterGameOver = 0f;
        
        while (true)
        {
            yield return new WaitForSeconds(10f);
            
            if (gameOver)
                timeAfterGameOver += 10f;
            
            if (timeAfterGameOver <= 20f)
            {
                Debug.Log("[lvl4mech] 🔄 Auto-refreshing leaderboard...");
                LoadLeaderboard();
            }
            else
            {
                Debug.Log("[lvl4mech] Stopping leaderboard auto-refresh");
                break;
            }
        }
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

        Debug.Log("[lvl4mech] ✓ Leaderboard reset!");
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
            Debug.Log($"[lvl4mech] ℹ No unlock - need at least 1⭐ to unlock next level (earned {bestStars})");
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
            Debug.Log($"[lvl4mech] ✅ AUTO-UNLOCK: {nextUnlockKey} = 1 (earned {bestStars}⭐)");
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
                Debug.Log($"[lvl4mech] ✅ AUTO-UNLOCK STAGE: {stageUnlockKey} = 1 (earned 15⭐ total in Stage {Stage})");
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

    void CheckAchievements()
    {
        AchievementManager achievementManager = AchievementManager.Instance;
        if (achievementManager != null)
        {
            Debug.Log("[lvl4mech] Checking achievements...");
            achievementManager.RefreshAchievements();
        }
    }

    void LoadPlayerProgressData(System.Action onComplete = null)
    {
        string playerName = PlayerPrefs.GetString("CurrentUsername");
        if (string.IsNullOrEmpty(playerName))
            playerName = PlayerPrefs.HasKey("PlayerName") ? PlayerPrefs.GetString("PlayerName") : "Unknown";
        
        Debug.Log($"[lvl4mech] Loading player progress from Firebase for: {playerName}");
        
        PlayerProgressManager progressManager = PlayerProgressManager.Instance;
        if (progressManager != null)
        {
            progressManager.LoadPlayerProgress(playerName, (progress) =>
            {
                if (progress != null)
                {
                    Debug.Log($"[lvl4mech] ✓ Loaded progress: {progress.GetProgressString()}");
                }
                else
                {
                    Debug.Log($"[lvl4mech] No progress found for player {playerName} on Firebase");
                }
                
                onComplete?.Invoke();
            });
        }
        else
        {
            Debug.LogWarning("[lvl4mech] PlayerProgressManager not found, skipping progress load");
            onComplete?.Invoke();
        }
    }

    void CheckLevelUnlock(System.Action onComplete)
    {
        string playerName = PlayerPrefs.GetString("CurrentUsername");
        if (string.IsNullOrEmpty(playerName))
            playerName = PlayerPrefs.HasKey("PlayerName") ? PlayerPrefs.GetString("PlayerName") : "Unknown";

        string unlockKey = $"Unlocked_B4";
        bool isUnlocked = PlayerPrefs.GetInt(unlockKey, 0) == 1;

        if (isUnlocked)
        {
            Debug.Log($"[lvl4mech] ✓ B4 is UNLOCKED for {playerName}");
            onComplete?.Invoke();
        }
        else
        {
            Debug.LogWarning($"[lvl4mech] ❌ B4 is LOCKED for {playerName}! Loading main menu...");
            StartCoroutine(ReturnToMainMenu());
        }
    }

    void DisplaySavedStars()
    {
        int savedStars = PlayerPrefs.GetInt("Stage1_Stars_Lvl4", 0);
        
        if (savedStars > 0)
        {
            Debug.Log($"[lvl4mech] ⭐ Displaying {savedStars} saved stars for this level");
            
            if (B4Stars != null && B4Stars.Length == 3)
            {
                for (int i = 0; i < B4Stars.Length; i++)
                {
                    bool shouldShow = i < savedStars;
                    B4Stars[i].SetActive(shouldShow);
                    Debug.Log($"[lvl4mech] Star {i + 1}: {(shouldShow ? "✓ VISIBLE" : "✗ hidden")}");
                }
            }
            else
            {
                Debug.LogWarning("[lvl4mech] B4Stars array not properly assigned in Inspector!");
            }
        }
        else
        {
            Debug.Log("[lvl4mech] No saved stars for this level yet");
            
            if (B4Stars != null && B4Stars.Length == 3)
            {
                for (int i = 0; i < B4Stars.Length; i++)
                    B4Stars[i].SetActive(false);
            }
        }
    }

    void LoadUserStarsFromFirebase()
    {
        if (leaderboardHelper == null) return;

        string playerName = PlayerPrefs.GetString("CurrentUsername");
        if (string.IsNullOrEmpty(playerName))
            playerName = PlayerPrefs.HasKey("PlayerName") ? PlayerPrefs.GetString("PlayerName") : "Unknown";
        
        Debug.Log($"[lvl4mech] Loading stars from Firebase for {playerName}...");
        leaderboardHelper.GetUserStars(playerName, LevelId, (stars) =>
        {
            Debug.Log($"[lvl4mech] ✓ Retrieved {stars} stars for {LevelId} from Firebase");
            
            if (stars > 0)
            {
                PlayerPrefs.SetInt("Stage1_Stars_Lvl4", stars);
                PlayerPrefs.Save();
                Debug.Log($"[lvl4mech] Synced {stars} stars to local storage");
                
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
