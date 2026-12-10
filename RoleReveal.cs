using HarmonyLib;
using UnityEngine;

namespace RevelarFuncoes
{
    public static class Cores
    {
        public static readonly Color Azul = new Color(0.25f, 0.55f, 1f, 1f);
        public static readonly Color Vermelho = new Color(1f, 0.1f, 0.1f, 1f);
    }

    // Nome em cima do boneco (durante a partida)
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.FixedUpdate))]
    public static class NomeNoMapa
    {
        public static void Postfix(PlayerControl __instance)
        {
            try
            {
                if (ShipStatus.Instance == null) return;      // so durante a partida
                var info = __instance.Data;
                if (info == null || info.Disconnected) return;
                var role = info.Role;
                if (role == null) return;
                var texto = __instance.cosmetics != null ? __instance.cosmetics.nameText : null;
                if (texto == null) return;

                string novo = "<size=70%>" + role.NiceName + "</size>\n" + info.PlayerName;
                if (texto.text != novo) texto.text = novo;
                texto.color = role.IsImpostor ? Cores.Vermelho : Cores.Azul;
            }
            catch { }
        }
    }

    // Nomes na tela de reuniao / votacao
    [HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.Update))]
    public static class NomeNaReuniao
    {
        public static void Postfix(MeetingHud __instance)
        {
            try
            {
                foreach (var pva in __instance.playerStates)
                {
                    if (pva == null || pva.NameText == null) continue;
                    var info = GameData.Instance.GetPlayerById(pva.TargetPlayerId);
                    if (info == null || info.Role == null) continue;

                    string novo = "<size=60%>" + info.Role.NiceName + "</size>\n" + info.PlayerName;
                    if (pva.NameText.text != novo) pva.NameText.text = novo;
                    pva.NameText.color = info.Role.IsImpostor ? Cores.Vermelho : Cores.Azul;
                }
            }
            catch { }
        }
    }
}
