// LetturaJson.cs
// In questo file raccolgo piccole funzioni per leggere i campi del JSON del modello senza rischiare errori.
// Il modello a volte scrive un campo del tipo sbagliato (un oggetto al posto di un testo, "si" al posto di true):
// invece di lasciare che il programma si blocchi, leggo il valore solo se è del tipo atteso, altrimenti lo considero assente.

using Newtonsoft.Json.Linq;

namespace InterviewSimulator.Valutazione
{
    internal static class LetturaJson
    {
        public static string? Testo(JToken? t) => t?.Type == JTokenType.String ? (string?)t : null;

        public static bool Vero(JToken? t) => t?.Type == JTokenType.Boolean && (bool)t;

        // Leggo un numero intero solo se è davvero intero e in un intervallo ragionevole: evito errori con numeri enormi.
        public static int? Intero(JToken? t)
        {
            if (t?.Type != JTokenType.Integer) return null;
            var v = (long)(t as JValue)!.Value!;
            return v >= int.MinValue && v <= int.MaxValue ? (int)v : (int?)null;
        }
    }
}
