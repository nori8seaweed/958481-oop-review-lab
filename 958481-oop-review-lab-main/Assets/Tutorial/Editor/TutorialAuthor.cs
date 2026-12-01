using System;
using System.Collections.Generic;
using System.IO;
using Unity.Tutorials.Editor;
using Unity.Tutorials.Editor.Paragraphs;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OopLab
{
    public static class TutorialAuthor
    {
        const string ContentFolder = "Assets/Tutorial/Content";

        static string FixtureRoot => Path.GetFullPath(Path.Combine(LabChecks.ProjectRoot, "..", "instructor", "Fixtures"));

        struct Step
        {
            public string Id;
            public string Title;
            public string Body;
            public string Instruction;
            public string Sample;
            public string Check;
        }

        [MenuItem("OOP Lab/Build tutorials")]
        public static void BuildFromMenu()
        {
            if (BuildTutorials())
                Debug.Log("OOP Lab tutorials rebuilt.");
        }

        public static void BuildAndProve()
        {
            string reportPath = Path.Combine(LabChecks.ProjectRoot, "Submissions", "prove-result.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(reportPath));
            try
            {
                if (!BuildTutorials())
                    throw new InvalidOperationException("Instructor fixtures are missing.");
                var failures = new List<string>();
                Prove(failures);
                if (failures.Count > 0)
                {
                    File.WriteAllText(reportPath, "NOT VERIFIED\n" + string.Join("\n", failures));
                    Debug.LogError(File.ReadAllText(reportPath));
                    EditorApplication.Exit(1);
                    return;
                }
                File.WriteAllText(reportPath, "VERIFIED\n");
                Debug.Log("VERIFIED");
                EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                File.WriteAllText(reportPath, "NOT VERIFIED\n" + exception);
                Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
        }

        static void Prove(List<string> failures)
        {
            string pass = Path.Combine(FixtureRoot, "pass");
            string fail = Path.Combine(FixtureRoot, "fail");
            Expect(failures, "pass Health", LabChecks.HealthIsEncapsulatedAt(pass));
            Expect(failures, "pass Enemy", LabChecks.EnemyFamilyMatchesAt(pass));
            Expect(failures, "pass Bullet", LabChecks.BulletUsesInterfaceAt(pass));
            Expect(failures, "pass Abstraction", LabChecks.OnlyHealthIsDamageableAt(pass));
            Expect(failures, "pass Modern", LabChecks.ModernCSharpPresentAt(pass));
            Expect(failures, "pass Diagram", LabChecks.DiagramVisibilityMatchesAt(pass));
            Expect(failures, "pass Sequence", LabChecks.SequenceWiringMatchesAt(pass));
            Expect(failures, "pass Principles", LabChecks.PrinciplesHoldAt(pass));
            Expect(failures, "pass Composition", LabChecks.FlyingShooterIsCompositionAt(pass));
            Expect(failures, "pass Hand-in files", LabChecks.HandInFilesExistAt(pass));
            Expect(failures, "fail Health stays false", !LabChecks.HealthIsEncapsulatedAt(fail));

            string zip = SubmissionPackager.Export(pass);
            if (zip == null)
                failures.Add("export returned no zip");
            else
            {
                Expect(failures, "zip matches", LabChecks.ZipMatchesProjectAt(pass));
                string manifest = Path.ChangeExtension(zip, null) + "-checks.txt";
                string manifestText = File.Exists(manifest) ? File.ReadAllText(manifest) : "";
                Expect(failures, "check manifest", manifestText.Contains("HealthIsEncapsulated=True") && manifestText.Contains("ZipMatchesProject=True"));
            }

            string containerPath = ContentFolder + "/OopReview.asset";
            var container = AssetDatabase.LoadAssetAtPath<TutorialContainer>(containerPath);
            if (container == null || container.Sections == null || container.Sections.Length != 10)
                failures.Add("container does not list 10 tutorials");
        }

        static void Expect(List<string> failures, string name, bool ok)
        {
            if (!ok)
                failures.Add(name);
        }

        public static bool BuildTutorials()
        {
            if (!Directory.Exists(Path.Combine(FixtureRoot, "pass", "Assets", "Scripts")))
            {
                Debug.LogError("Instructor fixtures are missing. Tutorials were not rebuilt.");
                return false;
            }
            if (AssetDatabase.IsValidFolder(ContentFolder))
                AssetDatabase.DeleteAsset(ContentFolder);
            Directory.CreateDirectory(ContentFolder);
            AssetDatabase.Refresh();

            EnsureScene();
            var scene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/OopReview.unity");
            var checks = EnsureChecks();
            Step[] steps = Steps();
            var tutorials = new Tutorial[steps.Length];
            var nextButtons = new NextTutorialButtonParagraph[steps.Length];

            for (int i = 0; i < steps.Length; i++)
            {
                tutorials[i] = CreateTutorial(steps[i], i + 1, checks, scene, out nextButtons[i]);
            }
            for (int i = 0; i < steps.Length - 1; i++)
                nextButtons[i].NextTutorial = tutorials[i + 1];

            var container = ScriptableObject.CreateInstance<TutorialContainer>();
            container.Title = "958481 OOP review lab";
            container.Subtitle = "Do each card in order. The last card writes the assignment zip.";
            container.Sections = new TutorialContainer.Section[steps.Length];
            for (int i = 0; i < steps.Length; i++)
            {
                container.Sections[i] = new TutorialContainer.Section
                {
                    Heading = (i + 1) + ". " + steps[i].Title,
                    Text = steps[i].Body,
                    Type = TutorialContainer.SectionType.Tutorial,
                    Image = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Tutorial/Icons/" + (i + 1).ToString("00") + "-" + steps[i].Id + ".png"),
                    Tutorial = tutorials[i]
                };
            }
            AssetDatabase.CreateAsset(container, ContentFolder + "/OopReview.asset");

            var settings = ScriptableObject.CreateInstance<TutorialProjectSettings>();
            settings.WelcomePage = null;
            settings.InitialScene = scene;
            settings.RestoreAssetsBackupOnTutorialReload = false;
            AssetDatabase.CreateAsset(settings, ContentFolder + "/TutorialProjectSettings.asset");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return true;
        }

        static LabChecks EnsureChecks()
        {
            const string path = "Assets/Tutorial/LabChecks.asset";
            var checks = AssetDatabase.LoadAssetAtPath<LabChecks>(path);
            if (checks != null)
                return checks;
            checks = ScriptableObject.CreateInstance<LabChecks>();
            AssetDatabase.CreateAsset(checks, path);
            return checks;
        }

        static Tutorial CreateTutorial(Step step, int number, LabChecks checks, SceneAsset scene, out NextTutorialButtonParagraph nextButton)
        {
            var tutorial = ScriptableObject.CreateInstance<Tutorial>();
            tutorial.TutorialTitle = number + ". " + step.Title;
            tutorial.LessonId = "oop-review-" + number.ToString("00");
            tutorial.ProgressTrackingEnabled = true;
            tutorial.SceneManagementBehavior = Tutorial.SceneManagementBehaviorType.UseActiveScene;
            tutorial.ReturnToPreviousScenes = false;
            tutorial.Scenes = new[] { scene };
            string path = ContentFolder + "/" + number.ToString("00") + "-" + step.Id + ".asset";
            AssetDatabase.CreateAsset(tutorial, path);

            var work = CreatePage(tutorial, step.Title);
            AddNarrative(work, step.Body);
            if (!string.IsNullOrEmpty(step.Sample))
            {
                string samplePath = Path.Combine(FixtureRoot, "pass", "Assets", "Scripts", step.Sample);
                string sample = LabChecks.ReadText(samplePath) ?? "";
                AddCode(work, sample);
            }
            AddInstruction(work, checks, step.Instruction, step.Check);

            var done = CreatePage(tutorial, "Continue");
            AddNarrative(done, "When the previous page shows a check mark, open the next card.");
            nextButton = null;
            if (number < 10)
            {
                nextButton = ScriptableObject.CreateInstance<NextTutorialButtonParagraph>();
                nextButton.name = "Next";
                nextButton.ButtonText = "Next tutorial";
                AssetDatabase.AddObjectToAsset(nextButton, done);
                done.Paragraphs.Add(nextButton);
            }

            EditorUtility.SetDirty(tutorial);
            return tutorial;
        }

        static TutorialPage CreatePage(Tutorial tutorial, string title)
        {
            var page = ScriptableObject.CreateInstance<TutorialPage>();
            page.name = title;
            page.Title = title;
            AssetDatabase.AddObjectToAsset(page, tutorial);
            tutorial.AddPage(page);
            return page;
        }

        static void AddNarrative(TutorialPage page, string text)
        {
            var paragraph = ScriptableObject.CreateInstance<NarrativeParagraph>();
            paragraph.name = "Narrative";
            paragraph.Text = text;
            AssetDatabase.AddObjectToAsset(paragraph, page);
            page.Paragraphs.Add(paragraph);
        }

        static void AddCode(TutorialPage page, string sample)
        {
            var paragraph = ScriptableObject.CreateInstance<CodeSampleParagraph>();
            paragraph.name = "Sample";
            paragraph.CodeSample = sample;
            AssetDatabase.AddObjectToAsset(paragraph, page);
            page.Paragraphs.Add(paragraph);
        }

        static void AddInstruction(TutorialPage page, LabChecks checks, string text, string method)
        {
            var paragraph = ScriptableObject.CreateInstance<InstructionsParagraph>();
            paragraph.name = "Instruction";
            paragraph.Title = "Do this";
            paragraph.Text = text;
            var criterion = ScriptableObject.CreateInstance<ArbitraryCriterion>();
            criterion.name = method;
            var callback = new ArbitraryCriterion.BoolCallback();
            callback.SetMethod(checks, method, false);
            criterion.Callback = callback;
            AssetDatabase.AddObjectToAsset(paragraph, page);
            AssetDatabase.AddObjectToAsset(criterion, page);
            paragraph.Criterias().AddItem(new TypedCriterion(new SerializedType(typeof(ArbitraryCriterion)), criterion));
            page.Paragraphs.Add(paragraph);
            EditorUtility.SetDirty(paragraph);
            EditorUtility.SetDirty(page);
        }

        static void EnsureScene()
        {
            const string path = "Assets/Scenes/OopReview.unity";
            if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
                AssetDatabase.CreateFolder("Assets", "Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            AddScript(UseUrpLit(CreateBody("Player", PrimitiveType.Capsule, new Vector3(0f, 1f, 0f))), "Assets/Scripts/LeakyPlayer.cs");
            UseUrpLit(CreateBody("Goblin", PrimitiveType.Capsule, new Vector3(3f, 1f, 4f)));
            UseUrpLit(CreateBody("Bat", PrimitiveType.Sphere, new Vector3(-3f, 2.2f, 4f)));
            AddScript(UseUrpLit(CreateBody("Crate", PrimitiveType.Cube, new Vector3(0f, 0.5f, 6f))), "Assets/Scripts/Crate.cs");
            UseUrpLit(CreateBody("Door", PrimitiveType.Cube, new Vector3(-4f, 1f, 2f)));
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Floor";
            UseUrpLit(floor);
            new GameObject("GameFlow");
            new GameObject("FlyingShooter");
            EditorSceneManager.SaveScene(scene, path);
        }

        static GameObject CreateBody(string name, PrimitiveType primitive, Vector3 position)
        {
            var body = GameObject.CreatePrimitive(primitive);
            body.name = name;
            body.transform.position = position;
            return body;
        }

        static GameObject UseUrpLit(GameObject body)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Lit.mat");
            if (material == null)
                throw new InvalidOperationException("URP Lit material is missing.");
            var meshRenderer = body.GetComponent<MeshRenderer>();
            if (meshRenderer != null)
                meshRenderer.sharedMaterial = material;
            return body;
        }

        static void AddScript(GameObject body, string assetPath)
        {
            var script = AssetDatabase.LoadAssetAtPath<MonoScript>(assetPath);
            Type type = script != null ? script.GetClass() : null;
            if (type == null)
                throw new InvalidOperationException("Cannot add " + assetPath + " to " + body.name);
            body.AddComponent(type);
        }

        static Step[] Steps()
        {
            return new[]
            {
                new Step
                {
                    Id = "encapsulation",
                    Title = "Encapsulation",
                    Body = "Replace the public health field. Hit points change only inside Health.TakeDamage.",
                    Sample = "Health.cs",
                    Instruction = "Health.cs is already in the project. Read it. Delete the LeakyPlayer component from Player and delete Assets/Scripts/LeakyPlayer.cs. Add Health to Player. Current must use a private setter.",
                    Check = "HealthIsEncapsulated"
                },
                new Step
                {
                    Id = "inheritance",
                    Title = "Inheritance",
                    Body = "Enemy is the is-a family. Goblin and Bat override one method each.",
                    Sample = "Enemy.cs",
                    Instruction = "Save Enemy.cs from the sample. Save Goblin.cs as 'public class Goblin : Enemy' with 'public override void Attack'. Save Bat.cs as 'public class Bat : Enemy' with 'public override void OnSpotted'. Add Goblin to the Goblin object and Bat to the Bat object.",
                    Check = "EnemyFamilyMatches"
                },
                new Step
                {
                    Id = "polymorphism",
                    Title = "Polymorphism",
                    Body = "The bullet asks for IDamageable. It does not name Goblin, Bat, or Crate.",
                    Sample = "Bullet.cs",
                    Instruction = "Save this interface as Assets/Scripts/IDamageable.cs: 'public interface IDamageable { void TakeDamage(DamageInfo hit); }'. Save Bullet.cs from the sample. Create Assets/Prefabs/Bullet.prefab, add Bullet, and mark the collider as a trigger.",
                    Check = "BulletUsesInterface"
                },
                new Step
                {
                    Id = "abstraction",
                    Title = "Abstraction",
                    Body = "Health is the capability. Enemy stays the family and does not implement IDamageable.",
                    Sample = "IDamageable.cs",
                    Instruction = "Make Health the only IDamageable. Delete Crate.cs and remove the Crate component. Leave a Health component on the Crate object.",
                    Check = "OnlyHealthIsDamageable"
                },
                new Step
                {
                    Id = "modern-csharp",
                    Title = "Modern C#",
                    Body = "Use a private setter, an expression-bodied member, var, a record, a switch expression, and ?.",
                    Sample = "DamageInfo.cs",
                    Instruction = "Add DamageInfo as a record. Bullet builds var hit. Health invokes Died?.Invoke. ScoreKeeper ranks the score with switch. Keep IsExternalInit.cs.",
                    Check = "ModernCSharpPresent"
                },
                new Step
                {
                    Id = "class-diagram",
                    Title = "Class diagram",
                    Body = "Match the visibility from the lecture diagram. maxHealth is private. Enemy.damage is protected. Current is a public property.",
                    Sample = "",
                    Instruction = "Edit Health, Enemy, Goblin, and Bat until the visibility matches. Goblin and Bat add no public fields.",
                    Check = "DiagramVisibilityMatches"
                },
                new Step
                {
                    Id = "sequence",
                    Title = "Sequence diagram",
                    Body = "PlayerShooter calls Spawn. BulletSpawner calls Init. Bullet calls TakeDamage. Health raises Died. GameFlow calls ScoreKeeper.Add. ScoreUI listens to ScoreChanged.",
                    Sample = "GameFlow.cs",
                    Instruction = "Save PlayerShooter, BulletSpawner, GameFlow, and ScoreUI. On the GameFlow object, assign playerHealth and enemyHealth in the Inspector, then save the scene.",
                    Check = "SequenceWiringMatches"
                },
                new Step
                {
                    Id = "principles",
                    Title = "SOLID, KISS, DRY, YAGNI",
                    Body = "Delete the god class and the door factory. One Door.Open method. The damage clamp lives only in Health.",
                    Sample = "Door.cs",
                    Instruction = "Delete Assets/Scripts/ToFix/BadGameManager.cs and DoorFactory.cs. Save Door.cs, PlayerMover.cs, and the other split types. Mathf.Max stays in Health.cs only.",
                    Check = "PrinciplesHold"
                },
                new Step
                {
                    Id = "composition",
                    Title = "Composition",
                    Body = "A flying shooter is a GameObject with Health, PlayerShooter, and FlyMover. It is not a new subclass.",
                    Sample = "FlyMover.cs",
                    Instruction = "Save FlyMover.cs. Create Assets/Prefabs/FlyingShooter.prefab with Health, PlayerShooter, and FlyMover. Do not add a class named FlyingShooter.",
                    Check = "FlyingShooterIsComposition"
                },
                new Step
                {
                    Id = "submit",
                    Title = "Hand in",
                    Body = "Write the four lab notes, put your student id on the first line of README.txt, then export the zip.",
                    Sample = "",
                    Instruction = "Create Assets/Submission/design.mmd, prompt.md, review.md, and reverse.mmd. design.mmd needs a classDiagram and a sequenceDiagram. review.md names SRP, KISS, DRY, or YAGNI. README.txt line 1 is your student id. Choose OOP Lab > Export assignment zip. Hand in Submissions/958481_<id>_OopLab.zip and the checks txt beside it.",
                    Check = "ZipMatchesProject"
                }
            };
        }
    }
}
