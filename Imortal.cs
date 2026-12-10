using HarmonyLib;

namespace RevelarFuncoes
{
    // O dono da sala (host) e quem valida os kills.
    // Com o modo imortal ligado, qualquer kill contra voce e recusado.
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.CheckMurder))]
    public static class BloquearKill
    {
        public static bool Prefix(PlayerControl target)
        {
            if (Plugin.Imortal
                && AmongUsClient.Instance != null && AmongUsClient.Instance.AmHost
                && target != null && target.AmOwner)
            {
                return false; // kill cancelado
            }
            return true;
        }
    }
}
