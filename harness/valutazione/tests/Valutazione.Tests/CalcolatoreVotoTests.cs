// CalcolatoreVotoTests.cs
// In questo file verifico il calcolo del voto con valori esatti, compresi i casi "a metà" (6,5 -> 7)
// e i casi con poche risposte, dove il voto non va dato.

using InterviewSimulator.Valutazione;
using InterviewSimulator.Valutazione.Modelli;

namespace Valutazione.Tests;

public class CalcolatoreVotoTests
{
    private static readonly Rubrica Rubrica = CaricatoreConfig.Carica(Path.Combine(AppContext.BaseDirectory, "config")).Rubrica;

    private static ValutazioneTurno Turno(string id, params int[] punteggi) => new ValutazioneTurno
    {
        TurnoId = id,
        Stato = StatoValutazione.Valutato,
        Punteggi = punteggi.Select((p, i) => new PunteggioCriterio
        {
            Criterio = i % 2 == 0 ? "chiarezza_struttura" : "pertinenza",
            Punteggio = p,
            Evidenza = "frase",
            Motivazione = "motivo"
        }).ToList()
    };

    [Fact]
    public void TuttiQuattro_DieciEPronto()
    {
        var esito = CalcolatoreVoto.Calcola(new[] { Turno("t1", 4, 4), Turno("t2", 4, 4), Turno("t3", 4, 4) }, Rubrica);
        Assert.Equal(10, esito.Voto);
        Assert.Equal("pronto", esito.Livello);
        Assert.False(esito.Parziale);
        Assert.Equal(3, esito.RisposteValutate);
    }

    [Fact]
    public void TuttiUno_UnoEDaPreparare()
    {
        var esito = CalcolatoreVoto.Calcola(new[] { Turno("t1", 1, 1), Turno("t2", 1, 1), Turno("t3", 1, 1) }, Rubrica);
        Assert.Equal(1, esito.Voto);
        Assert.Equal("da preparare", esito.Livello);
    }

    [Fact]
    public void MediaDueEMezzo_SeiQuasiPronto()
    {
        var esito = CalcolatoreVoto.Calcola(new[] { Turno("t1", 2, 3), Turno("t2", 2, 3), Turno("t3", 2, 3) }, Rubrica);
        Assert.Equal(2.5, esito.Media);
        Assert.Equal(6, esito.Voto);
        Assert.Equal("quasi pronto", esito.Livello);
    }

    [Fact]
    public void MediaTre_SetteQuasiPronto()
    {
        var esito = CalcolatoreVoto.Calcola(new[] { Turno("t1", 3, 3), Turno("t2", 3, 3), Turno("t3", 3, 3) }, Rubrica);
        Assert.Equal(7, esito.Voto);
        Assert.Equal("quasi pronto", esito.Livello);
    }

    [Fact]
    public void MediaTreVirgolaTrentatre_OttoPronto()
    {
        // 3,3,3 + 3,3,4 -> media 19/6 = 3.1667 -> 7.5 -> 8 (arrotondamento verso l'alto a .5)
        var esito = CalcolatoreVoto.Calcola(new[] { Turno("t1", 3, 3), Turno("t2", 3, 3), Turno("t3", 3, 4) }, Rubrica);
        Assert.Equal(8, esito.Voto);
        Assert.Equal("pronto", esito.Livello);
    }

    [Fact]
    public void MediaDiciassetteSesti_SetteQuasiPronto()
    {
        // 3,3,3,3,3,2 -> media 17/6 -> 6.5 -> 7
        var esito = CalcolatoreVoto.Calcola(new[] { Turno("t1", 3, 3), Turno("t2", 3, 3), Turno("t3", 3, 2) }, Rubrica);
        Assert.Equal(7, esito.Voto);
        Assert.Equal("quasi pronto", esito.Livello);
    }

    [Fact]
    public void MediaUndiciSesti_Quattro()
    {
        // 2,2,2,2,2,1 -> media 11/6 -> 3.5 -> 4
        var esito = CalcolatoreVoto.Calcola(new[] { Turno("t1", 2, 2), Turno("t2", 2, 2), Turno("t3", 2, 1) }, Rubrica);
        Assert.Equal(4, esito.Voto);
        Assert.Equal("da preparare", esito.Livello);
    }

    [Fact]
    public void MediaTreVirgolaTrentatre_OttoDalPiano()
    {
        // 3,4 ripetuto con un 3 in più: 3,3,4,3,3,4 -> 20/6 = 3.333 -> 8.0 -> 8
        var esito = CalcolatoreVoto.Calcola(new[] { Turno("t1", 3, 4), Turno("t2", 3, 3), Turno("t3", 4, 3) }, Rubrica);
        Assert.Equal(8, esito.Voto);
    }

    [Fact]
    public void DueTurni_NienteVotoReportParziale()
    {
        var esito = CalcolatoreVoto.Calcola(new[] { Turno("t1", 4, 4), Turno("t2", 4, 4) }, Rubrica);
        Assert.Null(esito.Voto);
        Assert.Null(esito.Livello);
        Assert.True(esito.Parziale);
        Assert.Equal(2, esito.RisposteValutate);
    }

    [Fact]
    public void ZeroTurni_NessunaEccezione()
    {
        var esito = CalcolatoreVoto.Calcola(Array.Empty<ValutazioneTurno>(), Rubrica);
        Assert.Null(esito.Voto);
        Assert.True(esito.Parziale);
        Assert.Equal(0, esito.RisposteValutate);
    }

    [Fact]
    public void TurniNonValutatiEPunteggiScartati_EsclusiDalCalcolo()
    {
        var scartato = Turno("t3", 4, 4);
        scartato.Punteggi.Add(new PunteggioCriterio { Criterio = "pertinenza", Punteggio = null, Motivazione = "evidenza non trovata" });
        scartato.Punteggi.Add(new PunteggioCriterio { Criterio = "motivazione_interesse", NonValutabile = true, Motivazione = "non applicabile" });
        var valutazioni = new[]
        {
            Turno("t1", 4, 4), Turno("t2", 4, 4), scartato,
            new ValutazioneTurno { TurnoId = "t4", Stato = StatoValutazione.NonValutabile, Motivo = "risposta troppo breve" },
            new ValutazioneTurno { TurnoId = "t5", Stato = StatoValutazione.NonValutato, Motivo = "output non valido",
                Punteggi = { new PunteggioCriterio { Criterio = "pertinenza", Punteggio = 1 } } }
        };

        var esito = CalcolatoreVoto.Calcola(valutazioni, Rubrica);

        Assert.Equal(3, esito.RisposteValutate);
        Assert.Equal(4.0, esito.Media);
        Assert.Equal(10, esito.Voto);
    }

    [Fact]
    public void TurnoValutatoSenzaPunteggiValidi_NonConta()
    {
        var vuoto = new ValutazioneTurno { TurnoId = "t3", Stato = StatoValutazione.Valutato,
            Punteggi = { new PunteggioCriterio { Criterio = "pertinenza", Punteggio = null } } };
        var esito = CalcolatoreVoto.Calcola(new[] { Turno("t1", 3, 3), Turno("t2", 3, 3), vuoto }, Rubrica);
        Assert.Equal(2, esito.RisposteValutate);
        Assert.True(esito.Parziale);
    }
}
