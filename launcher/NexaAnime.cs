using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Web.Script.Serialization;

internal static class NexaAnime
{
    static readonly string Package = AppDomain.CurrentDomain.BaseDirectory;
    static readonly string Base = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NEXA-ANIME");
    static readonly string Runtime = Path.Combine(Base, "runtime");
    static readonly string Data = Path.Combine(Base, "data");
    static readonly string Cache = Path.Combine(Base, "cache");
    static readonly string ConfigFile = Path.Combine(Base, "settings.json");
    static readonly JavaScriptSerializer Json = new JavaScriptSerializer();
    static TextBox rose, game;
    static CheckBox isolated;
    static Dictionary<string, object> config = new Dictionary<string, object>();

    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        LoadConfig();
        var form = new Form { Text = "NEXA ANIME", StartPosition = FormStartPosition.CenterScreen, ClientSize = new Size(690, 380), BackColor = Color.FromArgb(25, 11, 29), ForeColor = Color.White, Font = new Font("Segoe UI", 10) };
        form.Controls.Add(new Label { Text = "NEXA ANIME", Font = new Font("Segoe UI", 19, FontStyle.Bold), AutoSize = true, Location = new Point(24, 18) });
        form.Controls.Add(new Label { Text = "Choose your ROSE runtime and game.", AutoSize = true, Location = new Point(27, 62) });
        form.Controls.Add(new Label { Text = "ROSE runtime", AutoSize = true, Location = new Point(27, 105) });
        form.Controls.Add(new Label { Text = "Game executable", AutoSize = true, Location = new Point(27, 156) });
        rose = new TextBox { Location = new Point(162, 102), Width = 410, Text = Value(config, "rose") };
        game = new TextBox { Location = new Point(162, 153), Width = 410, Text = Value(config, "game") };
        form.Controls.Add(rose); form.Controls.Add(game);
        var browseRose = new Button { Text = "Browse", Location = new Point(581, 100), Size = new Size(80, 28), ForeColor = Color.Black };
        var browseGame = new Button { Text = "Browse", Location = new Point(581, 151), Size = new Size(80, 28), ForeColor = Color.Black };
        browseRose.Click += (s, e) => Browse(rose, "Select ROSE-runtime.exe");
        browseGame.Click += (s, e) => Browse(game, "Select game_scarlett_master.exe");
        form.Controls.Add(browseRose); form.Controls.Add(browseGame);
        isolated = new CheckBox { Text = "Use a separate copy of my ROSE saves (recommended)", AutoSize = true, Location = new Point(27, 205), Checked = !String.Equals(Value(config, "isolated"), "False", StringComparison.OrdinalIgnoreCase) };
        form.Controls.Add(isolated);
        form.Controls.Add(new Label { Text = "Unchecked: the game uses and can change your existing ROSE saves.", AutoSize = true, Location = new Point(48, 232), ForeColor = Color.LightGray });
        var play = new Button { Text = "PLAY", Location = new Point(522, 285), Size = new Size(139, 48), ForeColor = Color.Black, BackColor = Color.FromArgb(232, 173, 156), Font = new Font("Segoe UI", 12, FontStyle.Bold) };
        play.Click += (s, e) => { play.Enabled = false; try { StartGame(); form.Close(); } catch (Exception ex) { MessageBox.Show(form, ex.Message, "NEXA ANIME", MessageBoxButtons.OK, MessageBoxIcon.Error); } finally { if (!form.IsDisposed) play.Enabled = true; } };
        form.Controls.Add(play);
        form.Controls.Add(new Label { Text = "F4: menu   •   Hold U: techniques", AutoSize = true, Location = new Point(27, 297) });
        Application.Run(form);
    }

    static string Value(Dictionary<string, object> d, string key)
    {
        object value; return d != null && d.TryGetValue(key, out value) && value != null ? Convert.ToString(value) : "";
    }
    static Dictionary<string, object> Section(Dictionary<string, object> d, string key)
    {
        object value; return d != null && d.TryGetValue(key, out value) ? value as Dictionary<string, object> : null;
    }
    static Dictionary<string, object> ReadJson(string file)
    {
        if (!File.Exists(file)) return new Dictionary<string, object>();
        try { return Json.DeserializeObject(File.ReadAllText(file)) as Dictionary<string, object> ?? new Dictionary<string, object>(); }
        catch (Exception ex) { throw new InvalidOperationException("Could not read settings at " + file + ": " + ex.Message); }
    }
    static void LoadConfig()
    {
        config = ReadJson(ConfigFile);
        var roseConfig = ReadJson(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "com.nexaverse.rose", "launcher-config.json"));
        var paths = Section(roseConfig, "paths");
        if (String.IsNullOrWhiteSpace(Value(config, "rose"))) config["rose"] = Value(paths, "larpExe");
        if (String.IsNullOrWhiteSpace(Value(config, "game"))) { var dir = Value(paths, "gameDir"); if (!String.IsNullOrWhiteSpace(dir)) config["game"] = Path.Combine(dir, "game_scarlett_master.exe"); }
    }
    static void Browse(TextBox target, string title)
    {
        using (var dialog = new OpenFileDialog { Title = title, Filter = "Application (*.exe)|*.exe", CheckFileExists = true })
            if (dialog.ShowDialog() == DialogResult.OK) target.Text = dialog.FileName;
    }
    static void CopyTree(string source, string destination)
    {
        if (!Directory.Exists(source)) return;
        var di = new DirectoryInfo(source);
        if ((di.Attributes & FileAttributes.ReparsePoint) != 0) throw new IOException("Links are not supported in copied folders: " + source);
        Directory.CreateDirectory(destination);
        foreach (var file in di.GetFiles()) { if ((file.Attributes & FileAttributes.ReparsePoint) != 0) throw new IOException("Links are not supported: " + file.FullName); file.CopyTo(Path.Combine(destination, file.Name), true); }
        foreach (var dir in di.GetDirectories()) CopyTree(dir.FullName, Path.Combine(destination, dir.Name));
    }
    static void PrepareSave(string sourceData, string targetData, string marker)
    {
        if (File.Exists(marker)) return;
        var sourceSave = Path.Combine(sourceData, "7952987A", "saves");
        if (!Directory.Exists(sourceSave)) throw new DirectoryNotFoundException("ROSE saves were not found at " + sourceSave + ". Set up and save in ROSE first.");
        Directory.CreateDirectory(targetData);
        var isolatedTitle = Path.Combine(targetData, "7952987A");
        if (Directory.Exists(isolatedTitle)) throw new IOException("An existing NEXA ANIME data folder was found; it was left unchanged.");
        var temp = Path.Combine(targetData, ".save-copy-" + Guid.NewGuid().ToString("N"));
        try {
            CopyTree(sourceSave, Path.Combine(temp, "saves"));
            string ini = Path.Combine(sourceData, "7952987A", "settings.ini"); if (File.Exists(ini)) File.Copy(ini, Path.Combine(temp, "settings.ini"), false);
            Directory.Move(temp, isolatedTitle);
            File.WriteAllText(marker, "ROSE save copied for this independent NEXA ANIME profile.\n");
        } finally { if (Directory.Exists(temp)) Directory.Delete(temp, true); }
    }
    static void StartGame()
    {
        string exe = Path.GetFullPath(rose.Text.Trim()), gameExe = Path.GetFullPath(game.Text.Trim());
        if (!File.Exists(exe) || !String.Equals(Path.GetFileName(exe), "ROSE-runtime.exe", StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Select your ROSE-runtime.exe.");
        if (!File.Exists(gameExe) || !String.Equals(Path.GetFileName(gameExe), "game_scarlett_master.exe", StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Select your game_scarlett_master.exe.");
        if (Process.GetProcessesByName("ROSE-runtime").Length != 0) throw new InvalidOperationException("Close the running ROSE game before starting NEXA ANIME.");
        foreach (var item in new[] { "nexaanime.asi", "NexaAnimeRuntime.dll" }) if (!File.Exists(Path.Combine(Package, "payload", "plugins", item))) throw new FileNotFoundException("The extracted package is missing " + item + ".");
        foreach (var name in new[] { "gojo", "goku", "vegeta", "sukuna" }) if (!Directory.Exists(Path.Combine(Package, "characters", name))) throw new DirectoryNotFoundException("The extracted package is missing characters/" + name + ".");
        var roseConfig = ReadJson(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "com.nexaverse.rose", "launcher-config.json"));
        var paths = Section(roseConfig, "paths"); var launch = Section(roseConfig, "launch");
        var sourceData = Value(paths, "dataDir"); if (String.IsNullOrWhiteSpace(sourceData)) sourceData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "com.nexaverse.rose", "data");
        Directory.CreateDirectory(Base); Directory.CreateDirectory(Runtime); Directory.CreateDirectory(Cache);
        string original = Path.GetDirectoryName(exe); File.Copy(exe, Path.Combine(Runtime, "ROSE-runtime.exe"), true);
        foreach (string dir in new[] { "D3D12", "shader-replace", "dlss", "streamline", "fsr", "xess" }) CopyTree(Path.Combine(original, dir), Path.Combine(Runtime, dir));
        string sdl = Path.Combine(original, "SDL3.dll"); if (File.Exists(sdl)) File.Copy(sdl, Path.Combine(Runtime, "SDL3.dll"), true);
        CopyTree(Path.Combine(Package, "payload"), Runtime);
        string marker = Path.Combine(Base, "save-copy-ready.txt");
        if (isolated.Checked) PrepareSave(sourceData, Data, marker);
        if (!Directory.Exists(sourceData)) throw new DirectoryNotFoundException("ROSE data was not found at " + sourceData + ". Set up ROSE first.");
        config["rose"] = exe; config["game"] = gameExe; config["isolated"] = isolated.Checked; File.WriteAllText(ConfigFile, Json.Serialize(config));
        var psi = new ProcessStartInfo { FileName = Path.Combine(Runtime, "ROSE-runtime.exe"), WorkingDirectory = Runtime, UseShellExecute = false };
        string console = Value(launch, "console"); if (console != "series-x") console = "series-s";
        psi.Arguments = "run \"" + gameExe + "\" --execute --console " + console;
        if (Value(launch, "skipIntro").Equals("True", StringComparison.OrdinalIgnoreCase)) psi.Arguments += " -- -skipToIIS";
        foreach (var key in psi.EnvironmentVariables.Keys.Cast<string>().Where(k => k.StartsWith("LARP_", StringComparison.OrdinalIgnoreCase) || k.StartsWith("DARNER_", StringComparison.OrdinalIgnoreCase) || k.StartsWith("VICTORY_", StringComparison.OrdinalIgnoreCase)).ToArray()) psi.EnvironmentVariables.Remove(key);
        var env = psi.EnvironmentVariables;
        env["LARP_DATA_DIR"] = isolated.Checked ? Data : sourceData; env["LARP_CACHE_DIR"] = Cache; env["LARP_GAME_DIR"] = Path.GetDirectoryName(gameExe); env["LARP_RT"] = "hardware";
        env["LARP_SHADER_REPLACE"] = Path.Combine(Runtime, "shader-replace"); env["LARP_DLSS_PATH"] = Path.Combine(Runtime, "dlss"); env["LARP_STREAMLINE_DIR"] = Path.Combine(Runtime, "streamline");
        env["LARP_MOD_MENU"] = "1"; env["LARP_MOD_MODELS"] = "1"; env["LARP_MOD_CHARACTERS"] = Path.Combine(Package, "characters");
        env["LARP_MOD_MODEL"] = Path.Combine(Package, "characters", "gojo", "models", "gojo.vmdl");
        env["LARP_MOD_MODEL_EYES"] = Path.Combine(Package, "characters", "gojo", "models", "gojo-yeux.vmdl");
        env["LARP_MOD_MODEL_REAL"] = Path.Combine(Package, "characters", "gojo", "models", "gojo-realiste.vmdl");
        env["LARP_MOD_MODEL_TSHIRT"] = Path.Combine(Package, "characters", "gojo", "models", "gojo-tshirt.vmdl");
        env["LARP_GOJO_SOUNDS"] = Path.Combine(Package, "characters", "gojo", "sounds"); env["LARP_MOD_MENU_WEAPONS"] = Path.Combine(Package, "data", "weapons.tsv");
        string resolution = Value(launch, "resolution"); if (!String.IsNullOrWhiteSpace(resolution) && resolution != "default") env["LARP_RESOLUTION"] = resolution;
        string workers = Value(launch, "subrenderWorkers"); if (!String.IsNullOrWhiteSpace(workers) && workers != "0") env["LARP_SUBRENDER_WORKERS"] = workers;
        string bindings = Value(paths, "bindings"); if (File.Exists(bindings)) { var local = Path.Combine(Base, "bindings.ini"); if (!File.Exists(local)) File.Copy(bindings, local); env["LARP_MNK_BINDINGS"] = local; }
        if (Value(launch, "ultimateEdition").Equals("True", StringComparison.OrdinalIgnoreCase) || Value(launch, "viceCityPack").Equals("True", StringComparison.OrdinalIgnoreCase)) { var owned = new List<string>(); if (Value(launch, "ultimateEdition").Equals("True", StringComparison.OrdinalIgnoreCase)) owned.Add("9PN4LLBR8RCH"); if (Value(launch, "viceCityPack").Equals("True", StringComparison.OrdinalIgnoreCase)) owned.Add("9PLVSSH8849X"); env["LARP_OWNED"] = String.Join(",", owned); }
        Process.Start(psi);
    }
}
