using DSPCore;
using System;

namespace DSP_Battle
{
    internal static class TCFVPerformanceMonitor
    {
        private const string Root = DspBattlePlugin.GUID + ":cpu";
        internal static ProfilerSampleHandle MainLogic, Assault, MetaDrive, Damage, Kill, Ballistic, Droplet, EventSys, DrawCall;

        internal static void Register()
        {
            ProfilerSampleHandle Entry(string id, string label, string parent = Root) =>
                Diagnostics.RegisterProfilerEntry(Root + id, DspBattlePlugin.GUID, label.Translate(), parent);

            MainLogic = Entry("", "PF深空来敌", null);
            Assault = Entry(".assault", "PF入侵逻辑");
            MetaDrive = Entry(".meta", "PF元驱动");
            Damage = Entry(".damage", "PF伤害逻辑", Root + ".meta");
            Kill = Entry(".kill", "PF击杀逻辑", Root + ".meta");
            Ballistic = Entry(".ballistic", "PF弹道重写", Root + ".meta");
            Droplet = Entry(".droplet", "PF水滴");
            EventSys = Entry(".event", "PF事件链");
            DrawCall = Entry(".render", "PF深空绘制调用");
        }

        internal static Scope Sample(ProfilerSampleHandle handle) => new Scope(handle);

        internal readonly struct Scope : IDisposable
        {
            private readonly ProfilerSampleHandle handle;

            internal Scope(ProfilerSampleHandle handle)
            {
                this.handle = handle;
                handle.Begin();
            }

            public void Dispose() => handle.End();
        }
    }
}
