using LaboratorioAI.Core.ClientiPerServizio;
using LaboratorioAI.Core.Entita;
using Xunit;

namespace LaboratorioAI.Core.Tests;

/// <summary>23/12/2026 — Lavoro per sede in «Clienti per servizio» (definizione-clienti-per-servizio.md §12).</summary>
public class LavoroPerSedeTest
{
    private static readonly SedeCliente Pesaro = new(14732, "SI CON TE - Pesaro", null, null, "PESARO", "PU", null);
    private static readonly SedeCliente Montelabbate = new(14760, "SI CON TE - Montelabbate", null, null, "MONTELABBATE", "PU", null);
    private static readonly DateTime Oggi = new(2026, 12, 23);

    private static ServizioCliente Servizio(string macro, IReadOnlyDictionary<int, DateTime>? sedi, params EsecutoreServizio[] esecutori) =>
        new(macro, sedi is { Count: > 0 }, esecutori.Length > 0, esecutori, null, sedi?.Values.Max(), null, sedi);

    private static ClienteConServizi Raganelli(params ServizioCliente[] servizi) =>
        new(new ClienteServizi(25219, "7429", "RAGANELLI S.R.L.", null, null, new[] { Pesaro, Montelabbate }), null, null, Array.Empty<string>(), servizi);

    [Fact]
    public void Sedi_DaArcLab_SoloAzwConUnaSede_SoloAzwConPiuSedi()
    {
        var unaSede = new ClienteServizi(13488, "4195", "HOTEL NUOVO BELVEDERE", null, null, new[] { new SedeCliente(10640, "HOTEL NUOVO BELVEDERE", null, null, "RIMINI", "RN", null) });
        var arc = Servizio(Macrocategorie.Sicurezza, new Dictionary<int, DateTime> { [14732] = Oggi, [14760] = Oggi });
        var azw = Servizio(Macrocategorie.Formazione, null);

        Assert.Equal(new[] { 14732, 14760 }, LavoroPerSede.Sedi(Raganelli().Cliente, arc).Order());
        Assert.Equal(new[] { 10640 }, LavoroPerSede.Sedi(unaSede, azw));
        Assert.Equal(new[] { LavoroPerSede.SedeNonIndicata }, LavoroPerSede.Sedi(Raganelli().Cliente, azw));
    }

    [Fact]
    public void Dividi_RigaPerSede_ConsulenteDellaSede_FiltroConsulentePerSede()
    {
        var lara = new EsecutoreServizio("LARA", "Lara Ergascov", 0);
        var deAngelis = new EsecutoreServizio("VALERIO", "De Angelis Valerio", 0);
        var c = Raganelli(
            Servizio(Macrocategorie.Sicurezza, new Dictionary<int, DateTime> { [14732] = Oggi, [14760] = Oggi }, new EsecutoreServizio("BONLA", "Laura Bonci", 3)),
            Servizio(Macrocategorie.Haccp, new Dictionary<int, DateTime> { [14760] = Oggi }),
            Servizio(Macrocategorie.Formazione, null, new EsecutoreServizio("", MotoreClientiPerServizio.UfficioFormazione, 0)));
        EsecutoreServizio? Rif(int sede, string macro) => macro == Macrocategorie.Sicurezza ? lara : macro == Macrocategorie.Haccp ? deAngelis : null;

        var sedi = LavoroPerSede.Dividi(c, Rif);

        Assert.Equal(new[] { 14760, 14732, LavoroPerSede.SedeNonIndicata }, sedi.Select(s => s.IdInsediamento));   // per nome, «non indicata» in fondo
        Assert.Equal("sede non indicata", LavoroPerSede.NomeSede(sedi[2].Sede));
        Assert.Equal("Lara Ergascov", VistaPerCliente.Consulenti(sedi[1].PerSede.Servizi.Single()));
        Assert.Equal(MotoreClientiPerServizio.UfficioFormazione, VistaPerCliente.Consulenti(sedi[2].PerSede.Servizi.Single()));
        // Con il consulente De Angelis passa solo Montelabbate (dove segue l'HACCP).
        var passano = sedi.Where(s => VistaPerCliente.Servizi(s.PerSede, new HashSet<string>(), "De Angelis Valerio", null) is not null).Select(s => s.IdInsediamento);
        Assert.Equal(new[] { 14760 }, passano);
    }

