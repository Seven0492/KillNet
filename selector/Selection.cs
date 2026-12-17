using System;
using System.Collections.Generic;
using System.Linq;

namespace KillNetSelector
{
    internal static class Selection
    {
        internal const string KillNet = "dev.killcraft";
        internal const string Polarite = "com.d1g1tal.polarite";
        internal const string Testrite = "com.d1g1tal.testrite";

        // Only filter this launch's discovery result. Never edit the files or BepInEx's plugin cache.
        internal static void Choose<T>(IEnumerable<List<T>> files, Func<T, string> guid,
            Func<string[], string> prompt)
        {
            var present = new HashSet<string>(files.SelectMany(file => file).Select(guid));
            if (!present.Contains(KillNet) || !(present.Contains(Polarite) || present.Contains(Testrite)))
            {
                return;
            }

            string[] options = new[] { KillNet, Polarite, Testrite }.Where(present.Contains).ToArray();
            string selected = prompt(options);
            foreach (var plugins in files)
            {
                plugins.RemoveAll(plugin => options.Contains(guid(plugin)) && guid(plugin) != selected);
            }
        }
    }
}
