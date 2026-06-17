using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;
using Firebase.Database;

public class TimeTrialMode : MonoBehaviour
{
    [System.Serializable]
    public class Question
    {
        public string questionText;
        public string correctAnswer;
        public string[] options = new string[4];
    }

    [Header("UI Elements")]
    public TMP_Text questionText;
    public Button[] answerButtons;
    public TMP_Text timerText;
    public TMP_Text youWinText;
    public TMP_Text gameOverText;
    public TMP_Text correctAnswersText;
    public Button restartButton;
    public Button exitButton;
    public string exitSceneName = "MainMenu";

    [Header("Countdown")]
    public TMP_Text countdownText;
    public float countdownTime = 5f;

    [Header("Trial Settings")]
    public float trialDuration = 180f; // 3 minutes

    [Header("Cameras")]
    public Camera playerAttackCamera;
    public Camera enemyAttackCamera;
    public Camera mainCamera;

    [Header("Slashes")]
    public GameObject playerAttackSlash;
    public GameObject enemyAttackSlash;
    public float slashMoveSpeed = 5f;

    [Header("Hit Animations")]
    public Animator enemyHitAnimator;
    public Animator playerHitAnimator;
    public string isHitParameter = "isHit";

    [Header("Death Animations")]
    public Animator playerAnimator;
    public string isDeadParameter = "isDead";

    [Header("Health UI (Player Only)")]
    public GameObject[] playerHealthImages;

    [Header("Audio Sources")]
    public AudioSource playerSlashSource;
    public AudioSource enemySlashSource;
    public AudioSource playerDamagedSource;
    public AudioSource enemyDamagedSource;
    public AudioSource playerDeathSource;

    [Header("Audio Timing Offsets (seconds)")]
    public float playerSlashOffset = 0f;
    public float enemySlashOffset = 0f;
    public float playerDamagedOffset = 0f;
    public float enemyDamagedOffset = 0f;
    public float playerDeathOffset = 0f;

    [Header("Leaderboard Texts")]
    public TMP_Text[] txtNames = new TMP_Text[10];
    public TMP_Text[] txtScores = new TMP_Text[10];
    public Button resetLeaderboardButton;

    private int playerHealthIndex = 0;
    private int correctAnswersCount = 0;

    private List<Question> questions = new List<Question>();
    private List<Question> firebaseQuestions = new List<Question>();
    private List<Question> backupQuestions = new List<Question>();
    private int currentQuestionIndex = 0;
    private bool usingFirebaseQuestions = false;

    private Vector3 playerSlashOriginalPos;
    private Vector3 enemySlashOriginalPos;

    private float questionTimer = 60f;
    private bool timerPaused = false;
    private bool gameOver = false;

    private float trialTimer = 0f;
    private bool trialRunning = false;
    private bool gameStarted = false;

    private const string LeaderboardNameKey = "LeaderboardName_TimeTrial_";
    private const string LeaderboardScoreKey = "LeaderboardScore_TimeTrial_";
    private const string LevelId = "timetrial";
    private FirebaseManager firebaseManager;
    private FirebaseLeaderboardHelper leaderboardHelper;
    private FirebaseOfflineSyncManager offlineSyncManager;

    // Attempt analytics tracking
    private System.DateTime attemptStartTime;
    private int totalQuestionsAttempted = 0;

