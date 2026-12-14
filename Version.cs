// Versione condivisa da Corbol3D.exe e dall'installer. Cambiala qui (o con bump-version.ps1) prima di una nuova distribuzione.
using System.Reflection;

[assembly: AssemblyProduct("Corbol3D")]
[assembly: AssemblyCopyright(Corbol3D.AppVersion.Copyright)]
[assembly: AssemblyVersion("0.5.0.0")]
[assembly: AssemblyFileVersion("0.5.0.0")]

namespace Corbol3D
{
    static class AppVersion
    {
        // Autore e licenza: compaiono nelle proprietà degli exe e nella finestra dell'installer
        public const string Author = "Mauro Corboli";
        public const string Copyright = "Copyright © 2026 " + Author + " - MIT License";
        public const string RepoUrl = "https://github.com/corbolma/Corbol3D";
        public const string Text = "0.5.0";
    }
}
