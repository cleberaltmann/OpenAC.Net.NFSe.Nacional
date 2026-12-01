using System.Xml.Linq;
using OpenAC.Net.NFSe.Nacional.Common.Model;
using OpenAC.Net.NFSe.Nacional.Common.Types;

namespace OpenAC.Net.NFSe.Nacional.Test;

[TestClass]
public class TestSerializacaoDpsNT009
{
    private static XElement Informacoes(Dps dps)
        => XDocument.Parse(dps.GetXml()).Root!.Elements().Single(e => e.Name.LocalName == "infDPS");

    [TestMethod]
    public void SerializaRegimeSimplesDestinatarioETributacaoNaEstruturaNT009()
    {
        var dps = new Dps();
        var inf = dps.Informacoes;
        inf.FinalidadeNFSe = RTCFinNFSe.Regular;
        inf.IndicadorDestinatario = RTCIndDest.Outro;
        inf.Destinatario = new RTCInfoDest { Nome = "Destinatario de teste", NIF = "EX123" };
        inf.Prestador.Regime.OptanteSimplesNacional = OptanteSimplesNacional.OptantePendente;
        inf.Prestador.Regime.RegimeApuracaoIBSCBSSN = 2;
        inf.Servico.Informacoes.CodigoAtividadeSimples = "10";
        inf.Servico.Informacoes.DescricaoNT009 = "Servico de teste";
        inf.IBSCBS = new RTCInfoIBSCBS();
        var tributos = inf.IBSCBS.Valores.Tributos;
        tributos.GrupoIBSCBS = null;
        tributos.CodigoSituacaoTributaria = "000";
        tributos.CodigoClassificacaoTributaria = "000001";

        var xml = Informacoes(dps);
        var ns = xml.Name.Namespace;
        var regime = xml.Element(ns + "prest")!.Element(ns + "regTrib")!;
        Assert.AreEqual("4", regime.Element(ns + "opSimpNac")?.Value);
        Assert.AreEqual("2", regime.Element(ns + "regApIBSCBSSN")?.Value);
        Assert.AreEqual("0", xml.Element(ns + "finNFSe")?.Value);
        Assert.AreEqual("1", xml.Element(ns + "indDest")?.Value);
        Assert.AreEqual("EX123", xml.Element(ns + "dest")?.Element(ns + "NIF")?.Value);
        var servico = xml.Element(ns + "serv")!.Element(ns + "cServ")!;
        Assert.AreEqual("10", servico.Element(ns + "cAtvSN")?.Value);
        Assert.AreEqual("Servico de teste", servico.Elements(ns + "xDescServ").Single().Value);
        var servicoRelido = Informacoes(Dps.Load(dps.GetXml())).Descendants(ns + "cServ").Single();
        Assert.AreEqual("Servico de teste", servicoRelido.Elements(ns + "xDescServ").Single().Value);
        Assert.IsTrue(servicoRelido.Elements(ns + "cAtvSN").Single().ElementsAfterSelf(ns + "xDescServ").Any());
        var trib = xml.Element(ns + "IBSCBS")!.Element(ns + "valores")!.Element(ns + "trib")!;
        Assert.AreEqual("000", trib.Element(ns + "CST")?.Value);
        Assert.AreEqual("000001", trib.Element(ns + "cClassTrib")?.Value);
        Assert.IsNull(trib.Element(ns + "gIBSCBS"));
    }

    [TestMethod]
    public void ComercioExteriorPreservaMoedaZeroInicialEValorOpcional()
    {
        var dps = new Dps();
        var exterior = dps.Informacoes.Servico.ServicoExterior = new ServicoExterior
        {
            CodMoeda = 8, NumeroFatura = "0001", ValorFatura = 37.50m, ContratoCambio = "00023"
        };
        dps.Informacoes.Valores.AjusteBase = new AjusteBaseDps { ValorIssqn = 2m, ComercioExterior = 1.25m };
        var xml = Informacoes(dps);
        var ns = xml.Name.Namespace;
        var comExt = xml.Element(ns + "serv")!.Element(ns + "comExt")!;
        Assert.AreEqual("008", comExt.Element(ns + "tpMoeda")?.Value);
        Assert.IsNull(comExt.Element(ns + "vServMoeda"));
        Assert.AreEqual("0001", comExt.Element(ns + "nFatura")?.Value);
        Assert.AreEqual("00023", comExt.Element(ns + "nContCambio")?.Value);
        Assert.AreEqual(37.50m, (decimal)comExt.Element(ns + "vFatura")!);
        var ajuste = xml.Element(ns + "valores")!.Element(ns + "vAjusteBC")!;
        Assert.AreEqual(2m, (decimal)ajuste.Element(ns + "vAjusteBCISSQN")!);
        Assert.AreEqual(1.25m, (decimal)ajuste.Element(ns + "vAjusteBCIBSCBSComExt")!);
        var releitura = Dps.Load(dps.GetXml());
        Assert.AreEqual(8, releitura.Informacoes.Servico.ServicoExterior!.CodMoeda);
        Assert.IsNull(Informacoes(releitura).Descendants(ns + "vServMoeda").SingleOrDefault());
        exterior.ValorServico = 0m;
        var zeroExplicito = Dps.Load(dps.GetXml());
        Assert.AreEqual(0m, (decimal)Informacoes(zeroExplicito).Descendants(ns + "vServMoeda").Single());
        exterior.ValorServico = 14.25m;
        Assert.AreEqual(14.25m, Dps.Load(dps.GetXml()).Informacoes.Servico.ServicoExterior!.ValorServico);
    }

    [TestMethod]
    public void PreservaGruposDoLeiauteAnteriorQuandoCamposNT009NaoSaoInformados()
    {
        var dps = new Dps();
        dps.Informacoes.Servico.Informacoes.Descricao = "Servico anterior";
        var ibsCbs = dps.Informacoes.IBSCBS = new RTCInfoIBSCBS { FinalidadeNFSe = RTCFinNFSe.Regular };
        ibsCbs.Valores.Tributos.GrupoIBSCBS = new RTCInfoTributosSitClas
        {
            CodigoSituacaoTributaria = "000", CodigoClassificacaoTributaria = "000001"
        };
        var xml = Informacoes(dps);
        var ns = xml.Name.Namespace;
        Assert.IsNull(xml.Element(ns + "finNFSe"));
        Assert.IsNull(xml.Descendants(ns + "regApIBSCBSSN").SingleOrDefault());
        Assert.AreEqual("Servico anterior", xml.Descendants(ns + "xDescServ").Single().Value);
        Assert.AreEqual("Servico anterior", Informacoes(Dps.Load(dps.GetXml())).Descendants(ns + "xDescServ").Single().Value);
        var rtc = xml.Element(ns + "IBSCBS")!;
        Assert.AreEqual("0", rtc.Element(ns + "finNFSe")?.Value);
        var trib = rtc.Element(ns + "valores")!.Element(ns + "trib")!;
        Assert.IsNull(trib.Element(ns + "CST"));
        Assert.AreEqual("000001", trib.Element(ns + "gIBSCBS")?.Element(ns + "cClassTrib")?.Value);
    }
}
