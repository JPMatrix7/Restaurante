namespace Restaurante.Models;

public enum Turno
{
    Almoco = 1,
    Jantar = 2
}

public enum TipoPedido
{
    Local = 1,
    Delivery = 2,
    DeliveryAplicativo = 3
}

public enum StatusPedido
{
    Pendente = 1,
    Preparando = 2,
    Pronto = 5,
    Entregue = 3,
    Cancelado = 4
}

public enum StatusReserva
{
    Pendente = 1,
    Confirmada = 2,
    Recusada = 3,
    Cancelada = 4
}

public enum CategoriaPrato
{
    Bovina = 1,
    Aves = 2,
    Peixes = 3,
    Vegetariano = 4
}
