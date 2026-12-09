using System;
using System.Collections.Generic;

namespace DpiProfileSwitch
{
    internal sealed class SwitchEngine
    {
        readonly ProfileStore store;
        ProfileFile file;
        Snapshot snapshot;

        internal SwitchEngine(ProfileStore store)
        {
            this.store = store;
            Monitors = new List<MonitorInfo>();
            file = new ProfileFile();
            file.formatVersion = 1;
            file.profiles = new List<Profile>();
        }

        internal List<MonitorInfo> Monitors { get; private set; }
        internal int TextPercent { get; private set; }
        internal bool TextValuePresent { get; private set; }
        internal string LoadWarning { get; private set; }

        internal List<Profile> Profiles
        {
            get { return file.profiles; }
        }

        internal bool CanUndo
        {
            get { return snapshot != null; }
        }

        internal void LoadProfiles()
        {
            string warning;
            file = store.Load(out warning);
            LoadWarning = warning;
        }

        internal bool Refresh(out string error)
        {
            error = null;

            List<MonitorInfo> monitors;
            int win32Error;
            if (!DisplayConfigService.TryEnumerate(out monitors, out win32Error))
            {
                Monitors = new List<MonitorInfo>();
                error = "枚举显示器失败，Win32 错误码 " + win32Error;
                return false;
            }
            Monitors = monitors;

            int percent;
            bool present;
            if (!TextScaleService.TryRead(out percent, out present))
            {
                error = "读取文本大小失败";
                return false;
            }
            TextPercent = percent;
            TextValuePresent = present;
            return true;
        }

        internal Profile CreateProfile(string name)
        {
            Profile profile = new Profile();
            profile.name = name;
            profile.createdAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            profile.textScalePercent = TextPercent;
            profile.monitors = new List<ProfileMonitor>();
            foreach (MonitorInfo monitor in Monitors)
            {
                profile.monitors.Add(ToProfileMonitor(monitor));
            }
            return profile;
        }

        internal void AddProfile(Profile profile)
        {
            file.profiles.Add(profile);
            store.Save(file);
        }

        internal void ReplaceProfile(int index, Profile profile)
        {
            file.profiles[index] = profile;
            store.Save(file);
        }

        internal void RenameProfile(int index, string name)
        {
            file.profiles[index].name = name;
            store.Save(file);
        }

        internal void DeleteProfile(int index)
        {
            file.profiles.RemoveAt(index);
            store.Save(file);
        }

        internal List<ApplyItem> Apply(Profile profile)
        {
            return ApplyCore(profile, true);
        }

        internal List<ApplyItem> Undo()
        {
            List<ApplyItem> items = new List<ApplyItem>();
            if (snapshot == null)
            {
                items.Add(Item(ApplyStatus.Skipped, "撤销", "没有可撤销的切换"));
                return items;
            }

            Profile previous = snapshot.profile;
            bool wasAbsent = snapshot.textScaleWasAbsent;
            snapshot = null;

            items = ApplyCore(previous, false);
            if (wasAbsent)
            {
                TextScaleService.TryDeleteValue();
            }
            return items;
        }

        List<ApplyItem> ApplyCore(Profile profile, bool captureSnapshot)
        {
            List<ApplyItem> items = new List<ApplyItem>();

            string error;
            if (!Refresh(out error))
            {
                items.Add(Item(ApplyStatus.Failed, "整体", error + "；未改动任何设置"));
                return items;
            }

            if (captureSnapshot)
            {
                Snapshot captured = new Snapshot();
                captured.textScaleWasAbsent = !TextValuePresent;
                captured.profile = CreateProfile("撤销快照");
                snapshot = captured;
            }

            if (profile.monitors != null)
            {
                foreach (ProfileMonitor wanted in profile.monitors)
                {
                    items.Add(ApplyMonitor(wanted));
                }
            }
            items.Add(ApplyText(profile.textScalePercent));
            return items;
        }

