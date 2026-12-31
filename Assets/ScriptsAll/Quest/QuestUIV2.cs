using System.Collections;
using TMPro;
using UnityEngine;

public class QuestUIV2 : MonoBehaviour
{
    public TextMeshProUGUI questText;
    public CanvasGroup canvasGroup;
    private bool isVisible = false;

    void Start() => canvasGroup.alpha = 0;

    private bool hiddenForDemo = false;
    private bool keepVisibleForCurrentQuest;

    public void ShowNewQuest(QuestData quest)
{
    keepVisibleForCurrentQuest =
    quest.keepVisibleWhileActive;

    hiddenDuringTransition = false;

    questText.text = quest.GetTitleWithProgress();
    questText.color = Color.white;

    StopAllCoroutines();

    if (quest.keepVisibleWhileActive)
    {
        canvasGroup.alpha = 1f;
        isVisible = true;
        return;
    }

    StartCoroutine(FadeSequence());
}

    private IEnumerator FadeSequence()
    {
        isVisible = true;

        yield return StartCoroutine(
            Fade(1, 0.5f)
        );

        yield return new WaitForSeconds(2f);

        yield return StartCoroutine(
            Fade(0, 0.5f)
        );

        isVisible = false;
    }

    public void ToggleQuest()
    {
        if (keepVisibleForCurrentQuest)
    return;
    
        if (hiddenDuringTransition)
    return;
    
        if (hiddenForDemo)
            return;

        StopAllCoroutines();

        isVisible = true;

        StartCoroutine(FadeSequence());
    }

    private IEnumerator Fade(float targetAlpha, float duration)
    {
        float startAlpha = canvasGroup.alpha;
        float time = 0;
        while (time < duration)
        {
            time += Time.deltaTime;
            canvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, time / duration);
            yield return null;
        }
        canvasGroup.alpha = targetAlpha;
    }

    public IEnumerator CompleteAndSwitchRoutine(QuestData completedQuest, QuestData nextQuest = null)
    {
        if (canvasGroup.alpha < 0.1f)
        {
            questText.text = completedQuest.GetTitleWithProgress();
            questText.color = Color.white;
            yield return StartCoroutine(Fade(1, 0.5f));
        }

        questText.text = completedQuest.GetTitleWithProgress();

        questText.color = Color.green;

        transform.localScale = Vector3.one * 1.1f;

        yield return new WaitForSeconds(2f);

        transform.localScale = Vector3.one;

        yield return StartCoroutine(Fade(0, 0.5f));

        if (nextQuest != null)
        {
            yield return new WaitForSeconds(0.5f);
            ShowNewQuest(nextQuest);
        }
    }

    //torze nado perenesti v drugoe mesto
    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Q))
        {
            ToggleQuest();
        }
    }

    public void SetQuestText(string text, bool showTemporarily = false)
    {
        questText.text = text;
        questText.color = Color.white;

        if (showTemporarily)
        {
            StopAllCoroutines();
            StartCoroutine(FadeSequence());
        }
    }

    public void UpdateProgressUI(QuestData quest)
    {
        questText.text = quest.GetTitleWithProgress();

        if (canvasGroup.alpha < 0.1f)
        {
            StopAllCoroutines();
            StartCoroutine(Fade(1, 0.3f));
            isVisible = true;
        }
    }


public void HideForDemo()
{
    hiddenForDemo = true;

    StopAllCoroutines();

    if (questText != null)
    {
        questText.text = "";
    }

    if (canvasGroup != null)
    {
        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
    }

    transform.localScale = Vector3.one;

    isVisible = false;

    Debug.Log("[QuestUI] Hidden for demo ending.");
}

private bool hiddenDuringTransition;

public void HideDuringTransition()
{
    hiddenDuringTransition = true;

    StopAllCoroutines();

    questText.text = "";
    canvasGroup.alpha = 0f;

    transform.localScale = Vector3.one;

    isVisible = false;
}

public IEnumerator ShowFailedQuestRoutine(QuestData quest)
{
    StopAllCoroutines();

    hiddenDuringTransition = true;
    keepVisibleForCurrentQuest = true;

    transform.localScale = Vector3.one;

    isVisible = true;

    canvasGroup.alpha = 1f;

    questText.text = quest.title;

    questText.color = new Color(
        0.9f,
        0.12f,
        0.12f
    );

    yield return new WaitForSeconds(2f);

    yield return Fade(0f, 0.5f);

    isVisible = false;
}

}
