# DER — Modelo Entidade-Relacionamento

Modelo relacional das tabelas físicas do sistema (SQL Server), em notação Mermaid.

```mermaid
erDiagram
    AspNetUsers ||--o| PerfilCliente : "1..1"
    AspNetUsers ||--o{ EnderecoCliente : "1..N"
    AspNetUsers ||--o{ Pedido : "1..N"
    AspNetUsers ||--o{ ReservaMesa : "1..N"

    Pedido ||--|| Atendimento : "1..1 TPH"
    Pedido ||--o{ ItemPedido : "1..N"
    ItemPedido }o--|| ItemCardapio : "N..1"

    ItemCardapio }o--o{ Ingrediente : "N..N (ItemCardapioIngrediente)"
    SugestaoChefe }o--|| ItemCardapio : "N..1"

    Atendimento ||--o| Mesa : "0..1 (presencial)"
    Atendimento }o--o| AplicativoParceiro : "N..1 (app)"
    AplicativoParceiro ||--o{ Atendimento : "1..N"

    Mesa ||--o{ ReservaMesa : "1..N"

    AspNetUsers {
        nvarchar Id PK
        nvarchar UserName
        nvarchar Email
        nvarchar NomeCompleto
        nvarchar Telefone
        bit EmailConfirmed
        nvarchar PasswordHash
    }

    PerfilCliente {
        int Id PK
        nvarchar UsuarioId FK "UNIQUE"
        datetime DataNascimento
        nvarchar Cpf
        nvarchar PreferenciasAlimentares
        bit AceitaPromocoes
        datetime CriadoEm
    }

    EnderecoCliente {
        int Id PK
        nvarchar ClienteId FK
        nvarchar Logradouro
        bit Principal
    }

    ItemCardapio {
        int Id PK
        nvarchar Nome
        nvarchar Descricao
        decimal Preco "10,2"
        int Turno "enum"
        int Categoria "enum"
        bit PratoDoDia
        bit Ativo
    }

    Ingrediente {
        int Id PK
        nvarchar Nome
        nvarchar Descricao
        bit Alergeno
    }

    ItemCardapioIngrediente {
        int ItemCardapioId FK
        int IngredienteId FK
    }

    SugestaoChefe {
        int Id PK
        date Data
        int Turno "enum"
        int ItemCardapioId FK
        datetime CriadaEm
    }

    Pedido {
        int Id PK
        nvarchar ClienteId FK
        int Turno "enum"
        int Tipo "enum"
        datetime CriadoEm
        nvarchar EnderecoEntrega
        nvarchar ModalidadeDelivery
        decimal TaxaEntrega "10,2"
        decimal Subtotal "10,2"
        decimal Desconto "10,2"
        decimal Total "10,2"
        int Status "enum"
    }

    ItemPedido {
        int Id PK
        int PedidoId FK
        int ItemCardapioId FK
        int Quantidade
        decimal PrecoUnitario "10,2"
        bit EraPratoDoDia
    }

    Atendimento {
        int Id PK
        int PedidoId FK "UNIQUE"
        nvarchar TipoAtendimento "discriminador TPH"
        int MesaId FK "nullable"
        nvarchar EnderecoEntrega "nullable"
        decimal TaxaFixa "10,2 nullable"
        nvarchar ModalidadeDescricao "nullable"
        int AplicativoParceiroId FK "nullable"
        decimal ComissaoPercentual "5,4 nullable"
    }

    AplicativoParceiro {
        int Id PK
        nvarchar Nome
        decimal Comissao "5,4"
        decimal TaxaFixa "10,2"
        bit Ativo
    }

    TaxaDelivery {
        int Id PK
        nvarchar Modalidade
        int Turno "enum"
        decimal Valor "10,2"
        bit Ativa
    }

    Mesa {
        int Id PK
        int Numero UK
        int Capacidade
        bit Ativa
    }

    ReservaMesa {
        int Id PK
        int MesaId FK
        nvarchar ClienteId FK
        datetime DataHora
        date DataReserva
        int QuantidadePessoas
        int Turno "enum"
        int Status "enum"
        nvarchar CodigoConfirmacao
        nvarchar ObservacaoGestor
        datetime CriadaEm
    }

    ConfiguracaoReserva {
        int Id PK
        int AntecedenciaMinimaMinutos
        int HorarioInicioMinutos
        int HorarioFimMinutos
    }
```

---

## Índices e restrições

| Tabela | Índice / Restrição | Propósito |
|--------|--------------------|-----------|
| `Mesa` | `UNIQUE(Numero)` | Não permite mesas com mesmo número |
| `PerfilCliente` | `UNIQUE(UsuarioId)` | Garante relação 1–1 com `AspNetUsers` |
| `SugestaoChefe` | `UNIQUE(Data, Turno)` | Regra: 1 sugestão por turno por dia |
| `ReservaMesa` | `UNIQUE(MesaId, DataReserva) WHERE Status IN (1,2)` | Regra: 1 reserva ativa por mesa por noite |
| `Atendimento` | `UNIQUE(PedidoId)` | Garante 1–1 com `Pedido` |
| `ItemCardapioIngrediente` | PK composta `(ItemCardapioId, IngredienteId)` | Tabela de junção N–N |

---

## Heranca TPH — tabela `Atendimento`

Uma única tabela armazena todas as subclasses, distinguidas pela coluna `TipoAtendimento`:

| Valor | Colunas preenchidas | Representa |
|-------|--------------------|------------|
| `Presencial` | `MesaId` (opcional) | `AtendimentoPresencial` |
| `DeliveryProprio` | `EnderecoEntrega`, `TaxaFixa`, `ModalidadeDescricao` | `AtendimentoDeliveryProprio` |
| `DeliveryAplicativo` | `EnderecoEntrega`, `TaxaFixa`, `ComissaoPercentual`, `AplicativoParceiroId` | `AtendimentoDeliveryAplicativo` |

Colunas não-utilizadas ficam `NULL` na linha — é o custo/benefício do padrão TPH.

---

## Delete behaviors

| Relação | OnDelete | Motivo |
|---------|----------|--------|
| `Pedido` → `Atendimento` | Cascade | O atendimento pertence ao pedido |
| `ApplicationUser` → `PerfilCliente` | Cascade | Excluir usuário remove perfil |
| `ApplicationUser` → `EnderecoCliente` | Cascade | Endereços são do usuário |
| `Mesa` → `ReservaMesa` | Restrict | Protege histórico de reservas |
| `AplicativoParceiro` → `Atendimento` | Restrict | Protege histórico financeiro |
| `ItemCardapio` → `SugestaoChefe` | Restrict | Protege histórico de sugestões |

---

## Tipos de dados (convenções SQL Server)

- Monetário: `decimal(10,2)` — até 99.999.999,99
- Comissão percentual: `decimal(5,4)` — armazena 0,0000 a 0,9999 (0% a 99,99%)
- Identificadores: `int IDENTITY` (autoincremento)
- Ids do Identity: `nvarchar(450)` (GUIDs como string)
- Datas sem hora: `date`
- Datas com hora: `datetime2`
