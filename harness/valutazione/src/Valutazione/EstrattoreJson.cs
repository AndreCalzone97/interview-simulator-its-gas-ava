// EstrattoreJson.cs
// In questo file recupero il primo oggetto JSON dal testo restituito dal modello.
// Mi serve perché a volte il modello aggiunge frasi prima o dopo, oppure racchiude il JSON tra ```json e ```:
// invece di scartare tutta la risposta, ne estraggo la parte utile.

using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace InterviewSimulator.Valutazione
{
    public static class EstrattoreJson
    {
        public static JObject? PrimoOggetto(string testo)
        {
            if (string.IsNullOrEmpty(testo)) return null;

            // Provo da ogni parentesi graffa aperta, in ordine, finché trovo un oggetto completo e valido.
            for (var inizio = testo.IndexOf('{'); inizio >= 0; inizio = testo.IndexOf('{', inizio + 1))
            {
                var fine = FineOggetto(testo, inizio);
                if (fine < 0) continue;
                try
                {
                    return JObject.Parse(testo.Substring(inizio, fine - inizio + 1));
                }
                catch (JsonReaderException)
                {
                    // Non era un oggetto valido: provo con la graffa successiva.
                }
            }
            return null;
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
