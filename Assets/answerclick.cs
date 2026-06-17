using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class MathBattleManager : MonoBehaviour
{
    [Header("Scene / Sprites")]
    public GameObject playerSprite;
    public GameObject enemySprite;
    public Transform playerStart;        // idle positions
    public Transform enemyStart;
    public Transform playerAttackPoint;  // where player moves when attacking
    public Transform enemyAttackPoint;   // where enemy moves when attacking

    [Header("UI")]
    public TMP_Text questionText;
    public TMP_Text timerText;
    public TMP_Text playerLifeText;
    public TMP_Text enemyLifeText;
    public Button[] optionButtons;       // length 4
    public TMP_Text[] optionButtonTexts; // child text for each button

    [Header("Gameplay")]
    public int totalQuestions = 10;
    public int playerMaxLife = 3;
    public int enemyMaxLife = 5;
    public float timePerQuestion = 10f;   // 10 seconds per question
    public float attackMoveTime = 0.35f;
    public float attackReturnTime = 0.25f;

    [Header("Animators")]
    public Animator playerAnimator;
    public Animator enemyAnimator;

    // Internal variables
    private List<Question> questionPool = new List<Question>();
    private int currentQuestionIndex = 0;
    private float timer;
    private bool isBusy = false; // prevents input during attacks
    private int playerLife;
    private int enemyLife;
    private Coroutine timerCoroutine;

    void Awake()
    {
        // Assign TMP child texts if not set
        if (optionButtonTexts == null || optionButtonTexts.Length != 4)
        {
            optionButtonTexts = new TMP_Text[4];
            for (int i = 0; i < 4 && i < optionButtons.Length; i++)
            {
                optionButtonTexts[i] = optionButtons[i].GetComponentInChildren<TMP_Text>();
            }
        }

        // Wire button clicks
        for (int i = 0; i < optionButtons.Length; i++)
        {
            int idx = i;
            optionButtons[i].onClick.RemoveAllListeners();
            optionButtons[i].onClick.AddListener(() => OnOptionButtonClicked(idx));
        }
    }

    void Start()
    {
        playerLife = playerMaxLife;
        enemyLife = enemyMaxLife;
        UpdateLifeUI();

        GenerateQuestions(totalQuestions);
        Shuffle(questionPool);
        currentQuestionIndex = 0;

        // Position sprites at idle
        playerSprite.transform.position = playerStart.position;
        enemySprite.transform.position = enemyStart.position;

        // Set idle animations
        playerAnimator.SetBool("isIdle", true);
        enemyAnimator.SetBool("isIdle", true);

        NextQuestion();
    }

    #region Question Generation
    private void GenerateQuestions(int n)
    {
        questionPool.Clear();
        System.Random rng = new System.Random();

        while (questionPool.Count < n)
        {
            int op = rng.Next(0, 3); // 0=+,1=-,2=*
            int a = 0, b = 0, answer = 0;
            string q = "";

            switch (op)
            {
                case 0: a = rng.Next(1, 21); b = rng.Next(1, 21); answer = a + b; q = $"{a} + {b} = ?"; break;
                case 1: a = rng.Next(1, 21); b = rng.Next(1, a + 1); answer = a - b; q = $"{a} - {b} = ?"; break;
                case 2: a = rng.Next(1, 13); b = rng.Next(1, 13); answer = a * b; q = $"{a} × {b} = ?"; break;
            }

            HashSet<int> optionsSet = new HashSet<int>() { answer };
            List<int> options = new List<int>() { answer };

            while (options.Count < 4)
            {
                int delta = rng.Next(-6, 7);
                if (delta == 0) continue;
                int cand = answer + delta;
                if (cand < -10 || cand > 200) continue;
                if (optionsSet.Add(cand)) options.Add(cand);
            }

            questionPool.Add(new Question() { questionText = q, correctAnswer = answer, options = options.ToArray() });
        }
    }

    private void Shuffle<T>(IList<T> list)
    {
        System.Random rng = new System.Random();
        int n = list.Count;
        while (n > 1)
        {
            n--;
            int k = rng.Next(n + 1);
            T tmp = list[k];
            list[k] = list[n];
            list[n] = tmp;
        }
    }
    #endregion

    #region Question Flow
    void NextQuestion()
    {
        if (currentQuestionIndex >= questionPool.Count)
        {
            EndGameCheck();
            return;
        }

        isBusy = false;
        Question q = questionPool[currentQuestionIndex];
        questionText.text = q.questionText;

        int[] order = new int[] { 0, 1, 2, 3 };
        Shuffle(order);

        for (int i = 0; i < 4; i++)
        {
            int optIdx = order[i];
            int val = q.options[optIdx];
            optionButtonTexts[i].text = val.ToString();
            optionButtons[i].interactable = true;
        }

        timer = timePerQuestion;
        UpdateTimerUI(timer);

        if (timerCoroutine != null) StopCoroutine(timerCoroutine);
        timerCoroutine = StartCoroutine(TimerRoutine());
    }

    IEnumerator TimerRoutine()
    {
        while (timer > 0f)
        {
            if (!isBusy)
            {
                timer -= Time.deltaTime;
                UpdateTimerUI(timer);
            }
            yield return null;
        }

        if (!isBusy)
        {
            isBusy = true;
            StartCoroutine(HandleAttack(isPlayerAttacker: false));
        }
    }
    #endregion

    #region Input
    public void OnOptionButtonClicked(int buttonIndex)
    {
        if (isBusy) return;
        isBusy = true;

        foreach (var b in optionButtons) b.interactable = false;

        int selectedValue = int.Parse(optionButtonTexts[buttonIndex].text);
        Question q = questionPool[currentQuestionIndex];

        if (timerCoroutine != null) StopCoroutine(timerCoroutine);

        if (selectedValue == q.correctAnswer)
            StartCoroutine(HandleAttack(true));  // player attacks
        else
            StartCoroutine(HandleAttack(false)); // enemy attacks
    }
    #endregion

    #region Attack / Movement with Animations
    IEnumerator HandleAttack(bool isPlayerAttacker)
    {
        Transform attacker = isPlayerAttacker ? playerSprite.transform : enemySprite.transform;
        Transform defenderStart = isPlayerAttacker ? enemyStart : playerStart;
        Transform attackPoint = isPlayerAttacker ? playerAttackPoint : enemyAttackPoint;
        Animator attackerAnimator = isPlayerAttacker ? playerAnimator : enemyAnimator;
        Animator defenderAnimator = isPlayerAttacker ? enemyAnimator : playerAnimator;

        Vector3 originalPos = attacker.position;
        Vector3 attackPos = attackPoint != null ? attackPoint.position : (Vector3.Lerp(attacker.position, defenderStart.position, 0.6f));

        // start moving animation
        if (isPlayerAttacker) playerAnimator.SetBool("isMove", true);
        else enemyAnimator.SetBool("isWalk", true);

        // move forward
        yield return StartCoroutine(MoveTransform(attacker, originalPos, attackPos, attackMoveTime));

        if (isPlayerAttacker) playerAnimator.SetBool("isMove", false);
        else enemyAnimator.SetBool("isWalk", false);

        // attack animation
        if (isPlayerAttacker) playerAnimator.SetTrigger("isIdle"); // optional
        else enemyAnimator.SetTrigger("isAtk");

        // apply damage
        if (isPlayerAttacker)
        {
            enemyLife--;
            enemyAnimator.SetTrigger("isHit");
        }
        else
        {
            playerLife--;
            playerAnimator.SetTrigger("isHit");
        }

        UpdateLifeUI();
        yield return new WaitForSeconds(0.18f);

        // return to original position
        if (isPlayerAttacker) playerAnimator.SetBool("isMove", true);
        else enemyAnimator.SetBool("isWalk", true);

        yield return StartCoroutine(MoveTransform(attacker, attackPos, originalPos, attackReturnTime));

        if (isPlayerAttacker) playerAnimator.SetBool("isMove", false);
        else enemyAnimator.SetBool("isWalk", false);

        // idle after attack
        if (isPlayerAttacker) playerAnimator.SetBool("isIdle", true);
        else enemyAnimator.SetBool("isIdle", true);

        // end check
        if (playerLife <= 0 || enemyLife <= 0)
        {
            EndGameCheck();
            yield break;
        }

        currentQuestionIndex++;
        yield return new WaitForSeconds(0.2f);
        NextQuestion();
    }

    IEnumerator MoveTransform(Transform t, Vector3 from, Vector3 to, float duration)
    {
        if (duration <= 0f) { t.position = to; yield break; }

        // Determine direction to face
        float direction = (to.x - from.x) >= 0 ? 1f : -1f;
        Vector3 scale = t.localScale;
        scale.x = Mathf.Abs(scale.x) * direction;  // flip depending on direction
        t.localScale = scale;

        float elapsed = 0f;
        while (elapsed < duration)
        {
            float alpha = Mathf.SmoothStep(0f, 1f, elapsed / duration);
            t.position = Vector3.Lerp(from, to, alpha);

            // keep facing movement direction
            direction = (to.x - t.position.x) >= 0 ? 1f : -1f;
            scale = t.localScale;
            scale.x = Mathf.Abs(scale.x) * direction;
            t.localScale = scale;

            elapsed += Time.deltaTime;
            yield return null;
        }
        t.position = to;
    }
    #endregion

    #region UI
    void UpdateTimerUI(float t) => timerText.text = Mathf.CeilToInt(t).ToString();
    void UpdateLifeUI()
    {
        playerLifeText.text = $"Player: {playerLife}";
        enemyLifeText.text = $"Enemy: {enemyLife}";
    }

    void EndGameCheck()
    {
        foreach (var b in optionButtons) b.interactable = false;
        if (playerLife <= 0) { questionText.text = "You Lose!"; playerAnimator.SetBool("isDead", true); }
        else if (enemyLife <= 0) { questionText.text = "You Win!"; enemyAnimator.SetBool("isDead", true); }
        else questionText.text = "Draw!";
        timerText.text = "--";
    }
    #endregion

    private class Question
    {
        public string questionText;
        public int correctAnswer;
        public int[] options;
    }
}
