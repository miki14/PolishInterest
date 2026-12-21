// Pozwala używać rekordów (init) na netstandard2.0, który nie ma tego typu.
// Kompilator szuka go dokładnie w tej przestrzeni nazw, więc nie może ona odpowiadać folderowi projektu.
#pragma warning disable IDE0130
namespace System.Runtime.CompilerServices
{
    internal static class IsExternalInit { }
}
#pragma warning restore IDE0130
