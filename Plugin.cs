using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;

namespace RevelarFuncoes
{
    [BepInPlugin(Id, "Revelar Funcoes", "1.0.0")]
    [BepInProcess("Among Us.exe")]
    public class Plugin : BasePlugin
    {
        public const string Id = "com.privado.revelarfuncoes";

        public static bool Imortal;                 // liga/desliga pelo botao
        public static ConfigEntry<float> BotaoX;    // posicao do botao (arquivo .cfg)
        public static ConfigEntry<float> BotaoY;

        public override void Load()
        {
            BotaoX = Config.Bind("Botao", "PosicaoX", 1.0f, "Distancia da borda direita da tela");
            BotaoY = Config.Bind("Botao", "PosicaoY", 3.2f, "Distancia da borda de baixo da tela");

            Harmony.CreateAndPatchAll(typeof(Plugin).Assembly, Id);
            Log.LogInfo("Revelar Funcoes carregado.");
        }
    }
}
