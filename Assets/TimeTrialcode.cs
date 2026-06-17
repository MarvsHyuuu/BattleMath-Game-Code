using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Firebase.Database;

public class MathBattleTimeTrial : MonoBehaviour
{
    [System.Serializable]
    public class Question
    {
        public string questionText;
        public string[] options;
        public int correctAnswerIndex;
    }

    // Firebase managers
    private FirebaseManager firebaseManager;
    private FirebaseOfflineSyncManager offlineSyncManager;

    // Analytics tracking
    private System.DateTime attemptStartTime;
    private int correctAnswersCount = 0;
    private int totalQuestionsAnswered = 0;

    [Header("UI Elements")]
    public TMP_Text questionText;
    public TMP_Text timerText;
    public TMP_Text scoreText;
    public TMP_Text levelText; // Display LvL10
    public Button[] optionButtons;

    [Header("PLAYER SETTINGS")]
    public Animator playerAnimator;
    public Transform playerTransform;
    public string idleParameter = "isIdle";
    public string hitParameter = "isHit";
    public string moveParameter = "isMove";
    public string attackParameter = "isAtk";
    public string deadParameter = "isDead";

    [Header("PLAYER MOVEMENT SETTINGS")]
    public float playerMoveDistance = 3f;
    public float playerMoveSpeed = 3f;
    public float playerHitDuration = 0.5f;
    public float playerPreAttackIdle = 0.3f;
    public float playerPostAttackIdle = 0.3f;
    public int playerMaxLives = 5;

    [Header("ENEMY SETTINGS")]
    public Animator enemyAnimator;
    public Transform enemyTransform;
    public string enemyIdleParameter = "isIdle";
    public string enemyHitParameter = "isHit";
    public string enemyMoveParameter = "isWalk";
    public string enemyAttackParameter = "isAtk";
    public string enemyDeadParameter = "isDead";

    [Header("ENEMY MOVEMENT SETTINGS")]
    public float enemyMoveDistance = 3f;
    public float enemyMoveSpeed = 3f;
    public float enemyHitDuration = 0.5f;
    public float enemyPreAttackIdle = 0.3f;
    public float enemyPostAttackIdle = 0.3f;
    public int enemyMaxLives = 5;  // Enemy always 5 lives

    [Header("ATTACK DISTANCE SETTINGS")]
    public float playerStopDistance = 1f;
    public float enemyStopDistance = 1f;

    private List<Question> questions = new List<Question>();
    private int playerLives;
    private int enemyLives;
    private float timeLeft = 20f; // Timer per question
    private bool hasAnswered = false;
    private bool isAttackPhase = false;
    private Question currentQuestion;
    private Vector3 playerStartPos;
    private Vector3 enemyStartPos;
    private Vector3 playerOriginalScale;
    private Vector3 enemyOriginalScale;

    private int totalQuestions = 100; // Time trial total questions

    void Start()
    {
        // Initialize Firebase managers
        firebaseManager = FirebaseManager.Instance;
        offlineSyncManager = FirebaseOfflineSyncManager.Instance;
        
        Debug.Log("[timetrial] Starting Time Trial...");
        
        playerStartPos = playerTransform.position;
        enemyStartPos = enemyTransform.position;
        playerOriginalScale = playerTransform.localScale;
        enemyOriginalScale = enemyTransform.localScale;

        playerLives = playerMaxLives;
        enemyLives = enemyMaxLives;

        if (levelText != null)
            levelText.text = "LvL10";

        // Load questions from Firebase or fallback to generated questions
        LoadQuestionsFromFirebase(() =>
        {
            attemptStartTime = System.DateTime.UtcNow;
            correctAnswersCount = 0;
            totalQuestionsAnswered = 0;
            
            NextQuestion();
        });
    }

