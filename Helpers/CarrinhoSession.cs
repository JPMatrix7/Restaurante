using System.Text.Json;

namespace Restaurante.Helpers;

public static class CarrinhoSession
{
    private const string Key = "CarrinhoItens";

    public static Dictionary<int, int> Obter(this ISession session)
    {
        var raw = session.GetString(Key);
        if (string.IsNullOrEmpty(raw)) return new();
        return JsonSerializer.Deserialize<Dictionary<int, int>>(raw) ?? new();
    }

    public static void Salvar(this ISession session, Dictionary<int, int> carrinho)
    {
        session.SetString(Key, JsonSerializer.Serialize(carrinho));
    }

    public static void Adicionar(this ISession session, int itemId, int quantidade = 1)
    {
        var c = session.Obter();
        c[itemId] = c.TryGetValue(itemId, out var atual) ? atual + quantidade : quantidade;
        if (c[itemId] < 1) c.Remove(itemId);
        session.Salvar(c);
    }

    public static void DefinirQuantidade(this ISession session, int itemId, int quantidade)
    {
        var c = session.Obter();
        if (quantidade < 1) c.Remove(itemId);
        else c[itemId] = quantidade;
        session.Salvar(c);
    }

    public static void Remover(this ISession session, int itemId)
    {
        var c = session.Obter();
        c.Remove(itemId);
        session.Salvar(c);
    }

    public static void Limpar(this ISession session) => session.Remove(Key);

    public static int Total(this ISession session) => session.Obter().Values.Sum();
}
