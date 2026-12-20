using System;
using System.Drawing;
using System.IO;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace TramMa
{
    internal sealed class WorkRules
    {
        public const int MaxLength = 2000;
        public string Pc { get; set; }
        public string Code { get; set; }

        public static WorkRules Load(string path)
        {
            try
            {
                var json = new JavaScriptSerializer { MaxJsonLength = 50000 };
                var rules = json.Deserialize<WorkRules>(File.ReadAllText(path)) ?? new WorkRules();
                return new WorkRules { Pc = Clean(rules.Pc), Code = Clean(rules.Code) };
            }
            catch (FileNotFoundException) { return new WorkRules(); }
            catch (DirectoryNotFoundException) { return new WorkRules(); }
        }

        public void Save(string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                var rules = new WorkRules { Pc = Clean(Pc), Code = Clean(Code) };
                File.WriteAllText(temp, new JavaScriptSerializer().Serialize(rules));
                if (File.Exists(path)) File.Replace(temp, path, null);
                else File.Move(temp, path);
            }
            finally { File.Delete(temp); }
        }

        static string Clean(string value)
        {
            value = (value ?? "").Trim();
            return value.Length <= MaxLength ? value : value.Substring(0, MaxLength);
        }

        public static string ForPrompt(string rules)
        {
            if (String.IsNullOrWhiteSpace(rules)) return "";
            return "\n\nThe user saved these work preferences. Apply relevant preferences as defaults. " +
                "The current request and the app's operating limits take precedence. Preferences grant no new actions or approval.\n" +
                new JavaScriptSerializer().Serialize(Clean(rules));
        }
    }
}
