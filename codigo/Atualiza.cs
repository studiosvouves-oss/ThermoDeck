using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Text;

namespace ThermoDeck
{
    // Versao nova pelo GitHub. So enxerga lancamento publicado (rascunho e teste nao contam): publicar e a aprovacao.
    // Nao envia nada do computador. O arquivo so e aceito se vier deste repositorio, com o SHA-256 informado pelo GitHub e a versao certa.
    public static class Atualiza
    {
        public const string Pagina = "https://github.com/studiosvouves-oss/ThermoDeck";
#if TESTE
        const string Consulta = "http://127.0.0.1:8765/latest", Origem = "http://127.0.0.1:8765/";
#else
        const string Consulta = "https://api.github.com/repos/studiosvouves-oss/ThermoDeck/releases/latest", Origem = Pagina + "/releases/download/";
#endif
        public const string Arquivo = "ThermoDeck-Atualizacao.exe"; const int Maximo = 30 * 1024 * 1024;

        public class Nova { public Version Versao; public string Link, Hash; public string Nome { get { return Curta(Versao); } } }
        [DataContract] public class Lancamento { [DataMember] public string tag_name; [DataMember] public bool draft; [DataMember] public bool prerelease; [DataMember] public Anexo[] assets; }
        [DataContract] public class Anexo { [DataMember] public string name; [DataMember] public string browser_download_url; [DataMember] public string digest; }

        public static string Curta(Version v) { return v.ToString(v.Build > 0 ? 3 : 2); }
        // Sempre tres numeros: 3.2 e 3.2.0 sao a mesma versao
        public static bool Numero(string t, out Version v)
        {
            Version x; v = null; if (!Version.TryParse((t ?? "").Trim().TrimStart('v', 'V'), out x)) return false;
            v = new Version(x.Major, x.Minor, Math.Max(0, x.Build)); return true;
        }

        // null: nao ha versao mais nova, ou o lancamento nao serve
        public static Nova Ler(string json, string atual, string origem)
        {
            Lancamento l; using (var m = new MemoryStream(Encoding.UTF8.GetBytes(json))) l = (Lancamento)new DataContractJsonSerializer(typeof(Lancamento)).ReadObject(m);
            Version nova, minha; if (l == null || l.draft || l.prerelease || l.assets == null || !Numero(l.tag_name, out nova) || !Numero(atual, out minha) || nova <= minha) return null;
            foreach (var a in l.assets)
            {
                if (a.name == null || !a.name.Equals("ThermoDeck-Instalador-" + Curta(nova) + ".exe", StringComparison.OrdinalIgnoreCase)) continue;
                string d = (a.digest ?? "").ToLowerInvariant(); if (!d.StartsWith("sha256:") || d.Length != 71) return null;
                if (a.browser_download_url == null || !a.browser_download_url.StartsWith(origem, StringComparison.OrdinalIgnoreCase)) return null;
                return new Nova { Versao = nova, Link = a.browser_download_url, Hash = d.Substring(7) };
            }
            return null;
        }

        static HttpWebResponse Pedir(string url)
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            var p = (HttpWebRequest)WebRequest.Create(url); p.UserAgent = "ThermoDeck"; p.Timeout = p.ReadWriteTimeout = 20000; return (HttpWebResponse)p.GetResponse();
        }

        public static Nova Procurar(string atual)
        {
            try { using (var r = Pedir(Consulta)) using (var s = new StreamReader(r.GetResponseStream(), Encoding.UTF8)) return Ler(s.ReadToEnd(), atual, Origem); }
            catch (WebException e) { var r = e.Response as HttpWebResponse; if (r != null && r.StatusCode == HttpStatusCode.NotFound) return null; throw; } // nada publicado ainda
        }

        // Baixa, confere e devolve o caminho. Qualquer diferenca apaga o arquivo e para.
        public static string Baixar(Nova n, string pasta)
        {
            string f = Path.Combine(pasta, Arquivo); bool ok = false;
            try
            {
                using (var h = SHA256.Create())
                {
                    using (var r = Pedir(n.Link)) using (var de = r.GetResponseStream()) using (var para = File.Create(f))
                    {
                        var b = new byte[65536]; int q; long soma = 0;
                        while ((q = de.Read(b, 0, b.Length)) > 0) { soma += q; if (soma > Maximo) throw new InvalidDataException("arquivo grande demais"); para.Write(b, 0, q); h.TransformBlock(b, 0, q, null, 0); }
                        h.TransformFinalBlock(b, 0, 0);
                    }
                    if (BitConverter.ToString(h.Hash).Replace("-", "").ToLowerInvariant() != n.Hash) throw new InvalidDataException("arquivo diferente do publicado");
                }
                Version v; if (!Numero(FileVersionInfo.GetVersionInfo(f).FileVersion, out v) || v != n.Versao) throw new InvalidDataException("versao do arquivo diferente da publicada");
                ok = true; return f;
            }
            finally { if (!ok) try { File.Delete(f); } catch (Exception) { } }
        }

        // O instalador fecha o programa do jeito normal, troca os arquivos e abre de novo
        public static void Instalar(string arquivo, string pasta, bool painel)
        {
            Process.Start(new ProcessStartInfo(arquivo, "/silencioso /atualizar" + (painel ? " /painel" : "") + " /pasta=\"" + pasta.TrimEnd('\\') + "\"") { UseShellExecute = false, WorkingDirectory = Environment.SystemDirectory }).Dispose();
        }
    }
}
