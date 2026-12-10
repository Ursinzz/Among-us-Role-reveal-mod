using System;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace RevelarFuncoes
{
    public static class BotaoImortal
    {
        private static ActionButton _botao;
        private static string _ultimoTexto = "";
        private static bool _ultimoEstado;
        private static bool _primeiraVez = true;

        public static void Criar(HudManager hud)
        {
            // Clona o botao de kill: fica com o mesmo estilo dos botoes do jogo
            _botao = UnityEngine.Object.Instantiate(hud.KillButton, hud.KillButton.transform.parent);
            _botao.name = "BotaoImortal";
            _botao.graphic.sprite = Icone.Escudo;

            var traducao = _botao.buttonLabelText.GetComponent<TextTranslatorTMP>();
            if (traducao != null) UnityEngine.Object.Destroy(traducao);

            var passivo = _botao.GetComponent<PassiveButton>();
            passivo.OnClick = new Button.ButtonClickedEvent();
            passivo.OnClick.AddListener((UnityAction)Alternar);

            var pos = _botao.GetComponent<AspectPosition>();
            if (pos != null)
            {
                pos.Alignment = AspectPosition.EdgeAlignments.RightBottom;
                pos.DistanceFromEdge = new Vector3(Plugin.BotaoX.Value, Plugin.BotaoY.Value, pos.DistanceFromEdge.z);
                pos.AdjustPosition();
            }

            _botao.SetCoolDown(0f, 1f);
            _ultimoTexto = "";
            _primeiraVez = true;
            _botao.gameObject.SetActive(false);
        }

        private static void Alternar()
        {
            if (AmongUsClient.Instance == null || !AmongUsClient.Instance.AmHost) return;
            Plugin.Imortal = !Plugin.Imortal;
        }

        public static void Atualizar(HudManager hud)
        {
            if (_botao == null) return;
            try
            {
                var eu = PlayerControl.LocalPlayer;
                bool mostrar = eu != null && eu.Data != null && !eu.Data.IsDead
                               && ShipStatus.Instance != null && MeetingHud.Instance == null
                               && hud.ReportButton != null && hud.ReportButton.isActiveAndEnabled;

                if (_botao.gameObject.activeSelf != mostrar) _botao.gameObject.SetActive(mostrar);
                if (!mostrar) return;

                bool host = AmongUsClient.Instance != null && AmongUsClient.Instance.AmHost;
                string texto = !host ? "SO DONO" : (Plugin.Imortal ? "IMORTAL\nON" : "IMORTAL\nOFF");

                if (_primeiraVez || texto != _ultimoTexto || Plugin.Imortal != _ultimoEstado)
                {
                    _botao.buttonLabelText.text = texto;
                    _botao.graphic.color = Plugin.Imortal && host
                        ? new Color(0.35f, 1f, 0.45f, 1f)
                        : new Color(1f, 1f, 1f, host ? 1f : 0.45f);
                    _ultimoTexto = texto;
                    _ultimoEstado = Plugin.Imortal;
                    _primeiraVez = false;
                }
            }
            catch { }
        }
    }

    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Start))]
    public static class HudStart
    {
        public static void Postfix(HudManager __instance) => BotaoImortal.Criar(__instance);
    }

    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    public static class HudUpdate
    {
        public static void Postfix(HudManager __instance) => BotaoImortal.Atualizar(__instance);
    }
}
