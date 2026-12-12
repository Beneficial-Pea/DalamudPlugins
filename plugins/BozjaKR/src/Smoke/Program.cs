using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;

var lib = Path.GetFullPath(args[0]);
var dll = Path.GetFullPath(args[1]);
var alc = AssemblyLoadContext.Default;
alc.Resolving += (_, name) => File.Exists(Path.Combine(lib, name.Name + ".dll")) ? alc.LoadFromAssemblyPath(Path.Combine(lib, name.Name + ".dll")) : null;
var assembly = alc.LoadFromAssemblyPath(dll);
var manifest = JsonDocument.Parse(File.ReadAllText(Path.ChangeExtension(dll, "json"))).RootElement;
var entry = assembly.GetTypes().Single(t => t.GetInterfaces().Any(i => i.FullName == "Dalamud.Plugin.IDalamudPlugin"));
var host = entry.GetInterface("IDalamudPlugin")!.Assembly.GetName();
Console.WriteLine(host.FullName);
if (host.Version!.Major != manifest.GetProperty("DalamudApiLevel").GetInt32() ||
    assembly.GetName().Version!.ToString() != manifest.GetProperty("AssemblyVersion").GetString()) throw new InvalidDataException("manifest mismatch");
Console.WriteLine("PASS entry point and manifest");
var ctor = entry.GetConstructors().Single();
var services = ctor.GetParameters().Select(p => Stub.Make(p.ParameterType)).ToArray();
using (var plugin = (IDisposable)ctor.Invoke(services))
{
    if (!Stub.History.Contains("AddHandler") || !Stub.History.Contains("add_Update") || !Stub.History.Contains("add_Draw")) throw new Exception("registration");
    Console.WriteLine("PASS constructor and handler registration");
    if (!Equals(entry.GetMethod("Check", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(plugin, null), true)) throw new Exception("check");
    Stub.Available = false;
    if (!Equals(entry.GetMethod("Check", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(plugin, null), false)) throw new Exception("missing");
    Console.WriteLine("PASS mock IPC present / missing");
    Stub.Available = true;
    const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
    if (!Stub.History.Contains("add_OpenMainUi") || !Stub.History.Contains("add_OpenConfigUi")) throw new Exception("UI handlers");
    var command = entry.GetMethod("Command", flags)!;
    bool IsOpen(string name)
    {
        var win = entry.GetField(name, flags)!.GetValue(plugin)!;
        return (bool)win.GetType().GetProperty("IsOpen")!.GetValue(win)!;
    }
    command.Invoke(plugin, ["config"]);
    if (IsOpen("mainWindow") || !IsOpen("configWindow")) throw new Exception("config");
    command.Invoke(plugin, [""]);
    if (!IsOpen("mainWindow") || (bool)entry.GetField("run", flags)!.GetValue(plugin)!) throw new Exception("main");
    if (!File.Exists(Path.Combine(Path.GetDirectoryName(dll)!, "images", "icon.png")) || !manifest.GetProperty("IconUrl").GetString()!.EndsWith("icon.png")) throw new Exception("icon");
    Console.WriteLine("PASS UI handlers, separate main/config, idle on open, packaged icon and URL");
    var rotation = entry.GetField("rotation", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(plugin)!;
    var field = rotation.GetType().GetMethod("Field")!;
    for (int i = 0; i < 600; i++) field.Invoke(rotation, [i % 40 < 34, i * 100L]);
    if (!Stub.Sent.SequenceEqual(new byte[] { 3 })) throw new Exception("Manual toggled");
    if (!Stub.ManualOverride) throw new Exception("missing manual safeguards");
    var ipc = entry.GetField("services", flags)!.GetValue(plugin)!;
    if (!Equals(ipc.GetType().GetMethod("RequestDefense")!.Invoke(ipc, null), true) || !Stub.Defense) throw new Exception("missing defense");
    Console.WriteLine("PASS Manual override flags and separate 3-second DefenseSingle request");
    var set = rotation.GetType().GetMethod("Set")!;
    for (int i = 0; i < 300; i++) set.Invoke(rotation, [Enum.Parse(set.GetParameters()[0].ParameterType, "Auto")]);
    Console.WriteLine("PASS 600 mock field ticks and 300 mock CE ticks");
}
if (!Stub.History.Contains("remove_OpenMainUi") || !Stub.History.Contains("remove_OpenConfigUi") || !Stub.History.Contains("RemoveHandler") || !Stub.History.Contains("remove_Update") || !Stub.History.Contains("remove_Draw")) throw new Exception("disposal");
Console.WriteLine("PASS handler removal");
if (!Stub.Sent.SequenceEqual(new byte[] { 3, 1, 0 })) throw new Exception("bad RSR mode sequence");
Console.WriteLine("PASS mock RSR IPC bytes: " + string.Join(", ", Stub.Sent));

public class Stub : DispatchProxy
{
    public static List<byte> Sent = new();
    public static bool ManualOverride, Defense;
    public static bool Available = true;
    public static HashSet<string> History = new();
    public static object Make(Type t) => Create(t, typeof(Stub));
    protected override object? Invoke(MethodInfo? m, object?[]? args)
    {
        History.Add(m!.Name);
        if (m.Name == "InvokeAction" && args?[0] is byte value)
        {
            if (args.Length == 2) Defense = value == 4 && Equals(args[1], 3f);
            else
            {
                if (args.Length == 5) ManualOverride = args.Cast<byte>().SequenceEqual(new byte[] { 3, 0, 1, 1, 0 });
                Sent.Add(value);
            }
        }
        var t = m.ReturnType;
        if (t == typeof(void)) return null;
        if (t == typeof(bool)) return Available;
        if (t.IsInterface) return Make(t);
        return t.IsValueType ? Activator.CreateInstance(t) : null;
    }
}