    void LoadQuestionsFromFirebase(System.Action onComplete)
    {
        string cacheKey = "CachedQuestions_TimeTrial";
        
        // Try Firebase first
        if (firebaseManager != null && firebaseManager.IsInitialized)
        {
            Debug.Log("[timetrial] Loading questions from Firebase...");
            
            firebaseManager.ReadData("timetrial/teacher", (snapshot) =>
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
                        else
                        {
                            // Object format: {0: {question}, 1: {question}, ...}
                            // Use snapshot.Children to iterate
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
                            Debug.Log($"[timetrial] ✅ Loaded {questions.Count} questions from Firebase");
                            
                            // Cache for offline use
                            string json = JsonHelper.ToJson(questions.ToArray());
                            PlayerPrefs.SetString(cacheKey, json);
                            PlayerPrefs.Save();
                            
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
                        Debug.LogError($"[timetrial] Error parsing Firebase questions: {ex.Message}");
                    }
                }
                
                // Firebase failed - try cache
                LoadQuestionsFromCache(cacheKey, onComplete);
            });
        }
        else
        {
            Debug.LogWarning("[timetrial] Firebase not available, checking cache...");
            LoadQuestionsFromCache(cacheKey, onComplete);
        }
    }

    private void LoadQuestionsFromCache(string cacheKey, System.Action onComplete)
    {
        string cachedJson = PlayerPrefs.GetString(cacheKey, "");
        
        if (!string.IsNullOrEmpty(cachedJson))
        {
            try
            {
                questions = new List<Question>(JsonHelper.FromJson<Question>(cachedJson));
                Debug.Log($"[timetrial] Loaded {questions.Count} questions from cache");
                onComplete?.Invoke();
                return;
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[timetrial] Cache load failed: {ex.Message}");
            }
        }
        
        // Fall back to generated questions
        Debug.LogWarning("[timetrial] No cache, generating questions locally");
        GenerateQuestions(totalQuestions);
        onComplete?.Invoke();
    }

    private Question ParseQuestionFromData(Dictionary<string, object> data)
    {
        Question q = new Question
        {
            questionText = data.ContainsKey("questionText") ? data["questionText"].ToString() : "",
            correctAnswerIndex = data.ContainsKey("answerIndex") ? (int)data["answerIndex"] : 
                                 (data.ContainsKey("correctAnswer") ? (int)data["correctAnswer"] : 0),
            options = new string[4]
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

    void Update()
    {
        if (isAttackPhase || hasAnswered) return;

        timeLeft -= Time.deltaTime;
        timerText.text = "Time: " + Mathf.CeilToInt(timeLeft);

        if (timeLeft <= 0f && !hasAnswered)
        {
            hasAnswered = true;
            DisableButtons();
            questionText.text = "Time's Up!";
            StartCoroutine(EnemyAttackRoutine());
        }
    }

    void GenerateQuestions(int count)
    {
        questions.Clear();
        System.Random rng = new System.Random();
        for (int i = 0; i < count; i++)
        {
            int a = rng.Next(1, 11);
            int b = rng.Next(1, 11);
            string qText = a + " + " + b + " = ?";
            string[] opts = new string[4];
            int correct = rng.Next(0, 4);
            for (int j = 0; j < 4; j++)
            {
                if (j == correct)
                    opts[j] = (a + b).ToString();
                else
                {
                    int wrong;
                    do
                    {
                        wrong = (a + b) + rng.Next(-3, 4);
                    } while (wrong == (a + b) || wrong < 0);
                    opts[j] = wrong.ToString();
                }
            }
            questions.Add(new Question { questionText = qText, options = opts, correctAnswerIndex = correct });
        }
    }

    void NextQuestion()
    {
        if (questions.Count == 0 || playerLives <= 0)
        {
            EndBattle();
            return;
        }

        hasAnswered = false;
        isAttackPhase = false;
        timeLeft = 20f;

        currentQuestion = questions[0];
        questions.RemoveAt(0);

        questionText.text = currentQuestion.questionText;
        scoreText.text = $"Player: {playerLives} | Enemy: {enemyLives}";

        for (int i = 0; i < optionButtons.Length; i++)
        {
            if (i < currentQuestion.options.Length)
            {
                optionButtons[i].gameObject.SetActive(true);
                optionButtons[i].GetComponentInChildren<TMP_Text>().text = currentQuestion.options[i];
                int idx = i;
                optionButtons[i].onClick.RemoveAllListeners();
                optionButtons[i].onClick.AddListener(() => OnAnswerSelected(idx));
                optionButtons[i].interactable = true;
            }
            else optionButtons[i].gameObject.SetActive(false);
        }
    }

    void DisableButtons()
    {
        foreach (var btn in optionButtons)
            btn.interactable = false;
    }

    void OnAnswerSelected(int idx)
    {
        if (hasAnswered || isAttackPhase) return;

        hasAnswered = true;
        totalQuestionsAnswered++;
        
        DisableButtons();

        if (idx == currentQuestion.correctAnswerIndex)
        {
            correctAnswersCount++;
            questionText.text = "Correct!";
            StartCoroutine(PlayerAttackRoutine());
        }
        else
        {
            questionText.text = "Wrong!";
            StartCoroutine(EnemyAttackRoutine());
        }
    }

    IEnumerator PlayerAttackRoutine()
    {
        yield return PerformAttack(playerTransform, enemyTransform, playerAnimator, enemyAnimator, true);
    }

    IEnumerator EnemyAttackRoutine()
    {
        yield return PerformAttack(enemyTransform, playerTransform, enemyAnimator, playerAnimator, false);
    }

    IEnumerator PerformAttack(Transform attacker, Transform defender, Animator attackerAnim, Animator defenderAnim, bool isPlayerAttacker)
    {
        isAttackPhase = true;

        float speed = isPlayerAttacker ? playerMoveSpeed : enemyMoveSpeed;
        float hitTime = isPlayerAttacker ? playerHitDuration : enemyHitDuration;
        float preIdle = isPlayerAttacker ? playerPreAttackIdle : enemyPreAttackIdle;
        float postIdle = isPlayerAttacker ? playerPostAttackIdle : enemyPostAttackIdle;
        string moveParam = isPlayerAttacker ? moveParameter : enemyMoveParameter;
        string attackParam = isPlayerAttacker ? attackParameter : enemyAttackParameter;
        string hitParam = isPlayerAttacker ? enemyHitParameter : hitParameter;

        Vector3 startPos = attacker.position;
        Vector3 targetPos = isPlayerAttacker
            ? new Vector3(defender.position.x - playerStopDistance, startPos.y, startPos.z)
            : new Vector3(defender.position.x + enemyStopDistance, startPos.y, startPos.z);

        attacker.localScale = new Vector3(Mathf.Abs(attacker.localScale.x), attacker.localScale.y, attacker.localScale.z);
        attackerAnim.SetBool(moveParam, true);
        while (Vector3.Distance(attacker.position, targetPos) > 0.01f)
        {
            attacker.position = Vector3.MoveTowards(attacker.position, targetPos, speed * Time.deltaTime);
            yield return null;
        }
        attackerAnim.SetBool(moveParam, false);

        attackerAnim.SetBool(idleParameter, true);
        yield return new WaitForSeconds(preIdle);

        attackerAnim.SetBool(attackParam, true);
        if (isPlayerAttacker)
        {
            enemyLives--;
            if (enemyLives <= 0) // Enemy defeated
            {
                playerLives++;       // Player gains 1 life
                enemyLives = enemyMaxLives; // Reset enemy for next round
            }
        }
        else
        {
            playerLives--;
        }
        StartCoroutine(PlayHit(defenderAnim, hitParam, hitTime));
        yield return new WaitForSeconds(hitTime);
        attackerAnim.SetBool(attackParam, false);

        attackerAnim.SetBool(idleParameter, true);
        yield return new WaitForSeconds(postIdle);

        Vector3 returnPos = startPos;
        attacker.localScale = new Vector3(-Mathf.Abs(attacker.localScale.x), attacker.localScale.y, attacker.localScale.z);
        attackerAnim.SetBool(moveParam, true);
        while (Vector3.Distance(attacker.position, returnPos) > 0.01f)
        {
            attacker.position = Vector3.MoveTowards(attacker.position, returnPos, speed * Time.deltaTime);
            yield return null;
        }
        attackerAnim.SetBool(moveParam, false);

        attacker.localScale = isPlayerAttacker ? playerOriginalScale : enemyOriginalScale;
        attackerAnim.SetBool(idleParameter, true);

        if (playerLives <= 0)
        {
            EndBattle();
            yield break;
        }

        isAttackPhase = false;
        NextQuestion();
    }

    IEnumerator PlayHit(Animator anim, string hitParam, float duration)
    {
        anim.SetBool(hitParam, true);
        yield return new WaitForSeconds(duration);
        anim.SetBool(hitParam, false);
    }

    void EndBattle()
    {
        DisableButtons();
        questionText.text = (playerLives > 0) ? "Time Trial Complete!" : "Game Over!";
        scoreText.text = $"Correct Answers: {correctAnswersCount}";
        timerText.text = "";
        playerAnimator.SetBool(deadParameter, playerLives <= 0);
        enemyAnimator.SetBool(enemyDeadParameter, enemyLives <= 0);
        isAttackPhase = true;
        
        // Save attempt data for analytics
        SaveAttemptData();
    }

    private void SaveAttemptData()
    {
        string playerName = PlayerPrefs.HasKey("CurrentUsername") ? PlayerPrefs.GetString("CurrentUsername") : "Unknown";
        
        System.TimeSpan elapsedTime = System.DateTime.UtcNow - attemptStartTime;
        float totalTimeSeconds = (float)elapsedTime.TotalSeconds;
        float accuracy = totalQuestionsAnswered > 0 ? ((float)correctAnswersCount / totalQuestionsAnswered * 100f) : 0f;
        
        Debug.Log($"[timetrial] Saving attempt: {playerName} - {correctAnswersCount}/{totalQuestionsAnswered} correct, {totalTimeSeconds}s elapsed");
        
        Dictionary<string, object> attemptData = new Dictionary<string, object>
        {
            { "playerName", playerName },
            { "correctAnswers", correctAnswersCount },
            { "totalTime", totalTimeSeconds },
            { "questionsAttempted", totalQuestionsAnswered },
            { "timestamp", System.DateTime.UtcNow.ToString("O") },
            { "accuracy", accuracy }
        };
        
        // Save to Firebase
        if (firebaseManager != null && firebaseManager.IsInitialized)
        {
            try
            {
                string attemptId = System.DateTime.UtcNow.Ticks.ToString();
                string attemptsPath = $"timetrial/attempts/{playerName}/{attemptId}";
                firebaseManager.WriteData(attemptsPath, attemptData);
                Debug.Log($"[timetrial] Attempt saved to Firebase");
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[timetrial] Error saving to Firebase: {ex.Message}");
                // Queue for offline sync if available
                if (offlineSyncManager != null)
                {
                    offlineSyncManager.QueueAttempt(playerName, attemptData);
                }
            }
        }
        else if (offlineSyncManager != null)
        {
            // Queue for offline sync
            offlineSyncManager.QueueAttempt(playerName, attemptData);
            Debug.Log("[timetrial] Attempt queued for offline sync");
        }
    }
}
