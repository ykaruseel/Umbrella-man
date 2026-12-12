using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using FMODUnity;
using TMPro;

public class DialogueManager : MonoBehaviour
{
    public static DialogueManager instance;

    [Header("UI")]
    public GameObject dialoguePanel;   
    public TMP_Text nameText;
    public TMP_Text dialogueText;       

    [Header("Settings")]
    public float typingSpeed = 0.03f;  
    public float fadeDuration = 0.2f;   

    [Header("FMOD Voices")]
    [SerializeField] private EventReference danielVoiceEvent;
    [SerializeField] private EventReference lesterVoiceEvent;
    [SerializeField] private Transform danielTransform;
    [SerializeField] private Transform lesterTransform;
    [SerializeField] private EventReference knifeManVoiceEvent;
    [SerializeField] private Transform knifeManTransform;

    [SerializeField] private Animator danielAnimator;
    [SerializeField] private Animator lesterAnimator;
    [SerializeField] private Animator currentAnimator;

    [SerializeField]
    private EventReference emilyVoiceEvent;

    [SerializeField]
    private Transform emilyTransform;

    [Header("Cinematic Cameras")]
    public DialogueCameraSystem currentCameraSystem;

    [Header("Old Margo")]
    [SerializeField] private EventReference margotVoiceEvent;
    [SerializeField] private Transform margotTransform;
    [SerializeField] private Animator margotAnimator;

    [Header("Old Man")]
    [SerializeField]
    private FMODUnity.EventReference oldManVoiceEvent;

    [SerializeField]
    private Transform oldManVoiceOrigin;

    private Queue<DialogueLine> linesQueue = new Queue<DialogueLine>();
    private bool isDialogueActive = false;
    
    private bool isTyping = false;       
    private string currentSentence = ""; 
  
    private Coroutine typingCoroutine;
    private Coroutine fadeCoroutine; 

    private FMOD.Studio.EventInstance currentVoiceInstance;
    private bool hasActiveVoice = false;
    public CanvasGroup dialogueCanvasGroup; 

    
    private float lastClickTime = 0f;

    void Awake()
    {
        if (instance == null) instance = this;
        else Destroy(gameObject);
    }

    void Start()
    {
        if (dialoguePanel != null)
        {
            dialogueCanvasGroup = dialoguePanel.GetComponent<CanvasGroup>();
            if (dialogueCanvasGroup == null)
            {
                dialogueCanvasGroup = dialoguePanel.AddComponent<CanvasGroup>();
            }
            
            dialoguePanel.SetActive(false);
            dialogueCanvasGroup.alpha = 0f; 
        }
    }

    public void StartDialogue(DialogueLine[] lines)
    {
        if (lines == null || lines.Length == 0) return;

        linesQueue.Clear();
        foreach (var line in lines) linesQueue.Enqueue(line);

        isDialogueActive = true;

        if (dialoguePanel != null)
        {
            dialoguePanel.SetActive(true);
            if (fadeCoroutine != null) StopCoroutine(fadeCoroutine);
            fadeCoroutine = StartCoroutine(FadeCanvasGroup(dialogueCanvasGroup, 0f, 1f));
        }

        DisplayNextSentence();
    }

    public void DisplayNextSentence()
    {
        if (Time.unscaledTime - lastClickTime < 0.1f) return;
        lastClickTime = Time.unscaledTime;

        if (isTyping)
        {
            if (typingCoroutine != null) StopCoroutine(typingCoroutine);
            if (dialogueText != null) dialogueText.text = currentSentence; 
            isTyping = false;
            return; 
        }

        StopCurrentVoice(currentAnimator); 

        if (linesQueue.Count == 0)
        {
            EndDialogue();
            return;
        }

        
        DialogueLine line = linesQueue.Dequeue();
        currentSentence = line.sentence;
        
        
        if (currentCameraSystem != null)
        {
            currentCameraSystem.NextLine(line.speakerName);
        }

        if (nameText != null) nameText.text = line.speakerName;
        typingCoroutine = StartCoroutine(TypeSentence(line));
    }

    private IEnumerator TypeSentence(DialogueLine line)
    {
        isTyping = true; 
        if (dialogueText != null) dialogueText.text = "";
        StartVoiceForSpeaker(
            line.speakerName,
            line.voiceEvent
        );

        foreach (char letter in line.sentence.ToCharArray())
        {
            while (Pause.isPaused)
            {
                SetPaused(); 
                yield return null;
            }
            SetPaused(); 

            if (dialogueText != null) dialogueText.text += letter;
            yield return new WaitForSeconds(typingSpeed);
        }

        isTyping = false; 
        StopCurrentVoice(currentAnimator);
        typingCoroutine = null;
    }

