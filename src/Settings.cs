using System;
using System.IO;
using System.Text;

namespace ViciontTems
{
    internal sealed class Settings
    {
        public bool Enabled = true;
        public readonly bool[] Selected = Array.ConvertAll(Shortcut.All, s => s.Default);

        public static Settings Read(string path)
        {
            var result = new Settings();
            if (!File.Exists(path)) return result;
            foreach (string line in File.ReadAllLines(path))
            {
                int split = line.IndexOf('=');
                if (split < 1) continue;
                string id = line.Substring(0, split);
                string value = line.Substring(split + 1);
                if (value != "0" && value != "1") continue;
                if (id == "Activa") result.Enabled = value == "1";
                else
                {
                    int i = Array.FindIndex(Shortcut.All, s => s.Combination == id);
                    if (i >= 0) result.Selected[i] = value == "1";
                }
            }
            return result;
        }

        public string Serialize()
        {
            var text = new StringBuilder();
            text.Append("Activa=").AppendLine(Enabled ? "1" : "0");
            for (int i = 0; i < Selected.Length; ++i)
                text.Append(Shortcut.All[i].Combination).Append('=').AppendLine(Selected[i] ? "1" : "0");
            return text.ToString();
        }

        public static void Write(string path, string content)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temp = path + ".tmp";
            File.WriteAllText(temp, content, Encoding.UTF8);
            if (File.Exists(path)) File.Replace(temp, path, null);
            else File.Move(temp, path);
        }

        public static bool FileError(Exception ex)
        {
            return ex is IOException || ex is UnauthorizedAccessException ||
                   ex is System.Security.SecurityException || ex is NotSupportedException;
        }
    }
}
