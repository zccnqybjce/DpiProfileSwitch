using System;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32;

namespace DpiProfileSwitch
{
    internal static class TextScaleService
    {
        const string KeyPath = @"SOFTWARE\Microsoft\Accessibility";
        const string ValueName = "TextScaleFactor";

        internal const int MinPercent = 100;
        internal const int MaxPercent = 225;

        const string RuntimeClassName = "Windows.UI.ViewManagement.Core.UISettingsController";

        static readonly Guid IID_IUnknown = new Guid("00000000-0000-0000-0000-000000000000");
        static readonly Guid IID_IInspectable = new Guid("00000000-0000-0000-C000-000000000046");
        static readonly Guid IID_IAsyncInfo = new Guid("00000036-0000-0000-C000-000000000046");
        static readonly Guid IID_Statics = new Guid("eb3c68cc-c220-578c-8119-7db324ed26a6");

        // 槽位来自 DISPLAY-API-NOTES.md 第 2.1 节的实测结果，IID 之外的部分只能硬编码。
        const int SlotRequestDefaultAsync = 6;
        const int SlotGetStatus = 7;
        const int SlotGetResults = 8;
        const int SlotSetTextScaleFactor = 10;

        [DllImport("combase.dll", CharSet = CharSet.Unicode)]
        static extern int WindowsCreateString(string src, int len, out IntPtr hstr);

        [DllImport("combase.dll")]
        static extern int WindowsDeleteString(IntPtr hstr);

        [DllImport("combase.dll")]
        static extern int RoGetActivationFactory(IntPtr hstr, ref Guid iid, out IntPtr factory);

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        delegate int QueryInterfaceDel(IntPtr self, ref Guid iid, out IntPtr ppv);

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        delegate int GetIidsDel(IntPtr self, out uint count, out IntPtr iids);

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        delegate int RequestDefaultAsyncDel(IntPtr self, out IntPtr op);

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        delegate int GetStatusDel(IntPtr self, out int status);

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        delegate int GetResultsDel(IntPtr self, out IntPtr result);

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        delegate int SetTextScaleFactorDel(IntPtr self, double value);

        static IntPtr Slot(IntPtr obj, int index)
        {
            IntPtr vtable = Marshal.ReadIntPtr(obj);
            return Marshal.ReadIntPtr(vtable, index * IntPtr.Size);
        }

        static int QueryInterface(IntPtr obj, Guid iid, out IntPtr ppv)
        {
            QueryInterfaceDel fn = (QueryInterfaceDel)Marshal.GetDelegateForFunctionPointer(Slot(obj, 0), typeof(QueryInterfaceDel));
            return fn(obj, ref iid, out ppv);
        }

        static Guid[] GetIids(IntPtr obj)
        {
            GetIidsDel fn = (GetIidsDel)Marshal.GetDelegateForFunctionPointer(Slot(obj, 3), typeof(GetIidsDel));
            uint count;
            IntPtr array;
            int hr = fn(obj, out count, out array);
            if (hr != 0)
            {
                throw new InvalidOperationException("GetIids 失败，hr=0x" + hr.ToString("X8"));
            }
            Guid[] result = new Guid[count];
            for (uint i = 0; i < count; i++)
            {
                byte[] raw = new byte[16];
                Marshal.Copy(new IntPtr(array.ToInt64() + (long)i * 16), raw, 0, 16);
                result[i] = new Guid(raw);
            }
            return result;
        }

        static bool TryPickInterfaceIid(IntPtr obj, Guid exclude, out Guid iid)
        {
            iid = Guid.Empty;
            Guid[] iids = GetIids(obj);
            foreach (Guid candidate in iids)
            {
                if (candidate == IID_IUnknown || candidate == IID_IInspectable || candidate == exclude)
                {
                    continue;
                }
                iid = candidate;
                return true;
            }
            return false;
        }

        internal static bool TryRead(out int percent, out bool valuePresent)
        {
            percent = MinPercent;
            valuePresent = false;

            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(KeyPath, false))
            {
                if (key == null)
                {
                    return true;
                }
                object raw = key.GetValue(ValueName, null);
                if (raw == null)
                {
                    return true;
                }
                try
                {
                    percent = Convert.ToInt32(raw);
                    valuePresent = true;
                    return true;
                }
                catch (Exception)
                {
                    return false;
                }
            }
        }

