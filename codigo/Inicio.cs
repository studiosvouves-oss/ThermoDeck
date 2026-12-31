using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Security;
using System.Security.Principal;

namespace ThermoDeck
{
    // Iniciar com o Windows. Programa que pede administrador nao abre pela lista comum de inicializacao:
    // usa uma tarefa do Agendador, do proprio usuario, sem perguntar a cada vez.
    public static class Inicio
    {
        const string Nome = "ThermoDeck";
        static dynamic Pasta() { dynamic s = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service")); s.Connect(Type.Missing, Type.Missing, Type.Missing, Type.Missing); return s.GetFolder("\\"); }
        // Programa que a tarefa abre; null se nao houver tarefa
        public static string Alvo()
        {
            try { string x = Pasta().GetTask(Nome).Xml; var d = new System.Xml.XmlDocument(); d.LoadXml(x); var n = d.GetElementsByTagName("Command"); return n.Count == 0 ? "" : n[0].InnerText.Trim('"'); }
            catch (FileNotFoundException) { return null; } catch (COMException) { return null; }
        }
        public static void Ligar(string exe)
        {
            string eu = WindowsIdentity.GetCurrent().User.Value;
            // vale na bateria, sem prazo para encerrar e com prioridade normal (o padrao do Agendador e o contrario)
            Pasta().RegisterTask(Nome, "<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\"><RegistrationInfo><Author>Vouves</Author><Description>ThermoDeck</Description></RegistrationInfo>" +
                "<Triggers><LogonTrigger><Enabled>true</Enabled><UserId>" + eu + "</UserId><Delay>PT3S</Delay></LogonTrigger></Triggers><Principals><Principal id=\"Author\"><UserId>" + eu + "</UserId><LogonType>InteractiveToken</LogonType><RunLevel>HighestAvailable</RunLevel></Principal></Principals>" +
                "<Settings><MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy><DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries><StopIfGoingOnBatteries>false</StopIfGoingOnBatteries><ExecutionTimeLimit>PT0S</ExecutionTimeLimit><Priority>5</Priority></Settings>" +
                "<Actions Context=\"Author\"><Exec><Command>" + SecurityElement.Escape(exe) + "</Command><Arguments>--inicio</Arguments><WorkingDirectory>" + SecurityElement.Escape(Path.GetDirectoryName(exe)) + "</WorkingDirectory></Exec></Actions></Task>", 6, null, null, 3, null);
        }
        public static void Desligar() { if (Alvo() != null) Pasta().DeleteTask(Nome, 0); }
    }
}
