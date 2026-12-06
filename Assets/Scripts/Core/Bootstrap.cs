using UnityEngine;

namespace BBL
{
    /// <summary>
    /// 自动引导：任何场景按 Play 都会自动拉起 GameRoot，
    /// 这样即使没有手搓场景，导入工程也能直接运行。
    /// </summary>
    public static class Bootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBoot()
        {
            if (GameRoot.I != null) return;

            GameRoot existing = Object.FindObjectOfType<GameRoot>();
            if (existing != null) return;

            GameObject go = new GameObject("GameRoot (auto)");
            go.AddComponent<GameRoot>();
            Object.DontDestroyOnLoad(go);
        }
    }
}
