using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace RevelarFuncoes
{
    // O dono da sala (host) e quem valida os kills.
    // Com o modo imortal ligado, qualquer kill contra voce e recusado.
    [HarmonyPatch]
    public static class BloquearKill
    {
        // Protege todas as versoes dos metodos de kill que existirem neste jogo
        public static IEnumerable<MethodBase> TargetMethods()
        {
            var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            foreach (var m in typeof(PlayerControl).GetMethods(flags))
            {
                if (m.Name == "CheckMurder" || m.Name == "RpcMurderPlayer")
                {
                    Plugin.Logger.LogInfo("Imortal: protegendo " + m.Name + " (" + m.GetParameters().Length + " parametros)");
                    yield return m;
                }
            }
        }

        public static bool Prefix(object[] __args)
        {
            if (!Plugin.Imortal) return true;
            if (AmongUsClient.Instance == null || !AmongUsClient.Instance.AmHost) return true;

            foreach (var a in __args)
            {
                var alvo = a as PlayerControl;
                if (alvo != null && alvo.AmOwner)
                {
                    Plugin.Logger.LogInfo("Imortal: kill bloqueado");
                    return false; // kill cancelado
                }
            }
            return true;
        }
    }
}