    void Start()
    {
        Debug.Log("[timetrial] ===== TIME TRIAL START =====");
        
        // Initialize Firebase / leaderboard managers (optional)
        try
        {
            firebaseManager = FirebaseManager.Instance;
            if (firebaseManager == null)
            {
                Debug.LogWarning("[timetrial] ⚠ FirebaseManager.Instance returned null");
            }
            else
            {
                Debug.Log($"[timetrial] ✓ FirebaseManager found, IsInitialized: {firebaseManager.IsInitialized}");
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[timetrial] ❌ Error getting FirebaseManager: {ex.Message}");
            firebaseManager = null;
        }
        
        try
        {
            offlineSyncManager = FirebaseOfflineSyncManager.Instance;
            Debug.Log("[timetrial] ✓ OfflineSyncManager initialized");
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[timetrial] ❌ Error getting OfflineSyncManager: {ex.Message}");
        }
        
        if (leaderboardHelper == null)
        {
            leaderboardHelper = gameObject.AddComponent<FirebaseLeaderboardHelper>();
            Debug.Log("[timetrial] ✓ Added FirebaseLeaderboardHelper component");
        }

        playerAttackCamera.gameObject.SetActive(false);
        enemyAttackCamera.gameObject.SetActive(false);
        if (mainCamera != null) mainCamera.gameObject.SetActive(true);

        if (playerAttackSlash != null)
        {
            playerSlashOriginalPos = playerAttackSlash.transform.position;
            playerAttackSlash.SetActive(false);
        }
        if (enemyAttackSlash != null)
        {
            enemySlashOriginalPos = enemyAttackSlash.transform.position;
            enemyAttackSlash.SetActive(false);
        }

        questionText.gameObject.SetActive(false);
        timerText.gameObject.SetActive(false);
        foreach (Button btn in answerButtons)
            btn.gameObject.SetActive(false);

        if (youWinText != null) youWinText.gameObject.SetActive(false);
        if (gameOverText != null) gameOverText.gameObject.SetActive(false);
        if (correctAnswersText != null) correctAnswersText.gameObject.SetActive(false);
        if (restartButton != null) restartButton.gameObject.SetActive(false);
        // Exit button stays visible during gameplay
        if (exitButton != null) exitButton.gameObject.SetActive(true);

        // Load questions from Firebase across all stages (fallback to local GenerateQuestions)
        Debug.Log("[timetrial] Starting question load...");
        LoadQuestionsFromFirebase(() =>
        {
            Debug.Log("[timetrial] Questions loaded callback invoked");
            ShuffleQuestions();
            if (countdownText != null) countdownText.gameObject.SetActive(true);
            StartCoroutine(StartCountdown());
        });

        ShowLoadingLeaderboard();
        
        // Load leaderboard if helper is available
        if (leaderboardHelper != null)
        {
            Debug.Log("[timetrial] Loading leaderboard...");
            LoadLeaderboard();
            StartCoroutine(AutoRefreshLeaderboard());
        }
        else
        {
            Debug.LogWarning("[timetrial] ⚠ LeaderboardHelper not available, skipping leaderboard");
        }

        if (resetLeaderboardButton != null)
        {
            resetLeaderboardButton.onClick.RemoveAllListeners();
            resetLeaderboardButton.onClick.AddListener(ResetLeaderboard);
        }

        if (exitButton != null)
        {
            exitButton.onClick.RemoveAllListeners();
            exitButton.onClick.AddListener(() =>
            {
                if (!string.IsNullOrEmpty(exitSceneName))
                    SceneManager.LoadScene(exitSceneName);
            });
        }
    }

    void Update()
    {
        if (!gameStarted || gameOver) return;

        // Count down the 3-minute trial timer
        if (trialRunning)
        {
            trialTimer += Time.deltaTime;
            if (trialTimer >= trialDuration)
            {
                trialTimer = trialDuration;
                EndTrial(false); // Time ran out
                return;
            }
        }

        // Count down the per-question timer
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
        trialRunning = true;
        trialTimer = 0f;
        
        // Record attempt start time
        attemptStartTime = System.DateTime.UtcNow;
        totalQuestionsAttempted = 0;
        
        ShowQuestion();
    }

    void UpdateTimerUI()
    {
        if (timerText != null)
        {
            float timeRemaining = trialDuration - trialTimer;
            int minutes = Mathf.FloorToInt(timeRemaining / 60f);
            int seconds = Mathf.FloorToInt(timeRemaining % 60f);
            timerText.text = $"Time: {minutes:00}:{seconds:00} | Q: {Mathf.Ceil(questionTimer)}s";
        }
    }

    void GenerateQuestions()
    {
        questions.Clear();

        // Stage 1 - Level 1: Time Conversion (8 questions)
        questions.Add(new Question { questionText = "The Morning Alarm: Your class starts at 7:30 AM. How do you write this time using the 24-hour clock?", correctAnswer = "A", options = new string[] { "A. 07:30", "B. 19:30", "C. 7300", "D. 17:30" } });
        questions.Add(new Question { questionText = "Movie Night: The movie starts at 20:15 on the 24-hour clock. What time is this using AM/PM?", correctAnswer = "C", options = new string[] { "A. 8:15 AM", "B. 10:15 PM", "C. 8:15 PM", "D. 7:15 PM" } });
        questions.Add(new Question { questionText = "Late Lunch: You finished eating lunch at 1:45 PM. What is this time in 24-hour format?", correctAnswer = "B", options = new string[] { "A. 01:45", "B. 13:45", "C. 11:45", "D. 14:45" } });
        questions.Add(new Question { questionText = "Midnight Call: Your online class starts right at 00:00. What is this time in 12-hour format?", correctAnswer = "B", options = new string[] { "A. 12:00 PM", "B. 12:00 AM", "C. 11:59 PM", "D. 1:00 AM" } });
        questions.Add(new Question { questionText = "Time Jump: If the time is 11:59 PM, what will the time be in two minutes?", correctAnswer = "B", options = new string[] { "A. 12:01 PM", "B. 12:01 AM", "C. 00:01", "D. 1:01 AM" } });
        questions.Add(new Question { questionText = "The train leaves at 14:20. What is this in 12-hour format?", correctAnswer = "A", options = new string[] { "A. 2:20 PM", "B. 4:20 AM", "C. 12:20 PM", "D. 12:20 AM" } });
        questions.Add(new Question { questionText = "It is 9:50 PM right now. What will the time be after 30 minutes?", correctAnswer = "B", options = new string[] { "A. 10:10 PM", "B. 10:20 PM", "C. 9:20 PM", "D. 9:10 PM" } });
        questions.Add(new Question { questionText = "What is 6:45 PM in 24-hour format?", correctAnswer = "C", options = new string[] { "A. 06:45", "B. 16:45", "C. 18:45", "D. 19:45" } });

        // Stage 1 - Level 2: GMDAS (8 questions)
        questions.Add(new Question { questionText = "GMDAS Code 1: Solve: 10 - 2 x 3.", correctAnswer = "B", options = new string[] { "A. 24", "B. 4", "C. 8", "D. 1" } });
        questions.Add(new Question { questionText = "GMDAS Code 2: Solve: 15 / (3 + 2).", correctAnswer = "A", options = new string[] { "A. 3", "B. 5", "C. 8", "D. 25" } });
        questions.Add(new Question { questionText = "GMDAS Code 3: Solve: 4 x 5 - 20 / 4.", correctAnswer = "C", options = new string[] { "A. 0", "B. 1", "C. 15", "D. 16" } });
        questions.Add(new Question { questionText = "GMDAS Code 4: Solve: 7 + (10 - 5) x 2.", correctAnswer = "A", options = new string[] { "A. 17", "B. 24", "C. 10", "D. 12" } });
        questions.Add(new Question { questionText = "GMDAS Code 5: Solve: 20 / 5 x 2 + 1.", correctAnswer = "B", options = new string[] { "A. 1", "B. 9", "C. 10", "D. 12" } });
        questions.Add(new Question { questionText = "GMDAS Code 6: Solve: 18 ÷ 3 + 4 × 2", correctAnswer = "C", options = new string[] { "A. 10", "B. 14", "C. 14", "D. 12" } });
        questions.Add(new Question { questionText = "GMDAS Code 7: Solve: (25 − 5) ÷ 5", correctAnswer = "B", options = new string[] { "A. 1", "B. 4", "C. 5", "D. 2" } });
        questions.Add(new Question { questionText = "GMDAS Code 8: Solve: 30 ÷ (2 × 3)", correctAnswer = "A", options = new string[] { "A. 5", "B. 6", "C. 10", "D. 8" } });

        // Stage 1 - Level 3: Fractions (8 questions)
        questions.Add(new Question { questionText = "Pizza Share: You have 2/3 of a pizza. You want to share 1/2 of that with a friend. What fraction of the whole pizza does your friend get?", correctAnswer = "A", options = new string[] { "A. 1/3", "B. 3/5", "C. 2/6", "D. 1/6" } });
        questions.Add(new Question { questionText = "Juice Recipe: A recipe needs 3/4 cup of orange juice. You want to triple (multiply by 3) the recipe. How much juice do you need?", correctAnswer = "A", options = new string[] { "A. 2 1/4 cups", "B. 3 3/4 cups", "C. 9/12 cups", "D. 1 1/2 cups" } });
        questions.Add(new Question { questionText = "The Block: A wooden block is 5/6 meter long. If you cut off 1/5 of its length, how long is the piece you cut off?", correctAnswer = "A", options = new string[] { "A. 1/6 meter", "B. 6/30 meter", "C. 4/30 meter", "D. 1/30 meter" } });
        questions.Add(new Question { questionText = "Area of a Card: A rectangular card has a width of 3/5 cm and a length of 5 cm. What is its area?", correctAnswer = "A", options = new string[] { "A. 3 sq cm", "B. 25 sq cm", "C. 15/25 sq cm", "D. 4 sq cm" } });
        questions.Add(new Question { questionText = "Simplify: What is 2/5 x 5/8 in simplest form?", correctAnswer = "B", options = new string[] { "A. 10/40", "B. 1/4", "C. 2/8", "D. 7/13" } });
        questions.Add(new Question { questionText = "2/3×3/4=?", correctAnswer = "A", options = new string[] { "A. 1/2", "B. 2/4", "C. 3/8", "D. 6/12" } });
        questions.Add(new Question { questionText = "You drink 2/5L per day for 3 days. How much total?", correctAnswer = "A", options = new string[] { "A. 6/5L", "B. 3/5L", "C. 2/15L", "D. 1/3L" } });
        questions.Add(new Question { questionText = "What is 4/5×1/2?", correctAnswer = "A", options = new string[] { "A. 2/5", "B. 4/10", "C. 1/5", "D. 3/5" } });

        // Stage 1 - Level 4: Area (6 questions)
        questions.Add(new Question { questionText = "Parallelogram Flag: A flag is shaped like a parallelogram. Its base is 15 cm and its height is 10 cm. What is the area?", correctAnswer = "C", options = new string[] { "A. 25 sq cm", "B. 50 sq cm", "C. 150 sq cm", "D. 1500 sq cm" } });
        questions.Add(new Question { questionText = "Triangle Banner: A triangular banner has a base of 12 meters and a height of 5 meters. What is the area?", correctAnswer = "C", options = new string[] { "A. 60 sq meters", "B. 17 sq meters", "C. 30 sq meters", "D. 120 sq meters" } });
        questions.Add(new Question { questionText = "Trapezoid Field: A small field is a trapezoid. Its parallel sides are 8 meters and 10 meters, and its height is 4 meters. What is the area?", correctAnswer = "A", options = new string[] { "A. 36 sq meters", "B. 72 sq meters", "C. 22 sq meters", "D. 144 sq meters" } });
        questions.Add(new Question { questionText = "Missing Base: A parallelogram has an area of 70 sq cm. If its height is 7 cm, what is the length of its base?", correctAnswer = "A", options = new string[] { "A. 10 cm", "B. 5 cm", "C. 490 cm", "D. 63 cm" } });
        questions.Add(new Question { questionText = "Missing Height: A triangle has an area of 50 sq cm and a base of 20 cm. What is the height of the triangle?", correctAnswer = "A", options = new string[] { "A. 5 cm", "B. 2.5 cm", "C. 10 cm", "D. 50 cm" } });
        questions.Add(new Question { questionText = "A triangle has base 14 cm and height 6 cm. Area?", correctAnswer = "A", options = new string[] { "A. 42 sq cm", "B. 84 sq cm", "C. 28 sq cm", "D. 21 sq cm" } });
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

    void LoadBackupQuestions()
    {
        backupQuestions.Clear();
        backupQuestions.Add(new Question { questionText = "(Decimals) Aling Nena sells one bibingka for ₱25.50 and a bottle of water for ₱12.75. If Jose buys both, how much does he need to pay?", correctAnswer = "₱38.25", options = new string[] { "₱38.25", "₱37.25", "₱38.00", "₱37.50" } });
        backupQuestions.Add(new Question { questionText = "(Divisibility) There are 135 pieces of polvoron to be packed. If they must be put in small bags of 5 pieces each, will there be any leftovers?", correctAnswer = "No, because it ends in 5.", options = new string[] { "Yes, because 135 is odd.", "No, because it ends in 5.", "No, because it ends in 3.", "Yes, there will be 1 left." } });
        backupQuestions.Add(new Question { questionText = "(GMDAS) To compute the profit, the teacher uses this formula: $(10 x ₱20) + (5 x ₱10) - ₱50$. What is the final result?", correctAnswer = "₱200", options = new string[] { "₱250", "₱150", "₱200", "₱100" } });
        backupQuestions.Add(new Question { questionText = "(Solid Figures) Which of these local items is shaped like a cylinder?", correctAnswer = "A tin can of Ligo Sardines", options = new string[] { "A tin can of Ligo Sardines", "A balikbayan box", "A piece of Barquillos", "A party hat" } });
        backupQuestions.Add(new Question { questionText = "(Decimals) A sack of rice at the stall weighs 25.642 kg. What digit is in the hundredths place?", correctAnswer = "4", options = new string[] { "6", "2", "5", "4" } });
        Debug.Log($"[timetrial] ✅ Loaded {backupQuestions.Count} BACKUP questions");
    }

    Question GetNextQuestion()
    {
        // Try Firebase questions first
        if (usingFirebaseQuestions && currentQuestionIndex < firebaseQuestions.Count)
        {
            return firebaseQuestions[currentQuestionIndex];
        }
        
        // Otherwise use backup (cycling if necessary)
        if (!usingFirebaseQuestions && currentQuestionIndex < backupQuestions.Count)
        {
            return backupQuestions[currentQuestionIndex];
        }
        
        // If we've exhausted Firebase, switch to backup
        if (usingFirebaseQuestions && currentQuestionIndex >= firebaseQuestions.Count)
        {
            usingFirebaseQuestions = false;
            int backupIndex = currentQuestionIndex % backupQuestions.Count;
            Debug.Log($"[timetrial] 🔄 Firebase exhausted, switching to BACKUP question #{backupIndex + 1}");
            return backupQuestions[backupIndex];
        }
        
        // Cycle through backup questions
        if (currentQuestionIndex < backupQuestions.Count)
            return backupQuestions[currentQuestionIndex];
        else
        {
            int backupIndex = currentQuestionIndex % backupQuestions.Count;
            return backupQuestions[backupIndex];
        }
    }

    void LoadQuestionsFromFirebase(System.Action onComplete)
    {
        string cacheKey = "CachedQuestions_TimeTrial";
        string versionKey = "CachedQuestionsVersion_TimeTrial";
        LoadBackupQuestions(); // Always load backup as fallback


        string cachedJson = PlayerPrefs.GetString(cacheKey, "");
        bool hasCached = false;

        if (!string.IsNullOrEmpty(cachedJson))
        {
            try
            {
                questions = new List<Question>(JsonHelper.FromJson<Question>(cachedJson));
                if (questions.Count > 0)
                {
                    hasCached = true;
                    Debug.Log($"[timetrial] Loaded {questions.Count} questions from cache");
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[timetrial] Cache parse failed: {ex.Message}");
            }
        }

        // PRIORITY: ALWAYS fetch from Firebase first when available
        // (Removed #if FIREBASE_INSTALLED check - always attempt Firebase loading)
        if (firebaseManager != null && firebaseManager.IsInitialized)
        {
            Debug.Log("[timetrial] ⭐⭐⭐ PRIORITY: Fetching FIREBASE questions (ignoring cache)...");
            
            try
            {
                firebaseManager.ReadData("timetrial", (snapshot) =>
                {
                    if (snapshot != null && snapshot.Exists)
                    {
                        try
                        {
                            List<Question> firebaseQuestions = new List<Question>();
                            
                            // Handle both array and object formats
                            if (snapshot.Value is List<object> arrayData)
                            {
                                // Array format: [{question1}, {question2}, ...]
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
                            else if (snapshot.Value is Dictionary<string, object> dictData)
                            {
                                // Object format: {0: {question}, 1: {question}, ...}
                                foreach (var kvp in dictData)
                                {
                                    var data = kvp.Value as Dictionary<string, object>;
                                    if (data != null)
                                    {
                                        Question q = ParseQuestionFromData(data);
                                        firebaseQuestions.Add(q);
                                    }
                                }
                            }

                            if (firebaseQuestions.Count > 0)
                            {
                                this.firebaseQuestions = firebaseQuestions;
                                questions = firebaseQuestions;
                                usingFirebaseQuestions = true;
                                
                                // Update cache with Firebase data for offline use
                                string json = JsonHelper.ToJson(questions.ToArray());
                                PlayerPrefs.SetString(cacheKey, json);
                                PlayerPrefs.SetString(versionKey, System.DateTime.Now.Ticks.ToString());
                                PlayerPrefs.Save();
                                
                                Debug.Log($"[timetrial] ✅ SUCCESS: Loaded {questions.Count} Firebase questions - USING FIREBASE!");
                                onComplete?.Invoke();
                                return;
                            }
                            else
                            {
                                Debug.LogWarning("[timetrial] Firebase snapshot exists but no questions found");
                            }
                        }
                        catch (System.Exception ex)
                        {
                            Debug.LogError($"[timetrial] ❌ ERROR parsing Firebase questions: {ex.Message}\n{ex.StackTrace}");
                        }
                    }
                    else
                    {
                        Debug.LogWarning("[timetrial] Firebase snapshot is null or doesn't exist");
                    }

                    // Firebase fetch failed or returned no data - fall back to cache or GenerateQuestions
                    if (hasCached)
                    {
                        Debug.LogWarning($"[timetrial] ⚠️  Firebase unavailable, falling back to cached questions");
                        onComplete?.Invoke();
                    }
                    else
                    {
                        Debug.LogWarning("[timetrial] ❌ No Firebase data and no cache, using GenerateQuestions fallback");
                        GenerateQuestions();
                        onComplete?.Invoke();
                    }
                });
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[timetrial] ❌ Exception in ReadData call: {ex.Message}\n{ex.StackTrace}");
                
                // Fall back to cache
                if (hasCached)
                {
                    Debug.LogWarning($"[timetrial] Using cached questions");
                    onComplete?.Invoke();
                }
                else
                {
                    Debug.LogWarning("[timetrial] No cache available, using GenerateQuestions fallback");
                    GenerateQuestions();
                    onComplete?.Invoke();
                }
            }

            return;
        }

        // Firebase not available - use cache or fallback
        if (hasCached)
        {
            Debug.Log("[timetrial] Firebase not available, using cached questions");
            onComplete?.Invoke();
        }
        else
        {
            Debug.Log("[timetrial] No Firebase and no cache, using GenerateQuestions fallback");
            GenerateQuestions();
            onComplete?.Invoke();
        }
    }

    private Question ParseQuestionFromData(Dictionary<string, object> data)
    {
        // Get answer index and convert to letter (0→A, 1→B, 2→C, 3→D)
        string answerLetter = "A";
        if (data.ContainsKey("answerIndex"))
        {
            try
            {
                int answerIndex = 0;
                // Handle both int and string formats
                if (data["answerIndex"] is int idx)
                    answerIndex = idx;
                else if (int.TryParse(data["answerIndex"].ToString(), out int parsed))
                    answerIndex = parsed;
                
                // Convert index to letter: 0=A, 1=B, 2=C, 3=D
                answerLetter = ((char)('A' + answerIndex)).ToString();
            }
            catch { }
        }
        else if (data.ContainsKey("correctAnswer"))
        {
            answerLetter = data["correctAnswer"].ToString();
        }
        
        Question q = new Question
        {
            questionText = data.ContainsKey("questionText") ? data["questionText"].ToString() : "",
            correctAnswer = answerLetter,
            options = new string[4]
        };

        if (data.ContainsKey("options") && data["options"] is List<object> optList)
        {
            for (int i = 0; i < Mathf.Min(optList.Count, 4); i++)
            {
                if (optList[i] != null)
                    q.options[i] = optList[i].ToString();
                else
                    q.options[i] = "";
            }
        }

        // Ensure all options are set
        for (int i = 0; i < 4; i++)
        {
            if (string.IsNullOrEmpty(q.options[i]))
                q.options[i] = "";
        }

        return q;
    }

    void ShowQuestion()
    {
        if (gameOver) return;

        questionTimer = 60f;
        timerPaused = false;
        UpdateTimerUI();

        // Get the next question using the combined system
        Question q = GetNextQuestion();
        
        if (q == null)
        {
            Debug.LogError("[timetrial] Failed to get next question!");
            return;
        }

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
            btnText.text = optionText;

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
            // Correct answer - increment score
            correctAnswersCount++;

            PlaySFX(playerSlashSource, playerSlashOffset);
            PlaySFX(enemyDamagedSource, enemyDamagedOffset);

            playerAttackCamera.gameObject.SetActive(true);
            enemyAttackCamera.gameObject.SetActive(false);
            // Enemy is invincible - just show hit animation without reducing health
            StartCoroutine(MoveSlashWithHit(playerAttackSlash, -1.1f, enemyHitAnimator, true, playerSlashOriginalPos));
        }
        else
        {
            // Wrong answer - player takes damage
            PlaySFX(enemySlashSource, enemySlashOffset);
            PlaySFX(playerDamagedSource, playerDamagedOffset);

            playerAttackCamera.gameObject.SetActive(false);
            enemyAttackCamera.gameObject.SetActive(true);
            StartCoroutine(MoveSlashWithHit(enemyAttackSlash, -2.1f, playerHitAnimator, false, enemySlashOriginalPos));
        }
    }

    IEnumerator MoveSlashWithHit(GameObject slash, float targetX, Animator targetAnimator, bool isPlayerHit, Vector3 originalPos)
    {
        slash.SetActive(true);
        if (targetAnimator != null)
            targetAnimator.SetBool(isHitParameter, true);

        if (!isPlayerHit)
        {
            // Player was hit - reduce health
            playerHealthImages[playerHealthIndex].SetActive(false);
            playerHealthIndex++;
            if (playerHealthIndex >= playerHealthImages.Length)
            {
                PlaySFX(playerDeathSource, playerDeathOffset);
                EndTrial(true); // Player died - pass true
            }
        }
        // Enemy takes no damage (invincible)

        Vector3 startPos = slash.transform.position;
        Vector3 targetPos = new Vector3(targetX, startPos.y, startPos.z);

        while (Vector3.Distance(slash.transform.position, targetPos) > 0.01f)
        {
            slash.transform.position = Vector3.MoveTowards(slash.transform.position, targetPos, slashMoveSpeed * Time.deltaTime);
            yield return null;
        }

        if (targetAnimator != null)
            targetAnimator.SetBool(isHitParameter, false);

        yield return new WaitForSeconds(0.5f);

        slash.transform.position = originalPos;
        slash.SetActive(false);

        if (!gameOver)
            NextQuestion();
    }

    void EndTrial(bool playerDied)
    {
        gameOver = true;
        timerPaused = true;
        trialRunning = false;

        if (playerDied && playerAnimator != null)
            playerAnimator.SetBool(isDeadParameter, true);

        StartCoroutine(EndTrialSequence(playerDied));
    }

    IEnumerator EndTrialSequence(bool playerDied)
    {
        yield return new WaitForSeconds(2f);

        mainCamera.gameObject.SetActive(true);
        playerAttackCamera.gameObject.SetActive(false);
        enemyAttackCamera.gameObject.SetActive(false);

        if (playerDied)
            gameOverText.gameObject.SetActive(true);
        else
            youWinText.gameObject.SetActive(true);

        correctAnswersText.gameObject.SetActive(true);
        correctAnswersText.text = $"Correct Answers: {correctAnswersCount}";

        // Get full name from Firebase for leaderboard, with fallbacks (same pattern as lvl2)
        string playerName = "N/A";
        string username = "N/A";
        
        // Try CurrentUsername first (from login session)
        if (PlayerPrefs.HasKey("CurrentUsername"))
        {
            username = PlayerPrefs.GetString("CurrentUsername").Trim();
            Debug.Log($"[timetrial] ✓ Got username from CurrentUsername: '{username}'");
        }
        // Fallback to legacy PlayerName
        else if (PlayerPrefs.HasKey("PlayerName"))
        {
            username = PlayerPrefs.GetString("PlayerName").Trim();
            Debug.Log($"[timetrial] Got PlayerName from legacy key: '{username}'");
        }
        
        // If still empty, use fallback
        if (string.IsNullOrWhiteSpace(username))
        {
            username = "Player_" + System.DateTime.Now.Ticks;
            Debug.LogWarning($"[timetrial] No username found, using fallback: {username}");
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
                            Debug.Log($"[timetrial] ✓ Got full name from Firebase: '{playerName}'");
                        }
                        else
                        {
                            playerName = username;
                            Debug.Log($"[timetrial] Using username as fallback: '{playerName}'");
                        }
                        
                        Debug.Log($"[timetrial] ✓ Final playerName='{playerName}', score={correctAnswersCount}");
                        UpdateLeaderboard(playerName, correctAnswersCount);
                        SaveAttemptData(playerName, correctAnswersCount);
                    }
                    catch (System.Exception ex)
                    {
                        Debug.LogError($"[timetrial] ❌ Error in GetFullNameByUsername callback: {ex.Message}\n{ex.StackTrace}");
                        // Fallback: use username
                        playerName = username;
                        Debug.Log($"[timetrial] ⚠ Using username fallback: '{playerName}'");
                        UpdateLeaderboard(playerName, correctAnswersCount);
                        SaveAttemptData(playerName, correctAnswersCount);
                    }
                });
            }
            else
            {
                playerName = username;
                Debug.LogWarning($"[timetrial] FirebaseAuthManager not available, using username: '{playerName}'");
                Debug.Log($"[timetrial] ✓ Final playerName='{playerName}', score={correctAnswersCount}");
                UpdateLeaderboard(playerName, correctAnswersCount);
                SaveAttemptData(playerName, correctAnswersCount);
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[timetrial] ❌ Exception getting full name: {ex.Message}\n{ex.StackTrace}");
            playerName = username;
            UpdateLeaderboard(playerName, correctAnswersCount);
            SaveAttemptData(playerName, correctAnswersCount);
        }

