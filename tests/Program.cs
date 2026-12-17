using Killcraft;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

static void Check(bool condition, string scenario)
{
    if (!condition) throw new InvalidOperationException(scenario);
}

static void Microphone()
{
    var mic = new MicTransmission();
    Check(!mic.Update(1, true, true, false, false), "Local test with PTT released");
    Check(!mic.Update(2, true, true, false, true), "Local test with open mic");
    Check(!mic.Update(2.1f, true, false, false, false), "No tail from local test");
    Check(mic.Update(3, true, false, false, true), "Ordinary speech");
    Check(mic.Update(3.1f, true, false, false, false), "Allow key-up tail");
    Check(!mic.Update(3.2f, true, true, false, false), "Test interrupts an existing tail");
    Check(!mic.Update(3.25f, true, false, false, false), "Interrupted tail stays off");
    Check(mic.Update(4, true, false, false, true), "Resume speech");
    Check(!mic.Update(4.1f, true, false, true, true), "Chat input stops speech");
    Check(!mic.Update(5, false, false, false, true), "Disarmed");
    mic.Reset();
    Check(!mic.Open, "New party starts with no pending transmission");
}

static void ReplayChunks()
{
    const int piece = ReplayTransfer.Piece;
    var transfer = new ReplayTransfer(piece * 2 + 3);
    bool Send(int offset, int count, int actual, byte value)
    {
        using var reader = new BinaryReader(new MemoryStream(Enumerable.Repeat(value, actual).ToArray()));
        return transfer.Accept(reader, offset, count);
    }
    Check(!Send(-1, 1, 1, 1) && !Send(int.MaxValue, 1, 1, 1), "Out of range");
    Check(!Send(0, 0, 0, 1) && !Send(1, piece, piece, 1), "Empty or misaligned");
    Check(!Send(piece * 2, 3, 3, 3), "Last piece first");
    Check(!Send(0, piece, piece, 1), "Still missing middle");
    Check(!Send(0, piece, piece, 9), "Duplicate cannot complete or overwrite");
    Check(!Send(piece, piece, piece - 1, 9), "Truncated piece");
    Check(Send(piece, piece, piece, 2), "Complete after retry");
    Check(!Send(piece, piece, piece, 2), "Complete only once");
    Check(transfer.Data.Select((b, i) => b == i / piece + 1).All(ok => ok), "Exact reconstruction");
}

static void Revives()
{
    var attempt = new ReviveAttempt(7);
    Check(!attempt.Confirm(7), "No credit before completion");
    Check(attempt.Advance(.5f, 1, out float p) && p == .5f, "Halfway");
    attempt.Interrupt();
    Check(attempt.Advance(.5f, 1, out p) && p == .5f, "Restart after moving away");
    Check(attempt.Advance(.5f, 1, out p) && p == 1, "Send completion");
    Check(!attempt.Advance(2, 1, out _), "Delayed status cannot restart progress");
    Check(!attempt.Confirm(6), "Ignore another death");
    Check(attempt.Confirm(7) && !attempt.Confirm(7), "Credit exactly once");
    var next = new ReviveAttempt(8);
    Check(next.Advance(1, 1, out p) && !next.Confirm(7) && next.Confirm(8), "Next death");
}

static void PluginMetadata(string path)
{
    using var pe = new PEReader(File.OpenRead(path));
    MetadataReader metadata = pe.GetMetadataReader();
    var plugin = metadata.TypeDefinitions.Select(metadata.GetTypeDefinition)
        .Single(t => metadata.GetString(t.Namespace) == "Killcraft" && metadata.GetString(t.Name) == "Plugin");
    var blocked = new HashSet<string>();
    foreach (var handle in plugin.GetCustomAttributes())
    {
        var attr = metadata.GetCustomAttribute(handle);
        if (attr.Constructor.Kind != HandleKind.MemberReference) continue;
        var parent = metadata.GetMemberReference((MemberReferenceHandle)attr.Constructor).Parent;
        if (parent.Kind != HandleKind.TypeReference) continue;
        var type = metadata.GetTypeReference((TypeReferenceHandle)parent);
        if (metadata.GetString(type.Namespace) != "BepInEx" || metadata.GetString(type.Name) != "BepInIncompatibility") continue;
        var blob = metadata.GetBlobReader(attr.Value);
        Check(blob.ReadUInt16() == 1, "Custom attribute header");
        blocked.Add(blob.ReadSerializedString());
    }
    Check(blocked.Contains("com.d1g1tal.polarite") && blocked.Contains("com.d1g1tal.testrite"), "Polarite and Testrite conflict declarations");
    Console.WriteLine($"Verified BepInEx metadata in {path}");
}

Microphone();
ReplayChunks();
Revives();
Console.WriteLine("Microphone, replay transfer and revive checks passed.");
foreach (string path in args) PluginMetadata(path);
