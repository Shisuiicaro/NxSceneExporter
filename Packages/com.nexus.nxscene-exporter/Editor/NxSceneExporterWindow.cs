#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Nexus.NxScene;

namespace Nexus.NxScene.Editor
{
    public sealed class NxSceneExporterWindow : EditorWindow
    {
        private enum SourceKind
        {
            CurrentScene,
            PrefabFolder
        }

        private sealed class ExportItem
        {
            public GameObject source;
            public string assetPath;
            public string id;
            public string name;
        }

        private sealed class ModelReadabilityState
        {
            public string path;
            public bool wasReadable;
            public ModelImporterMeshCompression meshCompression;
        }

        private static readonly Dictionary<string, string> English = new Dictionary<string, string>
        {
            { "title", "Nexus Scene Exporter" },
            { "subtitle", "Create a portable scene package for Nexus" },
            { "source", "Source" },
            { "currentScene", "Current scene" },
            { "prefabFolder", "Prefab folder" },
            { "folder", "Folder" },
            { "chooseFolder", "Choose folder" },
            { "identity", "Package identity" },
            { "packageId", "Package ID" },
            { "packageName", "Package name" },
            { "version", "Version" },
            { "author", "Author" },
            { "options", "Export options" },
            { "targets", "Targets" },
            { "windows", "Windows" },
            { "linux", "Linux" },
            { "thumbnail", "Capture thumbnail" },
            { "output", "Output" },
            { "outputFolder", "Output folder" },
            { "chooseOutput", "Choose output" },
            { "preflight", "Run preflight" },
            { "export", "Export package" },
            { "ready", "Ready to export" },
            { "errors", "Export blocked" },
            { "warnings", "Warnings" },
            { "scriptsRemoved", "Scripts will be removed from {0} objects" },
            { "noErrors", "No blocking issues found" },
            { "selectOutput", "Choose an output folder" },
            { "sceneUnsaved", "Save the current scene first" },
            { "folderMissing", "Choose a prefab folder" },
            { "noPrefabs", "No prefabs found in the folder" },
            { "lightingUnavailable", "Export lighting unavailable" },
            { "urpRequired", "A URP render pipeline is required" },
            { "compiling", "Wait for Unity to finish compiling" },
            { "scriptCompilationFailed", "Project scripts contain errors" },
            { "windowsSupportMissing", "Install Windows Build Support in Unity Hub" },
            { "linuxSupportMissing", "Install Linux Build Support in Unity Hub" },
            { "bundleBuildFailed", "The {0} bundle could not be created" },
            { "idRequired", "Package ID is required" },
            { "idInvalid", "Package ID uses letters, numbers, dots, and hyphens" },
            { "nameRequired", "Package name is required" },
            { "versionRequired", "Package version is required" },
            { "exporting", "Exporting package" },
            { "building", "Building {0} bundles" },
            { "success", "Package exported" },
            { "packageMissing", "Package file was not created" },
            { "failed", "Export failed" },
            { "openFolder", "Open folder" },
            { "ok", "OK" },
            { "cancel", "Cancel" },
            { "sceneName", "Scene" },
            { "packageDefault", "Nexus package" },
            { "defaultAuthor", "Nexus creator" },
            { "lodRefsInvalid", "An LOD group references an object outside the scene" },
            { "lodLevelsNormalized", "LOD levels were normalized for {0} group(s): {1}" },
            { "materialShaderMissing", "Material {0} has no shader" },
            { "materialShaderUnsupported", "Material {0} uses an unsupported shader: {1}" },
            { "bundleMaterialInvalid", "Bundle material {0} cannot load shader {1}" },
            { "bundleTextureInvalid", "Bundle material {0} lost texture property {1}" },
            { "bundleRendererMissing", "Exported renderer {0} has no matching source renderer" },
            { "bundleTerrainDataMissing", "Exported terrain {0} is missing its terrain data" },
            { "bundleTerrainMissing", "Exported terrain {0} was not found" },
            { "bundleTerrainDataChanged", "Exported terrain {0} has different terrain data" },
            { "bundleMaterialAssignmentChanged", "Exported renderer {0} lost material {1}: {2}" },
            { "bundleMaterialShaderChanged", "Bundle material {0} changed shader from {1} to {2}" },
            { "bundleMaterialQueueChanged", "Render queue mismatch: {0} / {1} ({2}), expected {3}, got {4}" },
            { "bundleMaterialKeywordsChanged", "Shader keywords differ: {0} / {1} ({2}). Missing [{3}]. Added [{4}]." },
            { "tempMaterialFallback", "Material {0} was kept embedded because its temporary asset could not be written: {1}" },
            { "tempAssetFallback", "Asset {0} was kept embedded because its temporary asset could not be written: {1}" },
            { "bundleParticleMissing", "Exported particle system {0} has no matching source particle system" },
            { "bundleParticleRendererMissing", "Exported particle system {0} has no matching renderer" },
            { "bundleParticleRendererChanged", "Exported particle system {0} changed renderer settings" },
            { "bundleParticleModuleChanged", "Exported particle system {0} changed module {1}" },
            { "bundlePreservedComponentMissing", "Exported object {0} lost component {1}" },
            { "bundleVolumeChanged", "Exported volume {0} changed its profile" },
            { "diagnostics", "Diagnostics" },
            { "diagnosticsHint", "Scans the source for particle systems and VFX Graph components." },
            { "runDiagnostics", "Run diagnostics" },
            { "openDiagnostics", "Open diagnostics file" },
            { "vfxGraphUnsupported", "VFX Graph is not exported: {0} object(s) lose their Visual Effect component" },
            { "vfxGraphRemoved", "VFX Graph removed: {0}" },
            { "diagnosticsWritten", "Diagnostics written to {0}" },
            { "diagnosticsSummary", "Particle systems: {0}; VFX Graph components: {1}; removed components: {2}" }
        };

        private static readonly Dictionary<string, string> Portuguese = new Dictionary<string, string>
        {
            { "title", "Exportador de Cenas Nexus" },
            { "subtitle", "Crie um pacote de cena para o Nexus" },
            { "source", "Origem" },
            { "currentScene", "Cena atual" },
            { "prefabFolder", "Pasta de prefabs" },
            { "folder", "Pasta" },
            { "chooseFolder", "Escolher pasta" },
            { "identity", "Identidade do pacote" },
            { "packageId", "ID do pacote" },
            { "packageName", "Nome do pacote" },
            { "version", "Versão" },
            { "author", "Autor" },
            { "options", "Opções de exportação" },
            { "targets", "Destinos" },
            { "windows", "Windows" },
            { "linux", "Linux" },
            { "thumbnail", "Capturar miniatura" },
            { "output", "Saída" },
            { "outputFolder", "Pasta de saída" },
            { "chooseOutput", "Escolher saída" },
            { "preflight", "Verificar pacote" },
            { "export", "Exportar pacote" },
            { "ready", "Pronto para exportar" },
            { "errors", "Exportação bloqueada" },
            { "warnings", "Avisos" },
            { "scriptsRemoved", "Os scripts serão removidos de {0} objetos" },
            { "noErrors", "Nenhum problema bloqueante" },
            { "selectOutput", "Escolha uma pasta de saída" },
            { "sceneUnsaved", "Salve a cena atual primeiro" },
            { "folderMissing", "Escolha uma pasta de prefabs" },
            { "noPrefabs", "Nenhum prefab encontrado na pasta" },
            { "lightingUnavailable", "Iluminação de exportação indisponível" },
            { "urpRequired", "Um pipeline URP é necessário" },
            { "compiling", "Aguarde a compilação do Unity" },
            { "scriptCompilationFailed", "Os scripts do projeto têm erros" },
            { "windowsSupportMissing", "Instale o suporte de compilação do Windows pelo Unity Hub" },
            { "linuxSupportMissing", "Instale o suporte de compilação do Linux pelo Unity Hub" },
            { "bundleBuildFailed", "Não foi possível criar o bundle {0}" },
            { "idRequired", "O ID do pacote é necessário" },
            { "idInvalid", "Use letras, números, pontos e hífens no ID" },
            { "nameRequired", "O nome do pacote é necessário" },
            { "versionRequired", "A versão do pacote é necessária" },
            { "exporting", "Exportando pacote" },
            { "building", "Criando bundles {0}" },
            { "success", "Pacote exportado" },
            { "packageMissing", "O arquivo do pacote não foi criado" },
            { "failed", "Falha na exportação" },
            { "openFolder", "Abrir pasta" },
            { "ok", "OK" },
            { "cancel", "Cancelar" },
            { "sceneName", "Cena" },
            { "packageDefault", "Pacote Nexus" },
            { "defaultAuthor", "Criador Nexus" },
            { "lodRefsInvalid", "Um grupo LOD referencia um objeto fora da cena" },
            { "lodLevelsNormalized", "Os níveis LOD foram normalizados em {0} grupo(s): {1}" },
            { "materialShaderMissing", "O material {0} não possui shader" },
            { "materialShaderUnsupported", "O material {0} usa um shader incompatível: {1}" },
            { "bundleMaterialInvalid", "O material {0} não carregou o shader {1} no bundle" },
            { "bundleTextureInvalid", "O material {0} perdeu a textura {1} no bundle" },
            { "bundleRendererMissing", "O renderizador exportado {0} não corresponde a um renderizador de origem" },
            { "bundleTerrainDataMissing", "O terreno exportado {0} está sem os dados do terreno" },
            { "bundleTerrainMissing", "O terreno exportado {0} não foi encontrado" },
            { "bundleTerrainDataChanged", "O terreno exportado {0} possui dados diferentes" },
            { "bundleMaterialAssignmentChanged", "O renderizador exportado {0} perdeu o material {1}: {2}" },
            { "bundleMaterialShaderChanged", "O material {0} do bundle mudou o shader de {1} para {2}" },
            { "bundleMaterialQueueChanged", "Fila de renderização incorreta: {0} / {1} ({2}), esperado {3}, obtido {4}" },
            { "bundleMaterialKeywordsChanged", "Palavras-chave diferentes: {0} / {1} ({2}). Ausentes [{3}]. Adicionadas [{4}]." },
            { "tempMaterialFallback", "O material {0} foi mantido incorporado porque o arquivo temporário não pôde ser gravado: {1}" },
            { "tempAssetFallback", "O recurso {0} foi mantido incorporado porque o arquivo temporário não pôde ser gravado: {1}" },
            { "bundleParticleMissing", "O sistema de partículas exportado {0} não corresponde a um sistema de origem" },
            { "bundleParticleRendererMissing", "O sistema de partículas exportado {0} está sem renderizador" },
            { "bundleParticleRendererChanged", "O sistema de partículas exportado {0} mudou configurações do renderizador" },
            { "bundleParticleModuleChanged", "O sistema de partículas exportado {0} mudou o módulo {1}" },
            { "bundlePreservedComponentMissing", "O objeto exportado {0} perdeu o componente {1}" },
            { "bundleVolumeChanged", "O volume exportado {0} mudou o perfil" },
            { "diagnostics", "Diagnóstico" },
            { "diagnosticsHint", "Verifica a origem em busca de sistemas de partículas e componentes VFX Graph." },
            { "runDiagnostics", "Executar diagnóstico" },
            { "openDiagnostics", "Abrir arquivo de diagnóstico" },
            { "vfxGraphUnsupported", "VFX Graph não é exportado: {0} objeto(s) perdem o componente Visual Effect" },
            { "vfxGraphRemoved", "VFX Graph removido: {0}" },
            { "diagnosticsWritten", "Diagnóstico salvo em {0}" },
            { "diagnosticsSummary", "Sistemas de partículas: {0}; componentes VFX Graph: {1}; componentes removidos: {2}" }
        };

