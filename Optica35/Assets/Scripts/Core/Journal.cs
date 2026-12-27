using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace FocusLab
{
    public sealed class Journal
    {
        public Bench Saved;
        public int Completed;
        public bool Sound = true;
        public int SavedMission = -1;
        public readonly string FileName;
        public string Warning = "";

        public Journal(string folder)
        {
            FileName = Path.Combine(folder, "journal-v1.txt");
            try
            {
                if (!File.Exists(FileName)) return;
                string[] a = File.ReadAllText(FileName).Trim().Split('|');
                if (a.Length != 9 || a[0] != "focus1") throw new FormatException();
                int[] v = new int[8];
                for (int i = 0; i < v.Length; i++) v[i] = int.Parse(a[i+1], CultureInfo.InvariantCulture);
                var b = new Bench { Kind = (Element)v[4], ObjectX = v[5], ElementX = v[6], Focal = v[7] };
                if (v[0] < 0 || v[0] > 7 || v[1] < 0 || v[1] > 1 || v[2] < 0 || v[2] > 1 ||
                    v[3] < -1 || v[3] > 2 || !b.Valid()) throw new FormatException();
                Completed = v[0]; Sound = v[1] == 1; SavedMission = v[3];
                if (v[2] == 1) Saved = b;
            }
            catch (Exception) { Warning = "Не удалось прочитать журнал. Доступен новый опыт."; }
        }
        public bool Write()
        {
            Bench b = Saved ?? new Bench();
            string record = string.Join("|", new string[] { "focus1", Completed.ToString(), Sound ? "1" : "0",
                Saved == null ? "0" : "1", SavedMission.ToString(), ((int)b.Kind).ToString(),
                b.ObjectX.ToString(), b.ElementX.ToString(), b.Focal.ToString() });
            string temp = FileName + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FileName));
                File.WriteAllText(temp, record, new UTF8Encoding(false));
                if (File.Exists(FileName)) File.Replace(temp, FileName, null);
                else File.Move(temp, FileName);
                Warning = ""; return true;
            }
            catch (Exception) { Warning = "Запись на диск не удалась. Проверьте доступ к папке."; return false; }
            finally { try { if (File.Exists(temp)) File.Delete(temp); } catch (IOException) { } }
        }
    }
}
