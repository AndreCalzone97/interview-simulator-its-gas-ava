// EstrattoreJson.cs
// In questo file recupero il primo oggetto JSON dal testo restituito dal modello.
// Mi serve perché a volte il modello aggiunge frasi prima o dopo, oppure racchiude il JSON tra ```json e ```:
// invece di scartare tutta la risposta, ne estraggo la parte utile.

using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace InterviewSimulator.Valutazione
{
    public static class EstrattoreJson
    {
        public static JObject? PrimoOggetto(string testo) => PrimoOggetto(testo, out _);

        /// <summary>Come sopra, e restituisce anche il testo esatto dell'oggetto trovato.</summary>
        public static JObject? PrimoOggetto(string testo, out string grezzo)
        {
            grezzo = "";
            if (string.IsNullOrEmpty(testo)) return null;

            // Uso solo la prima parentesi graffa: se il JSON del modello è rotto o troncato non cerco più avanti,
            // perché "più avanti" potrebbe esserci un JSON scritto dallo studente e ripetuto dal modello.
            var inizio = testo.IndexOf('{');
            if (inizio < 0) return null;
            var fine = FineOggetto(testo, inizio);
            if (fine < 0) return null;
            try
            {
                grezzo = testo.Substring(inizio, fine - inizio + 1);
                return JObject.Parse(grezzo);
            }
            catch (JsonReaderException)
            {
                grezzo = "";
                return null;
            }
        }

        /// <summary>Vero se il testo del JSON (senza spazi e virgolette) compare dentro la risposta dello studente.</summary>
        public static bool ContenutoIn(string grezzo, string risposta)
        {
            if (string.IsNullOrEmpty(grezzo) || risposta.IndexOf('{') < 0) return false;
            static string Compatto(string s) => new string(s.Where(c => !char.IsWhiteSpace(c) && c != '"' && c != '\'' && c != '\\').ToArray()).ToLowerInvariant();
            return Compatto(risposta).Contains(Compatto(grezzo));
        }

        // Conto le graffe aperte e chiuse per trovare dove finisce l'oggetto.
        // Salto quelle dentro le stringhe tra virgolette (es. "x}"), che non chiudono nulla.
        private static int FineOggetto(string testo, int inizio)
        {
            var profondita = 0;
            var inStringa = false;
            for (var i = inizio; i < testo.Length; i++)
            {
                var c = testo[i];
                if (inStringa)
                {
                    if (c == '\\') i++;
                    else if (c == '"') inStringa = false;
                    continue;
                }
                if (c == '"') inStringa = true;
                else if (c == '{') profondita++;
                else if (c == '}' && --profondita == 0) return i;
            }
            return -1;
        }
    }
}