        private SourceKind m_source;
        private string m_prefabFolder = "Assets";
        private string m_outputFolder;
        private string m_packageId;
        private string m_packageName;
        private string m_packageVersion = "1.0.0";
        private string m_author;
        private bool m_thumbnail = true;
        private Vector2 m_scroll;
        private readonly List<string> m_errors = new List<string>();
        private readonly List<string> m_warnings = new List<string>();
        private string m_diagnosticsSummary;
        private string m_lastDiagnosticsPath;
        private string m_lastPackagePath;

        [MenuItem("Tools/Nexus/Export Scene Package", false, 2000)]
        private static void OpenCurrentScene()
        {
            Open(SourceKind.CurrentScene);
        }

        [MenuItem("Tools/Nexus/Export Prefab Folder", false, 2001)]
        private static void OpenPrefabFolder()
        {
            Open(SourceKind.PrefabFolder);
        }

        private static void Open(SourceKind source)
        {
            var window = GetWindow<NxSceneExporterWindow>();
            window.titleContent = new GUIContent(window.T("title"));
            window.m_source = source;
            window.InitializeDefaults();
            window.Show();
        }

        private void OnEnable()
        {
            minSize = new Vector2(560, 620);
            InitializeDefaults();
        }

        private void InitializeDefaults()
        {
            var scene = SceneManager.GetActiveScene();
            var sceneName = string.IsNullOrWhiteSpace(scene.name) ? T("packageDefault") : scene.name;
            if (string.IsNullOrWhiteSpace(m_packageName)) m_packageName = sceneName;
            if (string.IsNullOrWhiteSpace(m_packageId)) m_packageId = Slug(sceneName);
            if (string.IsNullOrWhiteSpace(m_author)) m_author = T("defaultAuthor");
            if (string.IsNullOrWhiteSpace(m_outputFolder)) m_outputFolder = GetDefaultOutputFolder();
        }

        private void OnGUI()
        {
            DrawHeader();
            m_scroll = EditorGUILayout.BeginScrollView(m_scroll);
            DrawSource();
            DrawIdentity();
            DrawOptions();
            DrawOutput();
            DrawValidation();
            DrawDiagnostics();
            EditorGUILayout.EndScrollView();
        }

        private void DrawHeader()
        {
            var rect = EditorGUILayout.GetControlRect(false, 72);
            EditorGUI.DrawRect(rect, new Color(0.08f, 0.12f, 0.18f));
            GUI.Label(new Rect(rect.x + 18, rect.y + 14, rect.width - 36, 28), T("title"), new GUIStyle(EditorStyles.boldLabel) { fontSize = 20, normal = { textColor = Color.white } });
            GUI.Label(new Rect(rect.x + 19, rect.y + 43, rect.width - 38, 18), T("subtitle"), new GUIStyle(EditorStyles.label) { normal = { textColor = new Color(0.65f, 0.75f, 0.86f) } });
            GUILayout.Space(8);
        }

        private void DrawSource()
        {
            BeginCard(T("source"));
            m_source = (SourceKind)GUILayout.Toolbar((int)m_source, new[] { T("currentScene"), T("prefabFolder") });
            if (m_source == SourceKind.PrefabFolder)
            {
                EditorGUILayout.BeginHorizontal();
                m_prefabFolder = EditorGUILayout.TextField(T("folder"), m_prefabFolder);
                if (GUILayout.Button(T("chooseFolder"), GUILayout.Width(120)))
                {
                    var selected = EditorUtility.OpenFolderPanel(T("chooseFolder"), Application.dataPath, string.Empty);
                    if (!string.IsNullOrEmpty(selected)) m_prefabFolder = ToAssetPath(selected);
                }
                EditorGUILayout.EndHorizontal();
            }
            EndCard();
        }

        private void DrawIdentity()
        {
            BeginCard(T("identity"));
            m_packageId = EditorGUILayout.TextField(T("packageId"), m_packageId);
            m_packageName = EditorGUILayout.TextField(T("packageName"), m_packageName);
            m_packageVersion = EditorGUILayout.TextField(T("version"), m_packageVersion);
            m_author = EditorGUILayout.TextField(T("author"), m_author);
            EndCard();
        }

        private void DrawOptions()
        {
            BeginCard(T("options"));
            EditorGUILayout.LabelField(T("targets"), T("windows") + ", " + T("linux"));
            m_thumbnail = EditorGUILayout.ToggleLeft(T("thumbnail"), m_thumbnail);
            EndCard();
        }

        private void DrawOutput()
        {
            BeginCard(T("output"));
            EditorGUILayout.BeginHorizontal();
            m_outputFolder = EditorGUILayout.TextField(T("outputFolder"), m_outputFolder);
            if (GUILayout.Button(T("chooseOutput"), GUILayout.Width(120)))
            {
                var selected = EditorUtility.OpenFolderPanel(T("chooseOutput"), m_outputFolder, string.Empty);
                if (!string.IsNullOrEmpty(selected)) m_outputFolder = selected;
            }
            EditorGUILayout.EndHorizontal();
            EndCard();
        }

        private void DrawValidation()
        {
            BeginCard(T("preflight"));
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button(T("preflight"), GUILayout.Height(30))) Validate();
            using (new EditorGUI.DisabledScope(m_errors.Count > 0))
            {
                if (GUILayout.Button(T("export"), GUILayout.Height(30))) Export();
            }
            EditorGUILayout.EndHorizontal();
            if (m_errors.Count == 0 && m_warnings.Count == 0) EditorGUILayout.HelpBox(T("noErrors"), MessageType.Info);
            if (m_errors.Count > 0)
            {
                EditorGUILayout.LabelField(T("errors"), EditorStyles.boldLabel);
                foreach (var error in m_errors) EditorGUILayout.HelpBox(error, MessageType.Error);
            }
            foreach (var warning in m_warnings) EditorGUILayout.HelpBox(warning, MessageType.Warning);
            EndCard();
        }

        private void DrawDiagnostics()
        {
            BeginCard(T("diagnostics"));
            EditorGUILayout.LabelField(T("diagnosticsHint"), EditorStyles.wordWrappedLabel);
            if (GUILayout.Button(T("runDiagnostics"))) RunDiagnostics();
            if (!string.IsNullOrEmpty(m_diagnosticsSummary)) EditorGUILayout.HelpBox(m_diagnosticsSummary, MessageType.Info);
            using (new EditorGUI.DisabledScope(string.IsNullOrEmpty(m_lastDiagnosticsPath) || !File.Exists(m_lastDiagnosticsPath)))
            {
                if (GUILayout.Button(T("openDiagnostics"))) EditorUtility.RevealInFinder(m_lastDiagnosticsPath);
            }
            EndCard();
        }

        private void RunDiagnostics()
        {
            var diagnostics = BuildDiagnostics(GetRoots(), null, null);
            m_diagnosticsSummary = string.Format(T("diagnosticsSummary"), diagnostics.particleSystemCount, diagnostics.visualEffectCount, diagnostics.removedComponentCount);
            LogDiagnostics(diagnostics);
            Repaint();
        }

