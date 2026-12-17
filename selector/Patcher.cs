using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Logging;
using HarmonyLib;
using Mono.Cecil;

namespace KillNetSelector
{
    // BepInEx 5 preloader entry point. By the time a plugin reaches Awake the loader
    // has already rejected incompatible pairs, and another mod may already be running.
    public static class Patcher
    {
        public static IEnumerable<string> TargetDLLs => Array.Empty<string>();
        public static void Patch(AssemblyDefinition assembly) { }

        public static void Finish()
        {
            var harmony = new Harmony("dev.killcraft.selector");
            harmony.Patch(AccessTools.Method(typeof(Chainloader), nameof(Chainloader.Start)),
                transpiler: new HarmonyMethod(typeof(Patcher), nameof(AfterDiscovery)));
        }

        // Run once in Chainloader.Start, after cache reads/writes but before dependency
        // resolution. Leave every other TypeLoader caller (including other patchers) alone.
        private static IEnumerable<CodeInstruction> AfterDiscovery(IEnumerable<CodeInstruction> code)
        {
            bool found = false;
            foreach (CodeInstruction instruction in code)
            {
                yield return instruction;
                if (instruction.opcode != OpCodes.Call || !(instruction.operand is MethodInfo method)
                    || method.DeclaringType != typeof(TypeLoader) || method.Name != nameof(TypeLoader.FindPluginTypes)
                    || method.ReturnType != typeof(Dictionary<string, List<PluginInfo>>))
                {
                    continue;
                }
                if (found) throw new InvalidOperationException("Ambiguous BepInEx plugin discovery.");
                found = true;
                yield return new CodeInstruction(OpCodes.Dup);
                yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(Patcher), nameof(SelectPlugins)));
            }
            if (!found) throw new InvalidOperationException("Could not find BepInEx 5 plugin discovery.");
        }

        private static void SelectPlugins(Dictionary<string, List<PluginInfo>> plugins)
        {
            Selection.Choose(plugins.Values, plugin => plugin.Metadata.GUID, options =>
            {
                var log = Logger.CreateLogSource("KillNet selector");
                try
                {
                    string selected = StartupDialog.Show(options);
                    log.LogInfo("Multiplayer selection for this launch: " + (selected ?? "neither mod"));
                    return selected;
                }
                catch (Exception error)
                {
                    log.LogError("Could not display the multiplayer choice. Skipping both mods. " + error.Message);
                    return null;
                }
            });
        }
    }
}
