using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;

// 一題的資料結構:題目文字 + 正確答案(是/否)
[System.Serializable]
public class QuizQuestion
{
    [TextArea] public string questionText;
    [Tooltip("這題的正確答案是不是「是」")]
    public bool correctAnswerIsTrue;
}

// 逃到外面之後跳出的震後逃生路線是非題測驗
public class EvacuationQuiz : MonoBehaviour
{
    [Header("題目內容(可以在 Inspector 增減、修改)")]
    [SerializeField]
    private List<QuizQuestion> questions = new List<QuizQuestion>
    {
        new QuizQuestion { questionText = "地震後逃生時，可以搭電梯快速下樓？", correctAnswerIsTrue = false },
        new QuizQuestion { questionText = "逃生途中想起貴重物品忘了拿，應該立刻回頭去拿？", correctAnswerIsTrue = false },
        new QuizQuestion { questionText = "逃到戶外後，應該遠離建築物、電線桿、招牌等，前往空曠的地方？", correctAnswerIsTrue = true },
        new QuizQuestion { questionText = "感覺到餘震時，應該立刻跑回室內確認狀況？", correctAnswerIsTrue = false },
        new QuizQuestion { questionText = "逃生時應該走樓梯，而不是電梯？", correctAnswerIsTrue = true },
    };

    [Header("UI 元件(需要在場景裡建立對應的 UI 並拖進來)")]
    [Tooltip("整個測驗面板,平常隱藏,測驗開始時才顯示")]
    [SerializeField] private GameObject quizPanel;
    [SerializeField] private TextMeshProUGUI questionText;
    [SerializeField] private TextMeshProUGUI feedbackText;
    [SerializeField] private Button trueButton;   // 「是」按鈕
    [SerializeField] private Button falseButton;  // 「否」按鈕

    [Header("避免跟手腕文字疊在一起")]
    [Tooltip("場景裡顯示提示訊息用的手腕文字(Text 元件)。測驗開始時會自動清空它的內容,避免視覺上跟題目重疊。")]
    [SerializeField] private Text wristText;

    [Header("節奏設定")]
    [Tooltip("答題後,顯示對錯回饋要停留多久,才會跳下一題")]
    [SerializeField] private float feedbackDisplayDuration = 1.8f;

    [Header("完成測驗設定")]
    [Tooltip("全部答完之後,恭喜訊息要停留顯示多久,才會關閉面板")]
    [SerializeField] private float completionDisplayDuration = 2.5f;

    // 給其他腳本查詢「玩家是否已經完成測驗」用
    public static bool hasCompletedQuiz = false;

    private int currentQuestionIndex = 0;
    private bool isAnswering = false;

    void Start()
    {
        if (quizPanel != null) quizPanel.SetActive(false);

        if (wristText == null)
        {
            wristText = FindAnyObjectByType<Text>();
        }

        if (trueButton != null) trueButton.onClick.AddListener(() => OnAnswer(true));
        if (falseButton != null) falseButton.onClick.AddListener(() => OnAnswer(false));
    }

    /// <summary>
    /// 開始測驗,從第一題開始播放。外部腳本(例如 DoorTeleportPoint)在玩家逃到外面之後呼叫這個方法。
    /// </summary>
    public void StartQuiz()
    {
        if (questions.Count == 0)
        {
            Debug.LogWarning("[震後測驗] 沒有設定任何題目,無法開始測驗。");
            return;
        }

        currentQuestionIndex = 0;
        hasCompletedQuiz = false;

        // 清空手腕文字,避免「逃生成功」的訊息跟題目文字疊在一起
        if (wristText != null)
        {
            wristText.text = "";
        }

        if (quizPanel != null)
        {
            quizPanel.SetActive(true);
            Debug.Log($"[震後測驗除錯] quizPanel 已設為顯示,目前 activeSelf = {quizPanel.activeSelf}");
        }
        else
        {
            Debug.LogWarning("[震後測驗除錯] quizPanel 是 null,沒有指定面板物件,測驗不會顯示出來！");
        }

        ShowCurrentQuestion();
    }

    private void ShowCurrentQuestion()
    {
        isAnswering = true;

        if (feedbackText != null) feedbackText.text = "";

        QuizQuestion q = questions[currentQuestionIndex];
        if (questionText != null)
        {
            questionText.text = $"第 {currentQuestionIndex + 1} / {questions.Count} 題\n\n{q.questionText}";
        }
    }

    private void OnAnswer(bool answer)
    {
        if (!isAnswering) return; // 防止同一題連續按好幾次
        isAnswering = false;

        QuizQuestion q = questions[currentQuestionIndex];
        bool isCorrect = (answer == q.correctAnswerIsTrue);

        if (feedbackText != null)
        {
            feedbackText.text = isCorrect
                ? "<color=green><b>【答對了！】</b></color>"
                : "<color=red><b>【答錯了，正確答案是「" + (q.correctAnswerIsTrue ? "是" : "否") + "」】</b></color>";
        }

        StartCoroutine(NextQuestionAfterDelay());
    }

    private IEnumerator NextQuestionAfterDelay()
    {
        yield return new WaitForSeconds(feedbackDisplayDuration);

        currentQuestionIndex++;

        if (currentQuestionIndex < questions.Count)
        {
            ShowCurrentQuestion();
        }
        else
        {
            StartCoroutine(FinishQuiz());
        }
    }

    private IEnumerator FinishQuiz()
    {
        hasCompletedQuiz = true;

        // 全部答完,顯示恭喜完成的訊息(統一放在題目欄位,回饋欄位清空)
        if (questionText != null)
        {
            questionText.text = "<color=green><b>【恭喜完成】</b></color>\n\n你已經完成全部的震後逃生路線測驗，做得非常棒！";
        }
        if (feedbackText != null)
        {
            feedbackText.text = "";
        }

        Debug.Log("[震後測驗] 玩家完成所有題目，測驗結束！");

        // 恭喜訊息停留一段時間,讓玩家看得到,再關閉整個面板
        yield return new WaitForSeconds(completionDisplayDuration);

        if (quizPanel != null) quizPanel.SetActive(false);
    }
}