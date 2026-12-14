// app.js — simulatore di colloquio nel browser (Ruolo C).
// Tre tappe: preparazione (quattro passi), colloquio, risultato. I testi del server e dello studente li inserisco
// sempre con textContent, mai come HTML. La dettatura registra la voce e la fa trascrivere a Gemini, così funziona
// in ogni browser; senza chiave uso la dettatura del browser dove c'è, altrimenti suggerisco Win+H.
{
  const $ = (id) => document.getElementById(id);
  const crea = (tag, classe, testo) => { const e = document.createElement(tag); if (classe) e.className = classe; if (testo != null) e.textContent = testo; return e; };
  const scelto = (nome) => document.querySelector(`input[name="${nome}"]:checked`)?.value ?? null;
  const imposta = (nome, valore) => document.querySelectorAll(`input[name="${nome}"]`).forEach(i => { i.checked = String(i.value) === String(valore); });
  const icona = (id) => { const s = document.createElementNS("http://www.w3.org/2000/svg", "svg"); s.setAttribute("class", "ico"); const u = document.createElementNS("http://www.w3.org/2000/svg", "use"); u.setAttribute("href", "#" + id); s.append(u); return s; };

  const stato = { config: null, cvFile: null, demo: null, id: null, passo: 1, totale: 4 };
  const movimentoRidotto = matchMedia("(prefers-reduced-motion: reduce)").matches;
  const suWindows = /Windows/i.test(navigator.userAgent);
  const tocco = matchMedia("(pointer: coarse)").matches;

  async function api(metodo, url, corpo, tipo) {
    const opzioni = { method: metodo, headers: {} };
    if (corpo instanceof Blob) { opzioni.body = corpo; opzioni.headers["Content-Type"] = tipo; }
    else if (corpo !== undefined) { opzioni.body = JSON.stringify(corpo); opzioni.headers["Content-Type"] = "application/json"; }
    const r = await fetch(url, opzioni);
    const dati = r.status === 204 ? {} : await r.json().catch(() => ({}));
    if (!r.ok) throw Object.assign(new Error("richiesta non riuscita"), { dati, codice: r.status });
    return dati;
  }

  function vaiA(tappa) {
    ["config", "colloquio", "report"].forEach((t, i, tutte) => {
      $(t).hidden = t !== tappa;
      const li = document.querySelector(`[data-tappa="${t}"]`);
      if (t === tappa) li.setAttribute("aria-current", "step"); else li.removeAttribute("aria-current");
      li.classList.toggle("fatta", tutte.indexOf(t) < tutte.indexOf(tappa));
    });
    window.scrollTo({ top: 0, behavior: movimentoRidotto ? "auto" : "smooth" });
    // Porto il focus sul titolo della nuova tappa: chi usa tastiera o lettore di schermo sa dove si trova.
    ({ config: () => document.querySelector(`.passo[data-passo="${stato.passo}"] h2`), colloquio: () => $("t-colloquio"), report: () => $("t-report") })[tappa]()?.focus({ preventScroll: true });
  }

  // --- Collegamento a Gemini dalla pagina ---
  function mostraStatoAi() {
    const ai = stato.config.modalita === "gemini";
    $("statoAi").classList.toggle("attivo", ai);
    $("statoAiTesto").textContent = ai ? `Gemini attivo · ${stato.config.modello}` : "Modalità di prova · collega Gemini";
    $("scollega").hidden = !ai;
    aggiornaVoceEMic();
  }
  function chiudiPannelloAi() { $("pannelloAi").hidden = true; $("statoAi").setAttribute("aria-expanded", "false"); }
  // Il pannello si chiude anche con Esc o con un clic fuori, come un normale menu a comparsa.
  document.addEventListener("keydown", (e) => { if (e.key === "Escape" && !$("pannelloAi").hidden) { chiudiPannelloAi(); $("statoAi").focus(); } });
  document.addEventListener("click", (e) => { if (!$("pannelloAi").hidden && !$("pannelloAi").contains(e.target) && !$("statoAi").contains(e.target)) chiudiPannelloAi(); });
  $("statoAi").addEventListener("click", () => { const p = $("pannelloAi"); p.hidden = !p.hidden; $("statoAi").setAttribute("aria-expanded", String(!p.hidden)); if (!p.hidden) $("chiave").focus(); });
  $("formChiave").addEventListener("submit", async (e) => {
    e.preventDefault();
    const esito = $("esitoChiave");
    try {
      await api("POST", "/api/chiave", { chiave: $("chiave").value });
      $("chiave").value = "";
      stato.config = await api("GET", "/api/config");
      esito.textContent = "Collegato: da ora domande, valutazioni, dettatura e voce usano Gemini."; esito.className = "esito ok";
      mostraStatoAi();
      // Dopo il collegamento chiudo il pannello da solo: lo stato resta visibile nel pulsante in alto
      // e il pannello non copre più la pagina (prima restava sopra il report).
      setTimeout(chiudiPannelloAi, 1500);
    } catch (err) { esito.textContent = err.dati?.errori?.[0] ?? "Non sono riuscito a collegare la chiave."; esito.className = "esito no"; }
  });
  $("scollega").addEventListener("click", async () => {
    await api("DELETE", "/api/chiave");
    stato.config = await api("GET", "/api/config");
    $("esitoChiave").textContent = "Scollegato: modalità di prova."; $("esitoChiave").className = "esito";
    mostraStatoAi();
  });

  // --- Preparazione ---
  async function avvia() {
    const c = stato.config = await api("GET", "/api/config");
    mostraStatoAi();
    const corso = $("corso");
    corso.append(new Option("Scegli il tuo corso", ""));
    c.corsi.forEach(x => corso.append(new Option(x.nome, x.id)));
    corso.addEventListener("change", () => disegnaPuntiForza([]));
    c.paure.forEach(p => $("paure").append(chip("paura", p.id, p.etichetta)));
    c.obiettivi.forEach(o => { const l = crea("label"); const i = crea("input"); i.type = "radio"; i.name = "obiettivo"; i.value = o.id; l.append(i, crea("span", null, o.etichetta)); $("obiettivi").append(l); });
    c.cvTest.forEach(cv => $("cvTest").append(new Option(`${cv.nome} · ${nomeCorso(cv.corso)} · ${cv.eta} anni`, cv.file)));
    $("cvTest").addEventListener("change", () => { stato.cvFile = $("cvTest").value; anteprima(stato.cvFile, true); });
    c.profiliDemo.forEach(p => {
      const b = crea("button", "profilo-demo"); b.type = "button"; b.setAttribute("aria-pressed", "false");
      b.append(crea("strong", null, `${p.nome} ${p.iniziale}.`), crea("span", null, `${nomeCorso(p.corso_id)} · ${p.anno}° anno`));
      b.addEventListener("click", () => usaDemo(p, b));
      $("profiliDemo").append(b);
    });
    document.querySelectorAll('input[name="partenza"]').forEach(i => i.addEventListener("change", cambiaPartenza));
    document.querySelectorAll("#passi button").forEach(b => b.addEventListener("click", () => { const n = Number(b.dataset.vai); if (n < stato.passo || passoValido(stato.passo, true)) mostraPasso(n); }));
    // Con un profilo demo i passi 2 e 3 sono già compilati: dal passo 1 vado dritto al riepilogo e ritorno.
    $("avanti").addEventListener("click", () => { if (passoValido(stato.passo, true)) mostraPasso(modoDemo() && stato.passo === 1 ? 4 : stato.passo + 1); });
    $("indietro").addEventListener("click", () => mostraPasso(modoDemo() && stato.passo === 4 ? 1 : stato.passo - 1));
    $("inizia").addEventListener("click", inizia);
    $("obiettivi").addEventListener("change", disegnaRiepilogo); $("obiettivoLibero").addEventListener("input", disegnaRiepilogo);
    disegnaPuntiForza([]);
    mostraPasso(1);
  }

  const nomeCorso = (id) => stato.config.corsi.find(c => c.id === id)?.nome ?? id;
  const etichetta = (lista, id) => lista.find(x => x.id === id)?.etichetta ?? id;

  const modoDemo = () => scelto("partenza") === "demo" && !!stato.demo;
  function mostraPasso(n) {
    stato.passo = Math.max(1, Math.min(4, n));
    if (modoDemo() && (stato.passo === 2 || stato.passo === 3)) stato.passo = 4;
    const demo = modoDemo();
    document.querySelectorAll("#passi li").forEach((li, i) => { li.hidden = demo && (i === 1 || i === 2); });
    $("nomePasso4").textContent = demo ? "Riepilogo" : "Obiettivo";
    $("lead").textContent = demo ? "Il profilo è già compilato: controlla la scheda qui sotto e inizia quando vuoi." : "Quattro passi brevi. Servono al recruiter per fare domande adatte a te e al report per darti consigli utili.";
    $("titoloPasso4").textContent = demo ? `Ecco il profilo di ${stato.demo.nome}` : "Il tuo obiettivo";
    document.querySelectorAll(".solo-manuale").forEach(x => { x.hidden = demo; });
    document.querySelectorAll(".passo").forEach(p => { p.hidden = Number(p.dataset.passo) !== stato.passo; });
    document.querySelectorAll("#passi li").forEach((li, i) => { li.classList.toggle("ora", i + 1 === stato.passo); li.classList.toggle("fatto", i + 1 < stato.passo); });
    $("indietro").hidden = stato.passo === 1;
    $("avanti").hidden = stato.passo === 4;
    $("inizia").hidden = stato.passo !== 4;
    $("erroriConfig").hidden = true;
    if (stato.passo === 4) disegnaRiepilogo();
    document.querySelector(`.passo[data-passo="${stato.passo}"] h2`)?.focus({ preventScroll: true });
  }

  // Controlli leggeri passo per passo: i controlli veri li fa il server (ValidatoreProfilo) alla partenza.
  function passoValido(n, mostra) {
    const errori = [];
    if (n === 1 && scelto("partenza") === "demo" && !stato.demo) errori.push("Scegli uno dei profili demo, oppure un'altra partenza.");
    if (n === 2) {
      if (!$("nome").value.trim()) errori.push("Scrivi il tuo nome.");
      if (!$("iniziale").value.trim()) errori.push("Scrivi l'iniziale del cognome.");
      if (!$("corso").value) errori.push("Scegli il tuo corso.");
      if (!scelto("forma")) errori.push("Scegli come vuoi che mi rivolga a te.");
      if (!scelto("livello")) errori.push("Indica la tua preparazione.");
    }
    if (mostra && errori.length) mostraErrori("Prima di andare avanti:", errori);
    // Segno il primo campo da sistemare e ci porto il focus, così l'errore è collegato al campo giusto.
    if (mostra && n === 2) {
      [["nome", !$("nome").value.trim()], ["iniziale", !$("iniziale").value.trim()], ["corso", !$("corso").value]].forEach(([id, male]) => $(id).setAttribute("aria-invalid", String(male)));
      document.querySelector('[aria-invalid="true"]')?.focus();
    }
    return errori.length === 0;
  }

  function mostraErrori(titolo, errori) {
    const box = $("erroriConfig"); const ul = crea("ul");
    errori.forEach(x => ul.append(crea("li", null, x)));
    box.replaceChildren(crea("span", null, titolo), ul); box.hidden = false;
  }

  function chip(gruppo, valore, testo) {
    const l = crea("label", "chip"); const i = crea("input"); i.type = "checkbox"; i.name = gruppo; i.value = valore;
    const s = crea("span"); s.append(icona("i-spunta"), document.createTextNode(testo)); l.append(i, s); return l;
  }

  // I punti di forza dipendono dalla famiglia del corso; ne lascio scegliere al massimo maxPuntiForza.
  function disegnaPuntiForza(preselezionati) {
    const box = $("puntiForza"); const c = stato.config;
    const corso = c.corsi.find(x => x.id === $("corso").value);
    box.replaceChildren();
    if (!corso) { box.append(crea("p", "nota", "Scegli prima il corso (passo 2): i punti di forza cambiano in base al corso.")); $("contaForza").textContent = ""; return; }
    (c.puntiForza[corso.famiglia] ?? []).forEach(o => box.append(chip("forza", o.id, o.etichetta)));
    box.querySelectorAll("input").forEach(i => { i.checked = preselezionati.includes(i.value); i.addEventListener("change", limitaForza); });
    limitaForza();
  }
  function limitaForza() {
    const max = stato.config.maxPuntiForza; const tutti = [...document.querySelectorAll('input[name="forza"]')];
    const n = tutti.filter(i => i.checked).length;
    tutti.forEach(i => { i.disabled = !i.checked && n >= max; });
    $("contaForza").textContent = `${n} di ${max}`;
  }

  function cambiaPartenza() {
    const p = scelto("partenza");
    // Cambiando partenza il profilo demo non vale più: lo tolgo, così ricompaiono i passi da compilare.
    if (p !== "demo" && stato.demo) { stato.demo = null; document.querySelectorAll(".profilo-demo").forEach(b => b.setAttribute("aria-pressed", "false")); }
    ["demo", "cv", "nessuno"].forEach(x => { $("p-" + x).hidden = x !== p; });
    if (p === "cv") { stato.cvFile = $("cvTest").value || stato.config.cvTest[0]?.file; $("cvTest").value = stato.cvFile; anteprima(stato.cvFile, true); }
    else if (p === "demo") { stato.cvFile = stato.demo?.cv ?? null; stato.cvFile ? anteprima(stato.cvFile) : ($("anteprimaCv").hidden = true); }
    else { stato.cvFile = null; $("anteprimaCv").hidden = true; }
  }

  // Con un profilo demo compilo tutto e salto al riepilogo: è la strada più veloce per una dimostrazione.
  function usaDemo(p, bottone) {
    stato.demo = p; stato.cvFile = p.cv;
    document.querySelectorAll(".profilo-demo").forEach(b => b.setAttribute("aria-pressed", String(b === bottone)));
    $("nome").value = p.nome; $("iniziale").value = p.iniziale; $("corso").value = p.corso_id;
    imposta("anno", p.anno); imposta("forma", p.forma); imposta("livello", p.livello); imposta("obiettivo", p.obiettivo);
    document.querySelectorAll('input[name="paura"]').forEach(i => { i.checked = p.paure.includes(i.value); });
    disegnaPuntiForza(p.punti_forza);
    anteprima(p.cv);
    mostraPasso(4);
  }

  // Mostro il CV scelto; con un CV di test (compila = true) riporto anche nome, iniziale e corso nel passo 2,
  // così lo studente completa solo quello che il CV non dice (anno, preparazione, forma).
  async function anteprima(file, compila) {
    const box = $("anteprimaCv");
    if (!file) { box.hidden = true; stato.cvDati = null; return; }
    let cv;
    try { cv = await api("GET", "/api/cv-test/" + encodeURIComponent(file)); }
    catch { box.replaceChildren(crea("p", "nota", "Non riesco a mostrare questo CV: scegline un altro.")); box.hidden = false; return; }
    stato.cvDati = cv;
    if (compila) {
      $("nome").value = cv.nome; $("iniziale").value = (cv.cognome ?? "").slice(0, 1);
      if (stato.config.corsi.some(c => c.id === cv.corso)) { $("corso").value = cv.corso; disegnaPuntiForza([]); }
    }
    if (stato.passo === 4) disegnaRiepilogo();
    const testa = crea("header"); testa.append(crea("h3", null, `${cv.nome} ${cv.cognome}`), crea("span", "nota", `${cv.eta} anni · ${nomeCorso(cv.corso)}`));
    const dl = crea("dl");
    [["Formazione", cv.formazione], ["Esperienze", cv.esperienze], ["Progetti", cv.progetti]].forEach(([t, voci]) => {
      const ul = crea("ul"); voci.forEach(v => ul.append(crea("li", null, v))); const dd = crea("dd"); dd.append(ul); dl.append(crea("dt", null, t), dd);
    });
    dl.append(crea("dt", null, "Competenze"), crea("dd", null, cv.competenze.join(", ")));
    box.replaceChildren(testa, crea("p", "nota", cv.nota), dl); box.hidden = false;
  }

  // Scheda del profilo: tutto quello che il recruiter saprà, in una schermata. Per i profili demo è la schermata
  // principale (niente moduli da compilare); per gli altri è il controllo finale prima di partire.
  function disegnaRiepilogo() {
    const c = stato.config; const cv = stato.cvFile ? stato.cvDati : null;
    const testi = (nome) => [...document.querySelectorAll(`input[name="${nome}"]:checked`)].map(i => i.closest("label").textContent.trim());
    const forme = { maschile: "al maschile", femminile: "al femminile", neutra: "in forma neutra" };
    const livelli = { base: "preparazione base", intermedio: "preparazione intermedia", avanzato: "preparazione avanzata" };
    const nome = `${$("nome").value} ${$("iniziale").value}.`.trim();
    const testa = crea("header", "sp-testa");
    testa.append(crea("span", "sp-iniziali", (($("nome").value[0] ?? "") + ($("iniziale").value[0] ?? "")).toUpperCase() || "?"));
    const chi = crea("div");
    chi.append(crea("strong", "sp-nome", nome.length > 1 ? nome : "Nome da indicare"),
      crea("span", "sp-corso", [nomeCorso($("corso").value) || "corso da scegliere", scelto("anno") ? `${scelto("anno")}° anno` : null].filter(Boolean).join(" · ")),
      crea("span", "sp-dettagli", [livelli[scelto("livello")], scelto("forma") ? `mi rivolgo ${forme[scelto("forma")]}` : null].filter(Boolean).join(" · ")));
    testa.append(chi);
    const blocco = (titolo, contenuto) => { const d = crea("div", "sp-blocco"); d.append(crea("h3", null, titolo), contenuto); return d; };
    const pillole = (lista, vuoto) => { const u = crea("ul", "sp-pillole"); (lista.length ? lista : [vuoto]).forEach(x => u.append(crea("li", lista.length ? null : "vuoto", x))); return u; };
    const corpo = crea("div", "sp-corpo");
    if (cv) {
      const u = crea("ul", "sp-cv");
      [cv.formazione?.[0], cv.progetti?.[0], cv.esperienze?.[0]].filter(Boolean).forEach(x => u.append(crea("li", null, x)));
      if (cv.competenze?.length) u.append(crea("li", null, "Competenze: " + cv.competenze.slice(0, 6).join(", ")));
      corpo.append(blocco("Dal CV", u));
    } else if (scelto("partenza") === "nessuno") {
      const righe = [["Competenze", $("competenze").value], ["Progetto", $("progetto").value], ["Esperienza", $("esperienza").value]].filter(([, v]) => v.trim());
      const u = crea("ul", "sp-cv"); righe.forEach(([t, v]) => u.append(crea("li", null, `${t}: ${v}`)));
      if (righe.length) corpo.append(blocco("Di te", u));
    }
    corpo.append(blocco("Punti di forza", pillole(testi("forza"), "nessuno indicato")));
    corpo.append(blocco("Cosa ti preoccupa", pillole([...testi("paura"), $("pauraLibera").value.trim()].filter(Boolean), "nessuna preoccupazione indicata")));
    const ob = scelto("obiettivo") ? etichetta(c.obiettivi, scelto("obiettivo")) : null;
    corpo.append(blocco("Obiettivo", crea("p", null, [ob, $("obiettivoLibero").value.trim()].filter(Boolean).join(" · ") || "da scegliere qui sopra")));
    $("riepilogo").replaceChildren(testa, corpo);
  }


  async function inizia() {
    if (!$("consenso").checked) { mostraErrori("Prima di iniziare:", ["Per iniziare serve il tuo consenso: spunta la casella qui sopra."]); $("consenso").focus(); return; }
    const p = scelto("partenza");
    const corpo = {
      nome: $("nome").value, iniziale: $("iniziale").value, corsoId: $("corso").value,
      anno: scelto("anno") ? Number(scelto("anno")) : null, forma: scelto("forma") ?? "", livello: scelto("livello") ?? "",
      puntiForza: [...document.querySelectorAll('input[name="forza"]:checked')].map(i => i.value),
      paure: [...document.querySelectorAll('input[name="paura"]:checked')].map(i => i.value),
      pauraLibera: $("pauraLibera").value, obiettivo: scelto("obiettivo"), obiettivoLibero: $("obiettivoLibero").value,
      cvTest: p === "nessuno" ? null : stato.cvFile,
      competenze: p === "nessuno" ? $("competenze").value : null, progetto: p === "nessuno" ? $("progetto").value : null, esperienza: p === "nessuno" ? $("esperienza").value : null,
      consenso: $("consenso").checked, domande: Number(scelto("durata") ?? 4), stile: scelto("stile") ?? "cordiale"
    };
    const b = $("inizia"); b.disabled = true; b.firstChild.textContent = "Preparo il colloquio…";
    try {
      const r = await api("POST", "/api/colloquio", corpo);
      stato.id = r.id; stato.totale = r.totale;
      $("ruoloRecruiter").textContent = `Colloquio per ${stato.config.corsi.find(x => x.id === corpo.corsoId).posizione}`;
      $("messaggi").replaceChildren();
      $("composer").hidden = false; $("fineColloquio").hidden = true;
      vaiA("colloquio");
      // Il recruiter entra dalla porta, si siede e saluta (con movimento ridotto è già seduto).
      avatar(s => movimentoRidotto ? s.seduto() : s.entra());
      messaggio("da-recruiter", r.saluto);
      // Il saluto con il nome lo legge anche la voce, insieme alla prima domanda.
      nuovaDomanda(r.domanda, r.indice, r.totale, r.saluto);
    } catch (e) {
      mostraErrori("Prima di iniziare, sistema questi punti:", e.dati?.errori ?? ["Il simulatore non risponde: controlla che la finestra del programma sia ancora aperta."]);
    } finally { b.disabled = false; b.firstChild.textContent = "Inizia il colloquio"; }
  }

  // --- Colloquio ---
  // Recruiter 3D (scena3d.js, caricata a parte): se non c'è, queste chiamate non fanno nulla e resta il ritratto.
  // Gli passo lo stesso segnale_avatar del turno che riceverebbe Unreal, così i due recruiter si comportano allo stesso modo.
  const avatar = (azione) => { const s = window.avatar3d; if (s?.pronta) try { azione(s); } catch (e) { console.warn(e); } };

  function messaggio(chi, testo) {
    const li = crea("li", "msg " + chi);
    li.append(crea("span", "chi", chi.startsWith("da-recruiter") ? "Recruiter" : "Tu"), document.createTextNode(testo));
    $("messaggi").append(li); li.scrollIntoView({ behavior: "smooth", block: "end" });
    return li;
  }

  function nuovaDomanda(testo, indice, totale, saluto) {
    stato.indice = indice;
    messaggio("da-recruiter", testo);
    $("contatore").textContent = `Domanda ${indice} di ${totale}`;
    $("pallini").replaceChildren(...Array.from({ length: totale }, (_, i) => crea("i", i + 1 < indice ? "fatto" : i + 1 === indice ? "ora" : "")));
    leggi(saluto ? `${saluto} ${testo}` : testo);
    $("risposta").focus();
  }

  // Un solo invio alla volta: il tasto Invio funziona anche quando il pulsante è disattivato, quindi uso un segnale.
  let inviando = false;
  $("composer").addEventListener("submit", async (ev) => {
    ev.preventDefault();
    if (inviando) return;
    // Se sto ancora registrando, prima trascrivo: lo studente rilegge e poi invia (non perdo quello che ha detto).
    if (registrazione) { await fermaRegistrazione(true); return; }
    if (ascolto) fermaBrowser();
    const testo = $("risposta").value.trim();
    if (!testo) { suggerisci("Scrivi o detta una risposta prima di inviare."); return; }
    inviando = true; $("messaggi").setAttribute("aria-busy", "true");
    $("risposta").value = ""; $("invia").disabled = true;
    zitto();
    messaggio("da-studente", testo);
    const attesa = messaggio("da-recruiter scrive", "Il recruiter sta preparando la prossima domanda…");
    try {
      const r = await api("POST", `/api/colloquio/${stato.id}/risposta`, { testo, indice: stato.indice });
      attesa.remove();
      if (r.fine) fineDomande();
      // Il recruiter dice anche la frase di passaggio tra le fasi ("Bene, passiamo a una parte più tecnica."):
      // la mostro e la leggo insieme alla domanda, come farà il recruiter 3D in Unreal.
      else { nuovaDomanda(r.turno?.testo_da_pronunciare || r.domanda, r.indice, r.totale); avatar(s => s.segnale(r.turno?.segnale_avatar)); }
    } catch {
      attesa.remove();
      messaggio("da-recruiter errore", "Non riesco a contattare il simulatore. La tua risposta è di nuovo nel riquadro: riprova tra un momento.");
      $("risposta").value = testo;
    }
    finally { $("invia").disabled = false; inviando = false; $("messaggi").removeAttribute("aria-busy"); }
  });
  // Dopo l'ultima risposta mostro il messaggio di chiusura e il pulsante "Termina il colloquio": lo studente vede
  // la sua ultima risposta inviata e decide lui quando passare al report (prima si passava subito, ed era brusco).
  function fineDomande() {
    const chiusura = "Grazie, abbiamo finito le domande. Quando vuoi, termina il colloquio e preparo il tuo riscontro.";
    messaggio("da-recruiter", chiusura);
    $("pallini").querySelectorAll("i").forEach(p => p.className = "fatto");
    $("contatore").textContent = "Domande completate";
    $("composer").hidden = true; $("fineColloquio").hidden = false;
    leggi(chiusura);
    avatar(s => s.congeda());
    $("termina").focus();
  }
  $("termina").addEventListener("click", () => { $("termina").disabled = true; concludi().finally(() => { $("termina").disabled = false; }); });

  // Su computer Invio invia; sul telefono Invio va a capo e si usa il pulsante Invia.
  $("risposta").addEventListener("keydown", (e) => { if (!tocco && e.key === "Enter" && !e.shiftKey && !e.isComposing) { e.preventDefault(); $("composer").requestSubmit(); } });
  const suggerimentoBase = () => tocco ? "Rileggi e premi Invia quando hai finito." : "Invio per inviare · Maiusc+Invio per andare a capo";
  $("suggerimento").textContent = suggerimentoBase();
  const suggerisci = (t) => { $("suggerimento").textContent = t; };

  // --- Voce del recruiter ---
  // Con Gemini uso la sua voce (naturale, pronuncia bene l'inglese). Senza, la voce del browser: scelgo la più naturale
  // e leggo i termini tecnici inglesi con una voce inglese, così "deploy" o "machine learning" non vengono storpiati.
  const TERMINI_INGLESI = ["machine learning", "deep learning", "prompt engineering", "problem solving", "full stack", "front end", "frontend", "back end", "backend",
    "soft skill", "soft skills", "hard skill", "hard skills", "cyber security", "cybersecurity", "data analyst", "digital twin", "smart working", "low poly",
    "cloud", "deploy", "dataset", "framework", "database", "software", "hardware", "team", "feedback", "developer", "junior", "senior", "debug", "bug",
    "container", "docker", "kubernetes", "python", "javascript", "react", "node", "github", "dashboard", "business", "marketing", "prompt", "chatbot",
    "unity", "blender", "rendering", "mindset", "skill", "skills", "web", "app", "design", "testing", "workflow", "startup", "meeting", "deadline", "performance"];
  const reInglese = new RegExp(`\\b(${TERMINI_INGLESI.sort((a, b) => b.length - a.length).map(t => t.replace(" ", "\\s+")).join("|")})\\b`, "gi");
  let voci = [];
  const caricaVoci = () => { voci = "speechSynthesis" in window ? speechSynthesis.getVoices() : []; };
  if ("speechSynthesis" in window) { caricaVoci(); speechSynthesis.addEventListener?.("voiceschanged", caricaVoci); }
  function miglioreVoce(lingua) {
    const candidate = voci.filter(v => v.lang?.toLowerCase().startsWith(lingua));
    // Il recruiter ha una sola voce, maschile: nel browser accetto solo voci maschili (nomi delle voci di Windows,
    // macOS e Chrome). Se non ce n'è una, restituisco null e la domanda resta solo scritta: meglio di una voce che cambia.
    const maschile = /(diego|cosimo|giuseppe|benigno|calimero|gianni|rinaldo|lorenzo|luca|paolo|guy|david|mark|christopher|eric|ryan|daniel|alex|fred|andrew|brian|male)/i;
    const femminile = /(elsa|isabella|alice|federica|paola|elena|fiamma|imelda|irma|palmira|pierina|google italiano|zira|aria|jenny|samantha|susan|hazel|libby|sonia|female)/i;
    const punti = (v) => (maschile.test(v.name) ? 8 : 0) - (femminile.test(v.name) ? 4 : 0) + (/(natural|neural|online)/i.test(v.name) ? 4 : 0) + (v.localService ? 0 : 1);
    return candidate.filter(v => maschile.test(v.name) && !femminile.test(v.name)).sort((a, b) => punti(b) - punti(a))[0] ?? null;
  }
  let audioCorrente = null;
  // Il ritratto "parla" sia nella chat sia nel report.
  const parla = (si) => { document.querySelectorAll(".ritratto").forEach(r => r.classList.toggle("parla", si)); avatar(s => s.parla(si)); };
  // Ogni lettura ha un numero: se nel frattempo ne è partita un'altra (o lo studente ha inviato la risposta),
  // l'audio arrivato in ritardo non parte. Prima poteva sovrapporsi alla domanda successiva, con due voci insieme.
  let turnoVoce = 0;
  function zitto() { turnoVoce++; if ("speechSynthesis" in window) speechSynthesis.cancel(); if (audioCorrente) { audioCorrente.pause(); audioCorrente = null; } parla(false); }
  async function leggi(testo) {
    zitto(); const mio = turnoVoce;
    if (!$("leggiVoce").checked) return;
    if (stato.config.voceAi) {
      try {
        const r = await fetch("/api/voce", { method: "POST", headers: { "Content-Type": "application/json" }, body: JSON.stringify({ testo }) });
        if (mio !== turnoVoce) return;
        if (r.status === 200) {
          const dati = await r.blob(); if (mio !== turnoVoce) return;
          const url = URL.createObjectURL(dati);
          const a = audioCorrente = new Audio(url);
          a.onplay = () => parla(true);
          a.onended = a.onpause = () => { parla(false); URL.revokeObjectURL(url); };
          await a.play(); return;
        }
      } catch { /* provo la voce del browser, se è maschile */ }
    }
    if (mio === turnoVoce) leggiConBrowser(testo);
  }
  function leggiConBrowser(testo) {
    if (!("speechSynthesis" in window)) return;
    const it = miglioreVoce("it"), en = miglioreVoce("en");
    if (!it) { suggerisci("Voce non disponibile su questo PC: leggi la domanda qui sopra."); return; }
    const pezzi = []; let ultimo = 0;
    for (const m of testo.matchAll(reInglese)) { if (m.index > ultimo) pezzi.push([testo.slice(ultimo, m.index), "it"]); pezzi.push([m[0], "en"]); ultimo = m.index + m[0].length; }
    if (ultimo < testo.length) pezzi.push([testo.slice(ultimo), "it"]);
    pezzi.forEach(([t, lingua], i) => {
      if (!t.trim()) return;
      const u = new SpeechSynthesisUtterance(t);
      const voce = lingua === "en" && en ? en : it; if (voce) u.voice = voce;
      u.lang = lingua === "en" && en ? en.lang : "it-IT"; u.rate = 1.02;
      if (i === 0) u.onstart = () => parla(true);
      if (i === pezzi.length - 1) u.onend = () => parla(false);
      speechSynthesis.speak(u);
    });
  }
  $("leggiVoce").addEventListener("change", () => { if (!$("leggiVoce").checked) zitto(); });

  // --- Dettatura ---
  const Riconoscimento = window.SpeechRecognition || window.webkitSpeechRecognition;
  const suBrave = !!navigator.brave;
  const puoRegistrare = !!(navigator.mediaDevices?.getUserMedia && window.MediaRecorder && (window.AudioContext || window.webkitAudioContext));
  let modoDettatura = "nessuno", registrazione = null, ascolto = null;

  function aggiornaVoceEMic() {
    const ai = stato.config?.modalita === "gemini";
    modoDettatura = ai && puoRegistrare ? "gemini" : (Riconoscimento && !suBrave ? "browser" : "nessuno");
    $("microfono").title = "Detta la risposta";
    $("infoVoce").textContent = (ai ? "Dettatura con Gemini: funziona in ogni browser e scrive bene i termini inglesi. " : modoDettatura === "browser" ? "Dettatura del browser (Chrome/Edge). Con Gemini è più precisa sui termini inglesi. " : (suWindows ? "Dettatura: clic nella risposta e Win+H, oppure collega Gemini in alto. " : "Dettatura: collega Gemini in alto, oppure scrivi la risposta. "))
      + (stato.config?.voceAi || miglioreVoce("it") ? "" : "Per sentire il recruiter collega Gemini: su questo PC non c'è una voce adatta.");
  }

  $("microfono").addEventListener("click", () => {
    if (modoDettatura === "gemini") return registrazione ? fermaRegistrazione(true) : avviaRegistrazione();
    if (modoDettatura === "browser") return ascolto ? fermaBrowser() : avviaBrowser();
    suggerisci(suWindows ? "Qui la dettatura non è disponibile: clic nella risposta e premi Win+H, oppure collega Gemini in alto." : "Qui la dettatura non è disponibile: collega Gemini in alto, oppure scrivi la risposta.");
    $("risposta").focus();
  });

  function statoMic(attivo, testo) {
    $("microfono").setAttribute("aria-pressed", String(attivo));
    $("microfono").querySelector("use").setAttribute("href", attivo ? "#i-stop" : "#i-mic");
    $("micTesto").textContent = testo;
  }

  async function avviaRegistrazione() {
    zitto();
    let flusso;
    try { flusso = await navigator.mediaDevices.getUserMedia({ audio: { channelCount: 1, echoCancellation: true, noiseSuppression: true } }); }
    catch { suggerisci("Il browser non ha dato il permesso al microfono: consentilo dall'icona accanto all'indirizzo."); return; }
    const pezzi = []; const rec = new MediaRecorder(flusso);
    const ac = new (window.AudioContext || window.webkitAudioContext)();
    // Se la richiesta di permesso è rimasta aperta a lungo, il contesto audio può nascere sospeso: lo riattivo.
    if (ac.state === "suspended") await ac.resume().catch(() => {});
    const analisi = ac.createAnalyser(); analisi.fftSize = 512; ac.createMediaStreamSource(flusso).connect(analisi);
    registrazione = { rec, flusso, ac, analisi, pezzi, inizio: Date.now() };
    rec.ondataavailable = (e) => { if (e.data.size) pezzi.push(e.data); };
    rec.start(250);
    statoMic(true, "Ferma");
    $("livelloMic").hidden = false; $("tempo").hidden = false;
    suggerisci("Registrazione avviata: parla, poi premi Ferma.");
    disegnaLivello();
  }

  // Barre del livello della voce e tempo trascorso: lo studente vede che il microfono lo sente. Fermo a 2 minuti.
  function disegnaLivello() {
    if (!registrazione) return;
    const { analisi, inizio } = registrazione; const tela = $("livelloMic"); const g = tela.getContext("2d");
    const dati = new Uint8Array(analisi.fftSize); analisi.getByteTimeDomainData(dati);
    let somma = 0; for (const v of dati) somma += ((v - 128) / 128) ** 2;
    const livello = Math.min(1, Math.sqrt(somma / dati.length) * 4);
    registrazione.storia = [...(registrazione.storia ?? []).slice(-23), livello];
    g.clearRect(0, 0, tela.width, tela.height);
    g.fillStyle = getComputedStyle(document.documentElement).getPropertyValue("--ambra").trim() || "#c27100";
    registrazione.storia.forEach((l, i) => { const h = Math.max(2, l * tela.height); g.fillRect(i * 5, (tela.height - h) / 2, 3, h); });
    // Il tempo sta in un elemento nascosto ai lettori di schermo: annunciarlo ogni secondo sarebbe solo rumore.
    const s = Math.floor((Date.now() - inizio) / 1000);
    $("tempo").textContent = `${Math.floor(s / 60)}:${String(s % 60).padStart(2, "0")}`;
    if (s >= 120) { fermaRegistrazione(true); return; }
    requestAnimationFrame(disegnaLivello);
  }

  async function fermaRegistrazione(trascrivi) {
    const r = registrazione; if (!r) return; registrazione = null;
    await new Promise(ok => { r.rec.onstop = ok; r.rec.stop(); });
    r.flusso.getTracks().forEach(t => t.stop()); r.ac.close();
    $("livelloMic").hidden = true; $("tempo").hidden = true; statoMic(false, "Detta");
    if (!trascrivi || !r.pezzi.length) { suggerisci(suggerimentoBase()); return; }
    const mic = $("microfono"); mic.disabled = true; mic.classList.add("lavora"); $("micTesto").textContent = "Trascrivo…";
    suggerisci("Sto trascrivendo la tua risposta…");
    try {
      const wav = await comeWav(new Blob(r.pezzi, { type: r.rec.mimeType }));
      const { testo } = await api("POST", `/api/trascrivi?colloquio=${encodeURIComponent(stato.id ?? "")}`, wav, "audio/wav");
      const box = $("risposta"); box.value = (box.value.trim() ? box.value.trimEnd() + " " : "") + testo; box.focus();
      suggerisci("Rileggi e correggi se serve, poi Invia.");
    } catch (e) { suggerisci(e.dati?.errore ?? "Non ho capito l'audio: avvicinati al microfono e riprova, oppure scrivi la risposta."); }
    finally { mic.disabled = false; mic.classList.remove("lavora"); $("micTesto").textContent = "Detta"; }
  }

  // Converto la registrazione (webm/ogg, dipende dal browser) in WAV mono a 16 kHz: un formato che Gemini accetta
  // sempre e abbastanza leggero (circa 2 MB per un minuto).
  async function comeWav(blob) {
    const ac = new (window.AudioContext || window.webkitAudioContext)();
    const audio = await ac.decodeAudioData(await blob.arrayBuffer()); ac.close();
    const freq = 16000; const off = new OfflineAudioContext(1, Math.ceil(audio.duration * freq), freq);
    const src = off.createBufferSource(); src.buffer = audio; src.connect(off.destination); src.start();
    const dati = (await off.startRendering()).getChannelData(0);
    const v = new DataView(new ArrayBuffer(44 + dati.length * 2));
    const scrivi = (o, s) => [...s].forEach((c, i) => v.setUint8(o + i, c.charCodeAt(0)));
    scrivi(0, "RIFF"); v.setUint32(4, 36 + dati.length * 2, true); scrivi(8, "WAVE"); scrivi(12, "fmt ");
    v.setUint32(16, 16, true); v.setUint16(20, 1, true); v.setUint16(22, 1, true); v.setUint32(24, freq, true); v.setUint32(28, freq * 2, true);
    v.setUint16(32, 2, true); v.setUint16(34, 16, true); scrivi(36, "data"); v.setUint32(40, dati.length * 2, true);
    dati.forEach((x, i) => v.setInt16(44 + i * 2, Math.max(-1, Math.min(1, x)) * 0x7fff, true));
    return new Blob([v], { type: "audio/wav" });
  }

  function avviaBrowser() {
    zitto();
    ascolto = new Riconoscimento(); ascolto.lang = "it-IT"; ascolto.continuous = true; ascolto.interimResults = true;
    const base = $("risposta").value ? $("risposta").value.trimEnd() + " " : "";
    ascolto.onresult = (e) => { let t = ""; for (const r of e.results) t += r[0].transcript; $("risposta").value = base + t; };
    ascolto.onerror = () => suggerisci("La dettatura del browser non è disponibile: usa Win+H oppure collega Gemini.");
    ascolto.onend = () => { ascolto = null; statoMic(false, "Detta"); };
    ascolto.start(); statoMic(true, "Ferma"); suggerisci("Ti ascolto… premi Ferma quando hai finito.");
  }
  function fermaBrowser() { ascolto?.stop(); ascolto = null; statoMic(false, "Detta"); suggerisci("Rileggi e correggi se serve, poi Invia."); }

  // --- Risultato ---
  async function concludi() {
    zitto(); vaiA("report"); $("attesa").hidden = false; $("contenutoReport").hidden = true; $("riprovaReport").hidden = true;
    $("attesaTesto").textContent = "Sto valutando le tue risposte e preparando il riscontro…";
    try { mostraReport(await api("POST", `/api/colloquio/${stato.id}/concludi`)); }
    catch (e) {
      // Le risposte restano sul server: un nuovo tentativo non fa perdere il colloquio.
      $("attesaTesto").textContent = e.dati?.errore ?? "Non sono riuscito a preparare il report.";
      $("riprovaReport").hidden = false; $("riprovaReport").focus();
    }
  }

  function mostraReport({ report, turni, valutazioni }) {
    $("voto").textContent = report.voto != null ? `${report.voto} su 10` : "Nessun voto";
    const liv = $("livello"); liv.textContent = report.livello ? report.livello[0].toUpperCase() + report.livello.slice(1) : "";
    liv.hidden = !report.livello; liv.className = "livello " + (report.livello ?? "").replace(" ", "-");
    $("fraseVoto").textContent = report.fraseVoto;
    // Il commento finale è la prima cosa del report e il recruiter lo legge ad alta voce, con il voto davanti
    // (il voto lo aggiungo io: nel testo del modello non c'è, così non rischio due numeri diversi).
    $("sintesi").textContent = report.sintesi ?? ""; $("boxSintesi").hidden = !report.sintesi;
    // Al parlato aggiungo il nome (resta sul PC: all'AI non arriva) e, in chiusura, l'incoraggiamento.
    $("incoraggiamento").textContent = report.incoraggiamento ?? ""; $("incoraggiamento").hidden = !report.incoraggiamento;
    const nome = $("nome").value.trim();
    const apertura = report.voto != null ? `${nome ? nome + ", hai" : "Hai"} ottenuto ${report.voto} su 10, livello ${report.livello}. ` : (nome ? nome + ". " : "");
    stato.parlato = report.sintesi ? [apertura + report.sintesi, report.incoraggiamento].filter(Boolean).join(" ") : "";
    const avviso = report.parziale ? "Le risposte valutate erano poche: per questo non c'è un voto, solo qualche indicazione."
      : stato.config.modalita !== "gemini" ? "Modalità di prova: domande, punteggi e report sono di esempio. Collega Gemini in alto per un riscontro vero."
      : report.diRiserva ? "Questo riscontro è più breve del solito: l'AI non era disponibile, quindi è stato preparato dai punteggi." : "";
    $("avviso").textContent = avviso; $("avviso").hidden = !avviso;

    // Media per criterio, calcolata dai punteggi validi: aiuta a vedere a colpo d'occhio dove si è più forti.
    const somme = {};
    valutazioni.forEach(v => v.punteggi.forEach(p => { if (p.punteggio != null) { (somme[p.criterio] ??= []).push(p.punteggio); } }));
    $("criteri").replaceChildren(...stato.config.criteri.filter(c => somme[c.id]).map(c => {
      const media = somme[c.id].reduce((a, b) => a + b, 0) / somme[c.id].length;
      const li = crea("li");
      // Trasformo la media (scala 1-4) in stelle da 1 a 5, arrotondate alla mezza stella: si leggono a colpo d'occhio.
      const stelle = Math.round((1 + (media - 1) * 4 / 3) * 2) / 2;
      const fila = crea("span", "stelle"); fila.setAttribute("role", "img"); fila.setAttribute("aria-label", `${String(stelle).replace(".", ",")} ${stelle === 1 ? "stella" : "stelle"} su 5`);
      for (let k = 0; k < 5; k++) {
        const st = crea("span", "stella"); st.style.setProperty("--pieno", `${Math.max(0, Math.min(1, stelle - k)) * 100}%`); st.style.setProperty("--k", k);
        st.innerHTML = '<svg aria-hidden="true"><use href="#i-stella"/></svg><span class="riempi"><svg aria-hidden="true"><use href="#i-stella"/></svg></span>';
        fila.append(st);
      }
      li.append(crea("span", null, c.nome), crea("span", "valore", String(stelle).replace(".", ",") + " su 5"), fila); return li;
    }));

    const riferimento = (id) => { const i = turni.findIndex(t => t.id === id); if (i < 0) return ""; const d = turni[i].domanda; return `Domanda ${i + 1} · ${d.length > 70 ? d.slice(0, 70) + "…" : d}`; };
    const punti = (lista, box) => $(box).replaceChildren(...lista.map(p => { const li = crea("li"); li.append(crea("span", "rif", riferimento(p.turnoId)), document.createTextNode(p.testo)); if (p.consiglio) li.append(crea("span", "consiglio", p.consiglio)); return li; }));
    punti(report.puntiForza, "forze"); punti(report.miglioramenti, "migliora");
    $("collegamento").textContent = report.collegamentoObiettivo; $("boxObiettivo").hidden = !report.collegamentoObiettivo;
    $("prossimiPassi").replaceChildren(...(report.prossimiPassi ?? []).map(t => crea("li", null, t))); $("boxPassi").hidden = !(report.prossimiPassi ?? []).length;
    $("elencoDomande").replaceChildren(...turni.map(t => {
      const v = valutazioni.find(x => x.turnoId === t.id);
      const commento = !v ? "" : v.stato !== "Valutato" ? `Non valutata: ${v.motivo ?? ""}` : v.punteggi.filter(p => p.punteggio != null).map(p => p.motivazione).join(" ");
      const li = crea("li"); li.append(crea("div", "d", t.domanda), crea("div", null, t.risposta), crea("div", "c", commento)); return li;
    }));
    ["pdf", "docx", "txt"].forEach(f => { $("dl-" + f).href = `/api/colloquio/${stato.id}/riepilogo.${f}`; });
    $("attesa").hidden = true; $("contenutoReport").hidden = false;
    // Il ritratto del report è una copia di quello della chat: un solo disegno da mantenere.
    if (!$("ritrattoReport").firstChild) $("ritrattoReport").append($("ritratto").querySelector("svg").cloneNode(true));
    // Le sezioni entrano una dopo l'altra (solo opacità e spostamento: leggero anche su PC poco potenti).
    $("contenutoReport").querySelectorAll(":scope > *").forEach((el, i) => { el.style.setProperty("--i", i); el.classList.remove("entra-report"); void el.offsetWidth; el.classList.add("entra-report"); });
    if (stato.parlato) leggi(stato.parlato);
  }

  $("riprovaReport").addEventListener("click", () => concludi());
  $("riascolta").addEventListener("click", () => { if (stato.parlato) { if (!$("leggiVoce").checked) $("leggiVoce").checked = true; leggi(stato.parlato); } });
  $("nuovo").addEventListener("click", () => { zitto(); stato.id = null; vaiA("config"); mostraPasso(4); });
  avvia().catch(() => {
    $("statoAiTesto").textContent = "Simulatore non raggiungibile";
    mostraErrori("Il simulatore non risponde.", ["Controlla che la finestra del programma sia ancora aperta, poi ricarica la pagina."]);
  });
}
