using LaboratorioAI.Core.Entita;

namespace LaboratorioAI.Core.ClientiPerServizio;

/// <summary>
/// Valori iniziali (16/12/2026, docs/definizioni/definizione-clienti-per-servizio.md §1.1 e §4): si inseriscono solo se le
/// tabelle sono vuote, poi si modificano dalla pagina.
/// 19/12/2026: Piscine separata da Legionella (tipo incarico 117, voce MAP, AT/ATR/HAC con «piscin», parola «piscin»);
/// sul database già avviato lo fa una volta sola <c>AggiornamentoAbbinamentiPiscine</c>.
/// 21/12/2026: RSPP esterno separato da Sicurezza (tipo incarico 95, voce RSP, parole «RSPP» e «responsabile del servizio
/// prevenzione»); sul database già avviato lo fa una volta sola <c>AggiornamentoAbbinamentiRspp</c>.
/// </summary>
public static class ValoriInizialiClientiPerServizio
{
    public sealed record Abbinamento(string Tipo, string Valore, string Macrocategoria, string? ParoleDescrizione = null);

    public static IReadOnlyList<Abbinamento> Abbinamenti()
    {
        var l = new List<Abbinamento>
        {
            new(TipiAbbinamento.TipoIncarico, "93-94", Macrocategorie.Sicurezza),
            new(TipiAbbinamento.TipoIncarico, "95", Macrocategorie.RsppEsterno),
            new(TipiAbbinamento.TipoIncarico, "96-111", Macrocategorie.Sicurezza),
            new(TipiAbbinamento.TipoIncarico, "112-114", Macrocategorie.Haccp),
            new(TipiAbbinamento.TipoIncarico, "115-116", Macrocategorie.Legionella),
            new(TipiAbbinamento.TipoIncarico, "117", Macrocategorie.Piscine),
            new(TipiAbbinamento.TipoIncarico, "118-119", Macrocategorie.Esclusa),
            new(TipiAbbinamento.TipoIncarico, "120-123", Macrocategorie.Ambiente),
            new(TipiAbbinamento.TipoIncarico, "124-125", Macrocategorie.Privacy),
            new(TipiAbbinamento.TipoIncarico, "126-183", Macrocategorie.Formazione),
            new(TipiAbbinamento.CentroAzw, "FOR", Macrocategorie.Formazione),
            new(TipiAbbinamento.CentroAzw, "FON", Macrocategorie.Formazione),
        };
        foreach (var v in "F62;FHA;FON;CFG;FSM;FPS;FOA;OHA;O62;OAN;CBA;CAA;SFU;HFU".Split(';'))
            l.Add(new(TipiAbbinamento.VoceAzw, v, Macrocategorie.Formazione));
        foreach (var v in "ANA;ANE;AMB;LEV;LEC;LEG;LEB;LEP;LPR;LBA;AND;ANR;TAR;TSO;TGA;VFI;PRO".Split(';'))
            l.Add(new(TipiAbbinamento.VoceAzw, v, Macrocategorie.Esclusa));
        l.AddRange(new Abbinamento[]
        {
            new(TipiAbbinamento.VoceAzw, "626", Macrocategorie.Sicurezza),
            new(TipiAbbinamento.VoceAzw, "RSP", Macrocategorie.RsppEsterno),
            new(TipiAbbinamento.VoceAzw, "HAC", Macrocategorie.Piscine, "piscin"),
            new(TipiAbbinamento.VoceAzw, "HAC", Macrocategorie.Haccp),
            new(TipiAbbinamento.VoceAzw, "MAP", Macrocategorie.Piscine),
            new(TipiAbbinamento.VoceAzw, "AT", Macrocategorie.Legionella, "legionell"),
            new(TipiAbbinamento.VoceAzw, "AT", Macrocategorie.Piscine, "piscin"),
            new(TipiAbbinamento.VoceAzw, "AT", Macrocategorie.Haccp),
            new(TipiAbbinamento.VoceAzw, "ATR", Macrocategorie.Legionella, "legionell"),
            new(TipiAbbinamento.VoceAzw, "ATR", Macrocategorie.Piscine, "piscin"),
            new(TipiAbbinamento.VoceAzw, "ATR", Macrocategorie.Haccp),
            new(TipiAbbinamento.VoceAzw, "RIF", Macrocategorie.Ambiente),
            new(TipiAbbinamento.VoceAzw, "PRY", Macrocategorie.Privacy),
        });
        void Parole(string macro, string parole)
        {
            foreach (var p in parole.Split(';')) l.Add(new(TipiAbbinamento.Parola, p, macro));
        }
        Parole(Macrocategorie.Legionella, "legionell");
        Parole(Macrocategorie.Piscine, "piscin");
        Parole(Macrocategorie.Privacy, "videosorv;telecamer;GPS;privacy;GDPR");
        Parole(Macrocategorie.Ambiente, "rifiut;scarich;MUD");
        Parole(Macrocategorie.Haccp, "HACCP;autocontrol;igien");
        Parole(Macrocategorie.Sicurezza, "DUVRI;emergenza;planimetr;valutazione rischi;rumore;fonometr;vibrazion;malattia professionale;POS;81/08");
        Parole(Macrocategorie.RsppEsterno, "RSPP;responsabile del servizio prevenzione");
        Parole(Macrocategorie.Formazione, "corso;formazione;attestat");
        return l;
    }

