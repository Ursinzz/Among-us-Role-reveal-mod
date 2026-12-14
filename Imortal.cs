using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace RevelarFuncoes
{
    // Quando voce morre com o imortal ligado, o mod deixa o kill acontecer
    // (corpo no chao para os outros) e te revive no seu jogo.
    public static class ModoVivo
    {
        private const float Atraso = 2.5f;            // segundos ate reviver
        private const float FlashDur = 1.2f;          // duracao do clarao verde
        private const float PopDur = 0.8f;            // duracao do "pulo" do boneco
        private const float NomeDur = 7f;             // quanto tempo o texto fica no nome

        private static object _roleOriginal;          // funcao que voce tinha em vida
        private static float _proxLeitura;
        private static float _reviverEm;
        private static bool _pendente;
        private static string _matador = "Alguem";

        // animacao na sua tela
        private static float _flashFim;
        private static bool _flashAtivo;
        private static float _popFim;
        private static bool _popAtivo;
        private static Vector3 _escalaOriginal = Vector3.one;

        // texto no nome (so o dono da sala consegue mudar o nome para todos)
        private static string _nomeOriginal;
        private static bool _nomeAlterado;
        private static float _nomeVoltaEm;

        private const BindingFlags Todos = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        public static void Agendar(string matador)
        {
            _matador = string.IsNullOrEmpty(matador) ? "Alguem" : matador;
            _reviverEm = Time.time + Atraso;
            _pendente = true;
            Plugin.Logger.LogInfo("Imortal: voce foi morto por " + _matador + ", revivendo em " + Atraso + "s");
        }

        public static void Tick()
        {
            try
            {
                var eu = PlayerControl.LocalPlayer;
                if (eu == null || eu.Data == null) return;

                Animar(eu);
                TickNome(eu);

                if (!eu.Data.IsDead)
                {
                    // vivo: guarda a funcao, o nome e o tamanho originais (1 vez por segundo)
                    if (Time.time >= _proxLeitura)
                    {
                        _proxLeitura = Time.time + 1f;
                        var r = eu.Data.Role;
                        if (r != null)
                        {
                            var tipo = Ler(r, "Role");
                            if (tipo != null) _roleOriginal = tipo;
                        }
                        if (!_nomeAlterado && !string.IsNullOrEmpty(eu.Data.PlayerName))
                            _nomeOriginal = eu.Data.PlayerName;
                        if (!_popAtivo) _escalaOriginal = eu.transform.localScale;
                    }
                    return;
                }

                if (!_pendente || Time.time < _reviverEm) return;
                _pendente = false;
                if (!Plugin.Imortal) return;
                Reviver(eu);
            }
            catch (Exception e)
            {
                Plugin.Logger.LogWarning("Imortal Tick erro: " + e.Message);
            }
        }

        private static void Reviver(PlayerControl eu)
        {
            Plugin.Logger.LogInfo("Imortal: reviver agora");

            // 1) marca como vivo (se o dono, isso pode sincronizar com os outros)
            Escrever(eu.Data, "IsDead", false);

            // 2) funcao de reviver do proprio jogo (volta a colisao, visual, botoes)
            Chamar(eu, "Revive");

            // 3) devolve a funcao que voce tinha (sai do papel de fantasma)
            if (_roleOriginal != null) Chamar(eu, "RpcSetRole", _roleOriginal, false);

            // 4) tenta sincronizar com os outros jogadores (so o dono consegue)
            Chamar(eu.Data, "MarkDirty");

            // 5) efeitos na sua tela
            _flashFim = Time.time + FlashDur;
            _flashAtivo = true;
            _popFim = Time.time + PopDur;
            _popAtivo = true;
            Avisar(_matador + " te matou, mas voce voltou!");

            // 6) texto "um fantasma voltou a vida" no seu nome, para todos (so o dono)
            bool dono = AmongUsClient.Instance != null && AmongUsClient.Instance.AmHost;
            if (dono && !string.IsNullOrEmpty(_nomeOriginal) && !_nomeAlterado)
            {
                string novo = "<color=#7CFF8A><size=70%>Um fantasma voltou a vida!</size></color>\n" + _nomeOriginal;
                Chamar(eu, "RpcSetName", novo);
                _nomeAlterado = true;
                _nomeVoltaEm = Time.time + NomeDur;
            }
        }

        // ---- animacao na sua tela ----
        private static void Animar(PlayerControl eu)
        {
            float t = Time.time;

            // clarao verde que some devagar
            if (_flashAtivo)
            {
                var fs = Ler(HudManager.Instance, "FullScreen") as SpriteRenderer;
                if (fs != null)
                {
                    if (t < _flashFim)
                    {
                        float k = (_flashFim - t) / FlashDur;   // 1 -> 0
                        fs.gameObject.SetActive(true);
                        fs.enabled = true;
                        fs.color = new Color(0.4f, 1f, 0.5f, 0.55f * k);
                    }
                    else
                    {
                        fs.color = new Color(0f, 0f, 0f, 0f);
                        fs.enabled = false;
                        _flashAtivo = false;
                    }
                }
                else _flashAtivo = false;
            }

            // boneco "pula" de tamanho e volta ao normal
            if (_popAtivo)
            {
                if (t < _popFim)
                {
                    float k = (_popFim - t) / PopDur;           // 1 -> 0
                    float esc = 1f + 0.5f * Mathf.Sin(k * Mathf.PI);
                    eu.transform.localScale = _escalaOriginal * esc;
                }
                else
                {
                    eu.transform.localScale = _escalaOriginal;
                    _popAtivo = false;
                }
            }
        }

        // volta o nome normal depois de alguns segundos
        private static void TickNome(PlayerControl eu)
        {
            if (_nomeAlterado && Time.time >= _nomeVoltaEm)
            {
                _nomeAlterado = false;
                if (!string.IsNullOrEmpty(_nomeOriginal)) Chamar(eu, "RpcSetName", _nomeOriginal);
            }
        }

        // ---- ajudantes por reflexao (nao quebram o build se o nome mudar) ----
        private static object Ler(object alvo, string nome)
        {
            try
            {
                if (alvo == null) return null;
                var t = alvo.GetType();
                var p = t.GetProperty(nome, Todos);
                if (p != null) return p.GetValue(alvo);
                var f = t.GetField(nome, Todos);
                if (f != null) return f.GetValue(alvo);
            }
            catch { }
            return null;
        }

        private static void Escrever(object alvo, string nome, object valor)
        {
            try
            {
                var t = alvo.GetType();
                var p = t.GetProperty(nome, Todos);
                if (p != null && p.CanWrite) { p.SetValue(alvo, valor); return; }
                var f = t.GetField(nome, Todos);
                if (f != null) { f.SetValue(alvo, valor); return; }
                Plugin.Logger.LogWarning("Imortal: nao achei " + nome);
            }
            catch (Exception e) { Plugin.Logger.LogWarning("Imortal: erro ao escrever " + nome + ": " + e.Message); }
        }

        private static void Chamar(object alvo, string nome, params object[] args)
        {
            try
            {
                foreach (var m in alvo.GetType().GetMethods(Todos))
                {
                    if (m.Name != nome) continue;
                    var ps = m.GetParameters();
                    if (ps.Length > args.Length) continue;
                    var usar = new object[ps.Length];
                    for (int i = 0; i < ps.Length; i++) usar[i] = args[i];
                    m.Invoke(alvo, usar);
                    Plugin.Logger.LogInfo("Imortal: chamou " + nome + " (" + ps.Length + " parametros)");
                    return;
                }
                Plugin.Logger.LogWarning("Imortal: nao achei o metodo " + nome);
            }
            catch (Exception e)
            {
                Plugin.Logger.LogWarning("Imortal: erro em " + nome + ": " + (e.InnerException != null ? e.InnerException.Message : e.Message));
            }
        }

        private static void Avisar(string texto)
        {
            try
            {
                var hud = HudManager.Instance;
                if (hud != null)
                {
                    var notificador = Ler(hud, "Notifier");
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

    // Detecta quando VOCE e morto (a execucao da morte; nao bloqueia nada)
    [HarmonyPatch]
    public static class DetectarMorte
    {
        public static bool Prepare() { return Metodos().Count > 0; }

        private static List<MethodBase> Metodos()
        {
            var lista = new List<MethodBase>();
            var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            foreach (var m in typeof(PlayerControl).GetMethods(flags))
                if (m.Name == "MurderPlayer") lista.Add(m);
            return lista;
        }

        public static IEnumerable<MethodBase> TargetMethods() { return Metodos(); }

        public static void Postfix(PlayerControl __instance, object[] __args)
        {
            try
            {
                if (!Plugin.Imortal) return;
                foreach (var a in __args)
                {
                    var alvo = a as PlayerControl;
                    if (alvo != null && alvo.AmOwner)
                    {
                        string quem = (__instance != null && __instance.Data != null) ? __instance.Data.PlayerName : "Alguem";
                        ModoVivo.Agendar(quem);
                    }
                }
            }
            catch { }
        }
    }

    // Roda o reviver e as animacoes a cada quadro
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
    public static class ModoVivoTick
    {
        public static void Postfix() { ModoVivo.Tick(); }
    }
}
