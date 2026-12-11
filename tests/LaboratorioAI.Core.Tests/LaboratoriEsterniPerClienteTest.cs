using LaboratorioAI.Core.Modelli;
using LaboratorioAI.Core.Offerte;
using Xunit;

namespace LaboratorioAI.Core.Tests;

/// <summary>
/// Regole del 10/12/2026 sui laboratori esterni: usabile in subappalto = Attivo e Frase in ArcLab; nei documenti per il
/// cliente mai il nome del laboratorio (nota § = Frase di ArcLab + testo fisso; nomi tolti da titoli e metodi).
/// </summary>
public class LaboratoriEsterniPerClienteTest
{
    internal const string FraseEpta = "prova in subappalto, presso laboratorio n° 13 elenco regionale laboratori Veneto";
    internal const string FraseChelab = "prova in subappalto, presso laboratorio n° 7 elenco regionale laboratori Veneto";

    /// <summary>Laboratori con i nomi veri di ArcLab (letti il 10/12/2026), per provare i casi reali.</summary>
    internal static LaboratoriEsterniPerCliente Laboratori(IEnumerable<LaboratorioAI.Core.TitoliCliente.TitoloConfermatoCliente>? titoli = null) => new(new[]
    {
        new VoceLaboratorioEsterno(1403269539, "EPTA NORD Srl n 0282", FraseEpta, true, "00253"),
        new VoceLaboratorioEsterno(1107789459, "Chelab s.r.l. 0051", FraseChelab, true),
        new VoceLaboratorioEsterno(-1792263698, "WHITE LAB - L.A.V. srl n. 0447", "prova in subappalto, presso laboratorio n° 008/RN/005 elenco regionale laboratori Emilia-Romagna", true),
        new VoceLaboratorioEsterno(1028307649, "Gruppo C.S.A. Spa n 0181", "prova in subappalto, presso laboratorio n° 008/RN/002 elenco regionale laboratori Emilia-Romagna", true),
        new VoceLaboratorioEsterno(-867474552, "Centro Ricerche Marine n. 0472", "prova in subappalto, presso laboratorio n° 008/CE/003 elenco regionale laboratori Emilia-Romagna", true),
        new VoceLaboratorioEsterno(1679914391, "Protex Italia Srl n 1619", null, true),
        new VoceLaboratorioEsterno(1059997650, "Laboratorio Rocchi di Rocchi Eugenio srl", null, false),
        new VoceLaboratorioEsterno(1479734752, "Synlab Toscana Srl n 0548", "prova in subappalto, presso laboratorio n° 036 elenco regionale laboratori Toscana", false),
    }, new[] { "sicural" }, titoli);

    // ── regola Attivo + Frase ──────────────────────────────────────────────────────────────────────────

    [Fact]
    public void Usabile_solo_se_attivo_e_con_frase()
    {
        Assert.Null(RegolaLaboratorioSubappalto.MotivoNonUsabile(true, FraseEpta));
        Assert.Equal("Laboratorio esterno non attivo in ArcLab", RegolaLaboratorioSubappalto.MotivoNonUsabile(false, FraseEpta));
        Assert.Equal("Laboratorio non qualificato: manca la Frase in ArcLab", RegolaLaboratorioSubappalto.MotivoNonUsabile(true, null));
        Assert.Equal("Laboratorio non qualificato: manca la Frase in ArcLab", RegolaLaboratorioSubappalto.MotivoNonUsabile(true, "  \n "));
        // Non attivo e senza Frase: vale il primo motivo.
        Assert.Equal("Laboratorio esterno non attivo in ArcLab", RegolaLaboratorioSubappalto.MotivoNonUsabile(false, null));
    }

