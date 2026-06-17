using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

public class boss4 : MonoBehaviour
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

    [Header("Star System for B20")]
    public GameObject[] B20Stars; // Assign 3 star images in inspector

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

    private const string LevelId = "lvl20";
    private const int Stage = 4;
    private const string LeaderboardNameKey = "Leaderboard_Lvl20_Name_";
    private const string LeaderboardTimeKey = "Leaderboard_Lvl20_Time_";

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
        Debug.Log("[boss4mech] Loading player progress from Firebase...");
        LoadPlayerProgressData(() =>
        {
            // Load questions from Firebase (cache-first), fallback to local set
            LoadQuestionsFromFirebase(() => {
                ShuffleQuestions();
            });

            if (countdownText != null) countdownText.gameObject.SetActive(true);
            StartCoroutine(StartCountdown());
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
        
        Debug.Log($"[boss4mech] Loading player progress from Firebase for: {playerName}");
        
        PlayerProgressManager progressManager = PlayerProgressManager.Instance;
        if (progressManager != null)
        {
            progressManager.LoadPlayerProgress(playerName, (progress) =>
            {
                if (progress != null)
                {
                    Debug.Log($"[boss4mech] ✓ Loaded progress: {progress.GetProgressString()}");
                }
                else
                {
                    Debug.Log($"[boss4mech] No progress found for player {playerName} on Firebase");
                }
                
                onComplete?.Invoke();
            });
        }
        else
        {
            Debug.LogWarning("[boss4mech] PlayerProgressManager not found, creating dynamically...");
            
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
                Debug.Log($"[boss4mech] ✓ Loaded progress (created instance): {progress.GetProgressString()}");
            }
            else
            {
                Debug.Log($"[boss4mech] No Firebase progress found for {playerName}");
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

    // Fallback questions used if Firebase unavailable or empty
    void GenerateBoss4QuestionsFallback()
    {
        questions.Clear();

        questions.Add(new Question
        {
            questionText = "Comparing Data: In a line graph, the point for Monday is at 8 and the point for Friday is at 12. What is the difference in value between Friday and Monday?",
            correctAnswer = "4",
            options = new string[] { "4", "20", "8", "12" }
        });

        questions.Add(new Question
        {
            questionText = "Finding the Total: A data set shows the following counts: Red = 10, Blue = 5, Yellow = 15. What is the total number counted?",
            correctAnswer = "30",
            options = new string[] { "20", "25", "30", "35" }
        });

        questions.Add(new Question
        {
            questionText = "Impossible Event: What is the probability of rolling an 8 on a standard six-sided die?",
            correctAnswer = "0",
            options = new string[] { "1/8", "1/6", "1", "0" }
        });

        questions.Add(new Question
        {
            questionText = "Certain Event: What is the probability of rolling a number less than 7 on a standard six-sided die?",
            correctAnswer = "1",
            options = new string[] { "1/6", "6/7", "1", "0" }
        });

        questions.Add(new Question
        {
            questionText = "Total Possible Outcomes: If you flip a coin and roll a die, what is the total number of possible combinations?",
            correctAnswer = "12",
            options = new string[] { "2", "6", "8", "12" }
        });

        questions.Add(new Question
        {
            questionText = "Converting Probability: If the probability of winning is 0.25, what is this expressed as a percentage?",
            correctAnswer = "25%",
            options = new string[] { "2.5%", "25%", "50%", "75%" }
        });

        questions.Add(new Question
        {
            questionText = "Ratio and Sharing: Two friends share ₱100.00 in a 2:3 ratio. How much does the friend with the smaller share (2 parts) receive?",
            correctAnswer = "₱40.00",
            options = new string[] { "₱20.00", "₱40.00", "₱50.00", "₱60.00" }
        });

        questions.Add(new Question
        {
            questionText = "Expense Budget (Pie Graph): In a family budget, the sector for 'Rent' in a pie graph is 180°. What percentage of the budget is spent on Rent?",
            correctAnswer = "50%",
            options = new string[] { "25%", "50%", "75%", "180%" }
        });

        questions.Add(new Question
        {
            questionText = "Multi-Step Data: The average height of 4 students is 140 cm. If a fifth student (150 cm) joins the group, what is the new average height of the 5 students?",
            correctAnswer = "142 cm",
            options = new string[] { "140 cm", "142 cm", "145 cm", "150 cm" }
        });

        questions.Add(new Question
        {
            questionText = "Probability & Cost: A raffle ticket costs ₱10.00. There are 100 tickets sold. What is the probability of winning the single prize?",
            correctAnswer = "0.01",
            options = new string[] { "10%", "0.01", "1/10", "1/1000" }
        });

        questions.Add(new Question
        {
            questionText = "Double Discount: A bag costs ₱1,000.00. You get a 10% discount, and then an additional 10% off the discounted price. What is the final price?",
            correctAnswer = "₱810.00",
            options = new string[] { "₱800.00", "₱810.00", "₱900.00", "₱890.00" }
        });

        questions.Add(new Question
        {
            questionText = "Pie Graph Calculation: A survey total is 40 people. If the 'Swimming' sector angle is 90°, how many people chose Swimming?",
            correctAnswer = "10 people",
            options = new string[] { "10 people", "20 people", "4 people", "30 people" }
        });

        questions.Add(new Question
        {
            questionText = "Complex Mean: The total score of 5 players is 450 points. A new player joins and the average score drops to 70 points. What was the score of the new player?",
            correctAnswer = "30 points",
            options = new string[] { "10 points", "20 points", "30 points", "40 points" }
        });

        questions.Add(new Question
        {
            questionText = "Percentage Increase: A vendor bought mangoes for ₱50.00 per kilo and sold them for ₱75.00 per kilo. What is the percentage profit (increase)?",
            correctAnswer = "50%",
            options = new string[] { "25%", "50%", "75%", "150%" }
        });

        questions.Add(new Question
        {
            questionText = "Probability of Success: A basketball player has a 2/5 probability of making a free throw. If he attempts 10 free throws, how many would you expect him to make?",
            correctAnswer = "4",
            options = new string[] { "2", "4", "5", "10" }
        });

        questions.Add(new Question
        {
            questionText = "Total Interest/Amount: You put ₱2,000.00 into a bank at 3% simple interest for 5 years. What is the total amount of money you will have after 5 years?",
            correctAnswer = "₱2,300.00",
            options = new string[] { "₱300.00", "₱2,300.00", "₱2,150.00", "₱2,060.00" }
        });
    }

    void LoadQuestionsFromFirebase(System.Action onComplete)
    {
        string cacheKey = $"CachedQuestions_Stage{Stage}_{LevelId}";
        string versionKey = $"CachedQuestionsVersion_Stage{Stage}_{LevelId}";

        string cachedJson = PlayerPrefs.GetString(cacheKey, "");
        string cachedVersion = PlayerPrefs.GetString(versionKey, "0");
        bool hasCachedQuestions = false;

        if (!string.IsNullOrEmpty(cachedJson))
        {
            try
            {
                questions = new List<Question>(JsonHelper.FromJson<Question>(cachedJson));
                if (questions.Count > 0)
                {
                    hasCachedQuestions = true;
                    Debug.Log($"[boss4] Loaded {questions.Count} questions from cache");
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[boss4] Cache parse failed: {e.Message}");
            }
        }

#if FIREBASE_INSTALLED
        if (firebaseManager != null && firebaseManager.IsInitialized)
        {
            firebaseManager.ReadData("stage4/lvl20_version", (versionSnapshot) =>
            {
                string serverVersion = versionSnapshot != null && versionSnapshot.Exists ? versionSnapshot.Value.ToString() : "0";

                if (serverVersion == cachedVersion && hasCachedQuestions)
                {
                    Debug.Log($"[boss4] Questions up to date (version {serverVersion})");
                    onComplete?.Invoke();
                    return;
                }

                firebaseManager.ReadData("stage4/lvl20", (snapshot) =>
                {
                    if (snapshot != null && snapshot.Exists)
                    {
                        List<Question> newQuestions = new List<Question>();
                        foreach (var child in snapshot.Children)
                        {
                            var data = child.Value as Dictionary<string, object>;
                            if (data == null) continue;

                            List<string> choiceList = new List<string>();
                            if (data.ContainsKey("options") && data["options"] is List<object> optList)
                            {
                                foreach (var o in optList) choiceList.Add(o.ToString());
                            }
                            else if (data.ContainsKey("choices") && data["choices"] is List<object> chList)
                            {
                                foreach (var o in chList) choiceList.Add(o.ToString());
                            }

                            string qText = data.ContainsKey("questionText") ? data["questionText"].ToString() : (data.ContainsKey("question") ? data["question"].ToString() : "");

                            string correctStr = "";
                            if (data.ContainsKey("answerIndex"))
                            {
                                if (int.TryParse(data["answerIndex"].ToString(), out int idx) && idx >= 0 && idx < choiceList.Count)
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

                            newQuestions.Add(q);
                        }

                        if (newQuestions.Count > 0)
                        {
                            questions = newQuestions;
                            string json = JsonHelper.ToJson(questions.ToArray());
                            PlayerPrefs.SetString(cacheKey, json);
                            PlayerPrefs.SetString(versionKey, serverVersion);
                            PlayerPrefs.Save();
                            Debug.Log($"[boss4] Updated to {questions.Count} questions (version {serverVersion})");
                            onComplete?.Invoke();
                            return;
                        }
                    }

                    if (hasCachedQuestions)
                    {
                        Debug.LogWarning("[boss4] Firebase fetch failed, using cached questions");
                        onComplete?.Invoke();
                        return;
                    }

                    Debug.LogWarning("[boss4] No cache and Firebase failed, using fallback");
                    GenerateBoss4QuestionsFallback();
                    onComplete?.Invoke();
                });
            });

            if (hasCachedQuestions)
            {
                onComplete?.Invoke();
                return;
            }

            return;
        }
#endif

        if (hasCachedQuestions)
        {
            Debug.Log("[boss4] Offline mode - using cached questions");
            onComplete?.Invoke();
        }
        else
        {
            Debug.Log("[boss4] Offline mode - using fallback questions");
            GenerateBoss4QuestionsFallback();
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
            Debug.Log($"[boss4] ⏭️ Skipping disabled question #{currentQuestionIndex}");
            currentQuestionIndex++;
        }

        if (currentQuestionIndex >= questions.Count)
        {
            Debug.LogWarning("[boss4] All questions exhausted!");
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
        Debug.Log($"[boss4] EndLevelSequence started: playerWon={playerWon}");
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
            Debug.Log("[boss4] Player won! Preparing leaderboard update...");
            // Get full name from Firebase for leaderboard, with fallbacks
            string playerName = "N/A";
            string username = "N/A";
            float finalGameTime = Mathf.Ceil(totalGameTimer);
            
            // Try CurrentUsername first (from login session)
            if (PlayerPrefs.HasKey("CurrentUsername"))
            {
                username = PlayerPrefs.GetString("CurrentUsername").Trim();
                Debug.Log($"[boss4] ✓ Got username from CurrentUsername: '{username}'");
            }
            // Fallback to legacy PlayerName
            else if (PlayerPrefs.HasKey("PlayerName"))
            {
                username = PlayerPrefs.GetString("PlayerName").Trim();
                Debug.Log($"[boss4] Got PlayerName from legacy key: '{username}'");
            }
            
            // If still empty, use fallback
            if (string.IsNullOrWhiteSpace(username))
            {
                username = "Player_" + System.DateTime.Now.Ticks;
                Debug.LogWarning($"[boss4] No username found, using fallback: {username}");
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
                                Debug.Log($"[boss4] ✓ Got full name from Firebase: '{playerName}'");
                            }
                            else
                            {
                                playerName = username;
                                Debug.Log($"[boss4] Using username as fallback: '{playerName}'");
                            }
                            
                            Debug.Log($"[boss4] ✓ Final playerName='{playerName}', time={finalGameTime}s");
                            
                            // Now do the star system and leaderboard update
                            int starsEarned = 3 - playerHealthIndex; // 3 hearts - hits taken
                            if (starsEarned < 1) starsEarned = 1;
                            if (starsEarned > 3) starsEarned = 3;
                            PlayerPrefs.SetInt("Stage4_Boss_Stars", starsEarned);
                            PlayerPrefs.Save();
                            if (B20Stars != null && B20Stars.Length == 3)
                            {
                                for (int i = 0; i < B20Stars.Length; i++)
                                    B20Stars[i].SetActive(i < starsEarned);
                            }
                            
                            UpdateLeaderboard(playerName, finalGameTime);
                            CheckAchievements();
                        }
                        catch (System.Exception ex)
                        {
                            Debug.LogError($"[boss4] ❌ Error in GetFullNameByUsername callback: {ex.Message}\n{ex.StackTrace}");
                            playerName = username;
                            Debug.Log($"[boss4] ⚠ Using username fallback: '{playerName}'");
                            
                            int starsEarned = 3 - playerHealthIndex;
                            if (starsEarned < 1) starsEarned = 1;
                            if (starsEarned > 3) starsEarned = 3;
                            PlayerPrefs.SetInt("Stage4_Boss_Stars", starsEarned);
                            PlayerPrefs.Save();
                            if (B20Stars != null && B20Stars.Length == 3)
                            {
                                for (int i = 0; i < B20Stars.Length; i++)
                                    B20Stars[i].SetActive(i < starsEarned);
                            }
                            
                            UpdateLeaderboard(playerName, finalGameTime);
                            CheckAchievements();
                        }
                    });
                }
                else
                {
                    playerName = username;
                    Debug.LogWarning($"[boss4] FirebaseAuthManager not available, using username: '{playerName}'");
                    Debug.Log($"[boss4] ✓ Final playerName='{playerName}', time={finalGameTime}s");
                    
                    int starsEarned = 3 - playerHealthIndex;
                    if (starsEarned < 1) starsEarned = 1;
                    if (starsEarned > 3) starsEarned = 3;
                    PlayerPrefs.SetInt("Stage4_Boss_Stars", starsEarned);
                    PlayerPrefs.Save();
                    if (B20Stars != null && B20Stars.Length == 3)
                    {
                        for (int i = 0; i < B20Stars.Length; i++)
                            B20Stars[i].SetActive(i < starsEarned);
                    }
                    
                    UpdateLeaderboard(playerName, finalGameTime);
                    CheckAchievements();
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[boss4] ❌ Exception getting full name: {ex.Message}\n{ex.StackTrace}");
                playerName = username;
                
                int starsEarned = 3 - playerHealthIndex;
                if (starsEarned < 1) starsEarned = 1;
                if (starsEarned > 3) starsEarned = 3;
                PlayerPrefs.SetInt("Stage4_Boss_Stars", starsEarned);
                PlayerPrefs.Save();
                if (B20Stars != null && B20Stars.Length == 3)
                {
                    for (int i = 0; i < B20Stars.Length; i++)
                        B20Stars[i].SetActive(i < starsEarned);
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
        Debug.Log("[boss4mech] LoadLeaderboard() called for leaderboards/boss/boss4");
        
        if (leaderboardHelper != null)
        {
            Debug.Log("[boss4mech] Using leaderboardHelper.GetLeaderboard()");
            leaderboardHelper.GetLeaderboard(LevelId, (leaderboardEntries) =>
            {
                if (leaderboardEntries == null)
                {
                    Debug.LogWarning("[boss4mech] leaderboardEntries is null");
                    return;
                }
                
                Debug.Log($"[boss4mech] LoadLeaderboard received {leaderboardEntries.Count} entries");
                DisplayLeaderboard(leaderboardEntries);
            }, Stage);
            return;
        }

        // Fallback to PlayerPrefs
        Debug.Log("[boss4mech] leaderboardHelper is null, using PlayerPrefs fallback");
        for (int i = 0; i < 10; i++)
        {
            if (txtNames[i] != null)
                txtNames[i].text = PlayerPrefs.GetString(LeaderboardNameKey + i, "---");
            if (txtTimes[i] != null)
                txtTimes[i].text = PlayerPrefs.GetFloat(LeaderboardTimeKey + i, 0f) > 0f ? SecondsToHHMMSS(PlayerPrefs.GetFloat(LeaderboardTimeKey + i, 0f)) : "---";
        }
    }

    void UpdateLeaderboard(string playerName, float totalTime)
    {
        Debug.Log($"[boss4] UpdateLeaderboard called: playerName={playerName}, totalTime={totalTime}");
        if (leaderboardHelper == null)
        {
            Debug.LogWarning("[boss4] Leaderboard helper not initialized!");
            return;
        }

        // Calculate stars earned
        int starsEarned = 3 - playerHealthIndex;
        if (starsEarned < 1) starsEarned = 1;
        if (starsEarned > 3) starsEarned = 3;

        Debug.Log($"[boss4] Calling SubmitScoreWithProgress with levelId={LevelId}, name={playerName}, time={totalTime}, stars={starsEarned}, stage={Stage}");
        
        // Submit score AND stars to Firebase
        leaderboardHelper.SubmitScoreWithProgress(LevelId, playerName, totalTime, starsEarned, (success, rank) =>
        {
            Debug.Log($"[boss4] SubmitScoreWithProgress callback: success={success}, rank={rank}");
            if (success)
            {
                Debug.Log($"[boss4] ✓ Score and stars saved! {playerName} ranked #{rank} with {starsEarned} stars");
                
                // Save level completion data
                leaderboardHelper.SaveLevelCompletion(playerName, LevelId, starsEarned, Stage);
                
                // ✅ IMPORTANT: Also save stars to PlayerPrefs for unlocking system
                string stageStarsKey = $"Stage{Stage}_Stars";
                int existingStars = PlayerPrefs.GetInt(stageStarsKey, 0);
                int bestStars = Mathf.Max(existingStars, starsEarned);
                PlayerPrefs.SetInt(stageStarsKey, bestStars);
                PlayerPrefs.Save();
                Debug.Log($"[boss4] ✅ Saved to PlayerPrefs: {stageStarsKey} = {bestStars}⭐");
                
                // ✅ AUTO-UNLOCK: Unlock next level/stage based on stars earned
                UnlockNextLevelOrStage(bestStars);
                
                // Check if this stage is now complete (all 5 levels in stage have stars)
                CheckAndSaveStageCompletion(playerName, starsEarned);
                
                // If offline, queue it for sync
                if (!firebaseManager.IsOnline)
                {
                    offlineSyncManager.QueueScore(LevelId, playerName, totalTime);
                    Debug.Log($"[boss4] ℹ Offline - score queued for sync");
                }
            }

            // Reload leaderboard display
            LoadLeaderboard();
        }, Stage);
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

            Debug.Log($"[boss4] Stage 4 Check: {totalStars}/15 stars earned");

            if (totalStars >= 15)  // Need 15 stars to complete Stage 4
            {
                Debug.Log($"[boss4] ✓ Stage 4 Complete! {totalStars} stars");
                leaderboardHelper.SaveStageCompletion(playerName, Stage, totalStars);
                PlayerPrefs.SetInt("Stage4_Complete", 1);
                PlayerPrefs.Save();
            }
        }
    }

    private void DisplayLeaderboard(List<FirebaseLeaderboardHelper.LeaderboardEntry> leaderboardEntries)
    {
        if (leaderboardEntries == null)
        {
            Debug.LogWarning("[boss4mech] DisplayLeaderboard: leaderboardEntries is null");
            return;
        }
        
        Debug.Log($"[boss4mech] DisplayLeaderboard: array length = {leaderboardEntries.Count}");
        
        for (int i = 0; i < 10; i++)
        {
            string name = i < leaderboardEntries.Count ? leaderboardEntries[i].playerName : "---";
            string time = i < leaderboardEntries.Count ? SecondsToHHMMSS(leaderboardEntries[i].time) : "---";
            
            Debug.Log($"[boss4mech] Row {i}: {name} - {time}");
            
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
        Debug.Log("[boss4mech] ShowLoadingLeaderboard() - displaying loading state");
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
        Debug.Log("[boss4mech] AutoRefreshLeaderboard() started - will refresh every 10 seconds");
        while (!gameOver)
        {
            yield return new WaitForSeconds(10f);
            if (!gameOver)
            {
                Debug.Log("[boss4mech] AutoRefreshLeaderboard() - refreshing");
                LoadLeaderboard();
            }
        }
        Debug.Log("[boss4mech] AutoRefreshLeaderboard() ended");
    }

    void ResetLeaderboard()
    {
        if (leaderboardHelper != null)
            leaderboardHelper.ClearLeaderboard(LevelId);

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
        Debug.Log("[boss4mech] ✓ Leaderboard reset!");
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
        
        // Map LevelId to next unlock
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
            Debug.Log($"[boss4] ✅ Unlocked next level: {nextLevel}");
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
                Debug.Log($"[boss4] ✅ Stage {Stage} complete! Unlocked Stage {Stage + 1}");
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
                Debug.Log("[boss4] ✓ Achievements refreshed");
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning($"[boss4] Could not refresh achievements: {ex.Message}");
        }
    }
}
