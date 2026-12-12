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
    var rotation = entry.GetField("rotation", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(plugin)!;
    var field = rotation.GetType().GetMethod("Field")!;
    for (int i = 0; i < 600; i++) field.Invoke(rotation, [i % 40 < 34, i * 100L]);
    if (!Stub.Sent.SequenceEqual(new byte[] { 5 })) throw new Exception("Henched toggled");
    var set = rotation.GetType().GetMethod("Set")!;
    for (int i = 0; i < 300; i++) set.Invoke(rotation, [Enum.Parse(set.GetParameters()[0].ParameterType, "Auto")]);
    Console.WriteLine("PASS 600 mock field ticks and 300 mock CE ticks");
}
if (!Stub.History.Contains("RemoveHandler") || !Stub.History.Contains("remove_Update") || !Stub.History.Contains("remove_Draw")) throw new Exception("disposal");
Console.WriteLine("PASS handler removal");
if (!Stub.Sent.SequenceEqual(new byte[] { 5, 1, 0 })) throw new Exception("bad RSR mode sequence");
Console.WriteLine("PASS mock RSR IPC bytes: " + string.Join(", ", Stub.Sent));

public class Stub : DispatchProxy
{
    public static List<byte> Sent = new();
    public static bool Available = true;
    public static HashSet<string> History = new();
    public static object Make(Type t) => Create(t, typeof(Stub));
    protected override object? Invoke(MethodInfo? m, object?[]? args)
    {
        History.Add(m!.Name);
        if (m.Name == "InvokeAction" && args?[0] is byte value) Sent.Add(value);
        var t = m.ReturnType;
        if (t == typeof(void)) return null;
        if (t == typeof(bool)) return Available;
        if (t.IsInterface) return Make(t);
        return t.IsValueType ? Activator.CreateInstance(t) : null;
    }
}