    [Fact]
    public void Motivo_per_id_e_laboratorio_sconosciuto()
    {
        var lab = Laboratori();
        Assert.Null(lab.MotivoNonUsabile(1403269539));
        Assert.Equal(RegolaLaboratorioSubappalto.MessaggioSenzaFrase, lab.MotivoNonUsabile(1679914391));
        Assert.Equal(RegolaLaboratorioSubappalto.MessaggioNonAttivo, lab.MotivoNonUsabile(1059997650));
        Assert.Equal(RegolaLaboratorioSubappalto.MessaggioNonAttivo, lab.MotivoNonUsabile(1479734752));   // ha la Frase ma non è attivo
        Assert.NotNull(lab.MotivoNonUsabile(42));
    }

    [Fact]
    public void Documento_esistente_si_modifica_ma_non_si_invia()
    {
        var lab = Laboratori();
        // All'invio: tutti i laboratori del documento, uno per laboratorio.
        var all = LaboratoriNeiDocumenti.NonUsabili(lab, new (int?, string?)[]
            { (1403269539, "EPTA"), (1679914391, "Protex"), (1679914391, "Protex"), (null, null) });
        var protex = Assert.Single(all);
        Assert.Equal(1679914391, protex.Id);
        Assert.Contains("Protex Italia", LaboratoriNeiDocumenti.Messaggio("Il preventivo", all));
        Assert.Contains("manca la Frase in ArcLab", LaboratoriNeiDocumenti.Messaggio("Il preventivo", all));

        // Al salvataggio: Protex era già nel documento → si salva; Rocchi è scelto adesso → rifiutato.
        var nuovi = LaboratoriNeiDocumenti.NuoviNonUsabili(lab, new int?[] { 1679914391, 1059997650, 1403269539 }, new int?[] { 1679914391 });
        Assert.Equal(1059997650, Assert.Single(nuovi).Id);
        Assert.Empty(LaboratoriNeiDocumenti.NuoviNonUsabili(lab, new int?[] { 1679914391 }, new int?[] { 1679914391 }));
    }

    // ── nota § ───────────────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void Nota_e_la_frase_di_arclab_com_e_piu_testo_fisso()
    {
        Assert.Equal(FraseEpta + " – prova non accreditata dal nostro Laboratorio",
            RegolaLaboratorioSubappalto.Nota("  " + FraseEpta + " \r\n"));
        // Il nome non entra mai: la nota non lo riceve. Senza Frase solo «prova in subappalto», nessun ripiego sul nome.
        Assert.Equal("prova in subappalto – prova non accreditata dal nostro Laboratorio", RegolaLaboratorioSubappalto.Nota(null));
    }

    [Fact]
    public void Nota_usa_la_frase_attuale_di_arclab()
    {
        var lab = Laboratori();
        // Riga salvata con una frase vecchia o vuota: vale quella attuale di ArcLab.
        Assert.StartsWith(FraseEpta, lab.Nota(1403269539, null));
        Assert.StartsWith(FraseEpta, lab.Nota(1403269539, "frase vecchia"));
        // Ordine letto da ArcLab senza id: vale la frase del documento.
        Assert.StartsWith(FraseChelab, lab.Nota(null, FraseChelab));
        Assert.DoesNotContain("Protex", lab.Nota(1679914391, null));
    }

    [Fact]
    public void Simbolo_singolo_o_numerato()
    {
        Assert.Equal("§", RegolaLaboratorioSubappalto.Simbolo(1, 1));
        Assert.Equal("§2", RegolaLaboratorioSubappalto.Simbolo(3, 2));
    }

    // ── parole ricavate dal nome ─────────────────────────────────────────────────────────────────────────

