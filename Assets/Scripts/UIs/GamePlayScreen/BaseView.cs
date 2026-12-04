using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public abstract class BaseView : MonoBehaviour
{
    public CanvasGroup canvasGroup;

    [HideInInspector]
    public bool isShow;

    /// <summary>
    /// 淡入淡出时长（秒）。
    /// 刻意用 Time.unscaledDeltaTime 计时：看激励视频时 Time.timeScale 会被置 0，
    /// 一旦广告回调丢失、timeScale 没恢复，基于缩放时间的补间会永远停在第一帧，界面再也显示不出来。
    /// </summary>
    protected const float VIEW_FADE_DURATION = 0.18f;

    private Coroutine fadeRoutine;

    // Start is called before the first frame update
    public abstract void Start();


    // Update is called once per frame
    public abstract void Update();

    public abstract void InitView();

    public abstract void SetLangText();

    public virtual void ShowView()
    {
        if (canvasGroup == null)
        {
            Debug.LogWarning($"[UI] {GetType().Name} 没有绑定 canvasGroup，无法淡入，按已显示处理");
            isShow = true;
            return;
        }

        if (!gameObject.activeSelf)
        {
            gameObject.SetActive(true);
        }

        StartFade(1f, true, null);
    }

    public virtual void ShowView(string content)
    {
        ShowView();
    }

    public virtual void HideView()
    {
        if (canvasGroup == null)
        {
            isShow = false;
            return;
        }

        StartFade(0f, false, null);
    }

    /// <summary>淡出结束后执行回调（复活弹窗关掉再弹结算页这类串联）。</summary>
    public void HideView(System.Action onComplete)
    {
        if (canvasGroup == null)
        {
            isShow = false;
            onComplete?.Invoke();
            return;
        }

        StartFade(0f, false, onComplete);
    }

    private void StartFade(float target, bool showing, System.Action onComplete)
    {
        if (fadeRoutine != null)
        {
            StopCoroutine(fadeRoutine);
            fadeRoutine = null;
        }

        // 打一行日志，方便在真机/开发者工具里确认到底是「没调用」还是「调用了没显示」
        Debug.Log($"[UI] {GetType().Name}.{(showing ? "Show" : "Hide")}View() 当前 alpha={canvasGroup.alpha:F2} → {target:F2}");

        if (!gameObject.activeInHierarchy)
        {
            // 物体不可见时协程起不来，直接落到终值，避免界面卡在中间态
            canvasGroup.alpha = target;
            canvasGroup.interactable = showing;
            canvasGroup.blocksRaycasts = showing;
            isShow = showing;
            onComplete?.Invoke();
            return;
        }

        fadeRoutine = StartCoroutine(FadeGroup(target, showing, onComplete));
    }

    private IEnumerator FadeGroup(float target, bool showing, System.Action onComplete)
    {
        if (showing)
        {
            canvasGroup.alpha = 0f;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
        }

        float start = canvasGroup.alpha;
        float elapsed = 0f;

        while (elapsed < VIEW_FADE_DURATION)
        {
            elapsed += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Lerp(start, target, Mathf.Clamp01(elapsed / VIEW_FADE_DURATION));
            yield return null;
        }

        canvasGroup.alpha = target;
        canvasGroup.interactable = showing;
        canvasGroup.blocksRaycasts = showing;
        isShow = showing;
        fadeRoutine = null;
        onComplete?.Invoke();
    }

    /// <summary>
    /// 弹一条纯文字提示（不触发插屏）。
    /// 激励视频失败时统一用它兜底：任何异常都不影响主流程，玩家至少知道「广告没看完」而不是毫无反应。
    /// </summary>
    protected void ShowAdTip(string message)
    {
        try
        {
            if (GameManager.instance != null && GameManager.instance.uiManager != null
                && GameManager.instance.uiManager.notiView != null)
            {
                GameManager.instance.uiManager.notiView.ShowTip(message);
            }
            else
            {
                Debug.LogWarning($"[广告] {message}");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"[广告] 提示文案显示失败：{e.Message}");
        }
    }



}
