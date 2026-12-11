using System.Reflection;

namespace RevelarFuncoes
{
    // Le campos/propriedades pelo nome, mesmo quando sao protegidos
    public static class Refl
    {
        private const BindingFlags Todos = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        public static object Get(object alvo, string nome)
        {
            if (alvo == null) return null;
            try
            {
                var t = alvo.GetType();
                var p = t.GetProperty(nome, Todos);
                if (p != null) return p.GetValue(alvo);
                var f = t.GetField(nome, Todos);
                if (f != null) return f.GetValue(alvo);
            }
            catch { }
            return null;
        }

        public static T Get<T>(object alvo, string nome) where T : class
        {
            return Get(alvo, nome) as T;
        }
    }
}