    public sealed record SettoreIniziale(string Nome, string? Pacchetto, string? Parole);
    public sealed record MacrosettoreIniziale(string Nome, string? Parole, IReadOnlyList<SettoreIniziale> Settori);

    /// <summary>Macrosettori di Mirko (16/12/2026) con i settori collegati ai pacchetti di consulenza (per nome).</summary>
    public static IReadOnlyList<MacrosettoreIniziale> Macrosettori() => new MacrosettoreIniziale[]
    {
        new("Strutture ricettive", "hotel;albergo;residence;B&B;affittacamere;camping;campeggio;ostello;villaggio", new SettoreIniziale[]
        {
            new("Albergo", "Albergo", "hotel;albergo"),
            new("Albergo con legionella", "Albergo con legionella", null),
        }),
        new("Stabilimenti balneari", "bagno;bagni;beach;spiaggia;lido;balneare", new SettoreIniziale[]
        {
            new("Stabilimento balneare con spiaggia e bar", "Stabilimento balneare CON spiaggia + bar", null),
            new("Stabilimento balneare solo spiaggia", "Stabilimento balneare SOLO spiaggia", null),
        }),
        new("Ristoranti, bar e gastronomie", "ristorante;ristorazione;trattoria;osteria;pizzeria;bar;caffè;pub;bistrot;sushi;rosticceria", new SettoreIniziale[]
        {
            new("Ristorante", "Ristorante", "ristorante;trattoria;osteria;pizzeria;sushi"),
            new("Bar", "Bar", "bar;caffè;caffetteria;pub"),
            new("Gastronomia", "Gastronomia", "gastronomia;rosticceria"),
            new("Piadineria, pizzerie d'asporto, kebab", "Piadineria, pizzerie d'asporto-kebab", "piadin;kebab;pizza al taglio"),
            new("Gelateria", "Gelateria", "gelateria;gelato"),
            new("Pasticceria", "Pasticceria", "pasticceria"),
            new("Forno", "Forno", "forno;panificio;panetteria"),
        }),
        new("Produzione alimentare", "salumificio;caseificio;pastificio;conserve;industria alimentare;prosciuttificio;macello;oleificio;birrificio;molino", Array.Empty<SettoreIniziale>()),
        new("Commercio alimentare", "supermercato;market;alimentari;pescheria;macelleria;ortofrutta", new SettoreIniziale[]
        {
            new("Pescheria", "Pescheria", "pescheria"),
            new("Piccolo alimentari", "PICCOLO alimentari", "alimentari;macelleria;ortofrutta"),
            new("Supermercato", "Supermercato", "supermercato;market"),
        }),
        new("Estetiste e parrucchieri", "parrucch;estetic;acconciature;barbiere;beauty;nail", new SettoreIniziale[]
        {
            new("Estetista", "Estetista", "estetic;beauty;nail"),
            new("Parrucchiera", "Parrucchiera", "parrucch;acconciature;barbiere"),
        }),
        new("Studi dentistici", "dentist;odontoiatr;odontotecn;dental", new SettoreIniziale[]
        {
            new("Dentista", "Dentista", "dentist;odontoiatr"),
            new("Laboratorio odontotecnico", "Laboratorio odontotecnico", "odontotecn"),
        }),
        new("Aziende agricole", "agricola;soc. agr.;s.agr.;agr.", new SettoreIniziale[]
        {
            new("Azienda agricola", "Azienda agricola", null),
        }),
        new("Uffici", "studio associato;commercialist;assicura;notai;agenzia immobiliare", new SettoreIniziale[]
        {
            new("Ufficio", "Ufficio", null),
        }),
        new("Magazzini e logistica", "logistica;trasporti;magazzin;spedizion;autotrasport", Array.Empty<SettoreIniziale>()),
        new("Artigiani", "falegnam;tappezz;officina;carrozzeria", new SettoreIniziale[]
        {
            new("Falegnameria", "Falegnameria", "falegnam"),
            new("Piccola tappezzeria", "Piccola tappezzeria", "tappezz"),
        }),
        new("Sport e associazioni", "a.s.d.;asd;s.s.d.;ssd;sportiva;palestra;associazione;circolo", new SettoreIniziale[]
        {
            new("A.s.d. o s.s.d.", "A.s.d o s.s.d", null),
        }),
        new("Altro", null, new SettoreIniziale[]
        {
            new("Toelettatore cani e gatti", "Toelettatore cani e gatti", "toelett"),
        }),
    };
}
