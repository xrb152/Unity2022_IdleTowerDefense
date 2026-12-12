// 调试开挂入口（只在编辑器 / Development Build / 手动加 CHEAT_ENABLED 宏时编译进包）
//
// 用法：
//   编辑器 / PC：按 G = 钻石补到 99,999,999　按 H = 金币补满　按 J = 水晶补满
//   手机 / 小游戏：四根手指同时按住 0.25 秒 = 钻石补满
//
// 打包注意：正式包默认不含本脚本。真机要测就勾 Build Settings 的 Development Build，
// 或者在 Player Settings > Scripting Define Symbols 里加 CHEAT_ENABLED。

#if UNITY_EDITOR || DEVELOPMENT_BUILD || CHEAT_ENABLED

using UnityEngine;

/// <summary>
/// 开发期开挂面板：把货币直接补到目标值。
/// 数值统一走 GameManager 的入账接口，所以 PlayerPrefs 落盘、HUD 刷新、特效都与正常发奖一致；
/// 已经在目标值之上则不动，避免反复触发把 int 加溢出成负数。
/// </summary>
public class CheatConsole : MonoBehaviour
{
    public const int TARGET_GEM = 99999999;      // 钻石目标值
    public const int TARGET_GOLD = 99999999;     // 金币目标值
    public const int TARGET_CRYSTAL = 99999999;  // 水晶目标值

    const float FOUR_FINGER_HOLD = 0.25f;        // 四指按住多久算一次
    const float TOAST_SECONDS = 1.6f;

    static CheatConsole instance;

    float fourFingerTimer;
    string toastText = string.Empty;
    float toastUntil;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (instance != null)
            return;

        GameObject go = new GameObject("~CheatConsole");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<CheatConsole>();
        Debug.Log("[开挂] 已挂载：G=钻石 H=金币 J=水晶（手机四指按住 0.25 秒）");
    }

    void Update()
    {
        // ---- 键盘：编辑器 / PC 真机 ----
        if (Input.GetKeyDown(KeyCode.G)) TopUpGem();
        if (Input.GetKeyDown(KeyCode.H)) TopUpGold();
        if (Input.GetKeyDown(KeyCode.J)) TopUpCrystal();

        // ---- 触屏：四指同时按住 ----
        if (Input.touchCount >= 4)
        {
            fourFingerTimer += Time.unscaledDeltaTime;
            if (fourFingerTimer >= FOUR_FINGER_HOLD)
            {
                fourFingerTimer = 0f;
                TopUpGem();
            }
        }
        else
        {
            fourFingerTimer = 0f;
        }
    }

    public void TopUpGem()
    {
        GameManager gm = GameManager.instance;
        if (gm == null)
        {
            // 还在加载场景：先写盘，GameManager.LoadData() 起来时会读到
            int cur = PlayerPrefs.GetInt("Gem", 0);
            if (cur < TARGET_GEM)
            {
                PlayerPrefs.SetInt("Gem", TARGET_GEM);
                PlayerPrefs.Save();
                Toast("钻石已写盘 " + TARGET_GEM + "（进场后生效）");
            }
            else
            {
                Toast("钻石已经是 " + cur);
            }
            return;
        }

        if (gm.currentGem >= TARGET_GEM)
        {
            Toast("钻石已经是 " + gm.currentGem + "，不用再加");
            return;
        }

        int add = TARGET_GEM - gm.currentGem;
        gm.MoreGems(add);                      // 内部会 SetInt + 刷新 HUD + 播特效
        PlayerPrefs.Save();
        Toast("钻石 +" + add + " → " + gm.currentGem);
    }

    public void TopUpGold()
    {
        GameManager gm = GameManager.instance;
        if (gm == null)
        {
            PlayerPrefs.SetInt("Gold", TARGET_GOLD);
            PlayerPrefs.Save();
            Toast("金币已写盘 " + TARGET_GOLD + "（进场后生效）");
            return;
        }

        if (gm.currentGold >= TARGET_GOLD)
        {
            Toast("金币已经是 " + gm.currentGold + "，不用再加");
            return;
        }

        int add = TARGET_GOLD - gm.currentGold;
        gm.MoreGold(add);
        PlayerPrefs.Save();
        Toast("金币 +" + add + " → " + gm.currentGold);
    }

    public void TopUpCrystal()
    {
        GameManager gm = GameManager.instance;
        if (gm == null)
        {
            PlayerPrefs.SetInt("Crystal", TARGET_CRYSTAL);
            PlayerPrefs.Save();
            Toast("水晶已写盘 " + TARGET_CRYSTAL + "（进场后生效）");
            return;
        }

        int cur = gm.currentCrystal;
        if (cur >= TARGET_CRYSTAL)
        {
            Toast("水晶已经是 " + cur + "，不用再加");
            return;
        }

        gm.currentCrystal = TARGET_CRYSTAL;
        PlayerPrefs.SetInt("Crystal", TARGET_CRYSTAL);
        PlayerPrefs.Save();
        SafeRefreshHud();
        Toast("水晶 → " + TARGET_CRYSTAL);
    }

    void SafeRefreshHud()
    {
        try
        {
            GameManager gm = GameManager.instance;
            if (gm != null && gm.uiManager != null && gm.uiManager.gameView != null)
                gm.uiManager.gameView.RefreshCurrencyText();
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[开挂] 刷新 HUD 失败（数值已入账）：" + e.Message);
        }
    }

    void Toast(string text)
    {
        toastText = text;
        toastUntil = Time.unscaledTime + TOAST_SECONDS;
        Debug.Log("[开挂] " + text);
    }

    void OnGUI()
    {
        if (Time.unscaledTime > toastUntil || string.IsNullOrEmpty(toastText))
            return;

        GUIStyle style = new GUIStyle(GUI.skin.box);
        style.fontSize = 30;
        style.alignment = TextAnchor.MiddleCenter;
        style.normal.textColor = Color.white;

        float w = Mathf.Min(Screen.width * 0.8f, 760f);
        GUI.Box(new Rect((Screen.width - w) / 2f, Screen.height * 0.18f, w, 96f), toastText, style);
    }
}

#endif
