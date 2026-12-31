using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using WF = System.Windows.Forms;

namespace ThermoDeck
{
    // Janela Sobre e atualizacao
    public static partial class Programa
    {
        static Window sob; static Atualiza.Nova nova; static bool ocupado; static string recado = ""; static DateTime ultimaCheia = DateTime.MinValue, ultimaBusca = DateTime.MinValue;
        static string Tentada { get { return System.IO.Path.Combine(Pasta, "atualizacao.txt"); } }
        static T So<T>(string n) where T : class { return sob.FindName(n) as T; }

        static void JanelaSobre()
        {
            So<Image>("SobreLogo").Source = Marca.Imagem(3, false, false, 72); So<TextBlock>("SobreVersao").Text = Lingua.F("Versão {0}", Versao);
            Op<Button>("AbrirSobre").Click += delegate { AbrirSobre(); };
            So<Button>("Site").Click += delegate { try { Process.Start(Atualiza.Pagina); } catch (Exception e) { Registrar(e); } };
            So<Button>("Procurar").Click += async delegate { if (nova != null) await Atualizar(); else await Buscar(true); };
            Peca<Button>("Novidade").Click += async delegate { await Atualizar(); };
            MostrarSobre();
        }

        static void AbrirSobre() { if (!jan.IsVisible) Abrir(); MostrarSobre(); AbrirJanelinha(sob); }

        static void MostrarSobre()
        {
            So<TextBlock>("SobreVersao").Text = Lingua.F("Versão {0}", Versao);
            So<TextBlock>("SobreEstado").Text = recado != "" ? Lingua.T(recado) : nova != null ? Lingua.F("Versão {0} disponível", nova.Nome) : Lingua.T(Opcoes.Atualizar ? "Procura sozinho por versão nova" : "Atualização automática desligada");
            So<TextBlock>("ProcurarTexto").Text = Lingua.T(nova != null ? "Atualizar" : "Procurar"); So<Button>("Procurar").IsEnabled = !ocupado;
            var b = Peca<Button>("Novidade"); b.Visibility = nova != null ? Visibility.Visible : Visibility.Collapsed; b.IsEnabled = !ocupado; Peca<TextBlock>("Aviso").MaxWidth = nova != null ? 190 : 345;
            if (nova != null) Peca<TextBlock>("NovidadeTexto").Text = Lingua.F("Atualizar para {0}", nova.Nome);
        }

        static async Task Buscar(bool pediu)
        {
            if (ocupado || saindo) return; ocupado = true; if (pediu) recado = "Procurando..."; MostrarSobre();
            try { nova = await Task.Run(() => Atualiza.Procurar(Versao)); recado = pediu && nova == null ? "Você já tem a versão mais nova" : ""; }
            catch (Exception e) { recado = pediu ? "O GitHub não respondeu. Tente mais tarde." : ""; if (!(e is System.Net.WebException)) Registrar(e); }
            ocupado = false; if (!saindo) MostrarSobre();
        }

        static async Task Atualizar()
        {
            if (ocupado || saindo || nova == null) return; ocupado = true; recado = "Baixando..."; MostrarSobre(); bool painel = jan.IsVisible; var n = nova;
            try
            {
                try { File.WriteAllText(Tentada, n.Nome); } catch (Exception) { }
                string f = await Task.Run(() => Atualiza.Baixar(n, Pasta)); if (saindo) return; Atualiza.Instalar(f, Pasta, painel);
                recado = "Instalando..."; MostrarSobre(); await Task.Delay(30000); // o instalador fecha este programa antes disso
                recado = "Não deu para atualizar. Tente de novo.";
            }
            catch (Exception e) { Registrar(e); recado = "Não deu para atualizar. Tente de novo."; }
            ocupado = false; if (!saindo) MostrarSobre();
        }

        // Procura ao abrir e a cada 6 horas. Instala sozinho so com o painel fora de uso e sem jogo em tela cheia nos ultimos 10 minutos,
        // e tenta cada versao uma vez so: se falhar, fica o botao.
        static void LigarAtualizacao()
        {
            int volta = 0; var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(20) };
            t.Tick += async delegate
            {
                if (volta++ == 0) Task.Run(() => { try { File.Delete(System.IO.Path.Combine(Pasta, Atualiza.Arquivo)); } catch (Exception) { } }).ToString();
                int pid; bool nossa; if (Frente.Cheia(out pid, out nossa)) ultimaCheia = DateTime.Now;
                if (!Opcoes.Atualizar || ocupado || saindo) return;
                bool livre = (DateTime.Now - ultimaCheia).TotalMinutes > 10;
                if (livre && nova == null && (DateTime.Now - ultimaBusca).TotalHours > 6) { ultimaBusca = DateTime.Now; await Buscar(false); }
                if (nova == null || !livre || EmUso || ocupado) return;
                string antes = ""; try { antes = File.ReadAllText(Tentada).Trim(); } catch (Exception) { }
                if (antes != nova.Nome) await Atualizar();
            };
            t.Start();
        }

        static void ContarAtualizacao() { avisouBandeja = true; bandeja.ShowBalloonTip(5000, NomeApp, Lingua.F("Atualizado para a versão {0}", Versao), WF.ToolTipIcon.Info); }
    }
}