    [Fact]
    public void Parole_dal_nome_di_arclab()
    {
        var epta = LaboratoriEsterniPerCliente.ParoleDaNome("EPTA NORD Srl n 0282");
        Assert.Contains("EPTA NORD", epta);
        Assert.Contains("EPTANORD", epta);
        Assert.Contains("EPTA", epta);
        Assert.DoesNotContain(epta, p => p.Contains("0282") || p.Contains("Srl", StringComparison.OrdinalIgnoreCase));

        Assert.Contains("Chelab", LaboratoriEsterniPerCliente.ParoleDaNome("Chelab s.r.l. 0051"));
        var white = LaboratoriEsterniPerCliente.ParoleDaNome("WHITE LAB - L.A.V. srl n. 0447");
        Assert.Contains("WHITE LAB", white);
        Assert.Contains("L.A.V.", white);
        Assert.DoesNotContain("WHITE", white);   // troppo comune da sola
        Assert.Contains("LAV", white);           // sigla anche senza punti, come nei titoli di ArcLab
        Assert.Contains("CSA", LaboratoriEsterniPerCliente.ParoleDaNome("Gruppo C.S.A. Spa n 0181"));

        // Parole comuni non si tolgono da sole: «marine», «ricerche», «centro» restano nei testi.
        var crm = LaboratoriEsterniPerCliente.ParoleDaNome("Centro Ricerche Marine n. 0472");
        Assert.Contains("Centro Ricerche Marine", crm);
        Assert.DoesNotContain(crm, p => p.Equals("Marine", StringComparison.OrdinalIgnoreCase) || p.Equals("Centro", StringComparison.OrdinalIgnoreCase));
        Assert.Contains("Rocchi", LaboratoriEsterniPerCliente.ParoleDaNome("Laboratorio Rocchi di Rocchi Eugenio srl"));
    }

    // ── pulizia dei nomi da titoli e metodi (casi chiesti da Mirko il 10/12/2026) ────────────────────────

    [Theory]
    [InlineData("Acque di piscina Vasca 2 (nostro + EPTA)", "Acque di piscina Vasca 2 (nostro)")]
    [InlineData("Acque di piscina (EPTA + nostro)", "Acque di piscina (nostro)")]
    [InlineData("pH, Cloro + EPTA", "pH, Cloro")]
    [InlineData("Alimenti Chimico (Istamina) EPTA", "Alimenti Chimico (Istamina)")]
    [InlineData("Alimenti Microbiologico (VP,VC) EPTA", "Alimenti Microbiologico (VP,VC)")]
    [InlineData("ACIDI GRASSI TRANS - epta", "ACIDI GRASSI TRANS")]
    [InlineData("Alimenti EPTA Microbiologico", "Alimenti Microbiologico")]
    [InlineData("NUTRIZIONALE LAVORO EPTANORD", "NUTRIZIONALE LAVORO")]
    [InlineData("Mercurio Acqua Epta", "Mercurio Acqua")]
    [InlineData("Diossine (nostro + EPTA NORD)", "Diossine (nostro)")]
    [InlineData("Acidi grassi saturi Chelab", "Acidi grassi saturi")]
    [InlineData("Acqua - microbiologico (CBT22) + chimico (pH, Cond, Cloro, Durezza EPTA)", "Acqua - microbiologico (CBT22) + chimico (pH, Cond, Cloro, Durezza)")]
    [InlineData("Pesticidi (EPTA) + Metalli (Chelab)", "Pesticidi + Metalli")]
    [InlineData("Metalli c/o C.S.A.", "Metalli")]
    [InlineData("Analisi white lab", "Analisi")]
    [InlineData("Tamponi (nostro e Sicural)", "Tamponi (nostro)")]
    [InlineData("Allergeni [EPTA]", "Allergeni")]
    [InlineData("Acque reflue (CSA) profilo TCS", "Acque reflue profilo TCS")]
    [InlineData("Acqua chimico (clorati) CSA", "Acqua chimico (clorati)")]
    [InlineData("Acque reflue (fosforo totale, ferro, cloruri LAV)", "Acque reflue (fosforo totale, ferro, cloruri)")]
    [InlineData("Zinco -LAV", "Zinco")]
    public void Toglie_il_nome_e_sistema_i_segni(string testo, string atteso)
    {
        var pulito = Laboratori().Pulisci(testo);
        Assert.Equal(atteso, pulito);
        Assert.DoesNotContain("  ", pulito);
        foreach (var resto in new[] { "()", "( )", "( +", "+ )", "(+", "+)", "[]" })
            Assert.DoesNotContain(resto, pulito);
    }

