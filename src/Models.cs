using System.Collections.Generic;

namespace DpiProfileSwitch
{
    internal sealed class MonitorInfo
    {
        public LUID SourceAdapterId;
        public uint SourceId;
        public string GdiName;
        public string DevicePath;
        public string FriendlyName;
        public ushort EdidManufactureId;
        public ushort EdidProductCodeId;
        public uint ConnectorInstance;
        public uint OutputTechnology;
        public bool IsInternal;

        public bool ScaleReadable;
        public int MinScaleRel;
        public int CurScaleRel;
        public int MaxScaleRel;
        public int RecommendedIndex;
        public int? ScalePercent;
        public int? MinPercent;
        public int? MaxPercent;

        public int Width;
        public int Height;

        public string KindLabel
        {
            get { return IsInternal ? "内置显示器" : "外接显示器"; }
        }
    }

    public sealed class ProfileMonitor
    {
        public string devicePath { get; set; }
        public int edidManufactureId { get; set; }
        public int edidProductCodeId { get; set; }
        public int connectorInstance { get; set; }
        public bool isInternal { get; set; }
        public string gdiName { get; set; }
        public string friendlyName { get; set; }
        public int? scalePercent { get; set; }
    }

    public sealed class Profile
    {
        public string name { get; set; }
        public string createdAt { get; set; }
        public int textScalePercent { get; set; }
        public List<ProfileMonitor> monitors { get; set; }
    }

    public sealed class ProfileFile
    {
        public int formatVersion { get; set; }
        public List<Profile> profiles { get; set; }
    }

    // 切换前捕获的状态，用于撤销。结构与 Profile 相同，因此撤销复用同一条应用路径。
    public sealed class Snapshot
    {
        public bool textScaleWasAbsent { get; set; }
        public Profile profile { get; set; }
    }

    public enum ApplyStatus
    {
        Success,
        Skipped,
        Failed
    }

    public sealed class ApplyItem
    {
        public ApplyStatus status;
        public string target;
        public string detail;
    }
}
