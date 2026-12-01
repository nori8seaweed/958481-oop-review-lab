using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace OopLab
{
    public class LabChecks : ScriptableObject
    {
        public static string ProjectRoot => Directory.GetParent(Application.dataPath).FullName;

        public bool HealthIsEncapsulated() => HealthIsEncapsulatedAt(ProjectRoot);
        public bool EnemyFamilyMatches() => EnemyFamilyMatchesAt(ProjectRoot);
        public bool BulletUsesInterface() => BulletUsesInterfaceAt(ProjectRoot);
        public bool OnlyHealthIsDamageable() => OnlyHealthIsDamageableAt(ProjectRoot);
        public bool ModernCSharpPresent() => ModernCSharpPresentAt(ProjectRoot);
        public bool DiagramVisibilityMatches() => DiagramVisibilityMatchesAt(ProjectRoot);
        public bool SequenceWiringMatches() => SequenceWiringMatchesAt(ProjectRoot);
        public bool PrinciplesHold() => PrinciplesHoldAt(ProjectRoot);
        public bool FlyingShooterIsComposition() => FlyingShooterIsCompositionAt(ProjectRoot);
        public bool HandInFilesExist() => HandInFilesExistAt(ProjectRoot);
        public bool ZipMatchesProject() => ZipMatchesProjectAt(ProjectRoot);

        public static bool HealthIsEncapsulatedAt(string root)
        {
            string health = ReadScript(root, "Health.cs");
            if (health == null)
                return false;
            return Has(health, @"private\s+set")
                && Has(health, @"\bTakeDamage\b")
                && !Has(health, @"\bpublic\s+int\s+health\b")
                && !File.Exists(Path.Combine(root, "Assets", "Scripts", "LeakyPlayer.cs"));
        }

        public static bool EnemyFamilyMatchesAt(string root)
        {
            string enemy = ReadScript(root, "Enemy.cs");
            string goblin = ReadScript(root, "Goblin.cs");
            string bat = ReadScript(root, "Bat.cs");
            if (enemy == null || goblin == null || bat == null)
                return false;
            return Has(enemy, @"\babstract\s+class\s+Enemy\b")
                && Has(enemy, @"\babstract\s+void\s+Attack\b")
                && Has(enemy, @"\bvirtual\s+void\s+OnSpotted\b")
                && Has(goblin, @"\bclass\s+Goblin\s*:\s*Enemy\b")
                && Has(goblin, @"\boverride\s+void\s+Attack\b")
                && Has(bat, @"\bclass\s+Bat\s*:\s*Enemy\b")
                && Has(bat, @"\boverride\s+void\s+OnSpotted\b");
        }

        public static bool BulletUsesInterfaceAt(string root)
        {
            string bullet = ReadScript(root, "Bullet.cs");
            if (bullet == null)
                return false;
            if (!Has(bullet, @"\bTryGetComponent\b") || !Has(bullet, @"\bTakeDamage\b"))
                return false;
            if (Has(bullet, @"\bGoblin\b") || Has(bullet, @"\bBat\b") || Has(bullet, @"\bCrate\b"))
                return false;
            return PrefabContainsScript(root, "Bullet.prefab", "Bullet.cs");
        }

        public static bool OnlyHealthIsDamageableAt(string root)
        {
            string health = ReadScript(root, "Health.cs");
            string enemy = ReadScript(root, "Enemy.cs");
            string face = ReadScript(root, "IDamageable.cs");
            if (health == null || enemy == null || face == null)
                return false;
            if (File.Exists(Path.Combine(root, "Assets", "Scripts", "Crate.cs")))
                return false;
            return Has(face, @"\binterface\s+IDamageable\b")
                && Has(health, @"\bclass\s+Health\b[^\{]*\bIDamageable\b")
                && !Has(enemy, @"\bclass\s+Enemy\b[^\{]*\bIDamageable\b")
                && SceneHasScriptOnObject(root, "Crate", "Health.cs");
        }

        public static bool ModernCSharpPresentAt(string root)
        {
            string health = ReadScript(root, "Health.cs");
            string bullet = ReadScript(root, "Bullet.cs");
            string damage = ReadScript(root, "DamageInfo.cs");
            string score = ReadScript(root, "ScoreKeeper.cs");
            if (health == null || bullet == null || damage == null || score == null)
                return false;
            return Has(health, @"private\s+set")
                && Has(health, @"Died\?\.Invoke")
                && Has(bullet, @"\bvar\s+hit\b")
                && Has(damage, @"\brecord\s+DamageInfo\b")
                && Has(score, @"\bswitch\b")
                && File.Exists(Path.Combine(root, "Assets", "Scripts", "IsExternalInit.cs"));
        }

        public static bool DiagramVisibilityMatchesAt(string root)
        {
            string health = ReadScript(root, "Health.cs");
            string enemy = ReadScript(root, "Enemy.cs");
            string goblin = ReadScript(root, "Goblin.cs");
            string bat = ReadScript(root, "Bat.cs");
            if (health == null || enemy == null || goblin == null || bat == null)
                return false;
            if (HasPublicField(goblin) || HasPublicField(bat))
                return false;
            return Has(health, @"\bprivate\b[\s\S]{0,80}\bmaxHealth\b")
                && Has(health, @"\bpublic\s+int\s+Current\b")
                && Has(health, @"private\s+set")
                && Has(enemy, @"\bprotected\s+int\s+damage\b")
                && Has(enemy, @"\babstract\s+void\s+Attack\b")
                && Has(enemy, @"\bvirtual\s+void\s+OnSpotted\b");
        }

        public static bool SequenceWiringMatchesAt(string root)
        {
            string shooter = ReadScript(root, "PlayerShooter.cs");
            string spawner = ReadScript(root, "BulletSpawner.cs");
            string bullet = ReadScript(root, "Bullet.cs");
            string health = ReadScript(root, "Health.cs");
            string flow = ReadScript(root, "GameFlow.cs");
            string scoreUi = ReadScript(root, "ScoreUI.cs");
            if (shooter == null || spawner == null || bullet == null || health == null || flow == null || scoreUi == null)
                return false;
            string scene = ReadText(Path.Combine(root, "Assets", "Scenes", "OopReview.unity"));
            return Has(shooter, @"\bSpawn\s*\(")
                && Has(spawner, @"\bInit\s*\(")
                && Has(bullet, @"\bTakeDamage\b")
                && Has(health, @"\bDied\b")
                && Has(flow, @"\+=")
                && Has(flow, @"-=")
                && Has(flow, @"\.Add\s*\(")
                && Has(scoreUi, @"\+=")
                && Has(scoreUi, @"-=")
                && Has(scoreUi, @"\bScoreChanged\b")
                && HasAssigned(scene, "playerHealth")
                && HasAssigned(scene, "enemyHealth");
        }

        public static bool PrinciplesHoldAt(string root)
        {
            if (File.Exists(ScriptPath(root, "ToFix/BadGameManager.cs")))
                return false;
            if (File.Exists(ScriptPath(root, "ToFix/DoorFactory.cs")))
                return false;
            string door = ReadScript(root, "Door.cs");
            string health = ReadScript(root, "Health.cs");
            if (door == null || health == null)
                return false;
            if (!Has(door, @"\bvoid\s+Open\s*\(") || Has(door, @"\bIDoorStrategy\b"))
                return false;
            if (!Has(health, @"\bMathf\.Max\b"))
                return false;
            foreach (string name in GradedScripts)
            {
                if (name == "Health.cs")
                    continue;
                string text = ReadScript(root, name);
                if (text != null && Has(text, @"\bMathf\.Max\b"))
                    return false;
            }
            return ReadScript(root, "PlayerMover.cs") != null
                && ReadScript(root, "PlayerShooter.cs") != null
                && ReadScript(root, "ScoreUI.cs") != null
                && ReadScript(root, "GameFlow.cs") != null;
        }

        public static bool FlyingShooterIsCompositionAt(string root)
        {
            if (File.Exists(ScriptPath(root, "FlyingShooter.cs")))
                return false;
            if (File.Exists(ScriptPath(root, "FlyingEnemy.cs")))
                return false;
            if (File.Exists(ScriptPath(root, "WalkingShooter.cs")))
                return false;
            return PrefabContainsScript(root, "FlyingShooter.prefab", "Health.cs")
                && PrefabContainsScript(root, "FlyingShooter.prefab", "PlayerShooter.cs")
                && PrefabContainsScript(root, "FlyingShooter.prefab", "FlyMover.cs");
        }

        public static bool ZipMatchesProjectAt(string root)
        {
            if (!HandInFilesExistAt(root))
                return false;
            string studentId = FirstLine(ReadText(Path.Combine(root, "Assets", "Submission", "README.txt")));
            foreach (char c in Path.GetInvalidFileNameChars())
                studentId = studentId.Replace(c, '_');
            string zipPath = Path.Combine(root, "Submissions", "958481_" + studentId + "_OopLab.zip");
            if (!File.Exists(zipPath))
                return false;
            var expected = new HashSet<string>(SubmissionPackager.AllowList());
            var actual = new HashSet<string>(SubmissionPackager.EntryNames(zipPath));
            if (!expected.SetEquals(actual))
                return false;
            foreach (string relative in expected)
            {
                if (relative.StartsWith("Library/", StringComparison.Ordinal)
                    || relative.StartsWith("Temp/", StringComparison.Ordinal)
                    || relative.StartsWith("Logs/", StringComparison.Ordinal))
                    return false;
            }
            return true;
        }

        public static bool HandInFilesExistAt(string root)
        {
            string readme = ReadText(Path.Combine(root, "Assets", "Submission", "README.txt"));
            if (string.IsNullOrWhiteSpace(FirstLine(readme)))
                return false;
            return ContainsToken(ReadText(Path.Combine(root, "Assets", "Submission", "design.mmd")), "classDiagram")
                && ContainsToken(ReadText(Path.Combine(root, "Assets", "Submission", "design.mmd")), "sequenceDiagram")
                && File.Exists(Path.Combine(root, "Assets", "Submission", "prompt.md"))
                && Has(ReadText(Path.Combine(root, "Assets", "Submission", "review.md")), @"\b(SRP|KISS|DRY|YAGNI)\b")
                && ContainsToken(ReadText(Path.Combine(root, "Assets", "Submission", "reverse.mmd")), "classDiagram");
        }

        public static readonly string[] GradedScripts =
        {
            "Health.cs", "DamageInfo.cs", "IDamageable.cs", "Enemy.cs", "Goblin.cs", "Bat.cs",
            "Bullet.cs", "BulletSpawner.cs", "PlayerMover.cs", "PlayerShooter.cs", "FlyMover.cs",
            "ScoreKeeper.cs", "ScoreUI.cs", "GameFlow.cs", "Door.cs", "HealthLabel.cs", "IsExternalInit.cs"
        };

        public static string ScriptPath(string root, string name)
        {
            return Path.Combine(root, "Assets", "Scripts", name.Replace('/', Path.DirectorySeparatorChar));
        }

        public static string ReadScript(string root, string name)
        {
            return StripComments(ReadText(ScriptPath(root, name)));
        }

        public static string ReadText(string path)
        {
            return File.Exists(path) ? File.ReadAllText(path) : null;
        }

        public static string FirstLine(string text)
        {
            if (string.IsNullOrEmpty(text))
                return "";
            int cut = text.IndexOfAny(new[] { '\r', '\n' });
            return (cut < 0 ? text : text.Substring(0, cut)).Trim();
        }

        public static string ReadGuid(string metaPath)
        {
            string text = ReadText(metaPath);
            if (text == null)
                return null;
            Match match = Regex.Match(text, @"guid:\s*([0-9a-fA-F]{32})");
            return match.Success ? match.Groups[1].Value : null;
        }

        static bool PrefabContainsScript(string root, string prefabName, string scriptName)
        {
            string guid = ReadGuid(ScriptPath(root, scriptName) + ".meta");
            string prefab = ReadText(Path.Combine(root, "Assets", "Prefabs", prefabName));
            return guid != null && prefab != null && prefab.IndexOf(guid, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        static bool SceneHasScriptOnObject(string root, string objectName, string scriptName)
        {
            string guid = ReadGuid(ScriptPath(root, scriptName) + ".meta");
            string scene = ReadText(Path.Combine(root, "Assets", "Scenes", "OopReview.unity"));
            if (guid == null || scene == null)
                return false;
            return ObjectHasScript(scene, objectName, guid);
        }

        public static bool ObjectHasScript(string yaml, string objectName, string guid)
        {
            var names = new Dictionary<string, string>();
            string[] blocks = Regex.Split(yaml, @"(?=^--- )", RegexOptions.Multiline);
            foreach (string block in blocks)
            {
                Match id = Regex.Match(block, @"&(\d+)");
                Match name = Regex.Match(block, @"m_Name:\s*(.+)");
                if (id.Success && name.Success && block.Contains("GameObject:"))
                    names[id.Groups[1].Value] = name.Groups[1].Value.Trim();
            }
            foreach (string block in blocks)
            {
                if (!block.Contains("MonoBehaviour:"))
                    continue;
                Match owner = Regex.Match(block, @"m_GameObject:\s*\{fileID:\s*(\d+)");
                Match script = Regex.Match(block, @"m_Script:.*guid:\s*([0-9a-fA-F]{32})");
                if (!owner.Success || !script.Success)
                    continue;
                if (!string.Equals(script.Groups[1].Value, guid, StringComparison.OrdinalIgnoreCase))
                    continue;
                if (names.TryGetValue(owner.Groups[1].Value, out string found)
                    && string.Equals(found, objectName, StringComparison.Ordinal))
                    return true;
            }
            return false;
        }

        static bool HasAssigned(string scene, string propertyName)
        {
            if (scene == null)
                return false;
            Match match = Regex.Match(scene, propertyName + @":\s*\{fileID:\s*(\d+)");
            return match.Success && match.Groups[1].Value != "0";
        }

        static bool HasPublicField(string source)
        {
            return Has(source, @"\bpublic\s+(?:int|float|string|bool)\s+\w+\s*;");
        }

        static bool ContainsToken(string text, string token)
        {
            return text != null && text.IndexOf(token, StringComparison.Ordinal) >= 0;
        }

        public static bool Has(string text, string pattern)
        {
            return text != null && Regex.IsMatch(text, pattern);
        }

        public static string StripComments(string source)
        {
            if (source == null)
                return null;
            var builder = new StringBuilder(source.Length);
            bool line = false;
            bool block = false;
            for (int i = 0; i < source.Length; i++)
            {
                char c = source[i];
                char next = i + 1 < source.Length ? source[i + 1] : '\0';
                if (line)
                {
                    if (c == '\n')
                    {
                        line = false;
                        builder.Append(c);
                    }
                    continue;
                }
                if (block)
                {
                    if (c == '*' && next == '/')
                    {
                        block = false;
                        i++;
                    }
                    continue;
                }
                if (c == '/' && next == '/')
                {
                    line = true;
                    i++;
                    continue;
                }
                if (c == '/' && next == '*')
                {
                    block = true;
                    i++;
                    continue;
                }
                builder.Append(c);
            }
            return builder.ToString();
        }
    }
}
