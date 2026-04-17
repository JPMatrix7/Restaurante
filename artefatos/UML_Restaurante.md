# Diagrama UML de Classes — Sistema de Gestão de Restaurante

Diagrama em notação Mermaid (renderizável no GitHub/VS Code com extensão Mermaid).

```mermaid
classDiagram
    %% ===================== USUÁRIOS =====================
    class ApplicationUser {
        +string Id
        +string UserName
        +string Email
        +string NomeCompleto
        +string Telefone
    }

    class PerfilCliente {
        +int Id
        +string UsuarioId
        +DateTime? DataNascimento
        +string Cpf
        +string PreferenciasAlimentares
        +bool AceitaPromocoes
    }

    class EnderecoCliente {
        +int Id
        +string ClienteId
        +string Logradouro
        +bool Principal
    }

    ApplicationUser "1" -- "1" PerfilCliente : possui
    ApplicationUser "1" -- "*" EnderecoCliente : cadastra
    ApplicationUser "1" -- "*" Pedido : faz
    ApplicationUser "1" -- "*" ReservaMesa : reserva

    %% ===================== CARDÁPIO =====================
    class ItemCardapio {
        +int Id
        +string Nome
        +string Descricao
        +decimal Preco
        +Turno Turno
        +CategoriaPrato Categoria
        +bool PratoDoDia
        +bool Ativo
    }

    class Ingrediente {
        +int Id
        +string Nome
        +string Descricao
        +bool Alergeno
    }

    class SugestaoChefe {
        +int Id
        +DateTime Data
        +Turno Turno
        +int ItemCardapioId
    }

    ItemCardapio "*" -- "*" Ingrediente : compõe
    SugestaoChefe "*" -- "1" ItemCardapio : destaca

    %% ===================== PEDIDO =====================
    class Pedido {
        +int Id
        +string ClienteId
        +Turno Turno
        +TipoPedido Tipo
        +DateTime CriadoEm
        +decimal Subtotal
        +decimal Desconto
        +decimal TaxaEntrega
        +decimal Total
        +StatusPedido Status
    }

    class ItemPedido {
        +int Id
        +int PedidoId
        +int ItemCardapioId
        +int Quantidade
        +decimal PrecoUnitario
        +bool EraPratoDoDia
    }

    Pedido "1" -- "*" ItemPedido
    ItemPedido "*" -- "1" ItemCardapio
    Pedido "*" -- "1" ApplicationUser

    %% ===================== HERANÇA ATENDIMENTO =====================
    class Atendimento {
        <<abstract>>
        +int Id
        +int PedidoId
        +string DescricaoResumo*
        +decimal CalcularCobranca(subtotal)*
    }

    class AtendimentoPresencial {
        +int? MesaId
        +CalcularCobranca() : 0
    }

    class AtendimentoDeliveryProprio {
        +string EnderecoEntrega
        +decimal TaxaFixa
        +string ModalidadeDescricao
        +CalcularCobranca() : TaxaFixa
    }

    class AtendimentoDeliveryAplicativo {
        +string EnderecoEntrega
        +int AplicativoParceiroId
        +decimal ComissaoPercentual
        +decimal TaxaFixa
        +CalcularCobranca() : TaxaFixa + subtotal*Comissao
    }

    Atendimento <|-- AtendimentoPresencial
    Atendimento <|-- AtendimentoDeliveryProprio
    Atendimento <|-- AtendimentoDeliveryAplicativo

    Pedido "1" -- "1" Atendimento : detalha

    %% ===================== PARCEIROS DE DELIVERY =====================
    class AplicativoParceiro {
        +int Id
        +string Nome
        +decimal Comissao
        +decimal TaxaFixa
        +bool Ativo
    }

    class TaxaDelivery {
        +int Id
        +string Modalidade
        +Turno Turno
        +decimal Valor
        +bool Ativa
    }

    AplicativoParceiro "1" -- "*" AtendimentoDeliveryAplicativo

    %% ===================== MESAS / RESERVAS =====================
    class Mesa {
        +int Id
        +int Numero
        +int Capacidade
        +bool Ativa
    }

    class ReservaMesa {
        +int Id
        +int MesaId
        +string ClienteId
        +DateTime DataHora
        +DateTime DataReserva
        +int QuantidadePessoas
        +Turno Turno
        +StatusReserva Status
        +string CodigoConfirmacao
        +string ObservacaoGestor
    }

    class ConfiguracaoReserva {
        +int Id
        +int AntecedenciaMinimaMinutos
        +int HorarioInicioMinutos
        +int HorarioFimMinutos
    }

    AtendimentoPresencial "*" -- "0..1" Mesa
    ReservaMesa "*" -- "1" Mesa
    ReservaMesa "*" -- "1" ApplicationUser

    %% ===================== ENUMS =====================
    class Turno {
        <<enumeration>>
        Almoco
        Jantar
    }
    class TipoPedido {
        <<enumeration>>
        Local
        Delivery
        DeliveryAplicativo
    }
    class StatusPedido {
        <<enumeration>>
        Pendente
        Preparando
        Pronto
        Entregue
        Cancelado
    }
    class StatusReserva {
        <<enumeration>>
        Pendente
        Confirmada
        Recusada
        Cancelada
    }
    class CategoriaPrato {
        <<enumeration>>
        Bovina
        Aves
        Peixes
        Vegetariano
    }
```

