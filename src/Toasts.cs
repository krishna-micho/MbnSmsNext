using System;

namespace MbnSmsNext
{
    /// <summary>
    /// 对外暴露的通知入口。内部由 <see cref="NotifyCenter"/> 负责合并、堆叠与排队：
    /// 同一会话连发多条只占一张卡片，一次来一串也不会互相顶掉。
    /// </summary>
    public static class Toasts
    {
        public static bool Available { get { return NotifyCenter.Enabled; } }

        public static void SetEnabled(bool enabled)
        {
            NotifyCenter.Enabled = enabled;
            if (!enabled) NotifyCenter.Clear();
        }

        /// <summary>key 用会话号码（或任意稳定标识），相同 key 的通知会被合并。</summary>
        public static void Show(string key, string title, string body, Action activated)
        {
            NotifyCenter.Show(key, title, body, activated);
        }
    }
}
