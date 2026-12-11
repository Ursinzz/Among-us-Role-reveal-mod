using System;
using System.Collections.Generic;
using System.Text;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace RevelarFuncoes
{
    public static class Cores
    {
        public static readonly Color Azul = new Color(0.25f, 0.55f, 1f, 1f);
        public static readonly Color Vermelho = new Color(1f, 0.1f, 0.1f, 1f);
    }

    // Acha o texto do nome de um jogador (com cache para nao pesar)
    public static class AchaNome
    {
        private static readonly Dictionary<int, TMP_Text> Cache = new Dictionary<int, TMP_Text>();
        private static bool _avisou;

        public static TMP_Text De(PlayerControl jogador)
        {
            int id = jogador.GetInstanceID();
            TMP_Text t;
            if (Cache.TryGetValue(id, out t) && t != null) return t;

            t = Refl.Get<TMP_Text>(jogador.cosmetics, "nameText");
            if (t == null)
            {
                foreach (var c in jogador.GetComponentsInChildren<TextMeshPro>(true))
                {
                    if (c != null && c.gameObject.name.Contains("NameText")) { t = c; break; }
                }
            }

            if (t == null && !_avisou)
            {
                _avisou = true;
                var sb = new StringBuilder("Nao achei o texto do nome. Textos do jogador: ");
                foreach (var c in jogador.GetComponentsInChildren<TextMeshPro>(true))
                    if (c != null) sb.Append(c.gameObject.name).Append(" | ");
                Plugin.Logger.LogWarning(sb.ToString());
            }

            if (t != null) Cache[id] = t;
            return t;
        }
    }

    // Nome em cima do boneco (durante a partida)
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    public static class NomeNoMapa
    {
        public static void Postfix()
        {
            try
            {
                if (ShipStatus.Instance == null) return;      // so durante a partida

                foreach (var jogador in PlayerControl.AllPlayerControls)
                {
                    if (jogador == null) continue;
                    var info = jogador.Data;
                    if (info == null || info.Disconnected) continue;
                    var role = info.Role;
                    if (role == null) continue;
                    var texto = AchaNome.De(jogador);
                    if (texto == null) continue;

                    string novo = "<size=70%>" + role.NiceName + "</size>\n" + info.PlayerName;
                    if (texto.text != novo) texto.text = novo;
                    texto.color = role.IsImpostor ? Cores.Vermelho : Cores.Azul;
                }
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
                foreach (var pva in __instance.GetComponentsInChildren<PlayerVoteArea>(true))
                {
                    if (pva == null) continue;
                    var nomeTxt = Refl.Get<TMP_Text>(pva, "NameText");
                    object idObj = Refl.Get(pva, "TargetPlayerId");
                    if (nomeTxt == null || idObj == null) continue;
                    int alvo = Convert.ToInt32(idObj);

                    foreach (var jogador in PlayerControl.AllPlayerControls)
                    {
                        if (jogador == null) continue;
                        object pid = Refl.Get(jogador, "PlayerId");
                        if (pid == null || Convert.ToInt32(pid) != alvo) continue;

                        var info = jogador.Data;
                        if (info == null || info.Role == null) break;

                        string novo = "<size=60%>" + info.Role.NiceName + "</size>\n" + info.PlayerName;
                        if (nomeTxt.text != novo) nomeTxt.text = novo;
                        nomeTxt.color = info.Role.IsImpostor ? Cores.Vermelho : Cores.Azul;
                        break;
                    }
                }
            }
            catch { }
        }
    }
}