    [Theory]
    [InlineData("Eptacloro e Heptacloro epossido")]   // «epta» dentro una parola: non è il laboratorio
    [InlineData("SEPTA test")]
    [InlineData("Acque marine costiere")]             // «marine» da sola non è Centro Ricerche Marine
    [InlineData("Centro di cottura (VP,VC)")]
    [InlineData("Conta Clostridium perfringens / UNI EN ISO 7937")]
    public void Non_tocca_i_testi_senza_nome(string testo)
    {
        var lab = Laboratori();
        Assert.Equal(testo, lab.Pulisci(testo));
        Assert.False(lab.Contiene(testo));
    }

    // ── righe in subappalto: via anche le parole di accreditamento (Mirko, 10/12/2026) ──────────────────

    [Theory]
    [InlineData("Acqua (Torbidità Accreditata Epta)", "Acqua (Torbidità)")]          // caso reale 3426
    [InlineData("Torbidità accreditato", "Torbidità")]
    [InlineData("Metalli (ACCREDITATI) + Pesticidi", "Metalli + Pesticidi")]
    [InlineData("Diossine accreditate EPTA", "Diossine")]
    [InlineData("Istamina accr. Chelab", "Istamina")]
    [InlineData("Istamina (Accred.)", "Istamina")]
    [InlineData("Cloro attivo - non accreditata", "Cloro attivo")]               // «non» non resta appeso
    [InlineData("UNI EN ISO 7027-1:2016 accr.", "UNI EN ISO 7027-1:2016")]
    // 10/12/2026: numero di accreditamento del laboratorio e frasi che lo indicano (casi reali 2715, 2803, 2810, 3136)
    [InlineData("Alimenti Chimico Olio profilo 1 - prove eseguite in subappalto presso laboratorio n°0282 (numero accreditamento)", "Alimenti Chimico Olio profilo 1 - prove eseguite in subappalto")]
    [InlineData("Alimenti Chimico Olio profilo 2 - prove eseguite in subappalto presso laboratorio n°0282 (numero accreditamento)", "Alimenti Chimico Olio profilo 2 - prove eseguite in subappalto")]
    [InlineData("Alimenti Chimico Olio profilo 3 - prove eseguite in subappalto presso laboratorio n°0282 (numero accreditamento)", "Alimenti Chimico Olio profilo 3 - prove eseguite in subappalto")]
    [InlineData("Alimenti Chimico Olio profilo 4 - prove eseguite in subappalto presso laboratorio n°0282 (numero accreditamento)", "Alimenti Chimico Olio profilo 4 - prove eseguite in subappalto")]
    [InlineData("Istamina n. 282", "Istamina")]                                   // senza zeri iniziali
    [InlineData("Istamina 0282", "Istamina")]                                     // con gli zeri basta il numero
    [InlineData("Metalli (N° 00253)", "Metalli")]                                  // colonna NumeroAccredia
    [InlineData("Diossine n. accreditamento 0282", "Diossine")]
    [InlineData("Pesticidi - numero di accreditamento", "Pesticidi")]
    [InlineData("Acidi grassi presso il laboratorio esterno n° 008/RN/005", "Acidi grassi")]
    public void Subappalto_toglie_anche_accreditamento(string testo, string atteso)
    {
        var pulito = Laboratori().Pulisci(testo, subappalto: true);
        Assert.Equal(atteso, pulito);
        Assert.DoesNotContain("  ", pulito);
        foreach (var resto in new[] { "()", "( )", "( +", "+ )", "(+", "+)" })
            Assert.DoesNotContain(resto, pulito);
    }

