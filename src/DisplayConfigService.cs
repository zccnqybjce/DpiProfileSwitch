using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace DpiProfileSwitch
{
    internal static class DisplayConfigService
    {
        internal static readonly int[] DpiVals = { 100, 125, 150, 175, 200, 225, 250, 300, 350, 400, 450, 500 };

        const uint QDC_ONLY_ACTIVE_PATHS = 0x2;
        const int ERROR_INSUFFICIENT_BUFFER = 122;
        const int ModeBufferStride = 128;

        const int GET_SOURCE_NAME = 1;
        const int GET_TARGET_NAME = 2;
        const int GET_DPI_SCALE = -3;
        const int SET_DPI_SCALE = -4;

        const uint OUTPUT_TECHNOLOGY_INTERNAL = 0x80000000;

        internal static void AssertStructSizes()
        {
            CheckSize(typeof(DISPLAYCONFIG_PATH_INFO), 72);
            CheckSize(typeof(DISPLAYCONFIG_SOURCE_DEVICE_NAME), 84);
            CheckSize(typeof(DISPLAYCONFIG_TARGET_DEVICE_NAME), 420);
            CheckSize(typeof(DISPLAYCONFIG_SOURCE_DPI_SCALE_GET), 32);
            CheckSize(typeof(DISPLAYCONFIG_SOURCE_DPI_SCALE_SET), 24);
        }

        static void CheckSize(Type t, int expected)
        {
            int actual = Marshal.SizeOf(t);
            if (actual != expected)
            {
                throw new InvalidOperationException(string.Format(
                    "结构体尺寸不符：{0} 期望 {1}，实际 {2}", t.Name, expected, actual));
            }
        }

        internal static bool TryEnumerate(out List<MonitorInfo> monitors, out int win32Error)
        {
            monitors = new List<MonitorInfo>();
            win32Error = 0;

            for (int attempt = 0; attempt < 3; attempt++)
            {
                uint pathCount;
                uint modeCount;
                int rc = NativeMethods.GetDisplayConfigBufferSizes(QDC_ONLY_ACTIVE_PATHS, out pathCount, out modeCount);
                if (rc != 0)
                {
                    win32Error = rc;
                    return false;
                }
                if (pathCount == 0)
                {
                    return true;
                }

                DISPLAYCONFIG_PATH_INFO[] paths = new DISPLAYCONFIG_PATH_INFO[pathCount];
                byte[] modes = new byte[(int)Math.Max(modeCount, 1) * ModeBufferStride];
                uint pathsInOut = pathCount;
                uint modesInOut = modeCount;

                rc = NativeMethods.QueryDisplayConfig(QDC_ONLY_ACTIVE_PATHS, ref pathsInOut, paths, ref modesInOut, modes, IntPtr.Zero);
                if (rc == ERROR_INSUFFICIENT_BUFFER)
                {
                    continue;
                }
                if (rc != 0)
                {
                    win32Error = rc;
                    return false;
                }

                for (int i = 0; i < (int)pathsInOut; i++)
                {
                    MonitorInfo info;
                    if (TryBuild(paths[i], out info))
                    {
                        monitors.Add(info);
                    }
                }

                RemoveDuplicateSources(monitors);
                FillResolutions(monitors);
                return true;
            }

            win32Error = ERROR_INSUFFICIENT_BUFFER;
            return false;
        }

        static bool TryBuild(DISPLAYCONFIG_PATH_INFO path, out MonitorInfo info)
        {
            info = null;

            DISPLAYCONFIG_SOURCE_DEVICE_NAME sourceName = new DISPLAYCONFIG_SOURCE_DEVICE_NAME();
            sourceName.header.type = GET_SOURCE_NAME;
            sourceName.header.size = (uint)Marshal.SizeOf(typeof(DISPLAYCONFIG_SOURCE_DEVICE_NAME));
            sourceName.header.adapterId = path.adapterId;
            sourceName.header.id = path.sourceId;
            if (NativeMethods.DisplayConfigGetDeviceInfo(ref sourceName) != 0)
            {
                return false;
            }

            DISPLAYCONFIG_TARGET_DEVICE_NAME targetName = new DISPLAYCONFIG_TARGET_DEVICE_NAME();
            targetName.header.type = GET_TARGET_NAME;
            targetName.header.size = (uint)Marshal.SizeOf(typeof(DISPLAYCONFIG_TARGET_DEVICE_NAME));
            targetName.header.adapterId = path.targetAdapterId;
            targetName.header.id = path.targetId;
            if (NativeMethods.DisplayConfigGetDeviceInfo(ref targetName) != 0)
            {
                return false;
            }

            MonitorInfo mi = new MonitorInfo();
            mi.SourceAdapterId = path.adapterId;
            mi.SourceId = path.sourceId;
            mi.GdiName = sourceName.viewGdiDeviceName;
            mi.DevicePath = targetName.monitorDevicePath;
            mi.FriendlyName = targetName.monitorFriendlyDeviceName;
            mi.EdidManufactureId = targetName.edidManufactureId;
            mi.EdidProductCodeId = targetName.edidProductCodeId;
            mi.ConnectorInstance = targetName.connectorInstance;
            mi.OutputTechnology = targetName.outputTechnology;
            mi.IsInternal = targetName.outputTechnology == OUTPUT_TECHNOLOGY_INTERNAL;

            int min;
            int cur;
            int max;
            int err;
            if (TryGetScale(path.adapterId, path.sourceId, out min, out cur, out max, out err))
            {
                mi.ScaleReadable = true;
                mi.MinScaleRel = min;
                mi.CurScaleRel = cur;
                mi.MaxScaleRel = max;
                mi.RecommendedIndex = -min;
                mi.ScalePercent = PercentFromRel(mi.RecommendedIndex, cur);
                mi.MinPercent = PercentFromRel(mi.RecommendedIndex, min);
                mi.MaxPercent = PercentFromRel(mi.RecommendedIndex, max);
            }

            info = mi;
            return true;
        }

        internal static bool TryGetScale(LUID adapterId, uint sourceId, out int minScaleRel, out int curScaleRel, out int maxScaleRel, out int win32Error)
        {
            minScaleRel = 0;
            curScaleRel = 0;
            maxScaleRel = 0;

            DISPLAYCONFIG_SOURCE_DPI_SCALE_GET packet = new DISPLAYCONFIG_SOURCE_DPI_SCALE_GET();
            packet.header.type = GET_DPI_SCALE;
            packet.header.size = (uint)Marshal.SizeOf(typeof(DISPLAYCONFIG_SOURCE_DPI_SCALE_GET));
            packet.header.adapterId = adapterId;
            packet.header.id = sourceId;

            win32Error = NativeMethods.DisplayConfigGetDeviceInfo(ref packet);
            if (win32Error != 0)
            {
                return false;
            }

            minScaleRel = packet.minScaleRel;
            curScaleRel = packet.curScaleRel;
            maxScaleRel = packet.maxScaleRel;
            return true;
        }

        internal static bool TrySetScale(MonitorInfo monitor, int targetPercent, out int win32Error)
        {
            win32Error = 0;

            int targetIndex = Array.IndexOf(DpiVals, targetPercent);
            if (targetIndex < 0)
            {
                win32Error = -1;
                return false;
            }
            if (!monitor.ScaleReadable)
            {
                win32Error = -3;
                return false;
            }

            int scaleRel = targetIndex - monitor.RecommendedIndex;
            if (scaleRel < monitor.MinScaleRel || scaleRel > monitor.MaxScaleRel)
            {
                win32Error = -2;
                return false;
            }

            DISPLAYCONFIG_SOURCE_DPI_SCALE_SET packet = new DISPLAYCONFIG_SOURCE_DPI_SCALE_SET();
            packet.header.type = SET_DPI_SCALE;
            packet.header.size = (uint)Marshal.SizeOf(typeof(DISPLAYCONFIG_SOURCE_DPI_SCALE_SET));
            packet.header.adapterId = monitor.SourceAdapterId;
            packet.header.id = monitor.SourceId;
            packet.scaleRel = scaleRel;

            win32Error = NativeMethods.DisplayConfigSetDeviceInfo(ref packet);
            return win32Error == 0;
        }

        internal static int? PercentFromRel(int recommendedIndex, int scaleRel)
        {
            int index = recommendedIndex + scaleRel;
            if (index < 0 || index >= DpiVals.Length)
            {
                return null;
            }
            return DpiVals[index];
        }

        static void RemoveDuplicateSources(List<MonitorInfo> monitors)
        {
            List<MonitorInfo> unique = new List<MonitorInfo>();
            foreach (MonitorInfo candidate in monitors)
            {
                bool duplicate = false;
                foreach (MonitorInfo kept in unique)
                {
                    if (kept.SourceAdapterId.LowPart == candidate.SourceAdapterId.LowPart
                        && kept.SourceAdapterId.HighPart == candidate.SourceAdapterId.HighPart
                        && kept.SourceId == candidate.SourceId)
                    {
                        duplicate = true;
                        break;
                    }
                }
                if (!duplicate)
                {
                    unique.Add(candidate);
                }
            }
            monitors.Clear();
            monitors.AddRange(unique);
        }

        static void FillResolutions(List<MonitorInfo> monitors)
        {
            Screen[] screens = Screen.AllScreens;
            foreach (MonitorInfo monitor in monitors)
            {
                if (string.IsNullOrEmpty(monitor.GdiName))
                {
                    continue;
                }
                foreach (Screen screen in screens)
                {
                    if (string.Equals(screen.DeviceName, monitor.GdiName, StringComparison.OrdinalIgnoreCase))
                    {
                        monitor.Width = screen.Bounds.Width;
                        monitor.Height = screen.Bounds.Height;
                        break;
                    }
                }
            }
        }
    }
}
