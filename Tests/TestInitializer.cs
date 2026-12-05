using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LetterController.Tests
{
    /// <summary>
    /// Assembly-level test lifecycle coordinator.
    /// Configures assembly resolution so that RimWorld game assemblies and Harmony
    /// can be located dynamically during unit test discovery and execution.
    /// </summary>
    [TestClass]
    public class TestInitializer
    {
        private static bool isInitialized;

        /// <summary>
        /// Ensures assembly resolution hooks are registered as soon as the test module initializes.
        /// </summary>
        [ModuleInitializer]
        internal static void ModuleInitialize()
        {
            RegisterAssemblyResolver();
        }

        /// <summary>
        /// Registers dynamic assembly resolution hooks for RimWorld dependencies before any unit test runs.
        /// </summary>
        /// <param name="context">The MSTest execution context.</param>
        [AssemblyInitialize]
        public static void AssemblyInitialize(TestContext context)
        {
            RegisterAssemblyResolver();
        }

        private static void RegisterAssemblyResolver()
        {
            if (isInitialized)
            {
                return;
            }

            isInitialized = true;

            AppDomain.CurrentDomain.AssemblyResolve += (sender, eventArgs) =>
            {
                var assemblyName = new AssemblyName(eventArgs.Name).Name;
                if (string.IsNullOrEmpty(assemblyName))
                {
                    return null;
                }

                string localCandidate = Path.Combine(AppContext.BaseDirectory, assemblyName + ".dll");
                if (File.Exists(localCandidate))
                {
                    return Assembly.LoadFrom(localCandidate);
                }

                string? rimWorldDir = ResolveRimWorldDirectory();
                if (!string.IsNullOrEmpty(rimWorldDir))
                {
                    string candidate = Path.Combine(rimWorldDir, assemblyName + ".dll");
                    if (File.Exists(candidate))
                    {
                        return Assembly.LoadFrom(candidate);
                    }
                }

                return null;
            };
        }

        private static string? ResolveRimWorldDirectory()
        {
            string? envDir = Environment.GetEnvironmentVariable("RIMWORLD_DIR");
            if (!string.IsNullOrEmpty(envDir) && IsRimWorldRoot(envDir))
            {
                return Path.GetFullPath(envDir);
            }

            // Walk upward from the test assembly/base directory to locate the RimWorld root when inside Mods/<ModName>
            string?[] startPaths =
            {
                AppContext.BaseDirectory,
                Path.GetDirectoryName(typeof(TestInitializer).Assembly.Location),
                Directory.GetCurrentDirectory()
            };

            foreach (var startPath in startPaths)
            {
                if (string.IsNullOrEmpty(startPath))
                {
                    continue;
                }

                var dir = new DirectoryInfo(startPath);
                while (dir != null)
                {
                    if (IsRimWorldRoot(dir.FullName))
                    {
                        return dir.FullName;
                    }

                    dir = dir.Parent;
                }
            }

            return null;
        }

        private static bool IsRimWorldRoot(string directory)
        {
            return File.Exists(Path.Combine(directory, "RimWorld.dll"))
                && File.Exists(Path.Combine(directory, "Assembly-CSharp.dll"));
        }
    }
}