    [Fact]
    public void Numeri_vecchi_dalla_lista_fissa_anche_senza_numero_nel_nome()
    {
        // 11/12/2026: in ArcLab i nomi non hanno più il numero; il vecchio «0282» di EPTA viene dalla lista fissa.
        var lab = new LaboratoriEsterniPerCliente(new[]
        {
            new VoceLaboratorioEsterno(1403269539, "EPTA NORD Srl ", FraseEpta, true, "00253"),
            new VoceLaboratorioEsterno(-914812082, "ARPAM ", "prova in subappalto, presso laboratorio n° 271 C elenco regionale laboratori Marche", true, "00245"),
            new VoceLaboratorioEsterno(1679914394, "Oil Control Transformers srl", "prova in subappalto, presso laboratorio REA RM-818225", true, "02210"),
        });
        Assert.Contains("282", lab.Numeri);
        Assert.Contains("253", lab.Numeri);
        Assert.Contains("271", lab.Numeri);
        Assert.Contains("2210", lab.Numeri);
        Assert.Equal("Olio profilo 1 - prove eseguite in subappalto",
            lab.Pulisci("Olio profilo 1 - prove eseguite in subappalto presso laboratorio n°0282 (numero accreditamento)", subappalto: true));
        Assert.Equal("Metalli", lab.Pulisci("Metalli n. 253", subappalto: true));
        Assert.Equal("Oli dielettrici", lab.Pulisci("Oli dielettrici N° 02210", subappalto: true));
        // La nota § non si tocca: la Frase va al cliente così com'è.
        Assert.Contains("n° 271 C", lab.Nota(-914812082, null));
    }

    [Fact]
    public void Accreditamento_resta_fuori_dal_subappalto_e_nelle_parole_lunghe()
    {
        var lab = Laboratori();
        // Riga nostra: si toglie solo il nome del laboratorio.
        Assert.Equal("Acqua (Torbidità Accreditata)", lab.Pulisci("Acqua (Torbidità Accreditata Epta)", subappalto: false));
        Assert.Equal("pH accreditato", lab.Pulisci("pH accreditato", subappalto: false));
        // Parole che iniziano allo stesso modo ma non sono l'indicazione: restano.
        Assert.Equal("Accreditamento ACCREDIA del metodo", lab.Pulisci("Accreditamento ACCREDIA del metodo", subappalto: true));
        // 10/12/2026: un numero uguale ma senza «n» e senza zeri resta (es. «282 g»); riga nostra: il numero resta.
        Assert.Equal("Confezione da 282 g", lab.Pulisci("Confezione da 282 g", subappalto: true));
        Assert.Equal("Istamina n. 282", lab.Pulisci("Istamina n. 282", subappalto: false));
        Assert.Contains("282", string.Join(",", lab.Numeri));
        Assert.Contains("253", string.Join(",", lab.Numeri));
        Assert.Null(lab.Pulisci("(accreditata)", subappalto: true));
        Assert.True(LaboratoriEsterniPerCliente.ContieneAccreditamento("Torbidità ACCR."));
        Assert.False(LaboratoriEsterniPerCliente.ContieneAccreditamento("Accreditamento"));
    }

    [Fact]
    public void Maiuscole_e_minuscole_e_testi_vuoti()
    {
        var lab = Laboratori();
        Assert.Equal("Coliformi", lab.Pulisci("Coliformi eptanord"));
        Assert.Equal("Coliformi", lab.Pulisci("Coliformi ChElAb"));
        Assert.Null(lab.Pulisci("(EPTA)"));      // non resta niente → il generatore usa il testo successivo
        Assert.Null(lab.Pulisci(null));
        Assert.Equal("", lab.Pulisci(""));
    }

    [Fact]
    public void Note_su_piu_righe_restano_su_piu_righe()
    {
        Assert.Equal("Prima riga\nSeconda riga, senza nomi", Laboratori().Pulisci("Prima riga EPTA\r\nSeconda riga, senza nomi"));
    }

    [Fact]
    public void Trovati_per_l_avviso_all_operatore()
    {
        var trovati = Laboratori().Trovati("Acque (nostro + EPTA) e metalli Chelab");
        Assert.Contains("EPTA", trovati);
        Assert.Contains("Chelab", trovati);
    }
}
