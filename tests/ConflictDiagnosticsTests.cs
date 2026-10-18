using System;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using PengchengUniform;

internal static class ConflictDiagnosticsTests
{
    private static string trace;
    private static bool failRebuild;
    private static int rebuildsBeforeFail = -1;
    public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        if (failRebuild) { failRebuild = false; throw new InvalidOperationException("Intentional rebuild failure"); }
        if (rebuildsBeforeFail == 0) { rebuildsBeforeFail = -1; throw new InvalidOperationException("Intentional partial reorder failure"); }
        if (rebuildsBeforeFail > 0) rebuildsBeforeFail--;
        return instructions;
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int Target(int value) { trace += "T"; return value + 1; }
    public static void First() { trace += "A"; }
    public static void Second() { trace += "B"; }
    public static void Postfix() { trace += "P"; }
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
        Console.WriteLine("PASS " + message);
    }
    private static HookEntry Find(string owner, HarmonyPatchType kind)
    {
        return ConflictDiagnostics.Entries(typeof(ConflictDiagnosticsTests).GetMethod("Target"))
            .Single(e => e.Patch.owner == owner && e.Kind == kind);
    }
    private static void Reject(Action action, string message)
    {
        bool rejected = false;
        try { action(); } catch (InvalidOperationException) { rejected = true; }
        Check(rejected, message);
    }
    public static int Main()
    {
        var a = new Harmony("test.uniform.a");
        var b = new Harmony("test.uniform.b");
        MethodInfo target = typeof(ConflictDiagnosticsTests).GetMethod("Target");
        try
        {
            a.Patch(target, prefix: new HarmonyMethod(typeof(ConflictDiagnosticsTests).GetMethod("First"), 400));
            b.Patch(target, prefix: new HarmonyMethod(typeof(ConflictDiagnosticsTests).GetMethod("Second"), 200));
            trace = ""; Check(Target(1) == 2 && trace == "ABT", "baseline prefix order");
            HookEntry original = Find(a.Id, HarmonyPatchType.Prefix);
            ConflictDiagnostics.SetPriority(original, 100);
            trace = ""; Check(Target(1) == 2 && trace == "BAT", "runtime priority changes executed order");
            Check(Find(a.Id, HarmonyPatchType.Prefix).Patch.owner == a.Id && Find(b.Id, HarmonyPatchType.Prefix).Patch.priority == 200,
                "owner preserved and foreign patch unchanged");
            Reject(() => ConflictDiagnostics.SetPriority(original, 500), "stale snapshot rejected");
            ConflictDiagnostics.SetPriority(Find(a.Id, HarmonyPatchType.Prefix), 400);
            trace = ""; Target(1); Check(trace == "ABT", "restore initial priority");
            var postfix = new HarmonyMethod(typeof(ConflictDiagnosticsTests).GetMethod("Postfix"), 400, new[] { "unloaded.before" }, new[] { "unloaded.after" }, false);
            postfix.wrapTryCatch = true;
            a.Patch(target, postfix: postfix);
            ConflictDiagnostics.SetPriority(Find(a.Id, HarmonyPatchType.Postfix), 600);
            Patch changed = Find(a.Id, HarmonyPatchType.Postfix).Patch;
            Check(changed.before.SequenceEqual(postfix.before) && changed.after.SequenceEqual(postfix.after) && changed.wrapTryCatch,
                "postfix constraints and wrapTryCatch preserved");
            trace = ""; Target(1); Check(trace == "ABTP", "postfix still executes exactly once");
            b.Patch(target, transpiler: new HarmonyMethod(typeof(ConflictDiagnosticsTests).GetMethod("Transpiler"), 400));
            ConflictDiagnostics.SetPriority(Find(b.Id, HarmonyPatchType.Transpiler), 300);
            Check(Find(b.Id, HarmonyPatchType.Transpiler).Patch.priority == 300, "transpiler priority adjustable");
            failRebuild = true;
            Reject(() => ConflictDiagnostics.SetPriority(Find(a.Id, HarmonyPatchType.Prefix), 100), "rebuild failure reported");
            Check(Find(a.Id, HarmonyPatchType.Prefix).Patch.priority == 400, "failed adjustment rolls back priority");
            trace = ""; Target(1); Check(trace == "ABTP", "rollback restores functioning hooks");
            var initialGroup = ConflictDiagnostics.SortedGroup(ConflictDiagnostics.Entries(target).Where(e => e.Kind == HarmonyPatchType.Prefix));
            Check(initialGroup.Select(e => e.Patch.owner).SequenceEqual(new[] { a.Id, b.Id }), "group sorted by Harmony order");
            var reversed = initialGroup.AsEnumerable().Reverse().ToList();
            ConflictDiagnostics.Reorder(reversed);
            trace = ""; Target(1); Check(trace == "BATP", "drag reorder changes runtime order");
            Check(Find(b.Id, HarmonyPatchType.Prefix).Patch.priority == 1000 && Find(a.Id, HarmonyPatchType.Prefix).Patch.priority == 999,
                "drag assigns descending distinct priorities");
            Reject(() => ConflictDiagnostics.Reorder(initialGroup), "stale drag snapshot rejected");
            var mixed = new[] { Find(a.Id, HarmonyPatchType.Prefix), Find(a.Id, HarmonyPatchType.Postfix) };
            Reject(() => ConflictDiagnostics.Reorder(mixed), "cross-type drag rejected");
            var duplicate = new[] { Find(a.Id, HarmonyPatchType.Prefix), Find(a.Id, HarmonyPatchType.Prefix) };
            Reject(() => ConflictDiagnostics.Reorder(duplicate), "duplicate drag entries rejected");
            var nextOrder = new[] { Find(a.Id, HarmonyPatchType.Prefix), Find(b.Id, HarmonyPatchType.Prefix) };
            rebuildsBeforeFail = 2;
            Reject(() => ConflictDiagnostics.Reorder(nextOrder), "partial group reorder failure reported");
            Check(Find(b.Id, HarmonyPatchType.Prefix).Patch.priority == 1000 && Find(a.Id, HarmonyPatchType.Prefix).Patch.priority == 999,
                "partial group reorder rolls back all modified priorities");
            trace = ""; Target(1); Check(trace == "BATP", "group rollback restores runtime order");
            ConflictDiagnostics.Reorder(new[] { Find(a.Id, HarmonyPatchType.Prefix), Find(b.Id, HarmonyPatchType.Prefix) });
            trace = ""; Target(1); Check(trace == "ABTP", "subsequent drag succeeds after rollback");
            a.Patch(target, postfix: new HarmonyMethod(typeof(ConflictDiagnosticsTests).GetMethod("First")));
            Reject(() => ConflictDiagnostics.SetPriority(Find(a.Id, HarmonyPatchType.Prefix), 800), "ambiguous multi-registration rejected");
            Check(ConflictDiagnostics.Entries(target).Count() == 5, "no patches lost on rejection");
            bool range = false;
            try { ConflictDiagnostics.SetPriority(Find(b.Id, HarmonyPatchType.Prefix), 20000); }
            catch (ArgumentOutOfRangeException) { range = true; }
            Check(range, "priority range validated");
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
        finally { a.UnpatchSelf(); b.UnpatchSelf(); }
    }
}
