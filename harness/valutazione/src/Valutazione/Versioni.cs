// Versioni.cs
// In questo file leggo la versione scritta nella prima riga di ogni prompt ("<!-- versione: 0.1.0 -->").
// L'ho messa in un punto solo perché la usano valutatore, report ed estrattore del CV, e serve al registro di controllo.

using System.Text.RegularExpressions;

namespace InterviewSimulator.Valutazione
{
    internal static class Versioni
    {
        private static readonly Regex Modello = new Regex(@"^\s*<!--\s*versione:\s*([^\s]+)\s*-->");

        public static string Da(string prompt)
        {
            var m = Modello.Match(prompt ?? "");
            return m.Success ? m.Groups[1].Value : "sconosciuta";
        }
    }
}