        if (restartButton != null)
        {
            restartButton.gameObject.SetActive(true);
            restartButton.onClick.RemoveAllListeners();
            restartButton.onClick.AddListener(() =>
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            });
        }

        if (exitButton != null)
            exitButton.gameObject.SetActive(true);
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
        totalQuestionsAttempted++;
        ShowQuestion();
    }

    void LoadLeaderboard()
    {
        Debug.Log("[timetrial] 📥 Loading leaderboard from Firebase path: leaderboards/timetrial/scores");
        
        if (firebaseManager == null || !firebaseManager.IsInitialized)
        {
            Debug.LogError("[timetrial] ❌ Firebase manager not available!");
            return;
        }

        // Read from actual Firebase path where time trial data is stored
        firebaseManager.ReadData("leaderboards/timetrial/scores", (snapshot) =>
        {
            try
            {
                List<FirebaseLeaderboardHelper.LeaderboardEntry> entries = new List<FirebaseLeaderboardHelper.LeaderboardEntry>();

                if (snapshot != null && snapshot.Exists && snapshot.Value is Dictionary<string, object> data)
                {
                    Debug.Log($"[timetrial] ✓ Received {data.Count} entries from Firebase");
                    
                    // Parse entries - expecting rank_1, rank_2, rank_3... keys
                    foreach (var kvp in data.OrderBy(x => x.Key))
                    {
                        var entryData = kvp.Value as Dictionary<string, object>;
                        if (entryData != null && entryData.ContainsKey("playerName"))
                        {
                            // Support both correctAnswers and stars fields
                            int correctAnswers = 0;
                            if (entryData.ContainsKey("correctAnswers"))
                            {
                                correctAnswers = int.TryParse(entryData["correctAnswers"].ToString(), out int ca) ? ca : 0;
                            }
                            else if (entryData.ContainsKey("stars"))
                            {
                                correctAnswers = int.TryParse(entryData["stars"].ToString(), out int s) ? s : 0;
                            }

                            var entry = new FirebaseLeaderboardHelper.LeaderboardEntry
                            {
                                playerName = entryData["playerName"].ToString(),
                                stars = correctAnswers,  // Correct answers stored as stars
                                time = 0f,
                                date = entryData.ContainsKey("timestamp") ? entryData["timestamp"].ToString() : System.DateTime.Now.ToString("O")
                            };

                            entries.Add(entry);
                            Debug.Log($"[timetrial] Entry: {entry.playerName} - {correctAnswers} questions");
                        }
                    }
                }

                DisplayLeaderboard(entries);
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[timetrial] Error loading leaderboard: {ex.Message}\n{ex.StackTrace}");
            }
        });
    }

    private void DisplayLeaderboard(List<FirebaseLeaderboardHelper.LeaderboardEntry> entries)
    {
        try
        {
            Debug.Log($"[timetrial] Displaying leaderboard with {entries?.Count ?? 0} entries");
            
            if (txtNames == null || txtNames.Length == 0)
            {
                Debug.LogWarning("[timetrial] ⚠ txtNames not assigned");
                return;
            }
            if (txtScores == null || txtScores.Length == 0)
            {
                Debug.LogWarning("[timetrial] ⚠ txtScores not assigned");
                return;
            }

            Debug.Log($"[timetrial] Array lengths: names={txtNames.Length}, scores={txtScores.Length}");

            for (int i = 0; i < Mathf.Min(10, Mathf.Max(txtNames.Length, txtScores.Length)); i++)
            {
                try
                {
                    if (i >= txtNames.Length || i >= txtScores.Length)
                        continue;
                    
                    if (txtNames[i] == null || txtScores[i] == null)
                        continue;

                    if (entries != null && i < entries.Count)
                    {
                        int displayScore = entries[i].time < 0f ? Mathf.RoundToInt(-entries[i].time) : Mathf.RoundToInt(entries[i].time);
                        txtNames[i].text = entries[i].playerName;
                        txtScores[i].text = displayScore.ToString();
                        Debug.Log($"[timetrial] Row {i}: {entries[i].playerName} - {displayScore}");
                    }
                    else
                    {
                        txtNames[i].text = "---";
                        txtScores[i].text = "---";
                    }
                }
                catch (System.Exception rowEx)
                {
                    Debug.LogError($"[timetrial] Error at row {i}: {rowEx.Message}");
                }
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[timetrial] Error in DisplayLeaderboard: {ex.Message}\n{ex.StackTrace}");
        }
    }

    void UpdateLeaderboard(string playerName, int score)
    {
        Debug.Log($"[timetrial] 💾 UpdateLeaderboard called: {playerName} scored {score} questions");
        
        if (firebaseManager == null || !firebaseManager.IsInitialized)
        {
            Debug.LogError("[timetrial] ❌ Firebase manager not available!");
            return;
        }

        // Read current leaderboard from Firebase
        firebaseManager.ReadData("leaderboards/timetrial/scores", (snapshot) =>
        {
            try
            {
                List<(string name, int score)> leaderboard = new List<(string, int)>();

                // Parse existing entries
                if (snapshot != null && snapshot.Exists && snapshot.Value is Dictionary<string, object> data)
                {
                    foreach (var kvp in data)
                    {
                        var entry = kvp.Value as Dictionary<string, object>;
                        if (entry != null && entry.ContainsKey("playerName"))
                        {
                            string entryName = entry["playerName"].ToString();
                            int entryScore = 0;
                            
                            // Support both correctAnswers and stars fields
                            if (entry.ContainsKey("correctAnswers"))
                            {
                                entryScore = int.TryParse(entry["correctAnswers"].ToString(), out int ca) ? ca : 0;
                            }
                            else if (entry.ContainsKey("stars"))
                            {
                                entryScore = int.TryParse(entry["stars"].ToString(), out int s) ? s : 0;
                            }

                            if (entryScore > 0)
                                leaderboard.Add((entryName, entryScore));
                        }
                    }
                }

                // Update or add current player's score (keep best score per player)
                bool playerExists = false;
                for (int i = 0; i < leaderboard.Count; i++)
                {
                    if (leaderboard[i].name == playerName)
                    {
                        if (score > leaderboard[i].score)
                        {
                            leaderboard[i] = (playerName, score);
                        }
                        playerExists = true;
                        break;
                    }
                }
                if (!playerExists)
                {
                    leaderboard.Add((playerName, score));
                }

                // Sort by correct answers DESC (higher = better rank)
                leaderboard.Sort((a, b) => b.score.CompareTo(a.score));

                // Keep only top 10
                if (leaderboard.Count > 10)
                    leaderboard.RemoveRange(10, leaderboard.Count - 10);

                // Find player's new rank
                int playerRank = -1;
                for (int i = 0; i < leaderboard.Count; i++)
                {
                    if (leaderboard[i].name == playerName)
                    {
                        playerRank = i + 1;
                        break;
                    }
                }

                Debug.Log($"[timetrial] ✓ Score saved! {playerName} scored {score} questions, ranked #{playerRank}");

                // Write back to Firebase with proper format
                Dictionary<string, object> leaderboardData = new Dictionary<string, object>();
                for (int i = 0; i < leaderboard.Count; i++)
                {
                    string rankKey = $"rank_{i + 1}";
                    leaderboardData[rankKey] = new Dictionary<string, object>
                    {
                        { "playerName", leaderboard[i].name },
                        { "correctAnswers", leaderboard[i].score },
                        { "timestamp", System.DateTime.UtcNow.ToString("O") }
                    };
                }

                firebaseManager.WriteData("leaderboards/timetrial/scores", leaderboardData);
                Debug.Log($"[timetrial] ✓ Leaderboard updated with {leaderboard.Count} entries");

                // Reload leaderboard display
                LoadLeaderboard();
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[timetrial] Error updating leaderboard: {ex.Message}\n{ex.StackTrace}");
                LoadLeaderboard();
            }
        });
    }

    void SaveAttemptData(string playerName, int correctAnswers)
    {
        Debug.Log($"[timetrial] 📊 Saving attempt data: {playerName} - {correctAnswers} correct answers");

        // Calculate elapsed time
        System.TimeSpan elapsedTime = System.DateTime.UtcNow - attemptStartTime;
        float totalTimeSeconds = (float)elapsedTime.TotalSeconds;

        // Call TimeTrialAnalyticsManager to record the attempt
        try
        {
            TimeTrialAnalyticsManager analyticsManager = TimeTrialAnalyticsManager.Instance;
            if (analyticsManager != null)
            {
                analyticsManager.RecordAttempt(
                    playerId: playerName,
                    playerName: playerName,
                    questionsAnswered: totalQuestionsAttempted,
                    correctAnswers: correctAnswers,
                    duration: totalTimeSeconds,
                    lives: playerHealthIndex,
                    score: correctAnswers
                );
                Debug.Log($"[timetrial] ✅ Attempt recorded via TimeTrialAnalyticsManager for {playerName}");
            }
            else
            {
                Debug.LogError("[timetrial] ❌ TimeTrialAnalyticsManager.Instance is null!");
                SaveAttemptToPlayerPrefs(playerName, correctAnswers, totalTimeSeconds);
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[timetrial] ❌ Error recording attempt: {ex.Message}\n{ex.StackTrace}");
            SaveAttemptToPlayerPrefs(playerName, correctAnswers, totalTimeSeconds);
        }
    }

    private void SaveAttemptToPlayerPrefs(string playerName, int correctAnswers, float totalTime)
    {
        // Local fallback - store recent attempts in PlayerPrefs
        string attemptKey = $"TimeTrial_Attempt_{System.DateTime.UtcNow.Ticks}";
        string attemptJson = $"{{\"playerName\":\"{playerName}\",\"correctAnswers\":{correctAnswers},\"totalTime\":{totalTime},\"timestamp\":\"{System.DateTime.UtcNow:O}\"}}";
        
        PlayerPrefs.SetString(attemptKey, attemptJson);
        PlayerPrefs.Save();
        
        Debug.Log($"[timetrial] ℹ Attempt saved locally to PlayerPrefs: {attemptKey}");
    }

    private void ShowLoadingLeaderboard()
    {
        try
        {
            if (txtNames == null || txtNames.Length == 0)
            {
                Debug.LogWarning("[timetrial] ⚠ txtNames array is null or empty");
                return;
            }
            if (txtScores == null || txtScores.Length == 0)
            {
                Debug.LogWarning("[timetrial] ⚠ txtScores array is null or empty");
                return;
            }

            if (txtNames.Length > 0 && txtNames[0] != null)
                txtNames[0].text = "Loading leaderboard...";
            
            for (int i = 1; i < Mathf.Min(10, txtNames.Length); i++)
            {
                if (txtNames[i] != null)
                    txtNames[i].text = "---";
            }
            
            for (int i = 0; i < Mathf.Min(10, txtScores.Length); i++)
            {
                if (txtScores[i] != null)
                    txtScores[i].text = "---";
            }
            
            Debug.Log("[timetrial] ✓ Loading display ready");
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[timetrial] Error in ShowLoadingLeaderboard: {ex.Message}");
        }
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
                Debug.Log("[timetrial] 🔄 Auto-refreshing leaderboard...");
                LoadLeaderboard();
            }
            else
            {
                Debug.Log("[timetrial] Stopping leaderboard auto-refresh");
                break;
            }
        }
    }

    void ResetLeaderboard()
    {
        try
        {
            if (leaderboardHelper != null)
            {
                leaderboardHelper.ClearLeaderboard(LevelId);
            }

            if (txtNames == null || txtScores == null)
            {
                Debug.LogWarning("[timetrial] ⚠ Cannot reset UI - arrays null");
                return;
            }

            for (int i = 0; i < Mathf.Min(10, Mathf.Max(txtNames.Length, txtScores.Length)); i++)
            {
                PlayerPrefs.DeleteKey(LeaderboardNameKey + i);
                PlayerPrefs.DeleteKey(LeaderboardScoreKey + i);

                if (i < txtNames.Length && txtNames[i] != null)
                    txtNames[i].text = "---";

                if (i < txtScores.Length && txtScores[i] != null)
                    txtScores[i].text = "---";
            }

            PlayerPrefs.Save();
            Debug.Log("[timetrial] ✓ Leaderboard reset");
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[timetrial] Error in ResetLeaderboard: {ex.Message}");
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
}