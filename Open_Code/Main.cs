using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using MelonLoader;
using Mono.Cecil;
using Rewired;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.UI;

[assembly: MelonInfo(typeof(GHPCModsMenu.ModsMenuMod), "GHPC Mods Menu", "1.2.2", "ZVerOboy125", null)]
[assembly: MelonGame(null, null)]
[assembly: AssemblyVersion("1.2.2.0")]
[assembly: AssemblyFileVersion("1.2.2.0")]

namespace GHPCModsMenu
{
    internal sealed class LangSwitch
    {
        private static readonly Color ColActive = new Color32(236, 236, 236, 255);
        private static readonly Color ColInactive = new Color32(140, 140, 140, 175);

        private GameObject _root;
        private Text _ruText;
        private Text _enText;

        public void Show()
        {
            if (_root != null || !RuApi.Loaded)
            {
                return;
            }
            try
            {
                Font font = Font.CreateDynamicFontFromOSFont(new string[] { "Segoe UI", "Arial" }, 24);
                if (font == null)
                {
                    return;
                }
                float num = Mathf.Sqrt((float)Screen.width / 1920f * ((float)Screen.height / 1080f));
                if (num <= 0f)
                {
                    num = 1f;
                }
                float x = (float)Screen.width * 0.06f;
                TMP_Text anchor = FindAnchor();
                if (anchor != null)
                {
                    Vector3[] corners = new Vector3[4];
                    anchor.rectTransform.GetWorldCorners(corners);
                    Vector3 pos = RectTransformUtility.WorldToScreenPoint((Camera)null, corners[0]);
                    if (pos.x > 0f && pos.x < (float)Screen.width * 0.5f)
                    {
                        x = pos.x;
                    }
                }
                _root = new GameObject("GHPCModsLangSwitch", new Type[] { typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster) });
                Canvas canvas = _root.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 50;
                CanvasScaler scaler = _root.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;
                float sx = x / num;
                float sy = 26f;
                float size = ((anchor != null && anchor.fontSize > 0f) ? Mathf.Clamp(anchor.fontSize, 16f, 26f) : 22f);
                _ruText = MakeItem(font, "Русский", size, sx, sy, delegate { Switch(true); });
                float w = _ruText.preferredWidth;
                _enText = MakeItem(font, "English", size, sx + w + size * 1.2f, sy, delegate { Switch(false); });
                UpdateColors();
            }
            catch (Exception ex)
            {
                MelonLogger.Warning("[GHPC_Mods_Menu] LangSwitch.Show: " + ex.Message);
                Destroy();
            }
        }

        public void Destroy()
        {
            if (_root != null)
            {
                UnityEngine.Object.Destroy(_root);
            }
            _root = null;
            _ruText = null;
            _enText = null;
        }

        private static void Switch(bool ru)
        {
            RuApi.SetEnabled(ru);
        }

        private void UpdateColors()
        {
            bool enabled = RuApi.Enabled;
            if (_ruText != null)
            {
                _ruText.color = enabled ? ColActive : ColInactive;
            }
            if (_enText != null)
            {
                _enText.color = enabled ? ColInactive : ColActive;
            }
        }

        private static TMP_Text FindAnchor()
        {
            TMP_Text result = null;
            TMP_Text changelog = null;
            TMP_Text[] texts = Resources.FindObjectsOfTypeAll<TMP_Text>();
            foreach (TMP_Text t in texts)
            {
                if (t == null || t.gameObject == null || !t.gameObject.activeInHierarchy)
                {
                    continue;
                }
                string lower = t.gameObject.name.ToLowerInvariant();
                if (changelog == null && lower.Contains("changelog"))
                {
                    changelog = t;
                }
                if (result == null)
                {
                    Transform parent = t.transform.parent;
                    Transform grand = ((parent != null) ? parent.parent : null);
                    if (parent != null && parent.name == "Tutorials" && grand != null && grand.name == "ButtonPanel")
                    {
                        result = t;
                    }
                }
            }
            return changelog ?? result;
        }