        ApplyItem ApplyMonitor(ProfileMonitor wanted)
        {
            string label = Describe(wanted);

            if (wanted.scalePercent == null)
            {
                return Item(ApplyStatus.Skipped, label, "配置中的缩放为未知（录制时不是标准档位）");
            }

            MonitorInfo match;
            string reason;
            if (!TryMatch(wanted, out match, out reason))
            {
                return Item(ApplyStatus.Skipped, label, reason);
            }
            if (!match.ScaleReadable)
            {
                return Item(ApplyStatus.Failed, label, "无法读取当前缩放");
            }

            int target = wanted.scalePercent.Value;
            if (match.ScalePercent == target)
            {
                return Item(ApplyStatus.Success, label, "已是 " + target + "%");
            }

            int win32Error;
            if (!DisplayConfigService.TrySetScale(match, target, out win32Error))
            {
                return Item(ApplyStatus.Failed, label, "写入缩放失败，错误码 " + win32Error);
            }

            int min;
            int cur;
            int max;
            int readError;
            if (!DisplayConfigService.TryGetScale(match.SourceAdapterId, match.SourceId, out min, out cur, out max, out readError))
            {
                return Item(ApplyStatus.Failed, label, "写入后回读失败，错误码 " + readError);
            }

            int? actual = DisplayConfigService.PercentFromRel(-min, cur);
            if (actual == null || actual.Value != target)
            {
                return Item(ApplyStatus.Failed, label,
                    "写入后回读为 " + (actual == null ? "未知" : actual.Value + "%") + "，与目标不一致");
            }
            return Item(ApplyStatus.Success, label, "已设为 " + actual.Value + "%");
        }

        ApplyItem ApplyText(int percent)
        {
            bool live;
            string detail;
            if (TextScaleService.TryApply(percent, out live, out detail))
            {
                return Item(ApplyStatus.Success, "文本大小", percent + "%，" + detail);
            }
            return Item(ApplyStatus.Failed, "文本大小", detail);
        }

        bool TryMatch(ProfileMonitor wanted, out MonitorInfo match, out string reason)
        {
            match = null;
            reason = null;

            if (!string.IsNullOrEmpty(wanted.devicePath))
            {
                foreach (MonitorInfo monitor in Monitors)
                {
                    if (string.Equals(monitor.DevicePath, wanted.devicePath, StringComparison.OrdinalIgnoreCase))
                    {
                        match = monitor;
                        return true;
                    }
                }
            }

            List<MonitorInfo> byEdid = new List<MonitorInfo>();
            foreach (MonitorInfo monitor in Monitors)
            {
                if (monitor.EdidManufactureId == wanted.edidManufactureId
                    && monitor.EdidProductCodeId == wanted.edidProductCodeId)
                {
                    byEdid.Add(monitor);
                }
            }
            if (byEdid.Count == 1)
            {
                match = byEdid[0];
                return true;
            }
            if (byEdid.Count > 1)
            {
                List<MonitorInfo> byConnector = new List<MonitorInfo>();
                foreach (MonitorInfo monitor in byEdid)
                {
                    if (monitor.ConnectorInstance == (uint)wanted.connectorInstance)
                    {
                        byConnector.Add(monitor);
                    }
                }
                if (byConnector.Count == 1)
                {
                    match = byConnector[0];
                    return true;
                }
                reason = "匹配到多块同型号显示器，无法确定目标";
                return false;
            }

            if (wanted.isInternal)
            {
                MonitorInfo internalMonitor = null;
                int internalCount = 0;
                foreach (MonitorInfo monitor in Monitors)
                {
                    if (monitor.IsInternal)
                    {
                        internalMonitor = monitor;
                        internalCount++;
                    }
                }
                if (internalCount == 1)
                {
                    match = internalMonitor;
                    return true;
                }
            }

            reason = "当前未连接该显示器";
            return false;
        }

        static ProfileMonitor ToProfileMonitor(MonitorInfo monitor)
        {
            ProfileMonitor result = new ProfileMonitor();
            result.devicePath = monitor.DevicePath;
            result.edidManufactureId = monitor.EdidManufactureId;
            result.edidProductCodeId = monitor.EdidProductCodeId;
            result.connectorInstance = (int)monitor.ConnectorInstance;
            result.isInternal = monitor.IsInternal;
            result.gdiName = monitor.GdiName;
            result.friendlyName = monitor.FriendlyName;
            result.scalePercent = monitor.ScalePercent;
            return result;
        }

        static string Describe(ProfileMonitor wanted)
        {
            string label = wanted.isInternal ? "内置显示器" : "外接显示器";
            if (!string.IsNullOrEmpty(wanted.friendlyName))
            {
                label += "（" + wanted.friendlyName + "）";
            }
            if (!string.IsNullOrEmpty(wanted.gdiName))
            {
                label += " " + wanted.gdiName;
            }
            return label;
        }

        static ApplyItem Item(ApplyStatus status, string target, string detail)
        {
            ApplyItem item = new ApplyItem();
            item.status = status;
            item.target = target;
            item.detail = detail;
            return item;
        }
    }
}