---

## Relacionamentos exigidos (checklist)

| Tipo | Relação | Multiplicidade | Implementação |
|------|---------|----------------|---------------|
| **Herança** | `Atendimento` → `Presencial`, `DeliveryProprio`, `DeliveryAplicativo` | — | TPH com discriminador `TipoAtendimento` |
| **1–1** | `ApplicationUser` ↔ `PerfilCliente` | 1:1 | FK única em `PerfilCliente.UsuarioId` |
| **1–1** | `Pedido` ↔ `Atendimento` | 1:1 | FK única em `Atendimento.PedidoId` |
| **1–N** | `ApplicationUser` → `EnderecoCliente` | 1:N | FK `EnderecoCliente.ClienteId` |
| **1–N** | `ApplicationUser` → `ReservaMesa` | 1:N | FK `ReservaMesa.ClienteId` |
| **1–N** | `AplicativoParceiro` → `AtendimentoDeliveryAplicativo` | 1:N | FK `AtendimentoDeliveryAplicativo.AplicativoParceiroId` |
| **N–N** | `Pedido` ↔ `ItemCardapio` | N:N c/ payload | Via tabela `ItemPedido` |
| **N–N** | `ItemCardapio` ↔ `Ingrediente` | N:N pura | Via tabela de junção `ItemCardapioIngrediente` |

---

## Hierarquia polimórfica — foco OO

```mermaid
classDiagram
    class Atendimento {
        <<abstract>>
        +int Id
        +int PedidoId
        +string DescricaoResumo*
        +CalcularCobranca(subtotal) decimal*
    }

    class AtendimentoPresencial {
        +int? MesaId
        +DescricaoResumo : "Presencial"
        +CalcularCobranca() : 0
    }

    class AtendimentoDeliveryProprio {
        +string EnderecoEntrega
        +decimal TaxaFixa
        +string ModalidadeDescricao
        +CalcularCobranca() : TaxaFixa
    }

    class AtendimentoDeliveryAplicativo {
        +string EnderecoEntrega
        +int AplicativoParceiroId
        +decimal ComissaoPercentual
        +decimal TaxaFixa
        +CalcularCobranca() : TaxaFixa + subtotal * ComissaoPercentual
    }

    Atendimento <|-- AtendimentoPresencial
    Atendimento <|-- AtendimentoDeliveryProprio
    Atendimento <|-- AtendimentoDeliveryAplicativo
```

**Contrato polimórfico** — cada subclasse sobrescreve:
- `DescricaoResumo` → texto para UI
- `CalcularCobranca(subtotal)` → soma paga além do subtotal, variando por tipo
