#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

namespace Freyja.StudioProof.Tests
{
    // Os testes de importação criam e removem ações; sem isto, o registro na biblioteca real
    // deixaria referências pendentes em StudioActionLibrary.asset. Desliga o registro só durante os testes deste namespace.
    [SetUpFixture]
    public sealed class StudioActionLibrarySandbox
    {
        [OneTimeSetUp] public void DisableLibraryRegistration() => SetEnabled(false);
        [OneTimeTearDown] public void RestoreLibraryRegistration() => SetEnabled(true);

        private static void SetEnabled(bool value)
        {
            Type importer = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Freyja.StudioProof.Editor.StudioProofActionImporter")).First(t => t != null);
            importer.GetField("RegisterInLibraryEnabled", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public).SetValue(null, value);
        }
    }
}
#endif
