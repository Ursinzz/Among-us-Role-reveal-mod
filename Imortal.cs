using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace RevelarFuncoes
{
    internal static class Achar
    {
        public const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        public static List<MethodBase> Metodos(Func<string, bool> filtro)
        {
            var lista = new List<MethodBase>();
            foreach (var m in typeof(PlayerControl).GetMethods(Flags))
                if (filtro(m.Name)) lista.Add(m);
            return lista;
        }
    }

    // Bloqueia o kill ANTES de a ordem ser enviada aos outros jogadores.
    [HarmonyPatch]
    public static class BloquearKill
    {
        private static long _ultimoAviso;

        public static bool Prepare() { return Achar.Metodos(n => n == "CheckMurder" || n == "RpcMurderPlayer").Count > 0; }

        public static IEnumerable<MethodBase> TargetMethods()
        {
            foreach (var m in Achar.Metodos(n => n == "CheckMurder" || n == "RpcMurderPlayer"))
            {
                Plugin.Logger.LogInfo("Imortal: bloqueando " + m.Name + " (" + m.GetParameters().Length + " parametros)");
                yield return m;
            }
        }

        public static bool Prefix(PlayerControl __instance, MethodBase __originalMethod, object[] __args)
        {
            try
            {
                bool dono = AmongUsClient.Instance != null && AmongUsClient.Instance.AmHost;
                bool euAlvo = false;
                foreach (var a in __args)
                {
                    var alvo = a as PlayerControl;
                    if (alvo != null && alvo.AmOwner) euAlvo = true;
                }
                if (!euAlvo) return true;

                bool bloquear = Plugin.Imortal && dono;
                Plugin.Logger.LogInfo("Imortal: " + __originalMethod.Name + " | imortal=" + Plugin.Imortal
                    + " | dono=" + dono + " | bloqueado=" + bloquear);
                if (!bloquear) return true;

                long agora = Environment.TickCount64;
                if (agora - _ultimoAviso > 1500)
                {
                    _ultimoAviso = agora;
                    string quem = "Alguem";
                    if (__instance != null && __instance.Data != null) quem = __instance.Data.PlayerName;
                    Avisar(quem + " tentou te matar!");
                }
                return false;
            }
            catch (Exception e)
            {
                Plugin.Logger.LogWarning("Imortal erro: " + e.Message);
                return true;
            }
        }

        private static void Avisar(string texto)
        {
            try
            {
                var hud = HudManager.Instance;
                if (hud != null)
                {
                    var notificador = Refl.Get(hud, "Notifier");
                    if (notificador != null)
                    {
                        var metodo = notificador.GetType().GetMethod("AddDisconnectMessage");
                        if (metodo != null) { metodo.Invoke(notificador, new object[] { texto }); return; }
                    }
                }
            }
            catch { }
            Plugin.Logger.LogInfo("AVISO: " + texto);
        }
    }

    // Apenas OBSERVA a execucao da morte. Se aparecer no log, o kill escapou.
    [HarmonyPatch]
    public static class ObservarMorte
    {
        public static bool Prepare() { return Achar.Metodos(n => n == "MurderPlayer").Count > 0; }

        public static IEnumerable<MethodBase> TargetMethods()
        {
            foreach (var m in Achar.Metodos(n => n == "MurderPlayer")) yield return m;
        }

        public static void Prefix(PlayerControl __instance, object[] __args)
        {
            try
            {
                foreach (var a in __args)
                {
                    var alvo = a as PlayerControl;
                    if (alvo != null && alvo.AmOwner)
                    {
                        string quem = (__instance != null && __instance.Data != null) ? __instance.Data.PlayerName : "?";
                        Plugin.Logger.LogInfo("Imortal: MurderPlayer EXECUTOU contra voce | matador=" + quem
                            + " | imortal=" + Plugin.Imortal
                            + " | dono=" + (AmongUsClient.Instance != null && AmongUsClient.Instance.AmHost));
                        var pilha = Environment.StackTrace.Split('\n');
                        for (int i = 0; i < pilha.Length && i < 10; i++)
                            Plugin.Logger.LogInfo("Imortal pilha: " + pilha[i].Trim());
                    }
                }
            }
            catch { }
        }
    }

    // Registra as ordens de rede (RPC) que chegam relacionadas a morte
    [HarmonyPatch]
    public static class ObservarRpc
    {
        public static bool Prepare() { return Achar.Metodos(n => n == "HandleRpc").Count > 0; }

        public static IEnumerable<MethodBase> TargetMethods()
        {
            foreach (var m in Achar.Metodos(n => n == "HandleRpc")) yield return m;
        }

        public static void Prefix(PlayerControl __instance, object[] __args)
        {
            try
            {
                if (__args == null || __args.Length == 0) return;
                int id = Convert.ToInt32(__args[0]);
                string nome = Enum.ToObject(typeof(RpcCalls), id).ToString();
                if (nome.Contains("Murder") || nome.Contains("Exile") || nome.Contains("SetRole") || nome.Contains("Protect"))
                {
                    string de = (__instance != null && __instance.Data != null) ? __instance.Data.PlayerName : "?";
                    Plugin.Logger.LogInfo("Imortal RPC: " + nome + " | jogador=" + de
                        + " | imortal=" + Plugin.Imortal
                        + " | dono=" + (AmongUsClient.Instance != null && AmongUsClient.Instance.AmHost));
                }
            }
            catch { }
        }
    }
}
