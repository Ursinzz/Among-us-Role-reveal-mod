using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace RevelarFuncoes
{
    [HarmonyPatch]
    public static class BloquearKill
    {
        private static long _ultimoAviso;

        // Intercepta todo metodo do PlayerControl que tenha "Murder" no nome
        // (decisao, envio e execucao do kill)
        public static IEnumerable<MethodBase> TargetMethods()
        {
            var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            foreach (var m in typeof(PlayerControl).GetMethods(flags))
            {
                if (m.Name.Contains("Murder"))
                {
                    Plugin.Logger.LogInfo("Imortal: monitorando " + m.Name + " (" + m.GetParameters().Length + " parametros)");
                    yield return m;
                }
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
                if (!euAlvo) return true; // kill contra outra pessoa: segue normal

                bool bloquear = Plugin.Imortal && dono;
                Plugin.Logger.LogInfo("Imortal: " + __originalMethod.Name
                    + " | imortal=" + Plugin.Imortal
                    + " | dono=" + dono
                    + " | bloqueado=" + bloquear);

                if (!bloquear) return true;

                // Aviso na tela (no maximo 1 a cada 1,5 segundo)
                long agora = Environment.TickCount64;
                if (agora - _ultimoAviso > 1500)
                {
                    _ultimoAviso = agora;
                    string quem = "Alguem";
                    if (__instance != null && __instance.Data != null) quem = __instance.Data.PlayerName;
                    Avisar(quem + " tentou te matar!");
                }

                return false; // kill cancelado: voce continua vivo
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
                        if (metodo != null)
                        {
                            metodo.Invoke(notificador, new object[] { texto });
                            return;
                        }
                    }
                }
            }
            catch { }
            Plugin.Logger.LogInfo("AVISO: " + texto);
        }
    }
}
