using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace DpiProfileSwitch
{
    internal sealed class ProfileStore
    {
        const int FormatVersion = 1;

        readonly string directory;
        readonly string path;
        readonly string backupPath;
        readonly JavaScriptSerializer serializer = new JavaScriptSerializer();

        internal ProfileStore()
        {
            directory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DpiProfileSwitch");
            path = Path.Combine(directory, "profiles.json");
            backupPath = Path.Combine(directory, "profiles.json.bak");
        }

        internal string FilePath
        {
            get { return path; }
        }

        internal ProfileFile Load(out string warning)
        {
            warning = null;
            ProfileFile empty = new ProfileFile();
            empty.formatVersion = FormatVersion;
            empty.profiles = new List<Profile>();

            if (!File.Exists(path))
            {
                return empty;
            }

            string json;
            try
            {
                json = File.ReadAllText(path, Encoding.UTF8);
            }
            catch (Exception ex)
            {
                warning = "读取配置文件失败，已按空配置启动：" + ex.Message;
                return empty;
            }

            try
            {
                ProfileFile file = serializer.Deserialize<ProfileFile>(json);
                if (file == null)
                {
                    throw new InvalidOperationException("文件内容为空");
                }
                if (file.profiles == null)
                {
                    file.profiles = new List<Profile>();
                }
                if (file.formatVersion <= 0)
                {
                    file.formatVersion = FormatVersion;
                }
                return file;
            }
            catch (Exception ex)
            {
                string corrupt = Path.Combine(directory,
                    "profiles.json.corrupt-" + DateTime.Now.ToString("yyyyMMddHHmmss"));
                try
                {
                    File.Move(path, corrupt);
                }
                catch (Exception)
                {
                }
                warning = "配置文件已损坏，已改名为 " + Path.GetFileName(corrupt)
                    + " 并从空配置开始（" + ex.Message + "）";
                return empty;
            }
        }

        internal void Save(ProfileFile file)
        {
            if (!Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }
            file.formatVersion = FormatVersion;

            string temp = path + ".tmp";
            File.WriteAllText(temp, serializer.Serialize(file), new UTF8Encoding(false));
            if (File.Exists(path))
            {
                File.Copy(path, backupPath, true);
                File.Delete(path);
            }
            File.Move(temp, path);
        }
    }
}
