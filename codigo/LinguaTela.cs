using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace ThermoDeck
{
    // Guarda o texto original de cada peca das janelas para trocar de idioma sem reabrir o programa
    public static class LinguaTela
    {
        static readonly List<Action> trocas = new List<Action>();
        public static readonly HashSet<string> SemTraducao = new HashSet<string>(); // para o teste
        static void Por(string s, Action<string> poe) { if (string.IsNullOrWhiteSpace(s)) return; if (!Lingua.Conhece(s)) { SemTraducao.Add(s); return; } trocas.Add(() => poe(Lingua.T(s))); }
        public static void Preparar(Window w) { Por(w.Title, s => w.Title = s); Andar(w); Aplicar(); }
        public static void Aplicar() { foreach (var a in trocas) a(); }
        static void Andar(DependencyObject o)
        {
            var e = o as FrameworkElement;
            if (e != null)
            {
                Por(e.ToolTip as string, s => e.ToolTip = s); Por(AutomationProperties.GetName(e), s => AutomationProperties.SetName(e, s));
                var t = e as TextBlock; if (t != null) Por(t.Text, s => t.Text = s); var c = e as ContentControl; if (c != null) Por(c.Content as string, s => c.Content = s);
            }
            foreach (object f in LogicalTreeHelper.GetChildren(o)) { var d = f as DependencyObject; if (d != null) Andar(d); }
        }
    }
}