    private void EndDialogue()
    {
        isDialogueActive = false;
        StopCurrentVoice(currentAnimator);

        if (currentCameraSystem != null)
        {
            currentCameraSystem.EndDialogue();
        }

        if (dialoguePanel != null && dialogueCanvasGroup != null)
        {
            if (fadeCoroutine != null) StopCoroutine(fadeCoroutine);
            fadeCoroutine = StartCoroutine(FadeCanvasGroup(dialogueCanvasGroup, 1f, 0f, true));
        }
    }

    private IEnumerator FadeCanvasGroup(CanvasGroup cg, float start, float end, bool disableAfter = false)
    {
        float timer = 0f;
        cg.alpha = start;

        while (timer < fadeDuration)
        {
            timer += Time.deltaTime;
            cg.alpha = Mathf.Lerp(start, end, timer / fadeDuration);
            yield return null;
        }

        cg.alpha = end;

        if (disableAfter && dialoguePanel != null)
        {
            dialoguePanel.SetActive(false);
        }
    }

    public bool IsDialogueActive()
    {
        return isDialogueActive;
    }

    private void StartVoiceForSpeaker(
        string speakerName,
        EventReference overrideEvent)
    {
        StopCurrentVoice(currentAnimator);
        EventReference voiceEvent = new EventReference();
        Transform speakerTransform = null;

        if (speakerName == "Daniel")
        {
            currentAnimator = danielAnimator;
            voiceEvent = danielVoiceEvent;
            speakerTransform = danielTransform;
        }
        else if (speakerName == "Lester")
        {
            currentAnimator = lesterAnimator;
            voiceEvent = lesterVoiceEvent;
            speakerTransform = lesterTransform;
        }
        else if (speakerName == "Suspicious man with a knife")
        {
            currentAnimator = null;
            voiceEvent = knifeManVoiceEvent;
            speakerTransform = knifeManTransform;
        }
        else if (speakerName == "Emily")
        {
            currentAnimator = null;
            voiceEvent = emilyVoiceEvent;
            speakerTransform = emilyTransform;
        } else if (speakerName == "Old Margo")
        {
            currentAnimator = margotAnimator;
            voiceEvent = margotVoiceEvent;
            speakerTransform = margotTransform;
        }
        else if (speakerName == "Old Man")
        {
            currentAnimator = null;
            voiceEvent = oldManVoiceEvent;
            speakerTransform = oldManVoiceOrigin;
        }
        else return;

        if (!overrideEvent.IsNull)
        {
            voiceEvent = overrideEvent;
        }
        if (currentAnimator != null)
        {
            currentAnimator.SetBool("Talk", true);
        }
        if (voiceEvent.IsNull || speakerTransform == null) return;
        currentVoiceInstance = RuntimeManager.CreateInstance(voiceEvent);
        RuntimeManager.AttachInstanceToGameObject(currentVoiceInstance, speakerTransform, speakerTransform.GetComponent<Rigidbody>());
        currentVoiceInstance.start();
        hasActiveVoice = true;
        if (currentAnimator != null) currentAnimator.SetBool("Talk", true);
    }

    private void StopCurrentVoice(Animator animator)
    {
        if (animator != null) animator.SetBool("Talk", false);
        if (!hasActiveVoice) return;
        if (currentVoiceInstance.isValid())
        {
            currentVoiceInstance.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
            currentVoiceInstance.release();
        }
        hasActiveVoice = false;
    }

    public void SetPaused()
    {
        if (hasActiveVoice && currentVoiceInstance.isValid())
            currentVoiceInstance.setPaused(Pause.isPaused);
    }

    void OnDestroy()
    {
        if (hasActiveVoice && currentVoiceInstance.isValid())
        {
            currentVoiceInstance.stop(FMOD.Studio.STOP_MODE.IMMEDIATE);
            currentVoiceInstance.release();
        }
    }


public void SkipDialogue()
{
    if (!isDialogueActive)
        return;

    if (typingCoroutine != null)
    {
        StopCoroutine(typingCoroutine);
        typingCoroutine = null;
    }

    isTyping = false;
    linesQueue.Clear();

    EndDialogue();

    Debug.Log("[DialogueManager] Dialogue skipped.");
}


private Transform savedLesterTransform;
private Animator savedLesterAnimator;

private bool lesterTemporarilyReplaced;

public void SetTemporaryLester(
    Transform newTransform,
    Animator newAnimator)
{
    if (!lesterTemporarilyReplaced)
    {
        savedLesterTransform = lesterTransform;
        savedLesterAnimator = lesterAnimator;

        lesterTemporarilyReplaced = true;
    }

    lesterTransform = newTransform;
    lesterAnimator = newAnimator;
}

public void RestoreOriginalLester()
{
    if (!lesterTemporarilyReplaced)
        return;

    if (lesterAnimator != null)
    {
        lesterAnimator.SetBool("Talk", false);
    }

    lesterTransform = savedLesterTransform;
    lesterAnimator = savedLesterAnimator;

    lesterTemporarilyReplaced = false;
}

}