        static bool TryWriteRegistry(int percent)
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(KeyPath))
            {
                if (key == null)
                {
                    return false;
                }
                key.SetValue(ValueName, percent, RegistryValueKind.DWord);
                return true;
            }
        }

        internal static void TryDeleteValue()
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(KeyPath, true))
            {
                if (key == null)
                {
                    return;
                }
                key.DeleteValue(ValueName, false);
            }
        }

        internal static bool TryApply(int percent, out bool liveApplied, out string detail)
        {
            liveApplied = false;
            detail = string.Empty;

            if (percent < MinPercent || percent > MaxPercent)
            {
                detail = string.Format("文本大小 {0}% 超出范围 {1}–{2}", percent, MinPercent, MaxPercent);
                return false;
            }

            int hr;
            bool live = TrySetLive(percent, out hr);

            int actual;
            bool present;
            if (!TryRead(out actual, out present))
            {
                detail = "读取文本大小失败";
                return false;
            }
            if (live && actual == percent)
            {
                liveApplied = true;
                detail = "已生效，运行中的程序立即更新";
                return true;
            }

            if (!TryWriteRegistry(percent))
            {
                detail = "写入注册表失败";
                return false;
            }
            if (!TryRead(out actual, out present) || actual != percent)
            {
                detail = "写入后回读不一致（" + actual + "%）";
                return false;
            }

            detail = live
                ? "接口返回成功但回读不一致；已改写注册表，部分程序需重新打开或注销后生效"
                : string.Format("即时生效接口不可用（hr=0x{0:X8}），仅写入注册表；部分程序需重新打开或注销后生效", hr);
            return true;
        }

        static bool TrySetLive(int percent, out int hr)
        {
            hr = 0;
            IntPtr className = IntPtr.Zero;
            try
            {
                hr = WindowsCreateString(RuntimeClassName, RuntimeClassName.Length, out className);
                if (hr != 0)
                {
                    return false;
                }

                Guid inspectable = IID_IInspectable;
                IntPtr factory;
                hr = RoGetActivationFactory(className, ref inspectable, out factory);
                if (hr != 0 || factory == IntPtr.Zero)
                {
                    return false;
                }

                IntPtr statics;
                hr = QueryInterface(factory, IID_Statics, out statics);
                Marshal.Release(factory);
                if (hr != 0 || statics == IntPtr.Zero)
                {
                    return false;
                }

                IntPtr operation;
                RequestDefaultAsyncDel request = (RequestDefaultAsyncDel)Marshal.GetDelegateForFunctionPointer(
                    Slot(statics, SlotRequestDefaultAsync), typeof(RequestDefaultAsyncDel));
                hr = request(statics, out operation);
                Marshal.Release(statics);
                if (hr != 0 || operation == IntPtr.Zero)
                {
                    if (hr == 0)
                    {
                        hr = -1;
                    }
                    return false;
                }

                IntPtr asyncInfo;
                hr = QueryInterface(operation, IID_IAsyncInfo, out asyncInfo);
                if (hr != 0 || asyncInfo == IntPtr.Zero)
                {
                    Marshal.Release(operation);
                    return false;
                }

                GetStatusDel getStatus = (GetStatusDel)Marshal.GetDelegateForFunctionPointer(
                    Slot(asyncInfo, SlotGetStatus), typeof(GetStatusDel));
                int status = 0;
                for (int i = 0; i < 200; i++)
                {
                    int statusHr = getStatus(asyncInfo, out status);
                    if (statusHr != 0)
                    {
                        hr = statusHr;
                        Marshal.Release(asyncInfo);
                        Marshal.Release(operation);
                        return false;
                    }
                    if (status != 0)
                    {
                        break;
                    }
                    Thread.Sleep(50);
                }
                Marshal.Release(asyncInfo);
                if (status != 1)
                {
                    hr = -2;
                    Marshal.Release(operation);
                    return false;
                }

                Guid operationIid;
                if (!TryPickInterfaceIid(operation, IID_IAsyncInfo, out operationIid))
                {
                    hr = -3;
                    Marshal.Release(operation);
                    return false;
                }

                IntPtr typedOperation;
                hr = QueryInterface(operation, operationIid, out typedOperation);
                Marshal.Release(operation);
                if (hr != 0 || typedOperation == IntPtr.Zero)
                {
                    return false;
                }

                IntPtr controller;
                GetResultsDel getResults = (GetResultsDel)Marshal.GetDelegateForFunctionPointer(
                    Slot(typedOperation, SlotGetResults), typeof(GetResultsDel));
                hr = getResults(typedOperation, out controller);
                Marshal.Release(typedOperation);
                if (hr != 0 || controller == IntPtr.Zero)
                {
                    if (hr == 0)
                    {
                        hr = -4;
                    }
                    return false;
                }

                Guid controllerIid;
                if (!TryPickInterfaceIid(controller, Guid.Empty, out controllerIid))
                {
                    hr = -5;
                    Marshal.Release(controller);
                    return false;
                }

                IntPtr controllerInterface;
                hr = QueryInterface(controller, controllerIid, out controllerInterface);
                Marshal.Release(controller);
                if (hr != 0 || controllerInterface == IntPtr.Zero)
                {
                    return false;
                }

                SetTextScaleFactorDel setFactor = (SetTextScaleFactorDel)Marshal.GetDelegateForFunctionPointer(
                    Slot(controllerInterface, SlotSetTextScaleFactor), typeof(SetTextScaleFactorDel));
                // 系统按 trunc(value × 100) 取整，加 0.5 偏移避免掉 1%。
                hr = setFactor(controllerInterface, (percent + 0.5) / 100.0);
                Marshal.Release(controllerInterface);
                return hr == 0;
            }
            catch (Exception ex)
            {
                hr = ex.HResult;
                return false;
            }
            finally
            {
                if (className != IntPtr.Zero)
                {
                    WindowsDeleteString(className);
                }
            }
        }
    }
}