    [Fact]
    public void Mese_AttivitaPoiManualePoiArcLabPoiFatturato()
    {
        var montelabbate = new[] { (new DateTime(2026, 11, 5), StatoCiclo.Fatturato), (new DateTime(2026, 12, 9), StatoCiclo.DaFare) };
        var pesaro = new[] { (new DateTime(2026, 9, 23), StatoCiclo.Fatturato), (new DateTime(2026, 9, 23), StatoCiclo.Fatturato) };

        Assert.Equal(new MeseSede(12, LavoroPerSede.FonteArcLab), LavoroPerSede.Mese(Array.Empty<int?>(), null, montelabbate));
        Assert.Equal(new MeseSede(9, LavoroPerSede.FonteFatturato), LavoroPerSede.Mese(Array.Empty<int?>(), null, pesaro));
        Assert.Equal("settembre (fatturato)", LavoroPerSede.Testo(LavoroPerSede.Mese(Array.Empty<int?>(), null, pesaro)));
        Assert.Equal(new MeseSede(3, LavoroPerSede.FonteManuale), LavoroPerSede.Mese(Array.Empty<int?>(), 3, montelabbate));
        Assert.Equal(new MeseSede(2, LavoroPerSede.FonteAttivita), LavoroPerSede.Mese(new int?[] { 6, null, 2 }, 3, montelabbate));
        Assert.Equal(new MeseSede(null, null), LavoroPerSede.Mese(Array.Empty<int?>(), null, Array.Empty<(DateTime, StatoCiclo)>()));
    }

    [Theory]
    [InlineData("Gestione ed assistenza documentazione Salute e Sicurezza nei Luoghi di Lavoro", "Gestione sicurezza")]
    [InlineData("Documento di valutazione dei rischi Dlgs 81/08 (DVR)", "DVR")]
    [InlineData("Piano di emergenza e planimetrie", "Piano di emergenza")]
    [InlineData("Redazione n.5 planimetrie", "Planimetrie")]
    [InlineData("Manuale autocontrolo HACCP", "Manuale HACCP")]
    [InlineData("Gestione ed assistenza autocontrolo HACCP", "Gestione HACCP")]
    [InlineData("Incarico Responsabile Servizio Prevenzione e Protezione (RSPP esterno)", "RSPP esterno")]
    [InlineData("Gestione ed assitenza Privacy GDPR n. 679/2016", "Gestione privacy")]
    [InlineData("Documentazione privacy GDPR n. 679/2016", "Documentazione privacy")]
    [InlineData("Gestione ed assistenza autocontrollo Legionellosi", "Gestione Legionella")]
    [InlineData("DUVRI", "DUVRI")]
    [InlineData("Dichiarazione annuale denuncia rifiuti  (MUD)", "MUD")]
    [InlineData("Valutazione rischio rumore", "Rischio rumore")]
    [InlineData("Centro servizi per il contrasto alla povertà  CUP C74H22000190006", "Centro servizi per il contrast…")]
    [InlineData(null, "incarico senza nome")]
    public void IncaricoBreve(string? descrizione, string atteso) => Assert.Equal(atteso, LavoroPerSede.IncaricoBreve(descrizione));

    [Fact]
    public void ContattiArcLab_SoloConRecapito_NomeFinto()
    {
        Assert.False(LavoroPerSede.ContattoUtile(null, " ", ""));
        Assert.True(LavoroPerSede.ContattoUtile(null, "333 1234567", null));
        Assert.Equal(LavoroPerSede.SenzaNome, LavoroPerSede.NomeContatto("X", "X"));
        Assert.Equal(LavoroPerSede.SenzaNome, LavoroPerSede.NomeContatto("c", null));
        Assert.Equal("Nicoletti", LavoroPerSede.NomeContatto(null, "Nicoletti"));
        Assert.Equal("GIANCARLO BOSI", LavoroPerSede.NomeContatto("GIANCARLO", "BOSI"));
    }
}
