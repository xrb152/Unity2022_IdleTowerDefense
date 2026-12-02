using System;
using UnityEngine;

/// <summary>
/// 插屏广告节奏控制。
/// 把「什么时候该弹插屏」统一收口，避免各界面各写一套计时导致：
/// 1) 同一局里反复弹，把玩家劝退；
/// 2) 两次插屏间隔不足 30 秒，被抖音直接报错（平台硬性限制）；
/// 3) 广告盖在弹窗淡入、结算数字滚动上，观感很差。
///
/// 现在的规则：
/// - 结算页（胜利 / 失败）：每 resultEveryNGames 局尝试一次，默认每局一次；
/// - 设置页：每 settingsEveryNOpens 次打开尝试一次，默认每次都尝试；
/// - 真正展示前统一延时 showDelay 秒，并交给 AdManager 做 30 秒最小间隔节流。
/// </summary>
public static class InterstitialPolicy
{
    /// <summary>结算页每多少局尝试一次插屏，1 = 每局都尝试</summary>
    public static int resultEveryNGames = 1;

    /// <summary>设置页每打开多少次尝试一次插屏，1 = 每次都尝试（默认值，由 AdManager 的 30 秒间隔兜底）</summary>
    public static int settingsEveryNOpens = 1;

    /// <summary>展示前的延时（秒），避开界面淡入动画；使用真实时间，暂停时照样计时</summary>
    public static float showDelay = 0.6f;

    private static int resultCount;
    private static int settingsCount;
    private static int requestCount;

    /// <summary>发起过的插屏请求次数（可能被间隔节流跳过），排查时看这个</summary>
    public static int RequestCount => requestCount;

    /// <summary>
    /// 结算页展示（胜利 / 失败都走这里）。
    /// </summary>
    /// <param name="isWin">是否通关，仅用于日志区分</param>
    /// <param name="stillValid">延时结束时的二次确认，返回 false 就放弃本次插屏（例如玩家已经点领取回主界面）</param>
    public static void OnResult(bool isWin, Func<bool> stillValid = null)
    {
        resultCount++;
        if (resultEveryNGames > 1 && resultCount % resultEveryNGames != 0)
        {
            return;
        }

        Show(isWin ? "胜利结算" : "失败结算", stillValid);
    }

    /// <summary>打开设置面板时调用</summary>
    public static void OnSettingsOpened(Func<bool> stillValid = null)
    {
        settingsCount++;
        if (settingsEveryNOpens > 1 && settingsCount % settingsEveryNOpens != 0)
        {
            return;
        }

        Show("设置面板", stillValid);
    }

    private static void Show(string reason, Func<bool> stillValid)
    {
        if (AdManager.Instance == null)
        {
            Debug.LogWarning($"[插屏] {reason}：场景里没有 AdManager，跳过");
            return;
        }

        requestCount++;
        Debug.Log($"[插屏] {reason}：{showDelay} 秒后尝试展示（第 {requestCount} 次请求）");
        AdManager.Instance.TryShowInterstitialAdDelayed(showDelay, stillValid);
    }

    /// <summary>切场景 / 重开时重置会话内计数</summary>
    public static void ResetCounters()
    {
        resultCount = 0;
        settingsCount = 0;
    }
}