        private Text MakeItem(Font font, string label, float size, float x, float y, Action onClick)
        {
            GameObject go = new GameObject("Lang_" + label, new Type[] { typeof(RectTransform) });
            go.transform.SetParent(_root.transform, false);
            Text text = go.AddComponent<Text>();
            text.font = font;
            text.fontSize = Mathf.RoundToInt(size);
            text.alignment = TextAnchor.MiddleLeft;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.supportRichText = false;
            text.raycastTarget = true;
            text.color = ColInactive;
            text.text = label;
            RectTransform rt = text.rectTransform;
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0f, 0f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(Mathf.Max(20f, text.preferredWidth + 8f), size * 1.5f);
            Button button = go.AddComponent<Button>();
            button.targetGraphic = text;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.94f, 0.8f, 1f);
            colors.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = Color.white;
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.05f;
            button.colors = colors;
            button.onClick.AddListener(delegate { onClick(); });
            return text;
        }
    }

    public class ModsMenuMod : MelonMod
    {
        private const float ScanInterval = 0.5f;

        private string _modDir;
        private ModsPanel _panel;
        private readonly LangSwitch _lang = new LangSwitch();
        private bool _injected;
        private float _nextScan;

        public override void OnInitializeMelon()
        {
            _modDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? "";
            _panel = new ModsPanel(_modDir, delegate (string msg) { LoggerInstance.Msg(msg); });
            MelonEvents.OnUpdate.Subscribe(OnUpdateLoop, 0, false);
            LoggerInstance.Msg("Mods menu ready. Mods dir: " + _modDir);
        }

        public override void OnSceneWasLoaded(int buildIndex, string sceneName)
        {
            _injected = false;
            if (_panel != null && _panel.IsOpen)
            {
                _panel.Close();
            }
            _lang.Destroy();
            RuApi.ResetCache();
        }

        private void OnUpdateLoop()
        {
            if (_panel != null)
            {
                if (_panel.IsOpen)
                {
                    CancelGuard.Suppress();
                }
                else
                {
                    CancelGuard.Poll();
                }
                if (_panel.IsOpen && Input.GetKeyDown(KeyCode.Escape))
                {
                    _panel.Close();
                    LoggerInstance.Msg("Mods panel closed by ESC.");
                }
                if (Input.GetKeyDown(KeyCode.F7))
                {
                    if (_panel.IsOpen)
                    {
                        _panel.Close();
                    }
                    else
                    {
                        OpenPanel();
                    }
                }
                _panel.Tick();
            }
            if (!(Time.unscaledTime < _nextScan))
            {
                _nextScan = Time.unscaledTime + ScanInterval;
                if (!_injected)
                {
                    InjectMenuButton();
                }
            }
        }

        private void InjectMenuButton()
        {
            try
            {
                Button credits = null;
                Button[] buttons = Resources.FindObjectsOfTypeAll<Button>();
                foreach (Button b in buttons)
                {
                    if (b == null || b.gameObject == null || !b.gameObject.activeInHierarchy || b.name != "Credits")
                    {
                        continue;
                    }
                    Transform parent = b.transform.parent;
                    if (parent != null && parent.name == "ButtonPanel")
                    {
                        credits = b;
                        break;
                    }
                }
                if (credits == null)
                {
                    return;
                }
                Transform panelParent = credits.transform.parent;
                if (panelParent.Find("Mods") != null)
                {
                    _injected = true;
                    _lang.Show();
                    return;
                }
                GameObject clone = UnityEngine.Object.Instantiate<GameObject>(credits.gameObject, panelParent);
                clone.name = "Mods";
                clone.transform.SetSiblingIndex(credits.transform.GetSiblingIndex() + 1);
                RectTransform srcRt = (RectTransform)credits.transform;
                RectTransform dstRt = (RectTransform)clone.transform;
                dstRt.anchoredPosition = srcRt.anchoredPosition + new Vector2(0f, -42f);
                dstRt.localScale = srcRt.localScale;
                dstRt.localRotation = srcRt.localRotation;
                TMP_Text[] tmp = clone.GetComponentsInChildren<TMP_Text>(true);
                for (int i = 0; i < tmp.Length; i++)
                {
                    tmp[i].text = "Mods";
                }
                Text[] texts = clone.GetComponentsInChildren<Text>(true);
                for (int i = 0; i < texts.Length; i++)
                {
                    texts[i].text = "Mods";
                }
                Button button = clone.GetComponent<Button>();
                if (button == null)
                {
                    LoggerInstance.Warning("Cloned Credits button has no Button component.");
                    UnityEngine.Object.Destroy(clone);
                    return;
                }
                button.onClick = new Button.ButtonClickedEvent();
                button.onClick.AddListener(delegate { OpenPanel(); });
                _injected = true;
                LoggerInstance.Msg("Mods button added to the main menu.");
                _lang.Show();
            }
            catch (Exception ex)
            {
                LoggerInstance.Warning("InjectMenuButton: " + ex);
            }
        }

        private void OpenPanel()
        {
            try
            {
                _panel.Open();
                LoggerInstance.Msg("Mods panel opened.");
            }
            catch (Exception ex)
            {
                LoggerInstance.Warning("OpenPanel: " + ex);
            }
        }
    }

    internal sealed class ModInfo
    {
        public string Name = "";
        public string Id = "";
        public string Category = "";
        public string Version = "";
        public string GithubRepo = "";
        public string SteamId = "";
        public string LinkLabel = "";
        public string LinkUrl = "";
        public string InfoPath = "";
        public string Image = "";
        public string Author = "";
        public string Description = "";
        public string Depends = "";
        public string DateText = "";

        private static Dictionary<string, string> ParseFlat(string text)
        {
            Dictionary<string, string> result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            Match match = Regex.Match(text ?? "", "\"([A-Za-z0-9_]+)\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"");
            while (match.Success)
            {
                string key = match.Groups[1].Value;
                string value = Regex.Replace(match.Groups[2].Value, "\\\\(.)", delegate (Match m)
                {
                    char c = m.Groups[1].Value.Length > 0 ? m.Groups[1].Value[0] : '\0';
                    if (c == 'n') return "\n";
                    if (c == 't') return "\t";
                    if (c == 'r') return "\r";
                    return m.Groups[1].Value;
                });
                if (!result.ContainsKey(key))
                {
                    result[key] = value;
                }
                match = match.NextMatch();
            }
            return result;
        }

        public static ModInfo Load(string dllPath, string modDir)
        {
            ModInfo info = new ModInfo();
            string dir = Path.GetDirectoryName(dllPath) ?? "";
            string baseName = Path.GetFileNameWithoutExtension(dllPath);
            List<string> candidates = new List<string>();
            candidates.Add(Path.Combine(dir, baseName + ".modinfo.json"));
            if (!string.Equals(dir, modDir, StringComparison.OrdinalIgnoreCase))
            {
                candidates.Add(Path.Combine(dir, "modinfo.json"));
            }
            foreach (string path in candidates)
            {
                try
                {
                    if (!File.Exists(path))
                    {
                        continue;
                    }
                    string raw = File.ReadAllText(path);
                    Dictionary<string, string> d = ParseFlat(raw);
                    if (d.Count == 0)
                    {
                        continue;
                    }
                    info.InfoPath = path;
                    info.Name = Get(d, "name");
                    info.Id = Get(d, "id");
                    info.Category = Get(d, "category").Trim().ToLowerInvariant();
                    info.Version = Get(d, "version");
                    info.GithubRepo = NormalizeRepo(Get(d, "github"));
                    if (info.GithubRepo.Length == 0)
                    {
                        Match link = Regex.Match(raw, "https?://(?:www\\.)?github\\.com/[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+");
                        if (link.Success)
                        {
                            info.GithubRepo = NormalizeRepo(link.Value);
                        }
                    }
                    info.SteamId = NormalizeSteamId(Get(d, "steam"));
                    info.Image = Get(d, "image");
                    if (string.IsNullOrEmpty(info.Image))
                    {
                        info.Image = Get(d, "icon");
                    }
                    info.Author = FirstNonEmpty(Get(d, "author"), Get(d, "authors"), Get(d, "createdby"), Get(d, "author_name"), ParseStringArray(raw, "author", "authors", "createdby"));
                    info.Description = FirstNonEmpty(Get(d, "description"), Get(d, "desc"), Get(d, "about"));
                    info.Depends = FirstNonEmpty(Get(d, "dependencies"), Get(d, "depends"), Get(d, "requires"), ParseStringArray(raw, "dependencies", "depends", "requires"));
                    info.DateText = FirstNonEmpty(Get(d, "updated"), Get(d, "update_date"), Get(d, "last_updated"), Get(d, "updated_at"), Get(d, "date"));
                    break;
                }
                catch
                {
                }
            }
            if (info.GithubRepo.Length > 0)
            {
                info.LinkLabel = "GitHub: " + info.GithubRepo;
                info.LinkUrl = "https://github.com/" + info.GithubRepo;
            }
            else if (info.SteamId.Length > 0)
            {
                info.LinkLabel = "Steam: " + info.SteamId;
                info.LinkUrl = "https://steamcommunity.com/sharedfiles/filedetails/?id=" + info.SteamId;
            }
            else if (info.Id.Length > 0)
            {
                info.LinkLabel = "ID: " + info.Id;
            }
            return info;
        }

        private static string ParseStringArray(string raw, params string[] keys)
        {
            if (string.IsNullOrEmpty(raw))
            {
                return "";
            }
            List<string> values = new List<string>();
            foreach (string key in keys)
            {
                Match arrayMatch = Regex.Match(raw, "\"" + Regex.Escape(key) + "\"\\s*:\\s*\\[(.*?)\\]", RegexOptions.Singleline | RegexOptions.IgnoreCase);
                if (!arrayMatch.Success)
                {
                    continue;
                }
                foreach (Match item in Regex.Matches(arrayMatch.Groups[1].Value, "\"((?:[^\"\\\\]|\\\\.)*)\""))
                {
                    string value = Regex.Replace(item.Groups[1].Value, "\\\\(.)", delegate (Match m)
                    {
                        char c = m.Groups[1].Value.Length > 0 ? m.Groups[1].Value[0] : '\0';
                        if (c == 'n') return "\n";
                        if (c == 't') return "\t";
                        if (c == 'r') return "\r";
                        return m.Groups[1].Value;
                    }).Trim();
                    if (value.Length > 0 && !values.Contains(value))
                    {
                        values.Add(value);
                    }
                }
            }
            return string.Join(", ", values.ToArray());
        }

        private static string FirstNonEmpty(params string[] values)
        {
            foreach (string v in values)
            {
                if (!string.IsNullOrEmpty(v))
                {
                    return v.Trim();
                }
            }
            return "";
        }

        private static string Get(Dictionary<string, string> d, string key)
        {
            string value;
            if (!d.TryGetValue(key, out value) || value == null)
            {
                return "";
            }
            return value;
        }

        private static string NormalizeRepo(string raw)
        {
            if (string.IsNullOrEmpty(raw))
            {
                return "";
            }
            string text = raw.Trim();
            int idx = text.IndexOf("github.com/", StringComparison.OrdinalIgnoreCase);
            if (idx >= 0)
            {
                text = text.Substring(idx + "github.com/".Length);
            }
            int cut = text.IndexOfAny(new char[] { '?', '#' });
            if (cut >= 0)
            {
                text = text.Substring(0, cut);
            }
            text = text.Trim('/');
            if (text.EndsWith(".git", StringComparison.OrdinalIgnoreCase))
            {
                text = text.Substring(0, text.Length - 4);
            }
            string[] parts = text.Split(new char[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2)
            {
                return parts[0] + "/" + parts[1];
            }
            return text;
        }

        private static string NormalizeSteamId(string raw)
        {
            if (string.IsNullOrEmpty(raw))
            {
                return "";
            }
            string text = raw.Trim();
            Match match = Regex.Match(text, "[?&]id=(\\d+)");
            if (match.Success)
            {
                return match.Groups[1].Value;
            }
            if (Regex.IsMatch(text, "^\\d+$"))
            {
                return text;
            }
            return "";
        }

        public string RepoOwner()
        {
            if (string.IsNullOrEmpty(GithubRepo))
            {
                return "";
            }
            int slash = GithubRepo.IndexOf('/');
            return (slash > 0) ? GithubRepo.Substring(0, slash) : "";
        }
    }

    internal sealed class ProbeResult
    {
        public string Name = "";
        public string Author = "";
        public string Version = "";
        public string AssemblyName = "";
        public string TypeText = "";
        public List<string> References = new List<string>();
    }

    internal static class AssemblyProbe
    {
        private static readonly Dictionary<string, ProbeResult> Cache = new Dictionary<string, ProbeResult>(StringComparer.OrdinalIgnoreCase);

        public static ProbeResult Probe(string dllPath)
        {
            ProbeResult result = new ProbeResult();
            try
            {
                if (!File.Exists(dllPath))
                {
                    return result;
                }
                string key = dllPath + "|" + File.GetLastWriteTimeUtc(dllPath).Ticks;
                ProbeResult cached;
                if (Cache.TryGetValue(key, out cached))
                {
                    return cached;
                }
                using (FileStream fs = File.OpenRead(dllPath))
                using (AssemblyDefinition asm = AssemblyDefinition.ReadAssembly(fs))
                {
                    result.AssemblyName = (asm.Name != null) ? (asm.Name.Name ?? "") : "";
                    if (asm.MainModule != null && asm.MainModule.Types != null)
                    {
                        StringBuilder typeText = new StringBuilder();
                        int typeCount = 0;
                        foreach (TypeDefinition type in asm.MainModule.Types)
                        {
                            if (type == null || type.Name == "<Module>")
                            {
                                continue;
                            }
                            if (typeCount++ > 160 || typeText.Length > 12000)
                            {
                                break;
                            }
                            typeText.Append(type.Name).Append(' ');
                            if (type.Methods != null)
                            {
                                int methodCount = 0;
                                foreach (MethodDefinition method in type.Methods)
                                {
                                    if (method == null)
                                    {
                                        continue;
                                    }
                                    if (methodCount++ > 12 || typeText.Length > 12000)
                                    {
                                        break;
                                    }
                                    typeText.Append(method.Name).Append(' ');
                                }
                            }
                        }
                        result.TypeText = typeText.ToString();
                    }
                    foreach (CustomAttribute ca in asm.CustomAttributes)
                    {
                        if (ca.AttributeType == null || !ca.AttributeType.FullName.EndsWith("MelonInfoAttribute", StringComparison.Ordinal))
                        {
                            continue;
                        }
                        if (!ca.HasConstructorArguments)
                        {
                            continue;
                        }
                        string[] args = new string[5];
                        for (int i = 0; i < ca.ConstructorArguments.Count && i < args.Length; i++)
                        {
                            args[i] = (ca.ConstructorArguments[i].Value as string) ?? "";
                        }
                        result.Name = args[1] ?? "";
                        result.Version = args[2] ?? "";
                        result.Author = args[3] ?? "";
                        break;
                    }
                    if (asm.MainModule != null)
                    {
                        foreach (AssemblyNameReference reference in asm.MainModule.AssemblyReferences)
                        {
                            if (!string.IsNullOrEmpty(reference.Name))
                            {
                                result.References.Add(reference.Name);
                            }
                        }
                    }
                }
                Cache[key] = result;
                return result;
            }
            catch
            {
                return result;
            }
        }
    }

    internal sealed class UpdateResult
    {
        public string Status = "failed";
        public string Tag = "";
        public string Detail = "";
        public bool HashChecked;
        public DateTime ReleaseDate;
    }

    internal static class ModUpdates
    {
        private static string Tr(string ru, string en)
        {
            if (!RuApi.Loaded || !RuApi.Enabled)
            {
                return en;
            }
            return ru;
        }

        private const int TimeoutMs = 15000;

        private sealed class NoReleaseException : Exception
        {
            public NoReleaseException(string message) : base(message)
            {
            }
        }

        private sealed class ReleaseInfo
        {
            public string Tag = "";
            public string Url = "";
            public string Name = "";
            public string Digest = "";
            public DateTime Published;
        }

        static ModUpdates()
        {
            try
            {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            }
            catch
            {
            }
        }

        public static UpdateResult CheckMod(string dllPath, ModInfo info)
        {
            UpdateResult result = new UpdateResult();
            if (info == null || info.GithubRepo.Length == 0)
            {
                if (info != null && info.SteamId.Length > 0)
                {
                    result.Status = "steam";
                    result.Detail = "Steam";
                }
                else
                {
                    result.Status = "nosource";
                }
                return result;
            }
            try
            {
                ReleaseInfo release = GetLatest(info.GithubRepo, dllPath, info);
                result.Tag = release.Tag;
                result.ReleaseDate = release.Published;
                if (!string.IsNullOrEmpty(info.Version) && CompareVersions(info.Version, release.Tag) >= 0)
                {
                    result.Status = "current";
                }
                else
                {
                    result.Status = "update";
                    result.HashChecked = !string.IsNullOrEmpty(release.Digest);
                }
                return result;
            }
            catch (NoReleaseException ex)
            {
                result.Status = "nosource";
                result.Detail = ex.Message;
                return result;
            }
            catch (Exception ex)
            {
                result.Status = "failed";
                result.Detail = FriendlyError(ex);
                return result;
            }
        }

        private static string FriendlyError(Exception ex)
        {
            WebException we = ex as WebException;
            if (we != null && we.Response != null)
            {
                HttpWebResponse resp = we.Response as HttpWebResponse;
                if (resp != null)
                {
                    if ((int)resp.StatusCode == 403)
                    {
                        return Tr("GitHub ограничил запросы (лимит), попробуйте позже", "GitHub rate limit exceeded, try again later");
                    }
                    if ((int)resp.StatusCode == 404)
                    {
                        return Tr("Репозиторий или релиз не найден", "Repository or release not found");
                    }
                    return Tr("Ошибка GitHub: ", "GitHub error: ") + (int)resp.StatusCode;
                }
            }
            return ex.Message;
        }

        public static UpdateResult ApplyMod(string dllPath, bool enabled, ModInfo info)
        {
            UpdateResult result = new UpdateResult();
            if (info == null || info.GithubRepo.Length == 0)
            {
                if (info != null && info.SteamId.Length > 0)
                {
                    result.Status = "steam";
                    result.Detail = "Steam";
                }
                else
                {
                    result.Status = "nosource";
                }
                return result;
            }
            string temp = null;
            try
            {
                ReleaseInfo release = GetLatest(info.GithubRepo, dllPath, info);
                result.Tag = release.Tag;
                if (!string.IsNullOrEmpty(info.Version) && CompareVersions(info.Version, release.Tag) >= 0)
                {
                    result.Status = "current";
                    return result;
                }
                temp = Path.Combine(Path.GetTempPath(), "ghpcmod_" + Guid.NewGuid().ToString("N") + Path.GetExtension(release.Url));
                Download(release.Url, temp);
                if (!string.IsNullOrEmpty(release.Digest))
                {
                    result.HashChecked = true;
                    if (!HashMatches(temp, release.Digest))
                    {
                        result.Status = "failed";
                        result.Detail = Tr("Хеш файла не совпал с релизом", "File hash did not match the release");
                        return result;
                    }
                }
                string basePath = enabled ? dllPath : StripDisabled(dllPath);
                string activePath = enabled ? basePath : (basePath + ".disabled");
                string oldFile = enabled ? basePath : (basePath + ".disabled");
                Backup(oldFile, basePath + ".bak");
                if (release.Url.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                {
                    string targetDir = Path.GetDirectoryName(basePath) ?? "";
                    if (!InstallZip(temp, targetDir, basePath, enabled))
                    {
                        result.Status = "failed";
                        result.Detail = Tr("В архиве нет DLL", "The archive has no DLL");
                        return result;
                    }
                }
                else
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(activePath) ?? "");
                    File.Copy(temp, activePath, true);
                }
                result.Status = "updated";
                result.Detail = release.Tag;
                result.ReleaseDate = release.Published;
                WriteVersion(info, release.Tag);
                return result;
            }
            catch (NoReleaseException ex)
            {
                result.Status = "nosource";
                result.Detail = ex.Message;
                return result;
            }
            catch (Exception ex)
            {
                result.Status = "failed";
                result.Detail = FriendlyError(ex);
                return result;
            }
            finally
            {
                try
                {
                    if (temp != null && File.Exists(temp))
                    {
                        File.Delete(temp);
                    }
                }
                catch
                {
                }
            }
        }

        private static bool LooksLikeVersion(string s)
        {
            if (string.IsNullOrEmpty(s))
            {
                return false;
            }
            string t = s.Trim();
            if (t.StartsWith("v", StringComparison.OrdinalIgnoreCase))
            {
                t = t.Substring(1);
            }
            return Regex.IsMatch(t, "^\\d+(\\.\\d+)*");
        }

        private static string NormalizeKey(string s)
        {
            if (s == null)
            {
                return "";
            }
            StringBuilder sb = new StringBuilder();
            foreach (char c in s.ToLowerInvariant())
            {
                if (char.IsLetterOrDigit(c))
                {
                    sb.Append(c);
                }
            }
            return sb.ToString();
        }

        private static int AssetScore(string url, string dllPath, ModInfo info)
        {
            string file = NormalizeKey(Path.GetFileNameWithoutExtension(url));
            if (file.Length == 0)
            {
                return 0;
            }
            string[] tokens = new string[]
            {
                NormalizeKey(info != null ? info.Id : ""),
                NormalizeKey(Path.GetFileNameWithoutExtension(dllPath ?? "")),
                NormalizeKey(info != null ? info.Name : "")
            };
            foreach (string token in tokens)
            {
                if (token.Length >= 3 && (file.Contains(token) || token.Contains(file)))
                {
                    return 2;
                }
            }
            return 0;
        }

        private static ReleaseInfo GetLatest(string repo, string dllPath, ModInfo info)
        {
            string json;
            try
            {
                json = HttpGet("https://api.github.com/repos/" + repo + "/releases/latest");
            }
            catch (WebException we)
            {
                HttpWebResponse resp = we.Response as HttpWebResponse;
                if (resp != null && (int)resp.StatusCode == 404)
                {
                    bool exists = false;
                    try
                    {
                        HttpGet("https://api.github.com/repos/" + repo);
                        exists = true;
                    }
                    catch
                    {
                        exists = false;
                    }
                    if (exists)
                    {
                        throw new NoReleaseException(Tr("В репозитории нет релизов GitHub", "The repository has no GitHub releases"));
                    }
                    throw new Exception(Tr("Репозиторий GitHub не найден", "GitHub repository not found"));
                }
                throw;
            }
            JObject obj = JObject.Parse(json);
            ReleaseInfo release = new ReleaseInfo();
            string tag = (string)obj["tag_name"] ?? "";
            string name = (string)obj["name"] ?? "";
            string published = (string)obj["published_at"] ?? "";
            DateTime pubDate;
            if (!string.IsNullOrEmpty(published) && DateTime.TryParse(published, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out pubDate))
            {
                release.Published = pubDate.ToLocalTime();
            }
            release.Tag = LooksLikeVersion(name) ? name.Trim() : tag;
            if (release.Tag.Length == 0)
            {
                throw new Exception(Tr("В релизе нет тега версии", "The release has no version tag"));
            }
            JArray assets = obj["assets"] as JArray;
            if (assets != null)
            {
                ReleaseInfo zipCandidate = null;
                int zipScore = -1;
                ReleaseInfo dllCandidate = null;
                int dllScore = -1;
                foreach (JToken token in assets)
                {
                    JObject asset = token as JObject;
                    if (asset == null)
                    {
                        continue;
                    }
                    string url = (string)asset["browser_download_url"] ?? "";
                    string digest = (string)asset["digest"] ?? "";
                    int score = AssetScore(url, dllPath, info);
                    if (url.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                    {
                        if (score > zipScore)
                        {
                            zipScore = score;
                            zipCandidate = new ReleaseInfo();
                            zipCandidate.Tag = release.Tag;
                            zipCandidate.Url = url;
                            zipCandidate.Name = (string)asset["name"] ?? "";
                            zipCandidate.Digest = digest;
                            zipCandidate.Published = release.Published;
                        }
                    }
                    else if (url.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
                    {
                        if (score > dllScore)
                        {
                            dllScore = score;
                            dllCandidate = new ReleaseInfo();
                            dllCandidate.Tag = release.Tag;
                            dllCandidate.Url = url;
                            dllCandidate.Name = (string)asset["name"] ?? "";
                            dllCandidate.Digest = digest;
                            dllCandidate.Published = release.Published;
                        }
                    }
                }
                ReleaseInfo best = (zipCandidate != null) ? zipCandidate : dllCandidate;
                if (best != null)
                {
                    release.Url = best.Url;
                    release.Name = best.Name;
                    release.Digest = best.Digest;
                    if (best.Published != DateTime.MinValue)
                    {
                        release.Published = best.Published;
                    }
                }
            }
            if (release.Url.Length == 0)
            {
                throw new Exception(Tr("В релизе нет файла .zip или .dll", "The release has no .zip or .dll file"));
            }
            return release;
        }

        private static string StripDisabled(string path)
        {
            if (path.EndsWith(".disabled", StringComparison.OrdinalIgnoreCase))
            {
                return path.Substring(0, path.Length - ".disabled".Length);
            }
            return path;
        }

        private static void Backup(string activeFile, string backupFile)
        {
            try
            {
                if (!string.IsNullOrEmpty(activeFile) && File.Exists(activeFile))
                {
                    File.Copy(activeFile, backupFile, true);
                }
            }
            catch
            {
            }
        }

        private static bool HashMatches(string file, string digest)
        {
            try
            {
                string expected = (digest ?? "").Trim();
                if (expected.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase))
                {
                    expected = expected.Substring("sha256:".Length);
                }
                using (SHA256 sha = SHA256.Create())
                using (FileStream fs = File.OpenRead(file))
                {
                    byte[] hash = sha.ComputeHash(fs);
                    StringBuilder sb = new StringBuilder();
                    for (int i = 0; i < hash.Length; i++)
                    {
                        sb.Append(hash[i].ToString("x2"));
                    }
                    return string.Equals(sb.ToString(), expected, StringComparison.OrdinalIgnoreCase);
                }
            }
            catch
            {
                return false;
            }
        }

        private static string NormVer(string v)
        {
            return (v ?? "").Trim().TrimStart('v', 'V');
        }

        private static int CompareVersions(string a, string b)
        {
            string[] pa = NormVer(a).Split('.');
            string[] pb = NormVer(b).Split('.');
            int n = Math.Max(pa.Length, pb.Length);
            for (int i = 0; i < n; i++)
            {
                int x = 0;
                int y = 0;
                if (i < pa.Length)
                {
                    int.TryParse(Regex.Match(pa[i], "^\\d+").Value, out x);
                }
                if (i < pb.Length)
                {
                    int.TryParse(Regex.Match(pb[i], "^\\d+").Value, out y);
                }
                if (x != y)
                {
                    return x.CompareTo(y);
                }
            }
            return 0;
        }

        private static string HttpGet(string url)
        {
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
            request.UserAgent = "GHPCModsMenu";
            request.Accept = "application/vnd.github+json";
            request.Timeout = TimeoutMs;
            using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
            using (StreamReader reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8))
            {
                return reader.ReadToEnd();
            }
        }

        private static void Download(string url, string dst)
        {
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
            request.UserAgent = "GHPCModsMenu";
            request.Timeout = 30000;
            request.ReadWriteTimeout = 30000;
            using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
            using (Stream input = response.GetResponseStream())
            using (FileStream output = File.Create(dst))
            {
                input.CopyTo(output);
            }
        }

        private static void WriteVersion(ModInfo info, string tag)
        {
            try
            {
                if (string.IsNullOrEmpty(info.InfoPath) || !File.Exists(info.InfoPath))
                {
                    return;
                }
                string text = File.ReadAllText(info.InfoPath);
                if (Regex.IsMatch(text, "\"version\"\\s*:"))
                {
                    text = Regex.Replace(text, "(\"version\"\\s*:\\s*\")[^\"]*(\")", "${1}" + tag + "${2}");
                }
                else
                {
                    int idx = text.IndexOf('{');
                    if (idx >= 0)
                    {
                        text = text.Substring(0, idx + 1) + "\n  \"version\": \"" + tag + "\"," + text.Substring(idx + 1);
                    }
                }
                File.WriteAllText(info.InfoPath, text);
            }
            catch
            {
            }
        }

        private static bool InstallZip(string zipPath, string targetDir, string basePath, bool enabled)
        {
            string targetRoot = Path.GetFullPath(targetDir);
            if (!targetRoot.EndsWith(Path.DirectorySeparatorChar.ToString()))
            {
                targetRoot += Path.DirectorySeparatorChar;
            }
            List<KeyValuePair<string, byte[]>> files = new List<KeyValuePair<string, byte[]>>();
            using (ZipArchive zip = ZipFile.OpenRead(zipPath))
            {
                foreach (ZipArchiveEntry entry in zip.Entries)
                {
                    string name = entry.FullName.Replace('\\', '/');
                    if (name.EndsWith("/") || name.StartsWith("/") || name.StartsWith("\\"))
                    {
                        continue;
                    }
                    string[] segments = name.Split(new char[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
                    if (segments.Length == 0)
                    {
                        continue;
                    }
                    bool bad = false;
                    foreach (string seg in segments)
                    {
                        if (seg == ".." || seg == "." || seg.Contains(":"))
                        {
                            bad = true;
                            break;
                        }
                    }
                    if (bad)
                    {
                        continue;
                    }
                    using (Stream input = entry.Open())
                    using (MemoryStream ms = new MemoryStream())
                    {
                        input.CopyTo(ms);
                        files.Add(new KeyValuePair<string, byte[]>(name, ms.ToArray()));
                    }
                }
            }
            if (files.Count == 0)
            {
                return false;
            }
            string top = CommonTopFolder(files);
            bool hasDll = false;
            foreach (KeyValuePair<string, byte[]> f in files)
            {
                string rel = (top.Length > 0) ? f.Key.Substring(top.Length) : f.Key;
                if (rel.StartsWith("Mods/", StringComparison.OrdinalIgnoreCase))
                {
                    rel = rel.Substring("Mods/".Length);
                }
                if (rel.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
                {
                    hasDll = true;
                }
            }
            if (!hasDll)
            {
                return false;
            }
            string baseName = Path.GetFileName(basePath);
            foreach (KeyValuePair<string, byte[]> f in files)
            {
                string rel = (top.Length > 0) ? f.Key.Substring(top.Length) : f.Key;
                if (rel.StartsWith("Mods/", StringComparison.OrdinalIgnoreCase))
                {
                    rel = rel.Substring("Mods/".Length);
                }
                if (rel.Length == 0)
                {
                    continue;
                }
                string dest = Path.GetFullPath(Path.Combine(targetRoot, rel.Replace('/', Path.DirectorySeparatorChar)));
                if (!dest.StartsWith(targetRoot, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                Directory.CreateDirectory(Path.GetDirectoryName(dest) ?? targetRoot);
                if (rel.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) && string.Equals(Path.GetFileName(rel), baseName, StringComparison.OrdinalIgnoreCase))
                {
                    string destDir = Path.GetDirectoryName(dest) ?? targetRoot;
                    string destName = enabled ? baseName : (baseName + ".disabled");
                    File.WriteAllBytes(Path.Combine(destDir, destName), f.Value);
                    if (enabled)
                    {
                        try
                        {
                            string disabled = Path.Combine(destDir, baseName + ".disabled");
                            if (File.Exists(disabled))
                            {
                                File.Delete(disabled);
                            }
                        }
                        catch
                        {
                        }
                    }
                }
                else
                {
                    File.WriteAllBytes(dest, f.Value);
                }
            }
            return true;
        }

        private static string CommonTopFolder(List<KeyValuePair<string, byte[]>> files)
        {
            string top = null;
            foreach (KeyValuePair<string, byte[]> file in files)
            {
                int idx = file.Key.IndexOf('/');
                if (idx <= 0)
                {
                    return "";
                }
                string first = file.Key.Substring(0, idx + 1);
                if (top == null)
                {
                    top = first;
                }
                else if (!string.Equals(top, first, StringComparison.OrdinalIgnoreCase))
                {
                    return "";
                }
            }
            if (top != null && string.Equals(top.TrimEnd('/'), "Mods", StringComparison.OrdinalIgnoreCase))
            {
                return "";
            }
            return top ?? "";
        }
    }

    internal static class CancelGuard
    {
        private static readonly List<ActionElementMap> DisabledMaps = new List<ActionElementMap>();
        private static bool _active;
        private static bool _restorePending;

        public static void Suppress()
        {
            if (_active)
            {
                return;
            }
            try
            {
                Rewired.Player player = ReInput.players != null ? ReInput.players.GetPlayer(0) : null;
                if (player == null || player.controllers == null || player.controllers.maps == null)
                {
                    return;
                }
                foreach (ControllerMap map in player.controllers.maps.GetAllMaps())
                {
                    if (map == null)
                    {
                        continue;
                    }
                    ActionElementMap[] aems = map.GetElementMapsWithAction("Cancel", true);
                    if (aems == null)
                    {
                        continue;
                    }
                    foreach (ActionElementMap aem in aems)
                    {
                        if (aem != null && aem.enabled)
                        {
                            aem.enabled = false;
                            DisabledMaps.Add(aem);
                        }
                    }
                }
                _active = true;
                _restorePending = false;
            }
            catch
            {
            }
        }

        public static void Release()
        {
            if (!_active)
            {
                return;
            }
            if (Input.GetKey(KeyCode.Escape))
            {
                _restorePending = true;
                return;
            }
            Restore();
        }

        public static void Poll()
        {
            if (_active && _restorePending && !Input.GetKey(KeyCode.Escape))
            {
                Restore();
            }
        }

        public static void Restore()
        {
            if (!_active)
            {
                return;
            }
            _active = false;
            _restorePending = false;
            foreach (ActionElementMap aem in DisabledMaps)
            {
                try
                {
                    if (aem != null)
                    {
                        aem.enabled = true;
                    }
                }
                catch
                {
                }
            }
            DisabledMaps.Clear();
        }
    }

    internal sealed class ModsPanel
    {
        private sealed class ModEntry
        {
            public string Path;
            public string BasePath;
            public string DllName;
            public string DisplayName;
            public bool Enabled;
            public bool IsSelf;
            public string Id;
            public string LinkLabel;
            public string LinkUrl;
            public string Category;
            public string Author;
            public string Description;
            public DateTime Updated;
            public Sprite Icon;
            public ModInfo Info;
            public string LoadError = "";
            public readonly List<string> MissingDeps = new List<string>();
            public readonly List<string> DisabledDeps = new List<string>();
            public readonly List<string> DependencyNames = new List<string>();
            public readonly List<ModEntry> DependsOn = new List<ModEntry>();
            public readonly List<string> RequiredBy = new List<string>();
        }

        private sealed class RowItem
        {
            public string Header;
            public ModEntry Mod;
        }

        private sealed class JobItem
        {
            public string BasePath;
            public string DllPath;
            public bool Enabled;
            public string Name;
            public ModInfo Info;
        }

        private const int PageSize = 8;
        private const string SelfDllName = "GHPCModsMenu.dll";

        private static readonly Color ColPanel = new Color32(20, 21, 24, 252);
        private static readonly Color ColText = new Color32(236, 236, 236, 255);
        private static readonly Color ColDim = new Color32(160, 164, 170, 255);
        private static readonly Color ColGood = new Color32(140, 215, 150, 255);
        private static readonly Color ColWarn = new Color32(255, 200, 90, 255);
        private static readonly Color ColBad = new Color32(240, 110, 110, 255);
        private static readonly Color ColLink = new Color32(130, 185, 245, 255);
        private static readonly Color ColTag = new Color32(175, 190, 210, 255);
        private static readonly Color ColBtn = new Color32(46, 49, 55, 255);
        private static readonly Color ColBtnOn = new Color32(46, 92, 58, 255);
        private static readonly Color ColBtnUpdate = new Color32(44, 82, 112, 255);
        private static readonly Color ColBtnDel = new Color32(104, 46, 46, 255);
        private static readonly Color ColTabOn = new Color32(180, 180, 180, 255);

        private static readonly string[] CatKeys = new string[] { "", "ai", "vehicles", "guns", "systems", "sounds" };
        private static readonly string[] CatRu = new string[] { "Все", "ИИ", "Техника", "Орудия", "Системы", "Звуки" };
        private static readonly string[] CatEn = new string[] { "All", "AI", "Vehicles", "Guns", "Systems", "Sounds" };

        private readonly string _modDir;
        private readonly Action<string> _log;
        private readonly List<ModEntry> _mods = new List<ModEntry>();
        private static readonly Dictionary<string, Sprite> _iconCache = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);

        private GameObject _root;
        private Transform _panel;
        private GameObject _content;
        private Font _font;
        private int _page;
        private string _notice;
        private Color _noticeColor;
        private string _search = "";
        private string _category = "";
        private bool _groupByAuthor;
        private Text _groupLabel;
        private string _detailPath;
        private string _confirmDelete;
        private float _confirmTime;

        private bool _autoScanStarted;
        private volatile bool _jobRunning;
        private volatile bool _jobCompleted;
        private string _jobMode = "";
        private int _jobDone;
        private int _jobTotal;
        private string _jobCurrent = "";
        private readonly object _jobLock = new object();
        private Dictionary<string, UpdateResult> _jobResults = new Dictionary<string, UpdateResult>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, UpdateResult> _checks = new Dictionary<string, UpdateResult>(StringComparer.OrdinalIgnoreCase);
        private float _jobUiTimer;

        public bool IsOpen { get { return _root != null; } }

        public ModsPanel(string modDir, Action<string> log)
        {
            _modDir = modDir;
            _log = log;
        }

        private static string Tr(string ru, string en)
        {
            if (!RuApi.Loaded || !RuApi.Enabled)
            {
                return en;
            }
            return ru;
        }

        public void Tick()
        {
            if (!_autoScanStarted && !string.IsNullOrEmpty(_modDir))
            {
                _autoScanStarted = true;
                ScanMods();
                StartCheckJob(JobSnapshot());
            }
            if (_confirmDelete != null && Time.unscaledTime - _confirmTime > 4f)
            {
                _confirmDelete = null;
                if (IsOpen)
                {
                    BuildContent();
                }
            }
            if (_jobRunning)
            {
                _jobUiTimer -= Time.unscaledDeltaTime;
                if (_jobUiTimer <= 0f)
                {
                    _jobUiTimer = 0.5f;
                    if (IsOpen)
                    {
                        BuildContent();
                    }
                }
            }
            if (_jobCompleted)
            {
                _jobCompleted = false;
                Dictionary<string, UpdateResult> results;
                lock (_jobLock)
                {
                    results = _jobResults;
                    _jobResults = new Dictionary<string, UpdateResult>(StringComparer.OrdinalIgnoreCase);
                }
                CompleteJob(_jobMode, results);
            }
        }

        private List<JobItem> JobSnapshot()
        {
            List<JobItem> list = new List<JobItem>();
            foreach (ModEntry m in _mods)
            {
                if (m.IsSelf)
                {
                    continue;
                }
                JobItem item = new JobItem();
                item.BasePath = m.BasePath;
                item.DllPath = m.BasePath;
                item.Enabled = m.Enabled;
                item.Name = m.DisplayName;
                item.Info = ModInfo.Load(m.BasePath, _modDir) ?? new ModInfo();
                list.Add(item);
            }
            return list;
        }

        private void StartCheckJob(List<JobItem> items)
        {
            if (_jobRunning)
            {
                return;
            }
            BeginJob("check", items);
        }

        private void StartUpdateAllJob()
        {
            if (_jobRunning)
            {
                ShowNotice(Tr("Дождитесь окончания текущей операции…", "Wait for the current operation…"), ColWarn);
                return;
            }
            BeginJob("updateall", JobSnapshot());
        }

        private void StartUpdateOneJob(ModEntry m)
        {
            if (_jobRunning)
            {
                ShowNotice(Tr("Дождитесь окончания текущей операции…", "Wait for the current operation…"), ColWarn);
                return;
            }
            List<JobItem> items = new List<JobItem>();
            JobItem item = new JobItem();
            item.BasePath = m.BasePath;
            item.DllPath = m.BasePath;
            item.Enabled = m.Enabled;
            item.Name = m.DisplayName;
            item.Info = ModInfo.Load(m.BasePath, _modDir) ?? new ModInfo();
            items.Add(item);
            BeginJob("updateone", items);
        }

        private void BeginJob(string mode, List<JobItem> items)
        {
            _jobRunning = true;
            _jobCompleted = false;
            _jobMode = mode;
            _jobDone = 0;
            _jobTotal = items.Count;
            _jobCurrent = "";
            lock (_jobLock)
            {
                _jobResults = new Dictionary<string, UpdateResult>(StringComparer.OrdinalIgnoreCase);
            }
            _notice = null;
            List<JobItem> snapshot = items;
            Task.Run(delegate
            {
                try
                {
                    bool doUpdate = (mode != "check");
                    for (int i = 0; i < snapshot.Count; i++)
                    {
                        JobItem item = snapshot[i];
                        _jobCurrent = item.Name;
                        _jobDone = i;
                        UpdateResult res;
                        if (doUpdate)
                        {
                            res = ModUpdates.ApplyMod(item.BasePath, item.Enabled, item.Info);
                            _log("Update " + item.Name + ": " + res.Status + " " + res.Detail);
                        }
                        else
                        {
                            res = ModUpdates.CheckMod(item.BasePath, item.Info);
                        }
                        lock (_jobLock)
                        {
                            _jobResults[item.BasePath] = res;
                        }
                    }
                    _jobDone = snapshot.Count;
                }
                catch (Exception ex)
                {
                    _log("Update job error: " + ex);
                }
                finally
                {
                    _jobRunning = false;
                    _jobCompleted = true;
                }
            });
        }

        private void CompleteJob(string mode, Dictionary<string, UpdateResult> results)
        {
            int available = 0;
            int current = 0;
            int nosource = 0;
            int failed = 0;
            int updated = 0;
            string lastUpdated = "";
            string lastError = "";
            foreach (KeyValuePair<string, UpdateResult> pair in results)
            {
                UpdateResult r = pair.Value;
                if (mode == "check")
                {
                    _checks[pair.Key] = r;
                    if (r.Status == "update")
                    {
                        available++;
                    }
                    else if (r.Status == "current")
                    {
                        current++;
                    }
                    else if (r.Status == "failed")
                    {
                        failed++;
                        lastError = r.Detail;
                    }
                    else
                    {
                        nosource++;
                    }
                }
                else
                {
                    if (r.Status == "updated")
                    {
                        updated++;
                        lastUpdated = r.Detail;
                        _checks.Remove(pair.Key);
                    }
                    else if (r.Status == "current")
                    {
                        current++;
                        _checks.Remove(pair.Key);
                    }
                    else if (r.Status == "failed")
                    {
                        failed++;
                        lastError = r.Detail;
                    }
                    else
                    {
                        nosource++;
                    }
                }
            }
            if (mode == "check")
            {
                _notice = Tr("Проверка: доступно обновлений " + available + ", актуальных " + current + ", без источника " + nosource + ", ошибок " + failed + ".",
                    "Check: updates available " + available + ", up to date " + current + ", no source " + nosource + ", failed " + failed + ".");
                if (failed > 0 && !string.IsNullOrEmpty(lastError))
                {
                    _notice += " (" + lastError + ")";
                }
                _noticeColor = (failed > 0) ? ColWarn : ColGood;
            }
            else if (mode == "updateone")
            {
                UpdateResult one = results.Values.FirstOrDefault();
                if (one == null)
                {
                    _notice = Tr("Обновление не выполнено.", "Update was not done.");
                    _noticeColor = ColWarn;
                }
                else if (one.Status == "updated")
                {
                    _notice = Tr("Мод обновлён до версии ", "Mod updated to version ") + one.Tag + ".";
                    _noticeColor = ColGood;
                }
                else if (one.Status == "current")
                {
                    _notice = Tr("У мода уже последняя версия.", "The mod is already up to date.");
                    _noticeColor = ColGood;
                }
                else if (one.Status == "nosource" || one.Status == "steam")
                {
                    _notice = Tr("У мода нет источника обновлений на GitHub.", "This mod has no GitHub update source.");
                    _noticeColor = ColWarn;
                }
                else
                {
                    _notice = Tr("Ошибка обновления: ", "Update error: ") + one.Detail;
                    _noticeColor = ColBad;
                }
            }
            else
            {
                _notice = Tr("Обновление: обновлено " + updated + ", актуальных " + current + ", без источника " + nosource + ", ошибок " + failed + ".",
                    "Update: updated " + updated + ", up to date " + current + ", no source " + nosource + ", failed " + failed + ".");
                if (updated > 0)
                {
                    _notice += " (" + lastUpdated + ")";
                }
                if (failed > 0 && !string.IsNullOrEmpty(lastError))
                {
                    _notice += " " + lastError;
                }
                _noticeColor = (failed > 0) ? ColWarn : ColGood;
            }
            ScanMods();
            if (IsOpen)
            {
                BuildContent();
            }
        }

        public void Open()
        {
            if (_root != null)
            {
                Refresh();
                return;
            }
            if (_font == null)
            {
                _font = Font.CreateDynamicFontFromOSFont(new string[] { "Segoe UI", "Arial" }, 28);
            }
            CancelGuard.Suppress();
            _root = new GameObject("GHPCModsPanel", new Type[] { typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster) });
            Canvas canvas = _root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 31000;
            CanvasScaler scaler = _root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            GameObject dim = MakeImage(_root.transform, "Dim", new Color(0f, 0f, 0f, 0.78f)).gameObject;
            Stretch((RectTransform)dim.transform);
            Image panelImg = MakeImage(_root.transform, "Panel", ColPanel);
            RectTransform panelRt = panelImg.rectTransform;
            panelRt.anchorMin = new Vector2(0.5f, 0.5f);
            panelRt.anchorMax = new Vector2(0.5f, 0.5f);
            panelRt.pivot = new Vector2(0.5f, 0.5f);
            panelRt.anchoredPosition = Vector2.zero;
            panelRt.sizeDelta = new Vector2(1180f, 800f);
            _panel = panelImg.transform;
            PanelDrag drag = panelImg.gameObject.AddComponent<PanelDrag>();
            drag.Target = panelRt;
            drag.Canvas = canvas;
            AddText(_panel, "Title", Tr("Моды", "Mods"), 32f, ColText, TextAnchor.UpperLeft, 44f, 20f, 400f, 44f, false, 32f);
            BuildHeader(_panel);
            _page = 0;
            _notice = null;
            _detailPath = null;
            _confirmDelete = null;
            Refresh();
        }

        public void Close()
        {
            if (_root != null)
            {
                UnityEngine.Object.Destroy(_root);
            }
            _root = null;
            _panel = null;
            _content = null;
            _groupLabel = null;
            _detailPath = null;
            _confirmDelete = null;
            CancelGuard.Release();
        }

        private void BuildHeader(Transform parent)
        {
            Button groupBtn = AddButton(parent, "GroupBtn", Tr("Группа: выкл", "Group: off"), 490f, 22f, 172f, 40f, delegate
            {
                _groupByAuthor = !_groupByAuthor;
                UpdateGroupLabel();
                _page = 0;
                BuildContent();
            }, ColBtn, Color.white, 15f);
            _groupLabel = groupBtn.GetComponentInChildren<Text>();
            UpdateGroupLabel();
            Image searchImg = MakeImage(parent, "Search", new Color(1f, 1f, 1f, 0.08f));
            Place(searchImg.rectTransform, 674f, 22f, 462f, 40f);
            Text placeholder = AddText(searchImg.transform, "Placeholder", Tr("Поиск по названию, ID или автору…", "Search by name, ID or author…"), 16f, ColDim, TextAnchor.MiddleLeft, 12f, 0f, 438f, 40f, false, 16f);
            placeholder.fontStyle = FontStyle.Italic;
            Text textComponent = AddText(searchImg.transform, "Text", "", 17f, ColText, TextAnchor.MiddleLeft, 12f, 0f, 438f, 40f, false, 17f);
            InputField input = searchImg.gameObject.AddComponent<InputField>();
            input.targetGraphic = searchImg;
            input.textComponent = textComponent;
            input.placeholder = placeholder;
            input.transition = Selectable.Transition.None;
            input.characterLimit = 64;
            input.lineType = InputField.LineType.SingleLine;
            input.text = _search ?? "";
            input.onValueChanged.AddListener(delegate (string v)
            {
                _search = v ?? "";
                if (_detailPath == null)
                {
                    _page = 0;
                    BuildContent();
                }
            });
        }

        private void UpdateGroupLabel()
        {
            if (_groupLabel != null)
            {
                _groupLabel.text = _groupByAuthor ? Tr("Группа: автор", "Group: author") : Tr("Группа: выкл", "Group: off");
            }
        }

        public void Refresh()
        {
            if (_root == null)
            {
                return;
            }
            ScanMods();
            BuildContent();
        }

        private static bool IsDisabledFile(string path)
        {
            return path.EndsWith(".disabled", StringComparison.OrdinalIgnoreCase);
        }

        private static string GetBasePath(string path)
        {
            return IsDisabledFile(path) ? path.Substring(0, path.Length - ".disabled".Length) : path;
        }

        private static string KeyOf(string path)
        {
            return GetBasePath(path).ToLowerInvariant();
        }

        private void ScanMods()
        {
            _mods.Clear();
            if (string.IsNullOrEmpty(_modDir) || !Directory.Exists(_modDir))
            {
                return;
            }
            Dictionary<string, bool> loaded = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, string> logErrors = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            ParseLog(loaded, logErrors);
            try
            {
                foreach (string file in Directory.EnumerateFiles(_modDir, "*", SearchOption.AllDirectories))
                {
                    string lower = file.ToLowerInvariant();
                    bool enabled;
                    if (lower.EndsWith(".dll"))
                    {
                        enabled = true;
                    }
                    else if (lower.EndsWith(".dll.disabled"))
                    {
                        enabled = false;
                    }
                    else
                    {
                        continue;
                    }
                    string basePath = GetBasePath(file);
                    ModEntry existingEntry = _mods.FirstOrDefault(e => string.Equals(e.BasePath, basePath, StringComparison.OrdinalIgnoreCase));
                    if (existingEntry != null)
                    {
                        if (enabled && !existingEntry.Enabled)
                        {
                            _mods.Remove(existingEntry);
                        }
                        else
                        {
                            continue;
                        }
                    }
                    string dllName = System.IO.Path.GetFileName(basePath);
                    bool isSelf = string.Equals(dllName, SelfDllName, StringComparison.OrdinalIgnoreCase);
                    ModInfo info = new ModInfo();
                    try
                    {
                        info = ModInfo.Load(basePath, _modDir) ?? new ModInfo();
                    }
                    catch (Exception ex)
                    {
                        _log("ModInfo " + dllName + ": " + ex);
                    }
                    ProbeResult probe = AssemblyProbe.Probe(file);
                    string displayName = !string.IsNullOrEmpty(info.Name) ? info.Name : (!string.IsNullOrEmpty(probe.Name) ? probe.Name : System.IO.Path.GetFileNameWithoutExtension(dllName));
                    string id = !string.IsNullOrEmpty(info.Id) ? info.Id : System.IO.Path.GetFileNameWithoutExtension(dllName);
                    string author = info.Author;
                    if (string.IsNullOrEmpty(author))
                    {
                        author = probe.Author;
                    }
                    if (string.IsNullOrEmpty(author))
                    {
                        author = info.RepoOwner();
                    }
                    if (string.IsNullOrEmpty(author))
                    {
                        author = Tr("Не указан", "Unknown");
                    }
                    ModEntry entry = new ModEntry();
                    entry.Path = file;
                    entry.BasePath = basePath;
                    entry.DllName = dllName;
                    entry.DisplayName = displayName;
                    entry.Enabled = enabled;
                    entry.IsSelf = isSelf;
                    entry.Id = id;
                    entry.Info = info;
                    entry.Author = author;
                    entry.Description = info.Description ?? "";
                    entry.LinkLabel = info.LinkLabel ?? "";
                    entry.LinkUrl = info.LinkUrl ?? "";
                    entry.Category = DetectCategory(info.Category, displayName + " " + info.Id + " " + dllName + " " + info.Description + " " + probe.Name + " " + probe.AssemblyName, probe.TypeText);
                    entry.Updated = GetUpdatedTime(file, info);
                    entry.Icon = LoadIcon(ResolveIconPath(info, basePath));
                    if (!isSelf && enabled)
                    {
                        string logErr;
                        if (logErrors.TryGetValue(dllName, out logErr))
                        {
                            entry.LoadError = logErr;
                        }
                        else if (loaded.Count > 0 && !loaded.ContainsKey(dllName))
                        {
                            entry.LoadError = Tr("Не загружен в последнем запуске (см. MelonLoader/Latest.log)", "Not loaded in the last run (see MelonLoader/Latest.log)");
                        }
                    }
                    _mods.Add(entry);
                }
            }
            catch (Exception ex)
            {
                _log("ScanMods: " + ex);
            }
            ResolveDependencies();
            _mods.Sort(delegate (ModEntry a, ModEntry b)
            {
                if (a.IsSelf != b.IsSelf)
                {
                    return a.IsSelf ? -1 : 1;
                }
                return string.Compare(a.DisplayName, b.DisplayName, StringComparison.OrdinalIgnoreCase);
            });
        }

        private void ParseLog(Dictionary<string, bool> loaded, Dictionary<string, string> errors)
        {
            try
            {
                string parent = System.IO.Path.GetDirectoryName(_modDir.TrimEnd('\\', '/'));
                if (string.IsNullOrEmpty(parent))
                {
                    return;
                }
                string logPath = System.IO.Path.Combine(parent, "MelonLoader", "Latest.log");
                if (!File.Exists(logPath))
                {
                    return;
                }
                foreach (string line in File.ReadLines(logPath))
                {
                    string low = line.ToLowerInvariant();
                    if (low.Contains("melon assembly loaded"))
                    {
                        Match m = Regex.Match(line, "([A-Za-z0-9_\\-\\.]+\\.dll)", RegexOptions.IgnoreCase);
                        if (m.Success)
                        {
                            loaded[m.Groups[1].Value] = true;
                        }
                    }
                    if (low.Contains(".dll") && (low.Contains("failed to load") || low.Contains("failed") || low.Contains("exception") || low.Contains("error")))
                    {
                        Match m2 = Regex.Match(line, "([A-Za-z0-9_\\-\\.]+\\.dll)", RegexOptions.IgnoreCase);
                        if (m2.Success)
                        {
                            string msg = line.Trim();
                            if (msg.Length > 160)
                            {
                                msg = msg.Substring(0, 157) + "...";
                            }
                            errors[m2.Groups[1].Value] = msg;
                        }
                    }
                }
            }
            catch
            {
            }
        }

        private void ResolveDependencies()
        {
            foreach (ModEntry m in _mods)
            {
                m.MissingDeps.Clear();
                m.DisabledDeps.Clear();
                m.DependencyNames.Clear();
                m.DependsOn.Clear();
                m.RequiredBy.Clear();
            }
            foreach (ModEntry m in _mods)
            {
                HashSet<string> tokens = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                HashSet<string> metaTokens = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                if (!string.IsNullOrEmpty(m.Info.Depends))
                {
                    foreach (string part in Regex.Split(m.Info.Depends, "[,;\\n\\r]+"))
                    {
                        string t = part.Trim();
                        if (t.Length > 0)
                        {
                            tokens.Add(t);
                            metaTokens.Add(t);
                        }
                    }
                }
                ProbeResult probe = AssemblyProbe.Probe(m.Path);
                foreach (string r in probe.References)
                {
                    string name = r.Trim();
                    if (name.Length > 0)
                    {
                        tokens.Add(name);
                    }
                }
                foreach (string token in tokens)
                {
                    string clean = token;
                    if (clean.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
                    {
                        clean = clean.Substring(0, clean.Length - 4);
                    }
                    ModEntry found = null;
                    foreach (ModEntry other in _mods)
                    {
                        if (other == m)
                        {
                            continue;
                        }
                        string otherBase = System.IO.Path.GetFileNameWithoutExtension(other.DllName);
                        ProbeResult otherProbe = AssemblyProbe.Probe(other.Path);
                        if (string.Equals(otherBase, clean, StringComparison.OrdinalIgnoreCase)
                            || string.Equals(other.Id, clean, StringComparison.OrdinalIgnoreCase)
                            || string.Equals(other.DisplayName, clean, StringComparison.OrdinalIgnoreCase)
                            || (otherProbe.AssemblyName.Length > 0 && string.Equals(otherProbe.AssemblyName, clean, StringComparison.OrdinalIgnoreCase))
                            || (otherProbe.Name.Length > 0 && string.Equals(otherProbe.Name, clean, StringComparison.OrdinalIgnoreCase)))
                        {
                            found = other;
                            break;
                        }
                    }
                    if (found != null)
                    {
                        if (!m.DependsOn.Contains(found))
                        {
                            m.DependsOn.Add(found);
                            string label = found.DisplayName + (found.Enabled ? "" : Tr(" (отключён)", " (disabled)"));
                            if (!m.DependencyNames.Contains(label))
                            {
                                m.DependencyNames.Add(label);
                            }
                        }
                        if (!found.Enabled && !m.DisabledDeps.Contains(found.DisplayName))
                        {
                            m.DisabledDeps.Add(found.DisplayName);
                        }
                    }
                    else if (metaTokens.Contains(token))
                    {
                        if (!m.MissingDeps.Contains(token))
                        {
                            m.MissingDeps.Add(token);
                        }
                        string label = token + Tr(" (не найден)", " (not found)");
                        if (!m.DependencyNames.Contains(label))
                        {
                            m.DependencyNames.Add(label);
                        }
                    }
                }
            }
            foreach (ModEntry m in _mods)
            {
                foreach (ModEntry dep in m.DependsOn)
                {
                    if (!dep.RequiredBy.Contains(m.DisplayName))
                    {
                        dep.RequiredBy.Add(m.DisplayName);
                    }
                }
            }
        }

        private static string DetectCategory(string metaCategory, string metaText, string typeText)
        {
            if (metaCategory == "ai" || metaCategory == "vehicles" || metaCategory == "guns" || metaCategory == "systems" || metaCategory == "sounds")
            {
                return metaCategory;
            }
            string found = ClassifyText((metaText ?? "").ToLowerInvariant());
            if (found.Length == 0)
            {
                found = ClassifyText((typeText ?? "").ToLowerInvariant());
            }
            return found.Length > 0 ? found : "systems";
        }

        private static string ClassifyText(string lower)
        {
            string vehicleModels = "(^|[^a-z0-9])(vehicle|vehicles|tank|tanks|armor|armour|armored|armoured|mbt|apc|ifv|bmp|btr|bmd|abrams|bradley|leopard|challenger|chieftain|sherman|patton|centurion|panther|tiger|panzer|stryker|m1a1|m1a2|m60|m48|m109|m113|m2a2|m2a3|m3a3|m4a1|m4a2|m4a3)([^a-z0-9]|$)"
                + "|(^|[^a-z0-9])(t|is|kv|su|pt)-?[0-9]+[a-z0-9]*([^a-z0-9]|$)";
            if (Regex.IsMatch(lower, vehicleModels)
                || lower.Contains("техник") || lower.Contains("машин") || lower.Contains("брон") || lower.Contains("танк") || lower.Contains("бтр") || lower.Contains("бмп")
                || lower.Contains("абрамс") || lower.Contains("леопард") || lower.Contains("челленджер") || lower.Contains("бредли") || lower.Contains("шерман")
                || lower.Contains("пантер") || lower.Contains("тигр") || lower.Contains("паттон") || lower.Contains("центурион"))
            {
                return "vehicles";
            }
            if (Regex.IsMatch(lower, "(^|[^a-z0-9])(gun|guns|cannon|weapon|weapons|artillery|projectile)([^a-z0-9]|$)")
                || lower.Contains("оруди") || lower.Contains("оружи") || lower.Contains("пушк"))
            {
                return "guns";
            }
            if (Regex.IsMatch(lower, "(^|[^a-z0-9])ai([^a-z0-9]|$)") || lower.Contains("искусственн") || Regex.IsMatch(lower, "(^|[^а-яё])ии([^а-яё]|$)"))
            {
                return "ai";
            }
            if (lower.Contains("sound") || lower.Contains("audio") || lower.Contains("music") || lower.Contains("звук") || lower.Contains("музык"))
            {
                return "sounds";
            }
            if (lower.Contains("system") || lower.Contains("menu") || lower.Contains("hud") || Regex.IsMatch(lower, "(^|[^a-z0-9])ui([^a-z0-9]|$)")
                || lower.Contains("кампан") || lower.Contains("мисси") || lower.Contains("интерфейс")
                || lower.Contains("перевод") || lower.Contains("локализ") || lower.Contains("русифик") || lower.Contains("translation") || lower.Contains("localization") || lower.Contains("localisation"))
            {
                return "systems";
            }
            return "";
        }

        private static string ResolveIconPath(ModInfo info, string dllPath)
        {
            string dir = System.IO.Path.GetDirectoryName(dllPath) ?? "";
            if (info != null && !string.IsNullOrEmpty(info.Image))
            {
                string p = info.Image.Trim();
                if (!System.IO.Path.IsPathRooted(p))
                {
                    p = System.IO.Path.Combine(dir, p);
                }
                if (File.Exists(p))
                {
                    return p;
                }
            }
            string[] names = new string[] { "icon.png", "image.png", "thumbnail.png", "logo.png", "cover.png" };
            foreach (string n in names)
            {
                string p = System.IO.Path.Combine(dir, n);
                if (File.Exists(p))
                {
                    return p;
                }
            }
            return null;
        }

        private static Sprite LoadIcon(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return null;
            }
            Sprite cached;
            if (_iconCache.TryGetValue(path, out cached))
            {
                return cached;
            }
            try
            {
                byte[] data = File.ReadAllBytes(path);
                Texture2D tex = new Texture2D(2, 2);
                if (!ImageConversion.LoadImage(tex, data))
                {
                    return null;
                }
                Sprite sprite = Sprite.Create(tex, new Rect(0f, 0f, (float)tex.width, (float)tex.height), new Vector2(0.5f, 0.5f));
                _iconCache[path] = sprite;
                return sprite;
            }
            catch
            {
                return null;
            }
        }

        private static DateTime ParseDate(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return DateTime.MinValue;
            }
            string t = text.Trim();
            string[] formats = new string[] { "dd.MM.yyyy", "dd.MM.yy", "yyyy-MM-dd", "dd/MM/yyyy", "MM/dd/yyyy", "yyyy-MM-ddTHH:mm:ssZ", "yyyy-MM-ddTHH:mm:ss" };
            DateTime dt;
            if (DateTime.TryParseExact(t, formats, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out dt))
            {
                return dt;
            }
            if (DateTime.TryParse(t, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out dt))
            {
                return dt;
            }
            return DateTime.MinValue;
        }

        private static DateTime GetUpdatedTime(string path, ModInfo info)
        {
            try
            {
                if (info != null)
                {
                    DateTime fromInfo = ParseDate(info.DateText);
                    if (fromInfo != DateTime.MinValue && fromInfo.Year >= 2000)
                    {
                        return fromInfo;
                    }
                }
                DateTime result = File.GetLastWriteTime(path);
                if (result.Year < 2000)
                {
                    result = File.GetCreationTime(path);
                }
                return result;
            }
            catch
            {
                return DateTime.MinValue;
            }
        }

        private List<ModEntry> Filtered()
        {
            string search = (_search ?? "").Trim().ToLowerInvariant();
            List<ModEntry> list = new List<ModEntry>();
            foreach (ModEntry m in _mods)
            {
                if (_category.Length > 0 && m.Category != _category)
                {
                    continue;
                }
                if (search.Length > 0)
                {
                    string hay = (m.DisplayName + " " + m.Id + " " + m.DllName + " " + m.Category + " " + m.Author + " " + m.Description).ToLowerInvariant();
                    if (!hay.Contains(search))
                    {
                        continue;
                    }
                }
                list.Add(m);
            }
            return list;
        }

        private ModEntry FindByBase(string basePath)
        {
            if (string.IsNullOrEmpty(basePath))
            {
                return null;
            }
            foreach (ModEntry m in _mods)
            {
                if (string.Equals(m.BasePath, basePath, StringComparison.OrdinalIgnoreCase))
                {
                    return m;
                }
            }
            return null;
        }

        private List<RowItem> BuildRows()
        {
            List<ModEntry> filtered = Filtered();
            List<RowItem> rows = new List<RowItem>();
            if (!_groupByAuthor)
            {
                foreach (ModEntry m in filtered)
                {
                    RowItem r = new RowItem();
                    r.Mod = m;
                    rows.Add(r);
                }
                return rows;
            }
            filtered.Sort(delegate (ModEntry a, ModEntry b)
            {
                int c = string.Compare(a.Author, b.Author, StringComparison.OrdinalIgnoreCase);
                if (c != 0)
                {
                    return c;
                }
                return string.Compare(a.DisplayName, b.DisplayName, StringComparison.OrdinalIgnoreCase);
            });
            string current = null;
            foreach (ModEntry m in filtered)
            {
                if (current == null || !string.Equals(current, m.Author, StringComparison.OrdinalIgnoreCase))
                {
                    current = m.Author;
                    RowItem header = new RowItem();
                    header.Header = current;
                    rows.Add(header);
                }
                RowItem r = new RowItem();
                r.Mod = m;
                rows.Add(r);
            }
            return rows;
        }

        private void BuildContent()
        {
            if (_content != null)
            {
                UnityEngine.Object.Destroy(_content);
            }
            GameObject content = new GameObject("Content", new Type[] { typeof(RectTransform) });
            content.transform.SetParent(_panel, false);
            Stretch((RectTransform)content.transform);
            _content = content;
            Transform t = content.transform;

            if (_detailPath != null)
            {
                ModEntry detail = FindByBase(_detailPath);
                if (detail != null)
                {
                    BuildDetail(t, detail);
                    _notice = null;
                    return;
                }
                _detailPath = null;
            }

            Place(MakeImage(t, "Sep", new Color(1f, 1f, 1f, 0.08f)).rectTransform, 44f, 74f, 1092f, 2f);
            float x = 44f;
            for (int i = 0; i < CatKeys.Length; i++)
            {
                string key = CatKeys[i];
                string label = Tr(CatRu[i], CatEn[i]);
                float w = 44f + (float)label.Length * 12f;
                if (w < 72f)
                {
                    w = 72f;
                }
                bool active = _category == key;
                string captured = key;
                AddButton(t, "Tab" + i, label, x, 86f, w, 36f, delegate
                {
                    _category = captured;
                    _page = 0;
                    _detailPath = null;
                    BuildContent();
                }, active ? ColTabOn : ColBtn, active ? Color.black : Color.white, 18f);
                x += w + 8f;
            }

            List<RowItem> rows = BuildRows();
            if (rows.Count == 0)
            {
                string empty = (_mods.Count == 0) ? Tr("В папке Mods пока нет модов.", "There are no mods in the Mods folder yet.") : Tr("Ничего не найдено.", "Nothing found.");
                AddText(t, "Empty", empty, 18f, ColDim, TextAnchor.MiddleCenter, 44f, 142f, 1092f, 30f, false, 18f);
            }
            List<int> pageStarts = new List<int>();
            if (rows.Count > 0)
            {
                int i = 0;
                while (i < rows.Count)
                {
                    pageStarts.Add(i);
                    int e = Math.Min(rows.Count, i + PageSize);
                    if (e < rows.Count && e > i && rows[e - 1].Header != null)
                    {
                        e--;
                    }
                    if (e <= i)
                    {
                        e = i + 1;
                    }
                    i = e;
                }
            }
            else
            {
                pageStarts.Add(0);
            }
            int pages = Math.Max(1, pageStarts.Count);
            if (_page >= pages)
            {
                _page = pages - 1;
            }
            if (_page < 0)
            {
                _page = 0;
            }
            int start = (rows.Count == 0) ? 0 : pageStarts[_page];
            int end = (rows.Count == 0) ? 0 : ((_page + 1 < pageStarts.Count) ? pageStarts[_page + 1] : rows.Count);
            float y = 134f;
            for (int idx = start; idx < end; idx++)
            {
                RowItem item = rows[idx];
                if (item.Header != null)
                {
                    AddText(t, "AuthorHeader", Tr("Автор: ", "Author: ") + item.Header, 17f, ColLink, TextAnchor.MiddleLeft, 46f, y + 4f, 600f, 30f, false, 17f);
                    Place(MakeImage(t, "AuthorLine", new Color(1f, 1f, 1f, 0.06f)).rectTransform, 44f, y + 34f, 1092f, 1f);
                    y += 40f;
                    continue;
                }
                BuildRow(t, item.Mod, y);
                y += 62f;
            }

            string noticeText = _notice;
            Color noticeColor = _noticeColor;
            if (_jobRunning)
            {
                string labelJob = (_jobMode == "check") ? Tr("Проверка обновлений", "Checking updates") : Tr("Обновление модов", "Updating mods");
                noticeText = labelJob + ": " + _jobDone + "/" + _jobTotal + " — " + _jobCurrent;
                noticeColor = ColLink;
            }
            if (!string.IsNullOrEmpty(noticeText))
            {
                AddText(t, "Notice", noticeText, 18f, noticeColor, TextAnchor.MiddleCenter, 44f, 636f, 1092f, 30f, false, 18f);
            }

            AddButton(t, "OpenFolder", Tr("Открыть папку Mods", "Open Mods folder"), 44f, 676f, 200f, 42f, OpenModsFolder, ColBtn, Color.white, 16f);
            AddButton(t, "UpdateAll", Tr("Обновить все моды", "Update all mods"), 252f, 676f, 170f, 42f, StartUpdateAllJob, ColBtn, Color.white, 16f);
            AddButton(t, "CheckUpdates", Tr("Проверить обновления", "Check for updates"), 430f, 676f, 180f, 42f, delegate
            {
                if (_jobRunning)
                {
                    ShowNotice(Tr("Дождитесь окончания текущей операции…", "Wait for the current operation…"), ColWarn);
                    return;
                }
                BeginJob("check", JobSnapshot());
            }, ColBtn, Color.white, 16f);
            AddButton(t, "AllOn", Tr("Вкл. все", "Enable all"), 618f, 676f, 90f, 42f, delegate { SetAll(true); }, ColBtn, Color.white, 15f);
            AddButton(t, "AllOff", Tr("Выкл. все", "Disable all"), 716f, 676f, 90f, 42f, delegate { SetAll(false); }, ColBtn, Color.white, 15f);
            AddButton(t, "Close", Tr("Закрыть", "Close"), 982f, 676f, 154f, 42f, Close, ColBtn, Color.white, 17f);
            AddButton(t, "SupportMarked", Tr("Поддержать автора", "Support author"), 814f, 676f, 160f, 42f, delegate { OpenUrl("https://boosty.to/zveroboy125"); }, ColBtn, Color.white, 16f);

            if (pages > 1)
            {
                AddButton(t, "Prev", "<", 1082f, 134f, 42f, 42f, delegate
                {
                    _page--;
                    BuildContent();
                }, ColBtn, Color.white, 18f);
                AddText(t, "Page", (_page + 1) + " / " + pages, 17f, ColDim, TextAnchor.MiddleCenter, 1062f, 180f, 82f, 28f, false, 17f);
                AddButton(t, "Next", ">", 1082f, 212f, 42f, 42f, delegate
                {
                    _page++;
                    BuildContent();
                }, ColBtn, Color.white, 18f);
            }
        }

        private void BuildRow(Transform parent, ModEntry m, float y)
        {
            Image row = MakeImage(parent, "Row_" + m.DllName, new Color(1f, 1f, 1f, 0.035f));
            Place(row.rectTransform, 44f, y, 1024f, 58f);
            Transform rt = row.transform;
            Image icon = MakeImage(rt, "Icon", new Color(1f, 1f, 1f, 0.06f));
            Place(icon.rectTransform, 6f, 5f, 48f, 48f);
            icon.raycastTarget = false;
            if (m.Icon != null)
            {
                icon.sprite = m.Icon;
                icon.color = Color.white;
                icon.preserveAspect = true;
            }
            else
            {
                AddText(icon.transform, "Ph", "?", 22f, ColDim, TextAnchor.MiddleCenter, 0f, 0f, 48f, 48f, false, 22f);
            }

            string name = m.DisplayName + (m.IsSelf ? Tr("  (панель модов)", "  (mods panel)") : "");
            AddText(rt, "Name", Shorten(name, 30), 19f, ColText, TextAnchor.MiddleLeft, 64f, 1f, 328f, 28f, false, 19f);

            string badge = "";
            Color badgeCol = ColGood;
            if (!string.IsNullOrEmpty(m.LoadError))
            {
                badge = Tr("Ошибка загрузки", "Load error");
                badgeCol = ColBad;
            }
            else if (m.DisabledDeps.Count > 0)
            {
                badge = Tr("Нужен: ", "Needs: ") + Shorten(m.DisabledDeps[0], 14);
                badgeCol = ColWarn;
            }
            else if (m.MissingDeps.Count > 0)
            {
                badge = Tr("Нет зависимости", "Missing dependency");
                badgeCol = ColBad;
            }
            else
            {
                UpdateResult chk;
                if (_checks.TryGetValue(KeyOf(m.BasePath), out chk) && chk.Status == "update")
                {
                    badge = Tr("Доступно: ", "Available: ") + Shorten(chk.Tag, 12);
                    badgeCol = ColGood;
                }
            }
            if (badge.Length > 0)
            {
                AddText(rt, "Badge", badge, 13f, badgeCol, TextAnchor.MiddleLeft, 400f, 3f, 142f, 24f, false, 13f);
            }

            string linkText = string.IsNullOrEmpty(m.LinkLabel) ? Tr("ID не указан", "No ID") : m.LinkLabel;
            if (!string.IsNullOrEmpty(m.LinkUrl))
            {
                string url = m.LinkUrl;
                AddLink(rt, "Link", Shorten(linkText, 16) + " ↗", 64f, 29f, 130f, 24f, delegate { OpenUrl(url); }, 13f);
            }
            else
            {
                AddText(rt, "Id", Shorten(linkText, 18), 13f, ColDim, TextAnchor.MiddleLeft, 64f, 29f, 130f, 24f, false, 13f);
            }
            AddText(rt, "Cat", Tr(CatRu[CatIndex(m.Category)], CatEn[CatIndex(m.Category)]), 14f, ColTag, TextAnchor.MiddleLeft, 198f, 29f, 74f, 24f, false, 14f);
            AddText(rt, "Author", Shorten(Tr("Автор: ", "By: ") + m.Author, 19), 13f, ColDim, TextAnchor.MiddleLeft, 276f, 29f, 130f, 24f, false, 13f);
            string date = (m.Updated == DateTime.MinValue) ? "" : Tr("Обновлён: ", "Updated: ") + m.Updated.ToString("dd.MM.yy");
            AddText(rt, "Updated", date, 13f, ColDim, TextAnchor.MiddleLeft, 410f, 29f, 132f, 24f, false, 13f);

            ModEntry entry = m;
            AddButton(rt, "Details", Tr("Детали", "Details"), 548f, 10f, 84f, 38f, delegate
            {
                _detailPath = entry.BasePath;
                _confirmDelete = null;
                _notice = null;
                BuildContent();
            }, ColBtn, Color.white, 14f);

            SubscribedButton(AddButton(rt, "Update", Tr("Обновить", "Update"), 638f, 10f, 94f, 38f, delegate
            {
                _confirmDelete = null;
                StartUpdateOneJob(entry);
            }, ColBtnUpdate, Color.white, 14f), m.IsSelf || _jobRunning);

            if (m.IsSelf)
            {
                AddButton(rt, "Toggle", Tr("Включён", "Enabled"), 738f, 10f, 146f, 38f, null, ColBtnOn, Color.white, 14f).interactable = false;
            }
            else
            {
                AddButton(rt, "Toggle", m.Enabled ? Tr("Включён", "Enabled") : Tr("Отключён", "Disabled"), 738f, 10f, 146f, 38f, delegate
                {
                    _confirmDelete = null;
                    ToggleMod(entry);
                }, m.Enabled ? ColBtnOn : ColBtn, Color.white, 14f);
            }

            bool confirming = _confirmDelete != null && string.Equals(_confirmDelete, entry.BasePath, StringComparison.OrdinalIgnoreCase);
            SubscribedButton(AddButton(rt, "Delete", confirming ? Tr("Точно?", "Sure?") : Tr("Удалить", "Delete"), 890f, 10f, 96f, 38f, delegate
            {
                if (entry.IsSelf)
                {
                    ShowNotice(Tr("Нельзя удалить сам менеджер модов.", "You cannot delete the mods menu itself."), ColWarn);
                    return;
                }
                if (_jobRunning)
                {
                    ShowNotice(Tr("Дождитесь окончания текущей операции…", "Wait for the current operation…"), ColWarn);
                    return;
                }
                RequestDelete(entry);
            }, confirming ? ColBtnDel : ColBtn, Color.white, 14f), m.IsSelf);
        }

        private void SubscribedButton(Button b, bool disabled)
        {
            if (b != null)
            {
                b.interactable = !disabled;
            }
        }

        private void BuildDetail(Transform parent, ModEntry m)
        {
            Place(MakeImage(parent, "Sep", new Color(1f, 1f, 1f, 0.08f)).rectTransform, 44f, 74f, 1092f, 2f);
            Image icon = MakeImage(parent, "BigIcon", new Color(1f, 1f, 1f, 0.06f));
            Place(icon.rectTransform, 44f, 96f, 150f, 150f);
            icon.raycastTarget = false;
            if (m.Icon != null)
            {
                icon.sprite = m.Icon;
                icon.color = Color.white;
                icon.preserveAspect = true;
            }
            else
            {
                AddText(icon.transform, "Ph", "?", 54f, ColDim, TextAnchor.MiddleCenter, 0f, 0f, 150f, 150f, false, 54f);
            }
            AddText(parent, "Name", m.DisplayName, 28f, ColText, TextAnchor.UpperLeft, 214f, 94f, 700f, 40f, true, 28f);
            AddText(parent, "IdLine", Tr("ID: ", "ID: ") + m.Id, 16f, ColDim, TextAnchor.MiddleLeft, 214f, 140f, 500f, 24f, false, 16f);
            AddText(parent, "AuthorLine", Tr("Автор: ", "Author: ") + m.Author, 17f, ColTag, TextAnchor.MiddleLeft, 214f, 168f, 500f, 24f, false, 17f);
            AddText(parent, "CatLine", Tr("Тип: ", "Type: ") + Tr(CatRu[CatIndex(m.Category)], CatEn[CatIndex(m.Category)]), 17f, ColTag, TextAnchor.MiddleLeft, 214f, 196f, 400f, 24f, false, 17f);
            DateTime shownDate = m.Updated;
            UpdateResult dateChk;
            if (_checks.TryGetValue(KeyOf(m.BasePath), out dateChk) && dateChk.ReleaseDate != DateTime.MinValue)
            {
                shownDate = dateChk.ReleaseDate;
            }
            string date = (shownDate == DateTime.MinValue) ? "—" : shownDate.ToString("dd.MM.yyyy HH:mm");
            AddText(parent, "UpdatedLine", Tr("Дата обновления: ", "Update date: ") + date, 17f, ColTag, TextAnchor.MiddleLeft, 214f, 224f, 500f, 24f, false, 17f);
            string shownVersion = m.Info.Version;
            if (string.IsNullOrEmpty(shownVersion))
            {
                UpdateResult verChk;
                if (_checks.TryGetValue(KeyOf(m.BasePath), out verChk) && !string.IsNullOrEmpty(verChk.Tag))
                {
                    shownVersion = verChk.Tag;
                }
            }
            AddText(parent, "VersionLine", Tr("Версия: ", "Version: ") + (string.IsNullOrEmpty(shownVersion) ? "—" : shownVersion), 17f, ColTag, TextAnchor.MiddleLeft, 214f, 252f, 400f, 24f, false, 17f);
            string state = m.Enabled ? Tr("Включён", "Enabled") : Tr("Отключён", "Disabled");
            Color stateCol = m.Enabled ? ColGood : ColDim;
            AddText(parent, "StateLine", Tr("Состояние: ", "State: ") + state, 17f, stateCol, TextAnchor.MiddleLeft, 640f, 252f, 400f, 24f, false, 17f);

            string statusText = "";
            Color statusCol = ColDim;
            if (!string.IsNullOrEmpty(m.LoadError))
            {
                statusText = Tr("Ошибка загрузки: ", "Load error: ") + m.LoadError;
                statusCol = ColBad;
            }
            else if (m.DisabledDeps.Count > 0)
            {
                statusText = Tr("Зависимость отключена: ", "Dependency is disabled: ") + string.Join(", ", m.DisabledDeps.ToArray());
                statusCol = ColWarn;
            }
            else if (m.MissingDeps.Count > 0)
            {
                statusText = Tr("Не найдена зависимость: ", "Dependency not found: ") + string.Join(", ", m.MissingDeps.ToArray());
                statusCol = ColBad;
            }
            if (statusText.Length > 0)
            {
                AddText(parent, "Status", statusText, 16f, statusCol, TextAnchor.UpperLeft, 214f, 286f, 820f, 46f, true, 16f);
            }
            UpdateResult chk;
            if (_checks.TryGetValue(KeyOf(m.BasePath), out chk) && chk.Status == "update")
            {
                AddText(parent, "UpdateInfo", Tr("Доступно обновление: ", "Update available: ") + chk.Tag, 17f, ColGood, TextAnchor.MiddleLeft, 214f, 334f, 600f, 26f, false, 17f);
            }
            else if (_checks.TryGetValue(KeyOf(m.BasePath), out chk) && chk.Status == "current")
            {
                AddText(parent, "UpdateInfo", Tr("Установлена последняя версия.", "The latest version is installed."), 17f, ColGood, TextAnchor.MiddleLeft, 214f, 334f, 600f, 26f, false, 17f);
            }
            else if (_checks.TryGetValue(KeyOf(m.BasePath), out chk) && chk.Status == "nosource" && !string.IsNullOrEmpty(m.Info.GithubRepo))
            {
                AddText(parent, "UpdateInfo", Tr("Обновление: ", "Update: ") + chk.Detail, 16f, ColWarn, TextAnchor.MiddleLeft, 214f, 334f, 820f, 26f, false, 16f);
            }

            string depLine = (m.DependencyNames.Count > 0) ? string.Join(", ", m.DependencyNames.ToArray()) : Tr("нет", "none");
            Color depCol = (m.MissingDeps.Count > 0) ? ColBad : ((m.DisabledDeps.Count > 0) ? ColWarn : ColTag);
            AddText(parent, "DepsLine", Tr("Зависимости: ", "Dependencies: ") + depLine, 16f, depCol, TextAnchor.UpperLeft, 44f, 378f, 1092f, 24f, true, 16f);
            string reqLine = (m.RequiredBy.Count > 0) ? string.Join(", ", m.RequiredBy.ToArray()) : Tr("никто", "nobody");
            AddText(parent, "ReqLine", Tr("Нужен для: ", "Required by: ") + reqLine, 16f, ColTag, TextAnchor.UpperLeft, 44f, 406f, 1092f, 24f, true, 16f);

            string desc = string.IsNullOrEmpty(m.Description) ? Tr("Описание не указано.", "No description.") : m.Description;
            if (RuApi.Loaded && RuApi.Enabled && !string.IsNullOrEmpty(m.Description))
            {
                string translated = RuApi.Translate(m.Description);
                if (!string.IsNullOrEmpty(translated) && translated != m.Description)
                {
                    desc = translated;
                }
            }
            if (desc.Length > 1500)
            {
                desc = desc.Substring(0, 1497) + "...";
            }
            AddText(parent, "DescTitle", Tr("Описание:", "Description:"), 18f, ColText, TextAnchor.UpperLeft, 44f, 446f, 400f, 26f, false, 18f);
            AddText(parent, "Desc", desc, 16f, ColDim, TextAnchor.UpperLeft, 44f, 476f, 1092f, 140f, true, 16f);

            string noticeText = _notice;
            Color noticeColor = _noticeColor;
            if (_jobRunning)
            {
                noticeText = Tr("Обновление модов", "Updating mods") + ": " + _jobDone + "/" + _jobTotal + " — " + _jobCurrent;
                noticeColor = ColLink;
            }
            if (!string.IsNullOrEmpty(noticeText))
            {
                AddText(parent, "Notice", noticeText, 17f, noticeColor, TextAnchor.MiddleCenter, 44f, 640f, 1092f, 26f, false, 17f);
            }

            ModEntry entry = m;
            AddButton(parent, "Back", Tr("Назад", "Back"), 44f, 676f, 110f, 42f, delegate
            {
                _detailPath = null;
                _confirmDelete = null;
                BuildContent();
            }, ColBtn, Color.white, 16f);
            SubscribedButton(AddButton(parent, "Update", Tr("Обновить", "Update"), 152f, 676f, 160f, 42f, delegate
            {
                _confirmDelete = null;
                StartUpdateOneJob(entry);
            }, ColBtnUpdate, Color.white, 16f), m.IsSelf || _jobRunning);
            if (m.IsSelf)
            {
                AddButton(parent, "Toggle", Tr("Включён", "Enabled"), 320f, 676f, 160f, 42f, null, ColBtnOn, Color.white, 16f).interactable = false;
            }
            else
            {
                AddButton(parent, "Toggle", m.Enabled ? Tr("Отключить", "Disable") : Tr("Включить", "Enable"), 320f, 676f, 160f, 42f, delegate
                {
                    _confirmDelete = null;
                    ToggleMod(entry);
                }, m.Enabled ? ColBtnOn : ColBtn, Color.white, 16f);
            }
            bool confirming = _confirmDelete != null && string.Equals(_confirmDelete, entry.BasePath, StringComparison.OrdinalIgnoreCase);
            SubscribedButton(AddButton(parent, "Delete", confirming ? Tr("Точно удалить?", "Really delete?") : Tr("Удалить", "Delete"), 488f, 676f, 140f, 42f, delegate
            {
                if (entry.IsSelf)
                {
                    ShowNotice(Tr("Нельзя удалить сам менеджер модов.", "You cannot delete the mods menu itself."), ColWarn);
                    return;
                }
                if (_jobRunning)
                {
                    ShowNotice(Tr("Дождитесь окончания текущей операции…", "Wait for the current operation…"), ColWarn);
                    return;
                }
                RequestDelete(entry);
            }, confirming ? ColBtnDel : ColBtn, Color.white, 15f), m.IsSelf);
            if (!string.IsNullOrEmpty(m.LinkUrl))
            {
                string url = m.LinkUrl;
                AddButton(parent, "OpenPage", Tr("Страница мода", "Mod page"), 636f, 676f, 160f, 42f, delegate { OpenUrl(url); }, ColBtn, Color.white, 16f);
            }
            else
            {
                AddButton(parent, "OpenPage", Tr("Нет ссылки", "No link"), 636f, 676f, 160f, 42f, null, ColBtn, Color.white, 16f).interactable = false;
            }
            AddButton(parent, "Close", Tr("Закрыть", "Close"), 804f, 676f, 332f, 42f, Close, ColBtn, Color.white, 16f);
        }

        private static int CatIndex(string key)
        {
            for (int i = 0; i < CatKeys.Length; i++)
            {
                if (CatKeys[i] == key)
                {
                    return i;
                }
            }
            return 0;
        }

        private static string Shorten(string s, int max)
        {
            if (string.IsNullOrEmpty(s))
            {
                return "";
            }
            if (s.Length <= max)
            {
                return s;
            }
            return s.Substring(0, Math.Max(1, max - 1)) + "…";
        }

        private void ShowNotice(string text, Color color)
        {
            _notice = text;
            _noticeColor = color;
            BuildContent();
        }

        private void RequestDelete(ModEntry m)
        {
            if (_confirmDelete != null && string.Equals(_confirmDelete, m.BasePath, StringComparison.OrdinalIgnoreCase))
            {
                _confirmDelete = null;
                DeleteMod(m);
                return;
            }
            _confirmDelete = m.BasePath;
            _confirmTime = Time.unscaledTime;
            ShowNotice(Tr("Нажмите «Удалить» ещё раз, чтобы подтвердить удаление ", "Press Delete again to confirm deleting ") + m.DisplayName, ColWarn);
        }

        private void DeleteMod(ModEntry m)
        {
            try
            {
                string basePath = m.BasePath;
                ModInfo info = ModInfo.Load(basePath, _modDir) ?? new ModInfo();
                DeleteIfExists(m.Path);
                DeleteIfExists(basePath + ".disabled");
                DeleteIfExists(basePath + ".bak");
                if (!string.IsNullOrEmpty(info.InfoPath))
                {
                    DeleteIfExists(info.InfoPath);
                }
                string cache = System.IO.Path.ChangeExtension(basePath, ".cache");
                string cfg = System.IO.Path.ChangeExtension(basePath, ".cfg");
                DeleteIfExists(cache);
                DeleteIfExists(cfg);
                _checks.Remove(KeyOf(basePath));
                _notice = Tr("Мод удалён: ", "Mod deleted: ") + m.DisplayName;
                _noticeColor = ColWarn;
                _detailPath = null;
                _confirmDelete = null;
                _log("Deleted " + m.DllName);
                Refresh();
            }
            catch (Exception ex)
            {
                _notice = Tr("Ошибка удаления: ", "Delete error: ") + ex.Message;
                _noticeColor = ColBad;
                _log("DeleteMod " + m.DllName + ": " + ex.Message);
                Refresh();
            }
        }

        private static void DeleteIfExists(string path)
        {
            try
            {
                if (!string.IsNullOrEmpty(path) && File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch
            {
            }
        }

        private void SetAll(bool enable)
        {
            if (_jobRunning)
            {
                ShowNotice(Tr("Дождитесь окончания текущей операции…", "Wait for the current operation…"), ColWarn);
                return;
            }
            int changed = 0;
            int errors = 0;
            List<string> affected = new List<string>();
            foreach (ModEntry m in _mods.ToArray())
            {
                if (m.IsSelf || m.Enabled == enable)
                {
                    continue;
                }
                try
                {
                    string dest = enable ? m.BasePath : (m.Path + ".disabled");
                    File.Move(m.Path, dest);
                    changed++;
                    if (!enable && m.RequiredBy.Count > 0)
                    {
                        affected.Add(m.DisplayName);
                    }
                }
                catch (Exception ex)
                {
                    errors++;
                    _log("SetAll " + m.DllName + ": " + ex.Message);
                }
            }
            _confirmDelete = null;
            _notice = (enable ? Tr("Включено модов: ", "Enabled mods: ") : Tr("Отключено модов: ", "Disabled mods: ")) + changed
                + (errors > 0 ? Tr(", ошибок: ", ", errors: ") + errors : "")
                + ". " + Tr("Для применения нужно перезапустить игру!", "Restart the game to apply changes!");
            if (affected.Count > 0)
            {
                _notice += " " + Tr("Внимание: отключены нужные другим: ", "Warning: disabled mods required by others: ") + string.Join(", ", affected.ToArray());
            }
            _noticeColor = (errors > 0) ? ColWarn : ColGood;
            Refresh();
        }

        private void ToggleMod(ModEntry m)
        {
            if (m.IsSelf)
            {
                return;
            }
            Color colWarn = ColWarn;
            try
            {
                string dest = m.Enabled ? (m.Path + ".disabled") : m.Path.Substring(0, m.Path.Length - ".disabled".Length);
                File.Move(m.Path, dest);
                _notice = (m.Enabled ? (Tr("Отключён: ", "Disabled: ") + m.DisplayName) : (Tr("Включён: ", "Enabled: ") + m.DisplayName)) + ". " + Tr("Для применения нужно перезапустить игру!", "Restart the game to apply changes!");
                if (m.Enabled && m.RequiredBy.Count > 0)
                {
                    _notice += " " + Tr("Внимание: от него зависят: ", "Warning: required by: ") + string.Join(", ", m.RequiredBy.ToArray());
                }
                _noticeColor = colWarn;
                _log((m.Enabled ? "Disabled " : "Enabled ") + m.DllName);
            }
            catch (Exception ex)
            {
                _notice = Tr("Ошибка: ", "Error: ") + ex.Message;
                _noticeColor = ColBad;
                _log("ToggleMod " + m.DllName + ": " + ex.Message);
            }
            Refresh();
        }

        private void OpenUrl(string url)
        {
            try
            {
                if (string.IsNullOrEmpty(url))
                {
                    return;
                }
                if (!url.StartsWith("https://github.com/", StringComparison.OrdinalIgnoreCase)
                    && !url.StartsWith("https://steamcommunity.com/", StringComparison.OrdinalIgnoreCase)
                    && !url.StartsWith("https://boosty.to/", StringComparison.OrdinalIgnoreCase))
                {
                    ShowNotice(Tr("Ссылка отклонена: разрешены только GitHub, Steam и Boosty.", "Link rejected: only GitHub, Steam and Boosty are allowed."), ColWarn);
                    return;
                }
                Process.Start(url);
            }
            catch (Exception ex)
            {
                _log("OpenUrl: " + ex.Message);
            }
        }

        private void OpenModsFolder()
        {
            try
            {
                if (Directory.Exists(_modDir))
                {
                    if (Environment.OSVersion.Platform == PlatformID.Win32NT)
                    {
                        Process.Start("explorer.exe", "\"" + _modDir + "\"");
                    }
                    else
                    {
                        Process.Start(new ProcessStartInfo { FileName = _modDir, UseShellExecute = true });
                    }
                }
            }
            catch (Exception ex)
            {
                _log("OpenModsFolder: " + ex.Message);
            }
        }

        private static Image MakeImage(Transform parent, string name, Color color)
        {
            GameObject go = new GameObject(name, new Type[] { typeof(RectTransform), typeof(Image) });
            go.transform.SetParent(parent, false);
            Image img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = true;
            return img;
        }

        private static void Stretch(RectTransform rt, float padX = 0f, float padY = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padX, padY);
            rt.offsetMax = new Vector2(0f - padX, 0f - padY);
        }

        private static void Place(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, 0f - y);
            rt.sizeDelta = new Vector2(w, h);
        }

        private Text AddText(Transform parent, string name, string text, float size, Color color, TextAnchor align, float x, float y, float w, float h, bool wrap, float fontSize = 0f)
        {
            GameObject go = new GameObject(name, new Type[] { typeof(RectTransform) });
            go.transform.SetParent(parent, false);
            Text t = go.AddComponent<Text>();
            t.font = _font;
            t.fontSize = Mathf.RoundToInt(fontSize > 0f ? fontSize : size);
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;
            t.supportRichText = false;
            t.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.text = text;
            Place(t.rectTransform, x, y, w, h);
            return t;
        }

        private Text AddLink(Transform parent, string name, string label, float x, float y, float w, float h, Action onClick, float fontSize = 15f)
        {
            Text t = AddText(parent, name, label, fontSize, ColLink, TextAnchor.MiddleLeft, x, y, w, h, false, fontSize);
            t.raycastTarget = true;
            Button b = t.gameObject.AddComponent<Button>();
            b.targetGraphic = t;
            ColorBlock colors = b.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.94f, 0.8f, 1f);
            colors.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = Color.white;
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.05f;
            b.colors = colors;
            b.onClick.AddListener(delegate { onClick(); });
            return t;
        }

        private Button AddButton(Transform parent, string name, string label, float x, float y, float w, float h, Action onClick, Color bg)
        {
            return AddButton(parent, name, label, x, y, w, h, onClick, bg, Color.white, 20f);
        }

        private Button AddButton(Transform parent, string name, string label, float x, float y, float w, float h, Action onClick, Color bg, Color labelColor)
        {
            return AddButton(parent, name, label, x, y, w, h, onClick, bg, labelColor, 20f);
        }

        private Button AddButton(Transform parent, string name, string label, float x, float y, float w, float h, Action onClick, Color bg, Color labelColor, float fontSize)
        {
            Image img = MakeImage(parent, name, Color.white);
            Place(img.rectTransform, x, y, w, h);
            Button b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            ColorBlock colors = b.colors;
            colors.normalColor = bg;
            colors.highlightedColor = Shift(bg, 0.14f);
            colors.pressedColor = Shift(bg, -0.07f);
            colors.selectedColor = bg;
            colors.disabledColor = new Color(bg.r * 0.8f, bg.g * 0.8f, bg.b * 0.8f, 0.7f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.05f;
            b.colors = colors;
            AddText(img.transform, "Label", label, fontSize, labelColor, TextAnchor.MiddleCenter, 0f, 0f, w, h, false, fontSize);
            if (onClick != null)
            {
                b.onClick.AddListener(delegate { onClick(); });
            }
            return b;
        }

        private static Color Shift(Color c, float delta)
        {
            return new Color(Mathf.Clamp01(c.r + delta), Mathf.Clamp01(c.g + delta), Mathf.Clamp01(c.b + delta), c.a);
        }
    }

    internal sealed class PanelDrag : MonoBehaviour, IDragHandler, IEventSystemHandler
    {
        public RectTransform Target;
        public Canvas Canvas;

        public void OnDrag(PointerEventData e)
        {
            if (Target == null || Canvas == null)
            {
                return;
            }
            float scale = (Canvas.scaleFactor <= 0f) ? 1f : Canvas.scaleFactor;
            Vector2 pos = Target.anchoredPosition + e.delta / scale;
            Transform parent = Target.parent;
            RectTransform parentRt = parent as RectTransform;
            if (parentRt != null)
            {
                float maxX = Mathf.Max(0f, (parentRt.rect.width - Target.rect.width) * 0.5f);
                float maxY = Mathf.Max(0f, (parentRt.rect.height - Target.rect.height) * 0.5f);
                pos.x = Mathf.Clamp(pos.x, 0f - maxX, maxX);
                pos.y = Mathf.Clamp(pos.y, 0f - maxY, maxY);
            }
            Target.anchoredPosition = pos;
        }
    }

    internal static class RuApi
    {
        public static bool Loaded { get { return FindType() != null; } }

        public static bool Enabled
        {
            get
            {
                Type type = FindType();
                if (type == null)
                {
                    return false;
                }
                PropertyInfo property = type.GetProperty("Enabled", BindingFlags.Static | BindingFlags.Public);
                object obj = (property != null) ? property.GetValue(null, null) : null;
                return (obj is bool) && (bool)obj;
            }
        }

        private static Type _cachedType;
        private static bool _typeSearched;

        public static Type FindType()
        {
            if (_typeSearched)
            {
                return _cachedType;
            }
            Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
            foreach (Assembly assembly in assemblies)
            {
                try
                {
                    Type type = assembly.GetType("GHPC_Russian.Ru", false);
                    if (type != null)
                    {
                        _cachedType = type;
                        _typeSearched = true;
                        return _cachedType;
                    }
                }
                catch
                {
                }
            }
            _typeSearched = true;
            return null;
        }

        public static void ResetCache()
        {
            _cachedType = null;
            _typeSearched = false;
        }

        public static void SetEnabled(bool ru)
        {
            Type type = FindType();
            if (type == null)
            {
                return;
            }
            MethodInfo method = type.GetMethod("SetEnabled", BindingFlags.Static | BindingFlags.Public, null, new Type[] { typeof(bool) }, null);
            if (method != null)
            {
                method.Invoke(null, new object[] { ru });
            }
        }

        public static string Translate(string text)
        {
            Type type = FindType();
            if (type == null || string.IsNullOrEmpty(text))
            {
                return text;
            }
            MethodInfo method = type.GetMethod("Translate", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, new Type[] { typeof(string) }, null);
            if (method == null)
            {
                return text;
            }
            try
            {
                object result = method.Invoke(null, new object[] { text });
                return (result is string) ? (string)result : text;
            }
            catch
            {
                return text;
            }
        }
    }
}
