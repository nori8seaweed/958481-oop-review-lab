using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace OopLab
{
    public static class SubmissionPackager
    {
        public static readonly string[] ExtraFiles =
        {
            "Assets/Scenes/OopReview.unity",
            "Assets/Scenes/OopReview.unity.meta",
            "Assets/Prefabs/Bullet.prefab",
            "Assets/Prefabs/Bullet.prefab.meta",
            "Assets/Prefabs/FlyingShooter.prefab",
            "Assets/Prefabs/FlyingShooter.prefab.meta",
            "Assets/Submission/README.txt",
            "Assets/Submission/design.mmd",
            "Assets/Submission/prompt.md",
            "Assets/Submission/review.md",
            "Assets/Submission/reverse.mmd"
        };

        public static List<string> AllowList()
        {
            var list = new List<string>();
            foreach (string script in LabChecks.GradedScripts)
            {
                string path = "Assets/Scripts/" + script.Replace('\\', '/');
                list.Add(path);
                list.Add(path + ".meta");
            }
            list.AddRange(ExtraFiles);
            return list;
        }

        [MenuItem("OOP Lab/Export assignment zip")]
        public static void ExportFromMenu()
        {
            string zip = Export(LabChecks.ProjectRoot);
            if (zip == null)
                EditorUtility.DisplayDialog("OOP Lab", "Write your student id on the first line of Assets/Submission/README.txt, then finish the scripts.", "OK");
            else
                EditorUtility.RevealInFinder(zip);
        }

        public static string Export(string root)
        {
            string readme = LabChecks.ReadText(Path.Combine(root, "Assets", "Submission", "README.txt"));
            string studentId = LabChecks.FirstLine(readme);
            if (studentId.Length == 0)
                return null;
            foreach (char c in Path.GetInvalidFileNameChars())
                studentId = studentId.Replace(c, '_');

            string folder = Path.Combine(root, "Submissions");
            Directory.CreateDirectory(folder);
            string zipPath = Path.Combine(folder, "958481_" + studentId + "_OopLab.zip");
            if (File.Exists(zipPath))
                File.Delete(zipPath);

            var missing = new List<string>();
            using (ZipArchive zip = ZipFile.Open(zipPath, ZipArchiveMode.Create))
            {
                foreach (string relative in AllowList())
                {
                    string source = Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar));
                    if (!File.Exists(source))
                    {
                        missing.Add(relative);
                        continue;
                    }
                    zip.CreateEntryFromFile(source, relative.Replace('\\', '/'), System.IO.Compression.CompressionLevel.Optimal);
                }
            }
            if (missing.Count > 0)
            {
                File.Delete(zipPath);
                Debug.LogError("Assignment zip is missing " + string.Join(", ", missing));
                return null;
            }
            WriteChecks(root, studentId, folder);
            return zipPath;
        }

        static void WriteChecks(string root, string studentId, string folder)
        {
            var report = new StringBuilder();
            report.AppendLine("studentId=" + studentId);
            report.AppendLine("HealthIsEncapsulated=" + LabChecks.HealthIsEncapsulatedAt(root));
            report.AppendLine("EnemyFamilyMatches=" + LabChecks.EnemyFamilyMatchesAt(root));
            report.AppendLine("BulletUsesInterface=" + LabChecks.BulletUsesInterfaceAt(root));
            report.AppendLine("OnlyHealthIsDamageable=" + LabChecks.OnlyHealthIsDamageableAt(root));
            report.AppendLine("ModernCSharpPresent=" + LabChecks.ModernCSharpPresentAt(root));
            report.AppendLine("DiagramVisibilityMatches=" + LabChecks.DiagramVisibilityMatchesAt(root));
            report.AppendLine("SequenceWiringMatches=" + LabChecks.SequenceWiringMatchesAt(root));
            report.AppendLine("PrinciplesHold=" + LabChecks.PrinciplesHoldAt(root));
            report.AppendLine("FlyingShooterIsComposition=" + LabChecks.FlyingShooterIsCompositionAt(root));
            report.AppendLine("HandInFilesExist=" + LabChecks.HandInFilesExistAt(root));
            report.AppendLine("ZipMatchesProject=" + LabChecks.ZipMatchesProjectAt(root));
            File.WriteAllText(Path.Combine(folder, "958481_" + studentId + "_OopLab-checks.txt"), report.ToString());
        }

        public static List<string> EntryNames(string zipPath)
        {
            var names = new List<string>();
            using (ZipArchive zip = ZipFile.OpenRead(zipPath))
            {
                foreach (ZipArchiveEntry entry in zip.Entries)
                    names.Add(entry.FullName.Replace('\\', '/'));
            }
            names.Sort(StringComparer.Ordinal);
            return names;
        }
    }
}