        private void Validate()
        {
            m_errors.Clear();
            m_warnings.Clear();
            if (string.IsNullOrWhiteSpace(m_outputFolder) || !Directory.Exists(m_outputFolder)) m_errors.Add(T("selectOutput"));
            if (string.IsNullOrWhiteSpace(m_packageId)) m_errors.Add(T("idRequired"));
            else if (!System.Text.RegularExpressions.Regex.IsMatch(m_packageId, "^[A-Za-z0-9][A-Za-z0-9._-]{1,63}$")) m_errors.Add(T("idInvalid"));
            if (string.IsNullOrWhiteSpace(m_packageName)) m_errors.Add(T("nameRequired"));
            if (string.IsNullOrWhiteSpace(m_packageVersion)) m_errors.Add(T("versionRequired"));
            if (GraphicsSettings.renderPipelineAsset == null || !GraphicsSettings.renderPipelineAsset.GetType().Name.Contains("Universal")) m_errors.Add(T("urpRequired"));
            if (EditorApplication.isCompiling) m_errors.Add(T("compiling"));
            else if (EditorUtility.scriptCompilationFailed) m_errors.Add(T("scriptCompilationFailed"));
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64)) m_errors.Add(T("windowsSupportMissing"));
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneLinux64)) m_errors.Add(T("linuxSupportMissing"));
            if (m_source == SourceKind.CurrentScene && string.IsNullOrWhiteSpace(SceneManager.GetActiveScene().path)) m_errors.Add(T("sceneUnsaved"));
            var roots = GetRoots();
            if (roots.Count == 0) m_errors.Add(m_source == SourceKind.CurrentScene ? T("sceneUnsaved") : T("noPrefabs"));
            var diagnostics = BuildDiagnostics(roots, null, null);
            if (diagnostics.visualEffectCount > 0) m_warnings.Add(string.Format(T("vfxGraphUnsupported"), diagnostics.visualEffectCount));
            ValidateMaterialShaders(roots);
            try { BuildLodGroups(roots.Select(root => new ExportItem { source = root }).ToList()); }
            catch { m_errors.Add(T("lodRefsInvalid")); }
            int scriptRootCount = roots.Count(RequiresScriptStrip);
            if (scriptRootCount > 0) m_warnings.Add(string.Format(T("scriptsRemoved"), scriptRootCount));
            Repaint();
        }

        private void Export()
        {
            Validate();
            if (m_errors.Count > 0)
            {
                EditorUtility.DisplayDialog(T("errors"), string.Join("\n", m_errors), T("ok"));
                return;
            }

            string tempDir = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(Application.dataPath)), "Temp", "nxscene_" + Guid.NewGuid().ToString("N"));
            string tempAssetRoot = "Assets/Nexus/Temp/NxSceneExport/" + Guid.NewGuid().ToString("N");
            var createdAssets = new List<string>();
            var items = new List<ExportItem>();
            var assetItems = new List<ExportItem>();
            var assetBySignature = new Dictionary<string, ExportItem>(StringComparer.Ordinal);
            var generatedMeshAssets = new Dictionary<int, Mesh>();
            var materialCopies = new Dictionary<Material, Material>();
            var transientReferences = new Dictionary<int, int>();
            var exportWarnings = new List<string>();
            bool assetEditing = false;
            try
            {
                Directory.CreateDirectory(tempDir);
                var roots = GetRoots();
                EnsureAssetFolder("Assets/Nexus/Temp");
                EnsureAssetFolder("Assets/Nexus/Temp/NxSceneExport");
                EnsureAssetFolder(tempAssetRoot);
                AssetDatabase.StartAssetEditing();
                assetEditing = true;
                for (int i = 0; i < roots.Count; i++)
                {
                    EditorUtility.DisplayProgressBar(T("exporting"), roots[i].name, (float)i / Math.Max(1, roots.Count));
                    string sourcePath = AssetDatabase.GetAssetPath(roots[i]);
                    string signature = m_source == SourceKind.PrefabFolder && !string.IsNullOrEmpty(sourcePath) ? "asset:" + AssetDatabase.AssetPathToGUID(sourcePath) : BuildAssetSignature(roots[i], transientReferences);
                    if (!assetBySignature.TryGetValue(signature, out var assetItem))
                    {
                        string assetPath = sourcePath;
                        if (m_source == SourceKind.CurrentScene || string.IsNullOrEmpty(sourcePath) || RequiresScriptStrip(roots[i]))
                        {
                            var clone = m_source == SourceKind.CurrentScene ? CreateSingleObjectClone(roots[i]) : Instantiate(roots[i]);
                            clone.name = roots[i].name;
                            clone.transform.localPosition = Vector3.zero;
                            clone.transform.localRotation = Quaternion.identity;
                            clone.transform.localScale = Vector3.one;
                            if (m_source != SourceKind.CurrentScene) StripScripts(clone);
                            PrepareBundleClone(clone, tempAssetRoot, createdAssets, generatedMeshAssets, materialCopies, exportWarnings);
                            assetPath = AssetDatabase.GenerateUniqueAssetPath(tempAssetRoot + "/" + BundleAssetFileName("prefab", roots[i], ".prefab"));
                            PrefabUtility.SaveAsPrefabAsset(clone, assetPath);
                            DestroyImmediate(clone);
                            createdAssets.Add(assetPath);
                        }
                        string id = m_source == SourceKind.CurrentScene ? StableId(string.Empty, signature, 0) : StableId(sourcePath, roots[i].name, i);
                        assetItem = new ExportItem { source = roots[i], assetPath = assetPath, id = id, name = roots[i].name };
                        assetBySignature.Add(signature, assetItem);
                        assetItems.Add(assetItem);
                    }
                    items.Add(new ExportItem { source = roots[i], assetPath = assetItem.assetPath, id = assetItem.id, name = roots[i].name });
                }
                AssetDatabase.StopAssetEditing();
                assetEditing = false;
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

                RestoreMaterialSettings(materialCopies);
                string bundlesRoot = Path.Combine(tempDir, "bundles");
                var targets = new List<Tuple<string, BuildTarget>>
                {
                    Tuple.Create("StandaloneWindows64", BuildTarget.StandaloneWindows64),
                    Tuple.Create("StandaloneLinux64", BuildTarget.StandaloneLinux64)
                };
                string bundleFileName = "scene-" + Guid.NewGuid().ToString("N") + ".bundle";
                var manifestPrefabs = assetItems.Select(item => new NxScenePrefab
                {
                    id = item.id,
                    name = item.name,
                    isFoliage = item.source.GetComponent<NxSceneFoliageTag>() != null || item.source.GetComponentInChildren<NxSceneFoliageTag>(true) != null,
                    bundles = targets.Select(target => new NxScenePlatformBundle { platform = target.Item1, path = "bundles/" + target.Item1 + "/" + bundleFileName, asset = item.assetPath.Replace('\\', '/').ToLowerInvariant() }).ToArray()
                }).ToArray();
                var readabilityStates = MakeSourceMeshesReadable(assetItems);
                bool stripUnusedMeshComponents = PlayerSettings.stripUnusedMeshComponents;
                try
                {
                    PlayerSettings.stripUnusedMeshComponents = false;
                    WithNexusLighting(tempAssetRoot, () =>
                    {
                        foreach (var target in targets)
                        {
                            string platformLabel = target.Item2 == BuildTarget.StandaloneWindows64 ? T("windows") : T("linux");
                            EditorUtility.DisplayProgressBar(T("exporting"), string.Format(T("building"), platformLabel), 0.5f);
                            string targetRoot = Path.Combine(bundlesRoot, target.Item1);
                            Directory.CreateDirectory(targetRoot);
                            var bundleAssetNames = GetBundleAssetNames(assetItems, createdAssets);
                            var builds = new[] { new AssetBundleBuild { assetBundleName = bundleFileName, assetNames = bundleAssetNames } };
                            var bundleManifest = BuildPipeline.BuildAssetBundles(targetRoot, builds, BuildAssetBundleOptions.ChunkBasedCompression, target.Item2);
                            if (bundleManifest == null || builds.Any(build => !File.Exists(Path.Combine(targetRoot, build.assetBundleName)))) throw new InvalidOperationException(string.Format(T("bundleBuildFailed"), platformLabel));
                            if (target.Item2 == EditorUserBuildSettings.activeBuildTarget && IsEditorCompatibleBundleTarget(target.Item2)) ValidateBuiltBundle(Path.Combine(targetRoot, bundleFileName), assetItems);
                        }
                    });
                }
                finally
                {
                    PlayerSettings.stripUnusedMeshComponents = stripUnusedMeshComponents;
                    RestoreSourceMeshReadability(readabilityStates);
                }

                string packageName = string.IsNullOrWhiteSpace(m_packageName) ? T("packageDefault") : m_packageName.Trim();
                var diagnostics = BuildDiagnostics(roots, assetItems, items);
                var lodWarnings = new List<string>();
                var lodGroups = BuildLodGroups(items, lodWarnings);
                var allWarnings = lodWarnings.Concat(exportWarnings).ToList();
                if (allWarnings.Count > 0) diagnostics.warnings = (diagnostics.warnings ?? Array.Empty<string>()).Concat(allWarnings).Distinct(StringComparer.Ordinal).ToArray();
                m_diagnosticsSummary = string.Format(T("diagnosticsSummary"), diagnostics.particleSystemCount, diagnostics.visualEffectCount, diagnostics.removedComponentCount);
                LogDiagnostics(diagnostics);
                var manifest = new NxSceneManifest
                {
                    version = "4",
                    sceneName = SceneManager.GetActiveScene().name,
                    packageId = m_packageId.Trim(),
                    packageName = packageName,
                    packageVersion = m_packageVersion.Trim(),
                    author = m_author.Trim(),
                    platforms = targets.Select(target => target.Item1).ToArray(),
                    prefabs = manifestPrefabs,
                    instances = BuildInstances(items),
                    lodGroups = lodGroups,
                    files = new NxSceneFileEntry[0],
                    diagnostics = diagnostics
                };
                string diagnosticsJson = JsonUtility.ToJson(diagnostics, true);
                File.WriteAllText(Path.Combine(tempDir, "diagnostics.json"), diagnosticsJson);
                File.WriteAllText(Path.Combine(tempDir, "manifest.json"), JsonUtility.ToJson(manifest, true));
                if (m_thumbnail && m_source == SourceKind.CurrentScene) TryCaptureThumbnail(Path.Combine(tempDir, "thumbnail.png"));
                manifest.files = BuildInventory(tempDir);
                File.WriteAllText(Path.Combine(tempDir, "manifest.json"), JsonUtility.ToJson(manifest, true));

                string outputPath = Path.Combine(m_outputFolder, Sanitize(packageName) + ".nxscene");
                if (File.Exists(outputPath)) File.Delete(outputPath);
                CreateZip(outputPath, tempDir);
                if (!File.Exists(outputPath) || Directory.Exists(outputPath)) throw new IOException(T("packageMissing"));
                string sidecarPath = outputPath + ".diagnostics.json";
                File.WriteAllText(sidecarPath, diagnosticsJson);
                m_lastDiagnosticsPath = sidecarPath;
                m_lastPackagePath = outputPath;
                Debug.Log(string.Format(T("diagnosticsWritten"), sidecarPath));
                EditorUtility.ClearProgressBar();
                EditorUtility.RevealInFinder(m_outputFolder);
                EditorUtility.DisplayDialog(T("success"), outputPath, T("openFolder"));
            }
            catch (Exception exception)
            {
                EditorUtility.ClearProgressBar();
                Debug.LogException(exception);
                EditorUtility.DisplayDialog(T("failed"), exception.Message, T("ok"));
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                if (assetEditing)
                {
                    AssetDatabase.StopAssetEditing();
                    assetEditing = false;
                }
                bool cleanupEditing = false;
                try
                {
                    AssetDatabase.StartAssetEditing();
                    cleanupEditing = true;
                    foreach (var path in createdAssets) if (!string.IsNullOrEmpty(path)) AssetDatabase.DeleteAsset(path);
                    if (AssetDatabase.IsValidFolder(tempAssetRoot)) AssetDatabase.DeleteAsset(tempAssetRoot);
                    AssetDatabase.StopAssetEditing();
                    cleanupEditing = false;
                    AssetDatabase.SaveAssets();
                }
                catch (Exception cleanupException)
                {
                    Debug.LogWarning("[NxSceneExport] " + cleanupException.Message);
                }
                finally
                {
                    if (cleanupEditing) AssetDatabase.StopAssetEditing();
                    AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                    try { if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true); } catch { }
                }
            }
        }

        private List<GameObject> GetRoots()
        {
            if (m_source == SourceKind.CurrentScene) return GetSceneObjects();
            if (!AssetDatabase.IsValidFolder(m_prefabFolder)) return new List<GameObject>();
            return AssetDatabase.FindAssets("t:Prefab", new[] { m_prefabFolder }).Select(AssetDatabase.GUIDToAssetPath).Select(path => AssetDatabase.LoadAssetAtPath<GameObject>(path)).Where(root => root != null).OrderBy(root => root.name, StringComparer.OrdinalIgnoreCase).ToList();
        }

        private void ValidateMaterialShaders(IEnumerable<GameObject> roots)
        {
            var materials = roots.Where(root => root != null)
                .SelectMany(root => root.GetComponentsInChildren<Renderer>(true).SelectMany(renderer => renderer.sharedMaterials ?? Array.Empty<Material>()))
                .Concat(roots.Where(root => root != null).SelectMany(GetDecalProjectors).Select(GetDecalMaterial));
            foreach (var material in materials)
            {
                if (material == null) continue;
                var shader = material.shader;
                if (shader == null)
                {
                    m_errors.Add(string.Format(T("materialShaderMissing"), material.name));
                    continue;
                }
                string shaderPath = AssetDatabase.GetAssetPath(shader);
                bool customUrp = shader.name.StartsWith("Shader Graphs/", StringComparison.Ordinal) ||
                    shader.name.StartsWith("Universal Render Pipeline/", StringComparison.Ordinal) ||
                    (!IsBuiltInConvertibleShaderName(shader.name) &&
                     (shaderPath.EndsWith(".shader", StringComparison.OrdinalIgnoreCase) || shaderPath.EndsWith(".shadergraph", StringComparison.OrdinalIgnoreCase)));
                if (customUrp && (!shader.isSupported || shader.passCount == 0)) m_errors.Add(string.Format(T("materialShaderUnsupported"), material.name, shader.name));
            }
        }

        private void WithNexusLighting(string tempAssetRoot, Action build)
        {
            var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(renderer, tempAssetRoot + "/Forward.asset");
            ResourceReloader.ReloadAllNullIn(renderer, UniversalRenderPipelineAsset.packagePath);
            AssetDatabase.SaveAssetIfDirty(renderer);
            var pipeline = UniversalRenderPipelineAsset.Create(renderer);
            pipeline.shadowCascadeCount = 4;
            using (var profile = new SerializedObject(pipeline))
            {
                profile.FindProperty("m_AdditionalLightShadowsSupported").boolValue = true;
                profile.FindProperty("m_SoftShadowsSupported").boolValue = true;
                profile.ApplyModifiedPropertiesWithoutUndo();
            }
            AssetDatabase.CreateAsset(pipeline, tempAssetRoot + "/Lighting.asset");

            var levels = QualitySettings.GetActiveQualityLevelsForPlatform("Standalone");
            if (levels.Length == 0 || !AssetDatabase.Contains(pipeline) || !AssetDatabase.Contains(renderer)) throw new InvalidOperationException(T("lightingUnavailable"));
            int index = levels.OrderBy(i => i == QualitySettings.GetQualityLevel()).First();
            using (var settings = new SerializedObject(QualitySettings.GetQualitySettings()))
            {
                var slot = settings.FindProperty("m_QualitySettings").GetArrayElementAtIndex(index).FindPropertyRelative("customRenderPipeline");
                var original = slot.objectReferenceValue;
                if (original == null && slot.objectReferenceInstanceIDValue != 0) throw new InvalidOperationException(T("lightingUnavailable"));
                try
                {
                    slot.objectReferenceValue = pipeline;
                    settings.ApplyModifiedPropertiesWithoutUndo();
                    if (QualitySettings.GetRenderPipelineAssetAt(index) != pipeline) throw new InvalidOperationException(T("lightingUnavailable"));
                    build();
                }
                finally
                {
                    settings.Update();
                    slot.objectReferenceValue = original;
                    settings.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }

        private static string[] GetBundleAssetNames(IEnumerable<ExportItem> items, IEnumerable<string> createdAssets)
        {
            var assetNames = new HashSet<string>(items.Select(item => item.assetPath), StringComparer.OrdinalIgnoreCase);
            foreach (var path in createdAssets.Where(path => !path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))) assetNames.Add(path);
            foreach (var terrainData in items.Select(item => item.source).Where(root => root != null)
                .SelectMany(root => root.GetComponentsInChildren<Terrain>(true).Select(terrain => terrain.terrainData)
                    .Concat(root.GetComponentsInChildren<TerrainCollider>(true).Select(collider => collider.terrainData)))
                .Where(data => data != null))
                AddTerrainDataAssetPath(assetNames, terrainData);
            foreach (var renderer in items.Select(item => item.source).Where(root => root != null).SelectMany(root => root.GetComponentsInChildren<Renderer>(true)))
            {
                AddMaterialAssetPaths(assetNames, renderer.sharedMaterials);
            }
            foreach (var terrain in items.Select(item => item.source).Where(root => root != null).SelectMany(root => root.GetComponentsInChildren<Terrain>(true)))
            {
                AddMaterialAssetPaths(assetNames, new[] { terrain.materialTemplate });
            }
            foreach (var projector in items.Select(item => item.source).Where(root => root != null).SelectMany(GetDecalProjectors))
            {
                AddDecalMaterialAssets(assetNames, GetDecalMaterial(projector));
            }
            foreach (var root in items.Select(item => item.source).Where(root => root != null))
            {
                AddPreservedComponentAssets(assetNames, root);
            }
            return assetNames.OrderBy(path => path, StringComparer.OrdinalIgnoreCase).ToArray();
        }

        private static void AddPreservedComponentAssets(HashSet<string> assetNames, GameObject root)
        {
            foreach (var component in root.GetComponentsInChildren<Component>(true))
            {
                if (component == null || !IsPreservedSceneComponent(component)) continue;
                if (component.GetType().FullName != "UnityEngine.Rendering.Volume") continue;
                var property = component.GetType().GetProperty("sharedProfile", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public);
                var profile = property?.GetValue(component, null) as UnityEngine.Object;
                if (profile != null) AddPackageAssetPath(assetNames, AssetDatabase.GetAssetPath(profile));
            }
        }

        private static void AddMaterialAssetPaths(HashSet<string> assetNames, IEnumerable<Material> materials)
        {
            foreach (var material in materials ?? Array.Empty<Material>())
            {
                if (material == null) continue;
                AddPackageAssetPath(assetNames, AssetDatabase.GetAssetPath(material));
                if (material.shader == null) continue;
                string shaderPath = AssetDatabase.GetAssetPath(material.shader);
                if (!string.IsNullOrWhiteSpace(shaderPath) &&
                    (shaderPath.EndsWith(".shader", StringComparison.OrdinalIgnoreCase) || shaderPath.EndsWith(".shadergraph", StringComparison.OrdinalIgnoreCase)))
                    AddPackageAssetPath(assetNames, shaderPath);
                for (int i = 0; i < material.shader.GetPropertyCount(); i++)
                {
                    if (material.shader.GetPropertyType(i) != ShaderPropertyType.Texture) continue;
                    var texture = material.GetTexture(material.shader.GetPropertyName(i));
                    if (texture != null) AddPackageAssetPath(assetNames, AssetDatabase.GetAssetPath(texture));
                }
            }
        }

        private static void AddDecalMaterialAssets(HashSet<string> assetNames, Material material)
        {
            if (material == null || material.shader == null) return;
            AddPackageAssetPath(assetNames, AssetDatabase.GetAssetPath(material));
            AddPackageAssetPath(assetNames, AssetDatabase.GetAssetPath(material.shader));
            for (int i = 0; i < material.shader.GetPropertyCount(); i++)
            {
                if (material.shader.GetPropertyType(i) != ShaderPropertyType.Texture) continue;
                var texture = material.GetTexture(material.shader.GetPropertyName(i));
                if (texture != null) AddPackageAssetPath(assetNames, AssetDatabase.GetAssetPath(texture));
            }
        }

        private static void AddPackageAssetPath(HashSet<string> assetNames, string path)
        {
            if (!string.IsNullOrWhiteSpace(path) &&
                (path.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase) || path.StartsWith("Packages/", StringComparison.OrdinalIgnoreCase)))
                assetNames.Add(path);
        }

        private static void AddTerrainDataAssetPath(HashSet<string> assetNames, TerrainData terrainData)
        {
            string path = AssetDatabase.GetAssetPath(terrainData);
            if (IsStandaloneAsset(terrainData, path)) AddPackageAssetPath(assetNames, path);
        }

        private static IEnumerable<Component> GetDecalProjectors(GameObject root)
        {
            return root.GetComponentsInChildren<Component>(true).Where(component => component != null && component.GetType().FullName == "UnityEngine.Rendering.Universal.DecalProjector");
        }

        private static Material GetDecalMaterial(Component projector)
        {
            var property = projector?.GetType().GetProperty("material", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public);
            return property?.GetValue(projector, null) as Material;
        }

        private void ValidateDecalMaterials(ExportItem item, GameObject bundledRoot)
        {
            var sourceProjectors = (m_source == SourceKind.CurrentScene
                ? item.source.GetComponents<Component>().Where(component => component != null && component.GetType().FullName == "UnityEngine.Rendering.Universal.DecalProjector")
                : GetDecalProjectors(item.source)).ToArray();
            var bundledProjectors = GetDecalProjectors(bundledRoot).ToArray();
            if (sourceProjectors.Length != bundledProjectors.Length) throw new InvalidDataException(string.Format(T("bundleRendererMissing"), item.name));
            var matched = new HashSet<Component>();
            foreach (var bundledProjector in bundledProjectors)
            {
                string bundledPath = GetRelativePath(bundledRoot.transform, bundledProjector.transform);
                var sourceProjector = sourceProjectors.FirstOrDefault(source => !matched.Contains(source) && GetRelativePath(item.source.transform, source.transform) == bundledPath);
                if (sourceProjector == null) throw new InvalidDataException(string.Format(T("bundleRendererMissing"), bundledProjector.name));
                matched.Add(sourceProjector);
                ValidateDecalMaterialPair(bundledProjector.name, GetDecalMaterial(sourceProjector), GetDecalMaterial(bundledProjector));
            }
        }

        private void ValidateDecalMaterialPair(string owner, Material source, Material bundled)
        {
            if (source == null || bundled == null) throw new InvalidDataException(string.Format(T("bundleMaterialInvalid"), owner, "missing decal material"));
            if (source.shader == null || bundled.shader == null || source.shader.name != bundled.shader.name)
                throw new InvalidDataException(string.Format(T("bundleMaterialInvalid"), bundled.name, bundled.shader != null ? bundled.shader.name : "missing decal shader"));
            for (int i = 0; i < source.shader.GetPropertyCount(); i++)
            {
                if (source.shader.GetPropertyType(i) != ShaderPropertyType.Texture) continue;
                string property = source.shader.GetPropertyName(i);
                var sourceTexture = source.GetTexture(property);
                if (sourceTexture != null && (!bundled.HasProperty(property) || bundled.GetTexture(property) == null))
                    throw new InvalidDataException(string.Format(T("bundleTextureInvalid"), bundled.name, property));
            }
        }

        private void ValidateParticleSystems(ExportItem item, GameObject bundledRoot)
        {
            var sourceParticles = m_source == SourceKind.CurrentScene
                ? item.source.GetComponents<ParticleSystem>()
                : item.source.GetComponentsInChildren<ParticleSystem>(true);
            var bundledParticles = bundledRoot.GetComponentsInChildren<ParticleSystem>(true);
            var matched = new HashSet<ParticleSystem>();
            foreach (var sourceParticle in sourceParticles)
            {
                if (sourceParticle == null) continue;
                string path = GetRelativePath(item.source.transform, sourceParticle.transform);
                var bundledParticle = bundledParticles.FirstOrDefault(candidate => !matched.Contains(candidate) && GetRelativePath(bundledRoot.transform, candidate.transform) == path);
                if (bundledParticle == null) throw new InvalidDataException(string.Format(T("bundleParticleMissing"), sourceParticle.name));
                matched.Add(bundledParticle);
                ValidateParticleRenderer(sourceParticle, bundledParticle);
                ValidateParticleModules(sourceParticle, bundledParticle);
            }
        }

        private void ValidateParticleRenderer(ParticleSystem source, ParticleSystem bundled)
        {
            var sourceRenderer = source.GetComponent<ParticleSystemRenderer>();
            var bundledRenderer = bundled.GetComponent<ParticleSystemRenderer>();
            if (sourceRenderer == null && bundledRenderer == null) return;
            if (sourceRenderer == null || bundledRenderer == null) throw new InvalidDataException(string.Format(T("bundleParticleRendererMissing"), source.name));
            var sourceMaterials = sourceRenderer.sharedMaterials ?? Array.Empty<Material>();
            var bundledMaterials = bundledRenderer.sharedMaterials ?? Array.Empty<Material>();
            var sourceStreams = GetVertexStreams(sourceRenderer);
            var bundledStreams = GetVertexStreams(bundledRenderer);
            if (sourceRenderer.renderMode != bundledRenderer.renderMode ||
                sourceRenderer.sortMode != bundledRenderer.sortMode ||
                GetUseCustomVertexStreams(sourceRenderer) != GetUseCustomVertexStreams(bundledRenderer) ||
                !sourceStreams.SequenceEqual(bundledStreams) ||
                sourceMaterials.Length != bundledMaterials.Length)
                throw new InvalidDataException(string.Format(T("bundleParticleRendererChanged"), source.name));
            for (int slot = 0; slot < sourceMaterials.Length; slot++)
            {
                var sourceMaterial = sourceMaterials[slot];
                var bundledMaterial = bundledMaterials[slot];
                if (sourceMaterial == null && bundledMaterial == null) continue;
                if (sourceMaterial == null || bundledMaterial == null || sourceMaterial.name != bundledMaterial.name)
                    throw new InvalidDataException(string.Format(T("bundleMaterialAssignmentChanged"), source.name, slot + 1, sourceMaterial != null ? sourceMaterial.name : "null"));
            }
        }

        private void ValidateParticleModules(ParticleSystem source, ParticleSystem bundled)
        {
            RequireParticleBool(source.name, "main.loop", source.main.loop, bundled.main.loop);
            RequireParticleBool(source.name, "main.playOnAwake", source.main.playOnAwake, bundled.main.playOnAwake);
            RequireParticleCurve(source.name, "main.startSize", source.main.startSize, bundled.main.startSize);
            RequireParticleCurve(source.name, "main.startLifetime", source.main.startLifetime, bundled.main.startLifetime);
            RequireParticleCurve(source.name, "emission.rateOverTime", source.emission.rateOverTime, bundled.emission.rateOverTime);
            RequireParticleBool(source.name, "customData.enabled", source.customData.enabled, bundled.customData.enabled);
            RequireParticleBool(source.name, "textureSheetAnimation.enabled", source.textureSheetAnimation.enabled, bundled.textureSheetAnimation.enabled);
            if (source.main.startColor.mode != bundled.main.startColor.mode ||
                (source.main.startColor.mode == ParticleSystemGradientMode.Color && source.main.startColor.color != bundled.main.startColor.color))
                throw new InvalidDataException(string.Format(T("bundleParticleModuleChanged"), source.name, "startColor"));
        }

        private void RequireParticleBool(string owner, string module, bool source, bool bundled)
        {
            if (source != bundled) throw new InvalidDataException(string.Format(T("bundleParticleModuleChanged"), owner, module));
        }

        private void RequireParticleCurve(string owner, string module, ParticleSystem.MinMaxCurve source, ParticleSystem.MinMaxCurve bundled)
        {
            if (!string.Equals(EditorJsonUtility.ToJson(source), EditorJsonUtility.ToJson(bundled), StringComparison.Ordinal))
                throw new InvalidDataException(string.Format(T("bundleParticleModuleChanged"), owner, module));
        }

        private void ValidatePreservedComponents(ExportItem item, GameObject bundledRoot)
        {
            var sourceComponents = (m_source == SourceKind.CurrentScene ? item.source.GetComponents<Component>() : item.source.GetComponentsInChildren<Component>(true))
                .Where(component => component != null && IsPreservedSceneComponent(component)).ToArray();
            var bundledComponents = bundledRoot.GetComponentsInChildren<Component>(true)
                .Where(component => component != null && IsPreservedSceneComponent(component)).ToArray();
            var matched = new HashSet<Component>();
            foreach (var sourceComponent in sourceComponents)
            {
                string path = GetRelativePath(item.source.transform, sourceComponent.transform);
                var bundledComponent = bundledComponents.FirstOrDefault(candidate => !matched.Contains(candidate) && candidate.GetType() == sourceComponent.GetType() && GetRelativePath(bundledRoot.transform, candidate.transform) == path);
                if (bundledComponent == null) throw new InvalidDataException(string.Format(T("bundlePreservedComponentMissing"), sourceComponent.name, sourceComponent.GetType().FullName));
                matched.Add(bundledComponent);
                if (sourceComponent.GetType().FullName != "UnityEngine.Rendering.Volume") continue;
                var sourceProfile = GetVolumeProfile(sourceComponent);
                var bundledProfile = GetVolumeProfile(bundledComponent);
                if ((sourceProfile == null) != (bundledProfile == null) || (sourceProfile != null && sourceProfile.name != bundledProfile.name))
                    throw new InvalidDataException(string.Format(T("bundleVolumeChanged"), sourceComponent.name));
            }
        }

        private static UnityEngine.Object GetVolumeProfile(Component volume)
        {
            var property = volume.GetType().GetProperty("sharedProfile", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public);
            return property?.GetValue(volume, null) as UnityEngine.Object;
        }

        private static bool GetUseCustomVertexStreams(ParticleSystemRenderer renderer)
        {
            var serialized = new SerializedObject(renderer);
            var property = serialized.FindProperty("m_UseCustomVertexStreams");
            return property != null && property.boolValue;
        }

        private static int[] GetVertexStreams(ParticleSystemRenderer renderer)
        {
            var serialized = new SerializedObject(renderer);
            var property = serialized.FindProperty("m_VertexStreams");
            if (property == null || !property.isArray) return Array.Empty<int>();
            var streams = new int[property.arraySize];
            for (int i = 0; i < streams.Length; i++) streams[i] = property.GetArrayElementAtIndex(i).intValue;
            return streams;
        }

        private void ValidateBuiltBundle(string bundlePath, IEnumerable<ExportItem> items)
        {
            var bundle = AssetBundle.LoadFromFile(bundlePath);
            if (bundle == null) throw new InvalidDataException(T("bundleBuildFailed"));
            try
            {
                foreach (var item in items)
                {
                    var bundledRoot = bundle.LoadAsset<GameObject>(item.assetPath);
                    if (bundledRoot == null) throw new InvalidDataException(string.Format(T("bundleBuildFailed"), item.name));
                    var sourceRenderers = item.source.GetComponentsInChildren<Renderer>(true);
                    var bundledRenderers = bundledRoot.GetComponentsInChildren<Renderer>(true);
                    var matchedSourceRenderers = new HashSet<Renderer>();
                    foreach (var bundledRenderer in bundledRenderers)
                    {
                        var sourceRenderer = sourceRenderers.FirstOrDefault(source => !matchedSourceRenderers.Contains(source) && source.GetType() == bundledRenderer.GetType() && GetRelativePath(item.source.transform, source.transform) == GetRelativePath(bundledRoot.transform, bundledRenderer.transform));
                        if (sourceRenderer == null) throw new InvalidDataException(string.Format(T("bundleRendererMissing"), bundledRenderer.name));
                        matchedSourceRenderers.Add(sourceRenderer);
                        var bundledMaterials = bundledRenderer.sharedMaterials;
                        var sourceMaterials = sourceRenderer.sharedMaterials;
                        ValidateMaterialAssignments(bundledRenderer.name, sourceMaterials, bundledMaterials);
                        for (int slot = 0; slot < bundledMaterials.Length; slot++)
                        {
                            var bundledMaterial = bundledMaterials[slot];
                            if (bundledMaterial == null) continue;
                            if (bundledMaterial.shader == null || ((!bundledMaterial.shader.isSupported || bundledMaterial.shader.passCount == 0) && !IsBuiltInConvertibleShaderName(bundledMaterial.shader.name))) throw new InvalidDataException(string.Format(T("bundleMaterialInvalid"), bundledMaterial.name, bundledMaterial.shader != null ? bundledMaterial.shader.name : "missing"));
                            var sourceMaterial = slot < sourceMaterials.Length ? sourceMaterials[slot] : null;
                            if (sourceMaterial == null || sourceMaterial.shader == null || IsBuiltInConvertibleShaderName(sourceMaterial.shader.name)) continue;
                            if (sourceMaterial.shader.name != bundledMaterial.shader.name) throw new InvalidDataException(string.Format(T("bundleMaterialShaderChanged"), bundledMaterial.name, sourceMaterial.shader.name, bundledMaterial.shader.name));
                            if (sourceMaterial.renderQueue != bundledMaterial.renderQueue)
                                throw new InvalidDataException(string.Format(T("bundleMaterialQueueChanged"), GetHierarchyPath(sourceRenderer.transform),
                                    sourceMaterial.name, sourceMaterial.shader.name, sourceMaterial.renderQueue, bundledMaterial.renderQueue));
                            var sourceKeywords = sourceMaterial.shaderKeywords ?? Array.Empty<string>();
                            var bundledKeywords = bundledMaterial.shaderKeywords ?? Array.Empty<string>();
                            if (!ShaderKeywordsMatch(sourceKeywords, bundledKeywords))
                                throw new InvalidDataException(string.Format(T("bundleMaterialKeywordsChanged"), GetHierarchyPath(sourceRenderer.transform),
                                    sourceMaterial.name, sourceMaterial.shader.name, string.Join(", ", sourceKeywords.Except(bundledKeywords)),
                                    string.Join(", ", bundledKeywords.Except(sourceKeywords))));
                            for (int i = 0; i < sourceMaterial.shader.GetPropertyCount(); i++)
                            {
                                if (sourceMaterial.shader.GetPropertyType(i) != ShaderPropertyType.Texture) continue;
                                string property = sourceMaterial.shader.GetPropertyName(i);
                                var sourceTexture = sourceMaterial.GetTexture(property);
                                if (sourceTexture != null && (!bundledMaterial.HasProperty(property) || bundledMaterial.GetTexture(property) == null)) throw new InvalidDataException(string.Format(T("bundleTextureInvalid"), bundledMaterial.name, property));
                            }
                        }
                    }
                    ValidateMeshAssignments(item, bundledRoot);
                    ValidateTerrainData(item, bundledRoot);
                    ValidateDecalMaterials(item, bundledRoot);
                    ValidateParticleSystems(item, bundledRoot);
                    ValidatePreservedComponents(item, bundledRoot);
                }
            }
            finally
            {
                bundle.Unload(true);
            }
        }

        private void ValidateMeshAssignments(ExportItem item, GameObject bundledRoot)
        {
            var bundledTransforms = bundledRoot.GetComponentsInChildren<Transform>(true).ToDictionary(transform => GetMeshOwnerPath(bundledRoot.transform, transform), StringComparer.Ordinal);
            var sourceTransforms = m_source == SourceKind.CurrentScene ? new[] { item.source.transform } : item.source.GetComponentsInChildren<Transform>(true);
            foreach (var sourceTransform in sourceTransforms)
            {
                string path = GetMeshOwnerPath(item.source.transform, sourceTransform);
                if (!bundledTransforms.TryGetValue(path, out var bundledTransform)) throw new InvalidDataException($"Export bundle is missing mesh owner '{path}' in '{item.name}'");
                var sourceFilters = sourceTransform.GetComponents<MeshFilter>();
                var bundledFilters = bundledTransform.GetComponents<MeshFilter>();
                if (sourceFilters.Length != bundledFilters.Length) throw new InvalidDataException($"Export bundle has a different MeshFilter count at '{path}' in '{item.name}'");
                for (int i = 0; i < sourceFilters.Length; i++) ValidateBundledMesh(sourceFilters[i].sharedMesh, bundledFilters[i].sharedMesh, item.name, path, "MeshFilter", i);
                var sourceSkinned = sourceTransform.GetComponents<SkinnedMeshRenderer>();
                var bundledSkinned = bundledTransform.GetComponents<SkinnedMeshRenderer>();
                if (sourceSkinned.Length != bundledSkinned.Length) throw new InvalidDataException($"Export bundle has a different SkinnedMeshRenderer count at '{path}' in '{item.name}'");
                for (int i = 0; i < sourceSkinned.Length; i++) ValidateBundledMesh(sourceSkinned[i].sharedMesh, bundledSkinned[i].sharedMesh, item.name, path, "SkinnedMeshRenderer", i);
                var sourceColliders = sourceTransform.GetComponents<MeshCollider>();
                var bundledColliders = bundledTransform.GetComponents<MeshCollider>();
                if (sourceColliders.Length != bundledColliders.Length) throw new InvalidDataException($"Export bundle has a different MeshCollider count at '{path}' in '{item.name}'");
                for (int i = 0; i < sourceColliders.Length; i++) ValidateBundledMesh(sourceColliders[i].sharedMesh, bundledColliders[i].sharedMesh, item.name, path, "MeshCollider", i);
            }
        }

        private static string GetMeshOwnerPath(Transform root, Transform current)
        {
            var parts = new Stack<string>();
            for (var cursor = current; cursor != null && cursor != root; cursor = cursor.parent) parts.Push(cursor.name + "[" + cursor.GetSiblingIndex() + "]");
            return string.Join("/", parts);
        }

        private static void ValidateBundledMesh(Mesh source, Mesh bundled, string prefabName, string path, string component, int index)
        {
            if (source == null && bundled == null) return;
            if (source == null || bundled == null) throw new InvalidDataException($"Export bundle mesh is missing: {prefabName}/{path}/{component}/{index}");
            if (source.vertexCount != bundled.vertexCount || source.subMeshCount != bundled.subMeshCount || source.indexFormat != bundled.indexFormat || source.bounds != bundled.bounds)
                throw new InvalidDataException($"Export bundle mesh differs from source: {prefabName}/{path}/{component}/{index}");
            if (!source.isReadable || !bundled.isReadable) return;
            string channel = !source.vertices.SequenceEqual(bundled.vertices) ? "vertices" :
                !source.normals.SequenceEqual(bundled.normals) ? "normals" :
                !source.tangents.SequenceEqual(bundled.tangents) ? "tangents" :
                !source.uv.SequenceEqual(bundled.uv) ? "uv" :
                !source.uv2.SequenceEqual(bundled.uv2) ? "uv2" :
                !source.uv3.SequenceEqual(bundled.uv3) ? "uv3" :
                !source.uv4.SequenceEqual(bundled.uv4) ? "uv4" :
                !source.colors.SequenceEqual(bundled.colors) ? "colors" :
                !source.boneWeights.SequenceEqual(bundled.boneWeights) ? "boneWeights" :
                !source.bindposes.SequenceEqual(bundled.bindposes) ? "bindposes" : null;
            if (channel != null) throw new InvalidDataException($"Export bundle mesh data differs from source: {prefabName}/{path}/{component}/{index} ({channel})");
            for (int subMesh = 0; subMesh < source.subMeshCount; subMesh++)
                if (source.GetTopology(subMesh) != bundled.GetTopology(subMesh) || !source.GetIndices(subMesh).SequenceEqual(bundled.GetIndices(subMesh)))
                    throw new InvalidDataException($"Export bundle mesh indices differ from source: {prefabName}/{path}/{component}/{index}");
        }

        private void ValidateTerrainData(ExportItem item, GameObject bundledRoot)
        {
            var sourceTerrains = m_source == SourceKind.CurrentScene ? item.source.GetComponents<Terrain>() : item.source.GetComponentsInChildren<Terrain>(true);
            foreach (var sourceTerrain in sourceTerrains)
            {
                var path = GetRelativePath(item.source.transform, sourceTerrain.transform);
                var bundledTerrain = bundledRoot.GetComponentsInChildren<Terrain>(true).FirstOrDefault(candidate => GetRelativePath(bundledRoot.transform, candidate.transform) == path);
                if (sourceTerrain.terrainData == null) continue;
                if (bundledTerrain == null) throw new InvalidDataException(string.Format(T("bundleTerrainMissing"), sourceTerrain.name));
                if (bundledTerrain.terrainData == null) throw new InvalidDataException(string.Format(T("bundleTerrainDataMissing"), sourceTerrain.name));
                if (!TerrainDataMatches(sourceTerrain.terrainData, bundledTerrain.terrainData))
                    throw new InvalidDataException(string.Format(T("bundleTerrainDataChanged"), sourceTerrain.name));
            }

            var sourceColliders = m_source == SourceKind.CurrentScene ? item.source.GetComponents<TerrainCollider>() : item.source.GetComponentsInChildren<TerrainCollider>(true);
            foreach (var sourceCollider in sourceColliders)
            {
                var path = GetRelativePath(item.source.transform, sourceCollider.transform);
                var bundledCollider = bundledRoot.GetComponentsInChildren<TerrainCollider>(true).FirstOrDefault(candidate => GetRelativePath(bundledRoot.transform, candidate.transform) == path);
                if (sourceCollider.terrainData == null) continue;
                if (bundledCollider == null) throw new InvalidDataException(string.Format(T("bundleTerrainMissing"), sourceCollider.name));
                if (bundledCollider.terrainData == null) throw new InvalidDataException(string.Format(T("bundleTerrainDataMissing"), sourceCollider.name));
                if (!TerrainDataMatches(sourceCollider.terrainData, bundledCollider.terrainData))
                    throw new InvalidDataException(string.Format(T("bundleTerrainDataChanged"), sourceCollider.name));
            }
        }

        private static bool TerrainDataMatches(TerrainData source, TerrainData bundled)
        {
            if (source == null || bundled == null || source.heightmapResolution != bundled.heightmapResolution || source.size != bundled.size ||
                source.alphamapResolution != bundled.alphamapResolution || source.terrainLayers.Length != bundled.terrainLayers.Length ||
                source.detailPrototypes.Length != bundled.detailPrototypes.Length || source.treePrototypes.Length != bundled.treePrototypes.Length) return false;
            int last = source.heightmapResolution - 1;
            var samples = new[] { Vector2Int.zero, new Vector2Int(0, last), new Vector2Int(last, 0), new Vector2Int(last, last), new Vector2Int(last / 2, last / 2) };
            foreach (var sample in samples)
                if (source.GetHeights(sample.x, sample.y, 1, 1)[0, 0] != bundled.GetHeights(sample.x, sample.y, 1, 1)[0, 0]) return false;
            return true;
        }

        private void ValidateMaterialAssignments(string rendererName, Material[] sourceMaterials, Material[] bundledMaterials)
        {
            int materialCount = Math.Max(sourceMaterials.Length, bundledMaterials.Length);
            for (int index = 0; index < materialCount; index++)
            {
                var sourceMaterial = index < sourceMaterials.Length ? sourceMaterials[index] : null;
                var bundledMaterial = index < bundledMaterials.Length ? bundledMaterials[index] : null;
                if (sourceMaterial != null && bundledMaterial == null) throw new InvalidDataException(string.Format(T("bundleMaterialAssignmentChanged"), rendererName, index + 1, sourceMaterial.name));
            }
        }

        private static bool IsBuiltInConvertibleShaderName(string name)
        {
            return name == "Standard" || name == "Standard (Specular setup)" || name.StartsWith("Legacy Shaders/", StringComparison.OrdinalIgnoreCase) ||
                name.StartsWith("Mobile/", StringComparison.OrdinalIgnoreCase) || name.StartsWith("Unlit/", StringComparison.OrdinalIgnoreCase) ||
                name.StartsWith("Nature/", StringComparison.OrdinalIgnoreCase) || name.StartsWith("Hidden/Terrain", StringComparison.OrdinalIgnoreCase) ||
                name.StartsWith("glTF/Pbr", StringComparison.Ordinal);
        }

        private static bool IsEditorCompatibleBundleTarget(BuildTarget target)
        {
            return Application.platform == RuntimePlatform.LinuxEditor && target == BuildTarget.StandaloneLinux64 ||
                Application.platform == RuntimePlatform.WindowsEditor && target == BuildTarget.StandaloneWindows64 ||
                Application.platform == RuntimePlatform.OSXEditor && target == BuildTarget.StandaloneOSX;
        }

        private static List<GameObject> GetSceneObjects()
        {
            var objects = new List<GameObject>();
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects().Where(root => root != null && root.hideFlags == HideFlags.None))
            {
                AddSceneObject(root.transform, objects);
            }
            return objects;
        }

        private static void AddSceneObject(Transform source, List<GameObject> objects)
        {
            objects.Add(source.gameObject);
            foreach (Transform child in source)
            {
                AddSceneObject(child, objects);
            }
        }

        private static string BuildAssetSignature(GameObject root, Dictionary<int, int> transientReferences)
        {
            var builder = new StringBuilder();
            builder.Append(root.activeSelf).Append('|').Append(root.layer).Append('|').Append(root.tag);
            var transforms = root.GetComponentsInChildren<Transform>(true);
            foreach (var transform in transforms)
            {
                builder.Append("|T|").Append(GetRelativePath(root.transform, transform));
                if (transform != root.transform)
                {
                    builder.Append('|').Append(transform.localPosition).Append('|').Append(transform.localRotation).Append('|').Append(transform.localScale);
                }
                builder.Append('|').Append(transform.gameObject.activeSelf).Append('|').Append(transform.gameObject.layer).Append('|').Append(transform.gameObject.tag);
            }

            var components = root.GetComponentsInChildren<Component>(true);
            foreach (var component in components)
            {
                if (component == null || component is Transform || component is LODGroup) continue;
                builder.Append("|C|").Append(GetRelativePath(root.transform, component.transform));
                builder.Append('|').Append(component.GetType().AssemblyQualifiedName);
                if (!(component is MonoBehaviour))
                {
                    builder.Append('|').Append(EditorJsonUtility.ToJson(component));
                    var property = new SerializedObject(component).GetIterator();
                    while (property.Next(true))
                    {
                        if (property.propertyType != SerializedPropertyType.ObjectReference || property.propertyPath == "m_GameObject") continue;
                        var reference = property.objectReferenceValue;
                        if (reference == null || EditorUtility.IsPersistent(reference)) continue;
                        int id = reference.GetInstanceID();
                        if (!transientReferences.TryGetValue(id, out int ordinal))
                        {
                            ordinal = transientReferences.Count;
                            transientReferences.Add(id, ordinal);
                        }
                        builder.Append('|').Append(property.propertyPath).Append('=').Append(ordinal);
                    }
                }
            }

            using var sha = SHA1.Create();
            return Hex(sha.ComputeHash(Encoding.UTF8.GetBytes(builder.ToString())));
        }

        private static string GetRelativePath(Transform root, Transform current)
        {
            var names = new Stack<string>();
            var cursor = current;
            while (cursor != null && cursor != root)
            {
                names.Push(cursor.name);
                cursor = cursor.parent;
            }
            return string.Join("/", names);
        }

        private static GameObject CreateSingleObjectClone(GameObject source)
        {
            var clone = Instantiate(source);
            clone.name = source.name;
            clone.layer = source.layer;
            clone.tag = source.tag;
            clone.SetActive(source.activeSelf);

            for (int i = clone.transform.childCount - 1; i >= 0; i--)
                DestroyImmediate(clone.transform.GetChild(i).gameObject);

            foreach (var component in clone.GetComponents<Component>())
            {
                if (component == null || component is Transform) continue;
                if (component is LODGroup || (component is MonoBehaviour && !IsPreservedSceneComponent(component)))
                    DestroyImmediate(component);
            }
            return clone;
        }

        private void PrepareBundleClone(GameObject clone, string tempAssetRoot, List<string> createdAssets, Dictionary<int, Mesh> generatedMeshAssets, Dictionary<Material, Material> materialCopies, List<string> warnings)
        {
            var terrainDataCopies = new Dictionary<int, TerrainData>();
            foreach (var filter in clone.GetComponentsInChildren<MeshFilter>(true))
                filter.sharedMesh = EnsureBundleMesh(filter.sharedMesh, tempAssetRoot, createdAssets, generatedMeshAssets, warnings);
            foreach (var renderer in clone.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                renderer.sharedMesh = EnsureBundleMesh(renderer.sharedMesh, tempAssetRoot, createdAssets, generatedMeshAssets, warnings);
            foreach (var collider in clone.GetComponentsInChildren<MeshCollider>(true))
                collider.sharedMesh = EnsureBundleMesh(collider.sharedMesh, tempAssetRoot, createdAssets, generatedMeshAssets, warnings);
            foreach (var terrain in clone.GetComponentsInChildren<Terrain>(true))
            {
                terrain.terrainData = CreateBundleTerrainData(terrain.terrainData, tempAssetRoot, createdAssets, terrainDataCopies, warnings);
                terrain.materialTemplate = EnsureBundleMaterial(terrain.materialTemplate, tempAssetRoot, createdAssets, materialCopies, warnings);
            }
            foreach (var collider in clone.GetComponentsInChildren<TerrainCollider>(true))
                collider.terrainData = CreateBundleTerrainData(collider.terrainData, tempAssetRoot, createdAssets, terrainDataCopies, warnings);
            foreach (var renderer in clone.GetComponentsInChildren<Renderer>(true))
            {
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                    materials[i] = EnsureBundleMaterial(materials[i], tempAssetRoot, createdAssets, materialCopies, warnings);
                renderer.sharedMaterials = materials;
            }
        }

        private static string BundleAssetFileName(string prefix, UnityEngine.Object source, string extension)
        {
            using var sha = SHA1.Create();
            string hash = Hex(sha.ComputeHash(Encoding.UTF8.GetBytes(source.GetInstanceID() + ":" + source.name)));
            return prefix + "_" + hash.Substring(0, 12) + extension;
        }

        private static bool TryCreateTempAsset(UnityEngine.Object copy, string tempAssetRoot, string prefix, string extension, List<string> createdAssets, out string assetPath, out string error)
        {
            assetPath = null;
            error = null;
            try
            {
                assetPath = AssetDatabase.GenerateUniqueAssetPath(tempAssetRoot + "/" + BundleAssetFileName(prefix, copy, extension));
                AssetDatabase.CreateAsset(copy, assetPath);
                if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(assetPath) == null)
                {
                    error = "the asset was not imported";
                    return false;
                }
                createdAssets.Add(assetPath);
                return true;
            }
            catch (Exception exception)
            {
                error = exception.Message;
                return false;
            }
        }

        private Mesh EnsureBundleMesh(Mesh source, string tempAssetRoot, List<string> createdAssets, Dictionary<int, Mesh> generatedMeshAssets, List<string> warnings)
        {
            if (source == null) return null;
            string sourcePath = AssetDatabase.GetAssetPath(source);
            if (AssetDatabase.Contains(source) && !string.IsNullOrWhiteSpace(sourcePath)) return source;
            if (generatedMeshAssets.TryGetValue(source.GetInstanceID(), out var cached)) return cached;
            var copy = UnityEngine.Object.Instantiate(source);
            copy.name = source.name;
            if (TryCreateTempAsset(copy, tempAssetRoot, "mesh", ".asset", createdAssets, out _, out var error))
            {
                generatedMeshAssets.Add(source.GetInstanceID(), copy);
                return copy;
            }
            warnings.Add(string.Format(T("tempAssetFallback"), source.name, error));
            generatedMeshAssets.Add(source.GetInstanceID(), source);
            return source;
        }

        private TerrainData CreateBundleTerrainData(TerrainData source, string tempAssetRoot, List<string> createdAssets, Dictionary<int, TerrainData> copies, List<string> warnings)
        {
            if (source == null) return null;
            if (copies.TryGetValue(source.GetInstanceID(), out var cached)) return cached;
            string sourcePath = AssetDatabase.GetAssetPath(source);
            if (IsStandaloneAsset(source, sourcePath))
            {
                copies[source.GetInstanceID()] = source;
                return source;
            }
            var copy = UnityEngine.Object.Instantiate(source);
            copy.name = source.name;
            if (TryCreateTempAsset(copy, tempAssetRoot, "terrain", ".asset", createdAssets, out _, out var error))
            {
                copies[source.GetInstanceID()] = copy;
                return copy;
            }
            warnings.Add(string.Format(T("tempAssetFallback"), source.name, error));
            copies[source.GetInstanceID()] = source;
            return source;
        }

        private Material EnsureBundleMaterial(Material source, string tempAssetRoot, List<string> createdAssets, Dictionary<Material, Material> copies, List<string> warnings)
        {
            if (source == null) return null;
            string sourcePath = AssetDatabase.GetAssetPath(source);
            if (sourcePath.StartsWith("Library/", StringComparison.OrdinalIgnoreCase) || sourcePath.StartsWith("Resources/", StringComparison.OrdinalIgnoreCase)) return source;
            if (IsStandaloneAsset(source, sourcePath)) return source;
            if (copies.TryGetValue(source, out var cached)) return cached;
            var copy = UnityEngine.Object.Instantiate(source);
            copy.name = source.name;
            copy.renderQueue = source.renderQueue;
            if (TryCreateTempAsset(copy, tempAssetRoot, "mat", ".mat", createdAssets, out _, out var error))
            {
                copies.Add(source, copy);
                return copy;
            }
            warnings.Add(string.Format(T("tempMaterialFallback"), source.name, error));
            copies[source] = source;
            return source;
        }

        private static bool ShaderKeywordsMatch(string[] source, string[] copy)
        {
            return source.SequenceEqual(copy) || new HashSet<string>(source, StringComparer.Ordinal).SetEquals(copy);
        }

        private static void RestoreMaterialSettings(Dictionary<Material, Material> materialCopies)
        {
            foreach (var pair in materialCopies)
            {
                var source = pair.Key;
                var copy = pair.Value;
                if (copy == source) continue;
                var keywords = source.shaderKeywords ?? Array.Empty<string>();
                bool keywordsChanged = !ShaderKeywordsMatch(keywords, copy.shaderKeywords ?? Array.Empty<string>());
                if (!keywordsChanged && copy.renderQueue == source.renderQueue) continue;
                if (keywordsChanged) copy.shaderKeywords = keywords;
                copy.renderQueue = source.renderQueue;
                EditorUtility.SetDirty(copy);
                AssetDatabase.SaveAssetIfDirty(copy);
            }
        }

        private static bool IsStandaloneAsset(UnityEngine.Object asset, string path)
        {
            return !string.IsNullOrWhiteSpace(path) &&
                (path.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase) || path.StartsWith("Packages/", StringComparison.OrdinalIgnoreCase)) &&
                !path.EndsWith(".unity", StringComparison.OrdinalIgnoreCase) &&
                !path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase) &&
                AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path) == asset;
        }

        private static string GetHierarchyPath(Transform source)
        {
            var names = new Stack<string>();
            var current = source;
            while (current != null)
            {
                names.Push(current.name);
                current = current.parent;
            }
            return string.Join("/", names);
        }

        private NxSceneInstance[] BuildInstances(List<ExportItem> items)
        {
            if (m_source != SourceKind.CurrentScene) return new NxSceneInstance[0];
            var indexes = items.Select((item, index) => new { item.source, index }).ToDictionary(value => value.source.GetInstanceID(), value => value.index);
            return items.Select(item => new NxSceneInstance
            {
                name = item.source.name,
                layer = LayerMask.LayerToName(item.source.layer),
                prefabId = item.id,
                parentIndex = item.source.transform.parent != null && indexes.TryGetValue(item.source.transform.parent.gameObject.GetInstanceID(), out var parentIndex) ? parentIndex : -1,
                parentPath = string.Empty,
                localPosition = item.source.transform.localPosition,
                localRotation = item.source.transform.localRotation,
                localScale = item.source.transform.localScale
            }).ToArray();
        }

        private NxSceneLodGroup[] BuildLodGroups(List<ExportItem> items, List<string> warnings = null)
        {
            if (m_source != SourceKind.CurrentScene) return Array.Empty<NxSceneLodGroup>();
            var indexes = items.Select((item, index) => new { item.source, index }).ToDictionary(value => value.source.GetInstanceID(), value => value.index);
            var groups = new List<NxSceneLodGroup>();
            var normalizedNames = new List<string>();
            int normalizedGroups = 0;
            for (int instanceIndex = 0; instanceIndex < items.Count; instanceIndex++)
            {
                var source = items[instanceIndex].source;
                var sourceGroups = source.GetComponents<LODGroup>();
                for (int componentIndex = 0; componentIndex < sourceGroups.Length; componentIndex++)
                {
                    var group = sourceGroups[componentIndex];
                    var sourceLods = group.GetLODs();
                    var levels = new NxSceneLodLevel[sourceLods.Length];
                    for (int lodIndex = 0; lodIndex < sourceLods.Length; lodIndex++)
                    {
                        var sourceRenderers = sourceLods[lodIndex].renderers ?? Array.Empty<Renderer>();
                        var renderers = new List<NxSceneLodRenderer>(sourceRenderers.Length);
                        foreach (var renderer in sourceRenderers)
                        {
                            if (renderer == null) continue;
                            if (!indexes.TryGetValue(renderer.gameObject.GetInstanceID(), out var rendererInstanceIndex))
                                throw new InvalidOperationException(T("lodRefsInvalid"));
                            var rendererComponents = renderer.gameObject.GetComponents<Renderer>();
                            int rendererComponentIndex = Array.IndexOf(rendererComponents, renderer);
                            if (rendererComponentIndex < 0) throw new InvalidOperationException(T("lodRefsInvalid"));
                            renderers.Add(new NxSceneLodRenderer { instanceIndex = rendererInstanceIndex, componentIndex = rendererComponentIndex });
                        }
                        levels[lodIndex] = new NxSceneLodLevel
                        {
                            transitionHeight = sourceLods[lodIndex].screenRelativeTransitionHeight,
                            fadeTransitionWidth = sourceLods[lodIndex].fadeTransitionWidth,
                            renderers = renderers.ToArray()
                        };
                    }
                    if (NormalizeLodLevels(levels) > 0)
                    {
                        normalizedGroups++;
                        normalizedNames.Add(source.name);
                    }
                    groups.Add(new NxSceneLodGroup
                    {
                        instanceIndex = instanceIndex,
                        componentIndex = componentIndex,
                        enabled = group.enabled,
                        fadeMode = (int)group.fadeMode,
                        animateCrossFading = group.animateCrossFading,
                        localReferencePoint = group.localReferencePoint,
                        size = group.size,
                        levels = levels
                    });
                }
            }
            if (normalizedGroups > 0 && warnings != null)
            {
                string message = string.Format(T("lodLevelsNormalized"), normalizedGroups, string.Join(", ", normalizedNames.Take(10)));
                warnings.Add(message);
                Debug.LogWarning("[NxSceneExport] " + message);
            }
            var result = groups.ToArray();
            NxSceneLodOwnership.NormalizeNestedRendererOwnership(result, BuildInstances(items));
            return result;
        }

        private static int NormalizeLodLevels(NxSceneLodLevel[] levels)
        {
            int changed = 0;
            var heights = new float[levels.Length];
            for (int i = 0; i < levels.Length; i++)
            {
                if (levels[i] == null)
                {
                    levels[i] = new NxSceneLodLevel { renderers = Array.Empty<NxSceneLodRenderer>() };
                    changed++;
                }
                var level = levels[i];
                if (level.renderers == null)
                {
                    level.renderers = Array.Empty<NxSceneLodRenderer>();
                    changed++;
                }
                float height = IsFinite(level.transitionHeight) ? Mathf.Clamp01(level.transitionHeight) : 0f;
                if (height != level.transitionHeight) changed++;
                heights[i] = height;
                float width = IsFinite(level.fadeTransitionWidth) ? Mathf.Clamp01(level.fadeTransitionWidth) : 0f;
                if (width != level.fadeTransitionWidth) changed++;
                level.fadeTransitionWidth = width;
            }
            Array.Sort(heights);
            Array.Reverse(heights);
            for (int i = 0; i < levels.Length; i++)
            {
                if (levels[i].transitionHeight != heights[i]) changed++;
                levels[i].transitionHeight = heights[i];
            }
            return changed;
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private NxSceneDiagnostics BuildDiagnostics(List<GameObject> roots, List<ExportItem> assetItems, List<ExportItem> items)
        {
            roots = roots ?? new List<GameObject>();
            var diagnostics = new NxSceneDiagnostics
            {
                exporterVersion = GetExporterVersion(),
                sceneName = SceneManager.GetActiveScene().name,
                rootCount = roots.Count,
                prefabCount = assetItems != null ? assetItems.Count : roots.Count,
                instanceCount = items != null ? items.Count : roots.Count,
                prefabs = Array.Empty<NxScenePrefabDiagnostics>(),
                removedComponents = Array.Empty<NxSceneRemovedComponent>(),
                warnings = Array.Empty<string>()
            };
            var prefabDiagnostics = new List<NxScenePrefabDiagnostics>();
            var removedComponents = new List<NxSceneRemovedComponent>();
            var warnings = new HashSet<string>(StringComparer.Ordinal);
            var prefabItems = assetItems ?? roots.Select(root => new ExportItem { source = root, name = root != null ? root.name : string.Empty }).ToList();
            int visualEffectCount = 0;
            int particleSystemCount = 0;
            foreach (var item in prefabItems)
            {
                if (item == null || item.source == null) continue;
                var sourceComponents = GetSourceComponents(item.source);
                var removed = sourceComponents.Where(IsRemovedComponent).ToArray();
                var entry = new NxScenePrefabDiagnostics
                {
                    name = item.name,
                    sourcePath = AssetDatabase.GetAssetPath(item.source),
                    sourceComponents = sourceComponents.Select(component => component.GetType().FullName).ToArray(),
                    exportedComponents = sourceComponents.Where(component => !IsRemovedComponent(component)).Select(component => component.GetType().FullName).ToArray(),
                    removedComponents = removed.Select(component => component.GetType().FullName).ToArray(),
                    visualEffectCount = sourceComponents.Count(IsVisualEffect),
                    particleSystemCount = sourceComponents.Count(component => component is ParticleSystem)
                };
                prefabDiagnostics.Add(entry);
                visualEffectCount += entry.visualEffectCount;
                particleSystemCount += entry.particleSystemCount;
                foreach (var component in removed)
                {
                    var removedEntry = new NxSceneRemovedComponent
                    {
                        path = GetHierarchyPath(component.transform),
                        component = component.GetType().FullName
                    };
                    removedComponents.Add(removedEntry);
                    if (IsVisualEffect(component)) warnings.Add(string.Format(T("vfxGraphRemoved"), removedEntry.path));
                }
            }
            diagnostics.prefabs = prefabDiagnostics.ToArray();
            diagnostics.removedComponents = removedComponents.ToArray();
            diagnostics.removedComponentCount = removedComponents.Count;
            diagnostics.visualEffectCount = visualEffectCount;
            diagnostics.particleSystemCount = particleSystemCount;
            diagnostics.warnings = warnings.ToArray();
            return diagnostics;
        }

        private Component[] GetSourceComponents(GameObject source)
        {
            var components = m_source == SourceKind.CurrentScene
                ? source.GetComponents<Component>()
                : source.GetComponentsInChildren<Component>(true);
            return components.Where(component => component != null).ToArray();
        }

        private bool IsRemovedComponent(Component component)
        {
            if (component == null || component is LODGroup) return false;
            if (!(component is MonoBehaviour)) return false;
            if (IsPreservedSceneComponent(component)) return false;
            return true;
        }

        private static bool IsPreservedSceneComponent(Component component)
        {
            if (component == null) return false;
            var type = component.GetType().FullName;
            return type == "UnityEngine.Rendering.Volume" ||
                   type == "UnityEngine.Rendering.Universal.UniversalAdditionalCameraData" ||
                   type == "UnityEngine.Rendering.Universal.UniversalAdditionalLightData" ||
                   type == "UnityEngine.Rendering.Universal.DecalProjector";
        }

        private static bool IsVisualEffect(Component component)
        {
            return component != null && component.GetType().FullName == "UnityEngine.VFX.VisualEffect";
        }

        private static string GetExporterVersion()
        {
            try
            {
                var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(NxSceneExporterWindow).Assembly);
                return package != null && !string.IsNullOrEmpty(package.version) ? package.version : "unknown";
            }
            catch
            {
                return "unknown";
            }
        }

        private static void LogDiagnostics(NxSceneDiagnostics diagnostics)
        {
            Debug.Log($"[NxSceneExport] diagnostics exporter={diagnostics.exporterVersion}; roots={diagnostics.rootCount}; prefabs={diagnostics.prefabCount}; instances={diagnostics.instanceCount}; particleSystems={diagnostics.particleSystemCount}; vfxGraphs={diagnostics.visualEffectCount}; removedComponents={diagnostics.removedComponentCount}");
            if (diagnostics.warnings != null)
                foreach (var warning in diagnostics.warnings.Take(50)) Debug.LogWarning("[NxSceneExport] " + warning);
            if (diagnostics.removedComponents != null)
                foreach (var removed in diagnostics.removedComponents.Take(50)) Debug.Log("[NxSceneExport] removed " + removed.component + " at " + removed.path);
        }

        private static NxSceneFileEntry[] BuildInventory(string root)
        {
            var files = Directory.GetFiles(root, "*", SearchOption.AllDirectories).Where(path => !path.EndsWith("manifest.json", StringComparison.OrdinalIgnoreCase) && IncludePackageFile(root, path)).OrderBy(path => path, StringComparer.OrdinalIgnoreCase);
            return files.Select(path => new NxSceneFileEntry
            {
                path = Relative(root, path).Replace('\\', '/'),
                sha256 = HashFile(path),
                size = new FileInfo(path).Length
            }).ToArray();
        }

        private static string HashFile(string path)
        {
            using var sha = SHA256.Create();
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 65536, FileOptions.SequentialScan);
            return Hex(sha.ComputeHash(stream));
        }

        private static bool RequiresScriptStrip(GameObject root)
        {
            return root.GetComponentsInChildren<MonoBehaviour>(true).Any(component => component != null);
        }

        private static List<ModelReadabilityState> MakeSourceMeshesReadable(List<ExportItem> items)
        {
            var states = new List<ModelReadabilityState>();
            var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var item in items)
            {
                foreach (var meshFilter in item.source.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (meshFilter != null && meshFilter.sharedMesh != null) paths.Add(AssetDatabase.GetAssetPath(meshFilter.sharedMesh));
                }
                foreach (var renderer in item.source.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    if (renderer != null && renderer.sharedMesh != null) paths.Add(AssetDatabase.GetAssetPath(renderer.sharedMesh));
                }
                foreach (var collider in item.source.GetComponentsInChildren<MeshCollider>(true))
                {
                    if (collider != null && collider.sharedMesh != null) paths.Add(AssetDatabase.GetAssetPath(collider.sharedMesh));
                }
            }

            try
            {
                foreach (var path in paths)
                {
                    if (string.IsNullOrEmpty(path)) continue;
                    var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                    if (importer == null || (importer.isReadable && importer.meshCompression == ModelImporterMeshCompression.Off)) continue;
                    states.Add(new ModelReadabilityState { path = path, wasReadable = importer.isReadable, meshCompression = importer.meshCompression });
                    importer.isReadable = true;
                    importer.meshCompression = ModelImporterMeshCompression.Off;
                    importer.SaveAndReimport();
                }
            }
            catch
            {
                RestoreSourceMeshReadability(states);
                throw;
            }
            return states;
        }

        private static void RestoreSourceMeshReadability(List<ModelReadabilityState> states)
        {
            foreach (var state in states)
            {
                var importer = AssetImporter.GetAtPath(state.path) as ModelImporter;
                if (importer == null || (importer.isReadable == state.wasReadable && importer.meshCompression == state.meshCompression)) continue;
                importer.isReadable = state.wasReadable;
                importer.meshCompression = state.meshCompression;
                importer.SaveAndReimport();
            }
        }

        private static void StripScripts(GameObject root)
        {
            var components = root.GetComponentsInChildren<MonoBehaviour>(true).Where(component => component != null && !IsPreservedSceneComponent(component)).ToList();
            while (components.Count > 0)
            {
                var component = components.FirstOrDefault(candidate => !components.Any(other => other != candidate && RequiresComponent(other.GetType(), candidate.GetType())));
                if (component == null) component = components[components.Count - 1];
                DestroyImmediate(component);
                components.Remove(component);
            }
        }

        private static bool RequiresComponent(Type componentType, Type requiredType)
        {
            var fields = new[] { "m_Type0", "m_Type1", "m_Type2" };
            foreach (var attribute in componentType.GetCustomAttributes(typeof(RequireComponent), true).Cast<RequireComponent>())
            {
                foreach (var fieldName in fields)
                {
                    var field = typeof(RequireComponent).GetField(fieldName, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
                    var type = field == null ? null : field.GetValue(attribute) as Type;
                    if (type != null && (type == requiredType || type.IsAssignableFrom(requiredType) || requiredType.IsAssignableFrom(type))) return true;
                }
            }
            return false;
        }

        private static void CreateZip(string output, string root)
        {
            using var stream = new FileStream(output, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            using var archive = new ZipArchive(stream, ZipArchiveMode.Create);
            foreach (var file in Directory.GetFiles(root, "*", SearchOption.AllDirectories))
            {
                string relative = Relative(root, file).Replace('\\', '/');
                if (!IncludePackageFile(root, file)) continue;
                var entry = archive.CreateEntry(relative, System.IO.Compression.CompressionLevel.NoCompression);
                using var entryStream = entry.Open();
                using var fileStream = File.OpenRead(file);
                fileStream.CopyTo(entryStream);
            }
        }

        private static bool IncludePackageFile(string root, string file)
        {
            string relative = Relative(root, file).Replace('\\', '/');
            if (file.EndsWith(".manifest", StringComparison.OrdinalIgnoreCase) || file.EndsWith(".manifest.meta", StringComparison.OrdinalIgnoreCase)) return false;
            return !relative.StartsWith("bundles/", StringComparison.OrdinalIgnoreCase) || relative.EndsWith(".bundle", StringComparison.OrdinalIgnoreCase);
        }

        private static void TryCaptureThumbnail(string output)
        {
            var camera = UnityEngine.Object.FindObjectsOfType<Camera>().FirstOrDefault(value => value != null && value.isActiveAndEnabled);
            if (camera == null) return;
            var previousTarget = camera.targetTexture;
            var previousActive = RenderTexture.active;
            var texture = new RenderTexture(640, 360, 24);
            var image = new Texture2D(640, 360, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = texture;
                camera.Render();
                RenderTexture.active = texture;
                image.ReadPixels(new Rect(0, 0, 640, 360), 0, 0);
                image.Apply();
                File.WriteAllBytes(output, image.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                DestroyImmediate(image);
                DestroyImmediate(texture);
            }
        }

        private static string StableId(string assetPath, string name, int index)
        {
            string value = string.IsNullOrEmpty(assetPath) ? SceneManager.GetActiveScene().path + "|" + name + "|" + index : AssetDatabase.AssetPathToGUID(assetPath);
            using var sha = SHA1.Create();
            return Hex(sha.ComputeHash(Encoding.UTF8.GetBytes(value)));
        }

        private static string Slug(string value)
        {
            var chars = value.ToLowerInvariant().Select(character => char.IsLetterOrDigit(character) ? character : '-').ToArray();
            return new string(chars).Trim('-');
        }

        private static string Sanitize(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return "package";
            foreach (var invalid in Path.GetInvalidFileNameChars()) value = value.Replace(invalid.ToString(), "_");
            var chars = value.Select(c => (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '-' || c == '_' || c == '.' || c == ' ' ? c : '_').ToArray();
            string cleaned = new string(chars).Trim().Trim('.');
            return string.IsNullOrWhiteSpace(cleaned) ? "package" : cleaned;
        }

        private static string Relative(string root, string path)
        {
            var basePath = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
            return Path.GetFullPath(path).StartsWith(basePath, StringComparison.OrdinalIgnoreCase) ? Path.GetFullPath(path).Substring(basePath.Length) : Path.GetFileName(path);
        }

        private static void EnsureAssetFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parts = path.Split('/');
            var current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                var next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }

        private static string ToAssetPath(string fullPath)
        {
            var data = Path.GetFullPath(Application.dataPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
            var full = Path.GetFullPath(fullPath);
            return full.StartsWith(data, StringComparison.OrdinalIgnoreCase) ? "Assets/" + full.Substring(data.Length).Replace('\\', '/') : "Assets";
        }

        private static string GetDefaultOutputFolder()
        {
            var folder = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            return string.IsNullOrEmpty(folder) ? Application.dataPath : folder;
        }

        private static string Hex(byte[] bytes)
        {
            return BitConverter.ToString(bytes).Replace("-", string.Empty).ToLowerInvariant();
        }

        private string T(string key)
        {
            var source = Application.systemLanguage == SystemLanguage.Portuguese ? Portuguese : English;
            return source.TryGetValue(key, out var value) ? value : key;
        }

        private void BeginCard(string title)
        {
            EditorGUILayout.BeginVertical("HelpBox");
            EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
        }

        private static void EndCard()
        {
            EditorGUILayout.EndVertical();
            GUILayout.Space(6);
        }
    }
}
#endif
