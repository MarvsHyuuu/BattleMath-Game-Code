using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class MathBattleFixed : MonoBehaviour
{
    [System.Serializable]
    public class Question
    {
        public string questionText;
        public string[] options;
        public int correctAnswerIndex;
    }

    [Header("UI Elements")]
    public TMP_Text questionText;
    public TMP_Text timerText;
    public TMP_Text scoreText;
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
    public int playerMaxLives = 3;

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
    public int enemyMaxLives = 5;

    [Header("ATTACK DISTANCE SETTINGS")]
    public float playerStopDistance = 1f;  // distance player stops before enemy
    public float enemyStopDistance = 1f;   // distance enemy stops before player

    private List<Question> questions = new List<Question>();
    private int playerLives;
    private int enemyLives;
    private float timeLeft = 10f;
    private bool hasAnswered = false;
    private bool isAttackPhase = false;
    private Question currentQuestion;
    private Vector3 playerStartPos;
    private Vector3 enemyStartPos;
    private Vector3 playerOriginalScale;
    private Vector3 enemyOriginalScale;

    void Start()
    {
        playerStartPos = playerTransform.position;
        enemyStartPos = enemyTransform.position;

        playerOriginalScale = playerTransform.localScale;
        enemyOriginalScale = enemyTransform.localScale;

        playerLives = playerMaxLives;
        enemyLives = enemyMaxLives;

        GenerateQuestions(10);
        NextQuestion();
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
            StartCoroutine(EnemyAttackRoutine());
        }
    }

    void GenerateQuestions(int count)
    {
        questions.Clear();
        System.Random rng = new System.Random();
        for (int i = 0; i < count; i++)
        {
            int a = rng.Next(1, 21);
            int b = rng.Next(1, 21);
            string qText = a + " + " + b + " = ?";
            string[] opts = new string[4];
            int correct = rng.Next(0, 4);
            for (int j = 0; j < 4; j++)
            {
                if (j == correct) opts[j] = (a + b).ToString();
                else opts[j] = (a + b + rng.Next(-5, 6)).ToString();
            }
            questions.Add(new Question { questionText = qText, options = opts, correctAnswerIndex = correct });
        }
    }

    void NextQuestion()
    {
        if (questions.Count == 0)
        {
            EndBattle();
            return;
        }

        hasAnswered = false;
        isAttackPhase = false;
        timeLeft = 10f;

        currentQuestion = questions[0];
        questions.RemoveAt(0);

        questionText.text = currentQuestion.questionText;
        scoreText.text = $"Lives: {playerLives} | Enemy: {enemyLives}";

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
        DisableButtons();

        if (idx == currentQuestion.correctAnswerIndex)
        {
            StartCoroutine(PlayerAttackRoutine());
        }
        else
        {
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

        // Settings based on attacker type
        float moveDist = isPlayerAttacker ? playerMoveDistance : enemyMoveDistance;
        float speed = isPlayerAttacker ? playerMoveSpeed : enemyMoveSpeed;
        float hitTime = isPlayerAttacker ? playerHitDuration : enemyHitDuration;
        float preIdle = isPlayerAttacker ? playerPreAttackIdle : enemyPreAttackIdle;
        float postIdle = isPlayerAttacker ? playerPostAttackIdle : enemyPostAttackIdle;
        string moveParam = isPlayerAttacker ? moveParameter : enemyMoveParameter;
        string attackParam = isPlayerAttacker ? attackParameter : enemyAttackParameter;
        string hitParam = isPlayerAttacker ? enemyHitParameter : hitParameter;

        Vector3 startPos = attacker.position;

        // --- Target position ---
        Vector3 targetPos;
        if (isPlayerAttacker)
        {
            targetPos = new Vector3(defender.position.x - playerStopDistance, playerStartPos.y, playerStartPos.z);
        }
        else
        {
            targetPos = new Vector3(defender.position.x + enemyStopDistance, enemyStartPos.y, enemyStartPos.z);
        }

        // --- Walk forward ---
        attacker.localScale = new Vector3(Mathf.Abs(attacker.localScale.x), attacker.localScale.y, attacker.localScale.z);
        attackerAnim.SetBool(moveParam, true);
        while (Vector3.Distance(attacker.position, targetPos) > 0.01f)
        {
            attacker.position = Vector3.MoveTowards(attacker.position, targetPos, speed * Time.deltaTime);
            yield return null;
        }
        attackerAnim.SetBool(moveParam, false);

        // --- Idle before attack ---
        attackerAnim.SetBool(idleParameter, true);
        yield return new WaitForSeconds(preIdle);

        // --- Attack ---
        attackerAnim.SetBool(attackParam, true);
        if (isPlayerAttacker) enemyLives--;
        else playerLives--;
        StartCoroutine(PlayHit(defenderAnim, hitParam, hitTime));
        yield return new WaitForSeconds(hitTime);
        attackerAnim.SetBool(attackParam, false);

        // --- Idle after attack ---
        attackerAnim.SetBool(idleParameter, true);
        yield return new WaitForSeconds(postIdle);

        // --- Walk back ---
        Vector3 returnPos = isPlayerAttacker ? startPos : enemyStartPos;
        attacker.localScale = new Vector3(-Mathf.Abs(attacker.localScale.x), attacker.localScale.y, attacker.localScale.z); // backward facing
        attackerAnim.SetBool(moveParam, true);
        while (Vector3.Distance(attacker.position, returnPos) > 0.01f)
        {
            attacker.position = Vector3.MoveTowards(attacker.position, returnPos, speed * Time.deltaTime);
            yield return null;
        }
        attackerAnim.SetBool(moveParam, false);

        // --- Face forward at original position ---
        attacker.localScale = isPlayerAttacker ? playerOriginalScale : enemyOriginalScale;
        attackerAnim.SetBool(idleParameter, true);

        if (playerLives <= 0 || enemyLives <= 0)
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
        questionText.text = (enemyLives <= 0) ? "You Win!" : "Game Over!";
        scoreText.text = $"Lives: {playerLives} | Enemy: {enemyLives}";
        timerText.text = "";
        playerAnimator.SetBool(deadParameter, playerLives <= 0);
        enemyAnimator.SetBool(enemyDeadParameter, enemyLives <= 0);
        isAttackPhase = true;
    }
}
