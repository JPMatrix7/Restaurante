using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Restaurante.Helpers;
using Restaurante.Models;

namespace Restaurante.Data;

public static class DbInitializer
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userMgr = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleMgr = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DbInitializer");

        // Aguarda o SQL Server ficar pronto (especialmente útil quando sobe via Docker)
        await WaitForDatabaseAsync(db, logger);

        // Se RESET_DATABASE_ON_STARTUP=true no .env, dropa e recria o banco do zero.
        // Isso garante que os dados padrão (seed) estejam sempre íntegros.
        var resetDb = string.Equals(
            Environment.GetEnvironmentVariable("RESET_DATABASE_ON_STARTUP"),
            "true",
            StringComparison.OrdinalIgnoreCase);

        if (resetDb)
        {
            logger.LogWarning("RESET_DATABASE_ON_STARTUP=true — recriando o banco do zero.");
            await db.Database.EnsureDeletedAsync();
        }

        await db.Database.MigrateAsync();

        await SeedRolesAsync(roleMgr);
        var gestor = await SeedGestorAsync(userMgr);
        var cliente = await SeedClienteAsync(userMgr);
        var maria = await SeedClienteExtraAsync(userMgr,
            "maria@email.com", "Cliente@123", "Maria Oliveira", "(11)99876-5432");
        var pedro = await SeedClienteExtraAsync(userMgr,
            "pedro@email.com", "Cliente@123", "Pedro Santos", "(21)98765-1234");

        await SeedConfiguracaoAsync(db);
        await SeedCardapioAsync(db);
        await SeedMesasAsync(db);
        await SeedTaxasAsync(db);
        await SeedAplicativosAsync(db);
        await SeedIngredientesAsync(db);
        await SeedSugestoesAsync(db);

        await SeedPerfilClienteAsync(db, cliente, "123.456.789-00", "Sem frutos do mar");
        await SeedPerfilClienteAsync(db, maria, "987.654.321-00", "Vegetariana");
        await SeedPerfilClienteAsync(db, pedro, "456.789.123-00", null);

        await SeedEnderecosAsync(db, cliente);
        await SeedEnderecosExtraAsync(db, maria,
            "Rua Haddock Lobo, 595 — Cerqueira César, São Paulo/SP");
        await SeedEnderecosExtraAsync(db, pedro,
            "Av. Atlântica, 500 — Copacabana, Rio de Janeiro/RJ");

        await SeedReservasAsync(db, cliente);
        await SeedPedidosAsync(db, new[] { cliente, maria, pedro });
    }

    private static async Task<ApplicationUser> SeedClienteExtraAsync(
        UserManager<ApplicationUser> userMgr,
        string email, string senha, string nome, string telefone)
    {
        var existente = await userMgr.FindByEmailAsync(email);
        if (existente != null) return existente;

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            NomeCompleto = nome,
            Telefone = telefone
        };
        var result = await userMgr.CreateAsync(user, senha);
        if (result.Succeeded)
            await userMgr.AddToRoleAsync(user, Roles.Cliente);
        return user;
    }

    private static async Task SeedEnderecosExtraAsync(
        ApplicationDbContext db, ApplicationUser cliente, string logradouro)
    {
        if (await db.EnderecoClientes.AnyAsync(e => e.ClienteId == cliente.Id)) return;
        db.EnderecoClientes.Add(new EnderecoCliente
        {
            ClienteId = cliente.Id,
            Logradouro = logradouro,
            Principal = true
        });
        await db.SaveChangesAsync();
    }

    private static async Task SeedIngredientesAsync(ApplicationDbContext db)
    {
        if (await db.Ingredientes.AnyAsync()) return;

        db.Ingredientes.AddRange(
            new Ingrediente { Nome = "Tomate", Descricao = "Tomate italiano fresco" },
            new Ingrediente { Nome = "Cebola" },
            new Ingrediente { Nome = "Alho" },
            new Ingrediente { Nome = "Queijo mussarela", Alergeno = true, Descricao = "Contém lactose" },
            new Ingrediente { Nome = "Queijo parmesão", Alergeno = true, Descricao = "Contém lactose" },
            new Ingrediente { Nome = "Arroz branco" },
            new Ingrediente { Nome = "Feijão preto" },
            new Ingrediente { Nome = "Manteiga", Alergeno = true, Descricao = "Contém lactose" },
            new Ingrediente { Nome = "Azeite extra virgem" },
            new Ingrediente { Nome = "Farinha de trigo", Alergeno = true, Descricao = "Contém glúten" },
            new Ingrediente { Nome = "Salmão", Alergeno = true, Descricao = "Peixe" },
            new Ingrediente { Nome = "Camarão", Alergeno = true, Descricao = "Crustáceo" },
            new Ingrediente { Nome = "Filé bovino" },
            new Ingrediente { Nome = "Frango" },
            new Ingrediente { Nome = "Leite de coco" },
            new Ingrediente { Nome = "Dendê" },
            new Ingrediente { Nome = "Coentro" },
            new Ingrediente { Nome = "Maracujá" },
            new Ingrediente { Nome = "Alecrim" },
            new Ingrediente { Nome = "Batata" }
        );
        await db.SaveChangesAsync();

        // Associa alguns itens do cardápio a ingredientes (N–N).
        var items = await db.ItensCardapio.ToListAsync();
        var ings = await db.Ingredientes.ToDictionaryAsync(i => i.Nome);

        async Task AssociarAsync(string nomeItem, params string[] nomesIngs)
        {
            var item = items.FirstOrDefault(x => x.Nome == nomeItem);
            if (item == null) return;
            var itemFull = await db.ItensCardapio.Include(i => i.Ingredientes).FirstAsync(i => i.Id == item.Id);
            foreach (var n in nomesIngs)
                if (ings.TryGetValue(n, out var ing)) itemFull.Ingredientes.Add(ing);
        }

        await AssociarAsync("Filé à Parmegiana", "Filé bovino", "Queijo mussarela", "Queijo parmesão", "Tomate", "Farinha de trigo", "Arroz branco", "Batata");
        await AssociarAsync("Feijoada Completa", "Feijão preto", "Arroz branco", "Alho", "Cebola");
        await AssociarAsync("Moqueca de Peixe", "Leite de coco", "Dendê", "Coentro", "Cebola", "Tomate");
        await AssociarAsync("Salmão Grelhado ao Maracujá", "Salmão", "Maracujá", "Azeite extra virgem");
        await AssociarAsync("Risoto de Camarão", "Camarão", "Arroz branco", "Alho", "Manteiga");
        await AssociarAsync("Cordeiro ao Alecrim", "Alecrim", "Batata", "Azeite extra virgem");
        await db.SaveChangesAsync();
    }

    private static async Task SeedSugestoesAsync(ApplicationDbContext db)
    {
        var hoje = DateTime.Today;
        if (await db.SugestoesChefe.AnyAsync(s => s.Data == hoje)) return;

        var pratoAlmoco = await db.ItensCardapio
            .FirstOrDefaultAsync(i => i.Turno == Turno.Almoco && i.PratoDoDia);
        var pratoJantar = await db.ItensCardapio
            .FirstOrDefaultAsync(i => i.Turno == Turno.Jantar && i.PratoDoDia);

        if (pratoAlmoco != null)
        {
            db.SugestoesChefe.Add(new SugestaoChefe
            {
                Data = hoje,
                Turno = Turno.Almoco,
                ItemCardapioId = pratoAlmoco.Id
            });
        }
        if (pratoJantar != null)
        {
            db.SugestoesChefe.Add(new SugestaoChefe
            {
                Data = hoje,
                Turno = Turno.Jantar,
                ItemCardapioId = pratoJantar.Id
            });
        }
        await db.SaveChangesAsync();
    }

    private static async Task SeedPerfilClienteAsync(
        ApplicationDbContext db, ApplicationUser cliente,
        string cpf, string? preferencias)
    {
        if (await db.PerfisCliente.AnyAsync(p => p.UsuarioId == cliente.Id)) return;
        db.PerfisCliente.Add(new PerfilCliente
        {
            UsuarioId = cliente.Id,
            DataNascimento = new DateTime(1990, 5, 20),
            Cpf = cpf,
            PreferenciasAlimentares = preferencias,
            AceitaPromocoes = true
        });
        await db.SaveChangesAsync();
    }

    private static async Task SeedAplicativosAsync(ApplicationDbContext db)
    {
        if (await db.AplicativosParceiros.AnyAsync()) return;

        db.AplicativosParceiros.AddRange(
            new AplicativoParceiro { Nome = "iFood", Comissao = 0.15m, TaxaFixa = 3.99m, Ativo = true },
            new AplicativoParceiro { Nome = "AppX", Comissao = 0.12m, TaxaFixa = 5.00m, Ativo = true },
            new AplicativoParceiro { Nome = "Rappi", Comissao = 0.18m, TaxaFixa = 4.50m, Ativo = true }
        );
        await db.SaveChangesAsync();
    }

    /// <summary>
    /// Aguarda o SQL Server aceitar conexões no banco 'master' antes de prosseguir.
    /// Usa um SqlConnection cru (sem EF) para não acumular retries e não depender
    /// do banco da aplicação existir ainda. Total máximo: ~80s.
    /// </summary>
    private static async Task WaitForDatabaseAsync(ApplicationDbContext db, ILogger logger)
    {
        var originalCs = db.Database.GetConnectionString()
            ?? throw new InvalidOperationException("Connection string não configurada.");

        // Conecta no 'master' para validar apenas disponibilidade do servidor.
        var builder = new SqlConnectionStringBuilder(originalCs)
        {
            InitialCatalog = "master",
            ConnectTimeout = 5
        };

        const int maxTentativas = 40;
        var delay = TimeSpan.FromSeconds(2);

        for (int tentativa = 1; tentativa <= maxTentativas; tentativa++)
        {
            try
            {
                await using var conn = new SqlConnection(builder.ConnectionString);
                await conn.OpenAsync();
                await conn.CloseAsync();
                logger.LogInformation("SQL Server disponível (tentativa {Tentativa}).", tentativa);
                return;
            }
            catch (Exception ex) when (tentativa < maxTentativas)
            {
                logger.LogInformation("Aguardando SQL Server... ({Tentativa}/{Max}) — {Msg}",
                    tentativa, maxTentativas, ex.GetType().Name);
                await Task.Delay(delay);
            }
        }

        throw new TimeoutException(
            $"SQL Server não ficou pronto após {maxTentativas * delay.TotalSeconds}s. " +
            "Verifique se o container está saudável: 'docker compose ps'.");
    }

    private static async Task SeedRolesAsync(RoleManager<IdentityRole> roleMgr)
    {
        foreach (var role in new[] { Roles.Gestor, Roles.Cliente })
        {
            if (!await roleMgr.RoleExistsAsync(role))
                await roleMgr.CreateAsync(new IdentityRole(role));
        }
    }

    private static async Task<ApplicationUser> SeedGestorAsync(UserManager<ApplicationUser> userMgr)
    {
        const string email = "gestor@restaurante.com";
        var user = await userMgr.FindByEmailAsync(email);
        if (user != null) return user;

        user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            NomeCompleto = "Gestor Padrão",
            Telefone = "(11)90000-0000"
        };
        var result = await userMgr.CreateAsync(user, "Gestor@123");
        if (result.Succeeded)
            await userMgr.AddToRoleAsync(user, Roles.Gestor);
        return user;
    }

    private static async Task<ApplicationUser> SeedClienteAsync(UserManager<ApplicationUser> userMgr)
    {
        const string email = "cliente@restaurante.com";
        var user = await userMgr.FindByEmailAsync(email);
        if (user != null) return user;

        user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            NomeCompleto = "João da Silva",
            Telefone = "(11)98765-4321"
        };
        var result = await userMgr.CreateAsync(user, "Cliente@123");
        if (result.Succeeded)
            await userMgr.AddToRoleAsync(user, Roles.Cliente);
        return user;
    }

    private static async Task SeedConfiguracaoAsync(ApplicationDbContext db)
    {
        if (await db.ConfiguracoesReserva.AnyAsync()) return;

        db.ConfiguracoesReserva.Add(new ConfiguracaoReserva
        {
            AntecedenciaMinimaMinutos = BusinessRules.AntecedenciaMinimaDefaultMinutos,
            HorarioInicioMinutos = BusinessRules.HorarioInicioReservaDefaultMinutos,
            HorarioFimMinutos = BusinessRules.HorarioFimReservaDefaultMinutos
        });
        await db.SaveChangesAsync();
    }

    private static async Task SeedCardapioAsync(ApplicationDbContext db)
    {
        if (await db.ItensCardapio.AnyAsync()) return;

        // ============ ALMOÇO (20 itens, 1 sugestão do chefe) ============
        var almoco = new List<ItemCardapio>
        {
            new() { Nome = "Filé à Parmegiana", Descricao = "Filé bovino empanado coberto com molho de tomate e queijo gratinado, acompanha arroz branco e fritas crocantes.", Preco = 48.90m, Turno = Turno.Almoco, Categoria = CategoriaPrato.Bovina, PratoDoDia = true },
            new() { Nome = "Feijoada Completa", Descricao = "Feijoada tradicional com linguiça, carne seca e bacon. Acompanha arroz, couve, farofa e laranja.", Preco = 42.00m, Turno = Turno.Almoco, Categoria = CategoriaPrato.Bovina },
            new() { Nome = "Picanha na Chapa", Descricao = "Fatias de picanha grelhadas no ponto desejado, acompanha arroz, vinagrete e farofa.", Preco = 65.00m, Turno = Turno.Almoco, Categoria = CategoriaPrato.Bovina },
            new() { Nome = "Moqueca de Peixe", Descricao = "Moqueca baiana de badejo no dendê com leite de coco, pimentões e coentro.", Preco = 55.00m, Turno = Turno.Almoco, Categoria = CategoriaPrato.Peixes },
            new() { Nome = "Escondidinho de Carne Seca", Descricao = "Purê de mandioca gratinado com recheio de carne seca desfiada refogada.", Preco = 38.00m, Turno = Turno.Almoco, Categoria = CategoriaPrato.Bovina },
            new() { Nome = "Strogonoff de Frango", Descricao = "Strogonoff cremoso de frango com champignons, acompanha arroz e batata palha.", Preco = 34.90m, Turno = Turno.Almoco, Categoria = CategoriaPrato.Aves },
            new() { Nome = "Galinhada com Paçoca", Descricao = "Arroz cremoso de galinha caipira com paçoca de carne seca ao lado.", Preco = 36.00m, Turno = Turno.Almoco, Categoria = CategoriaPrato.Aves },
            new() { Nome = "Bobó de Camarão", Descricao = "Creme de mandioca com camarões salteados no dendê, acompanha arroz branco.", Preco = 58.00m, Turno = Turno.Almoco, Categoria = CategoriaPrato.Peixes },
            new() { Nome = "Arroz Carreteiro", Descricao = "Arroz gaúcho tradicional com charque desfiado, linguiça calabresa e temperos.", Preco = 32.00m, Turno = Turno.Almoco, Categoria = CategoriaPrato.Bovina },
            new() { Nome = "Peixe Grelhado com Legumes", Descricao = "Tilápia grelhada com legumes assados e purê de batata baroa.", Preco = 44.00m, Turno = Turno.Almoco, Categoria = CategoriaPrato.Peixes },
            new() { Nome = "Lasanha à Bolonhesa", Descricao = "Lasanha italiana com molho bolonhesa, presunto, queijo mussarela e parmesão.", Preco = 36.50m, Turno = Turno.Almoco, Categoria = CategoriaPrato.Bovina },
            new() { Nome = "Frango à Passarinho", Descricao = "Pedaços de frango empanados e fritos, acompanha mandioca cozida e limão.", Preco = 28.00m, Turno = Turno.Almoco, Categoria = CategoriaPrato.Aves },
            new() { Nome = "Costela ao Barbecue", Descricao = "Costela bovina assada lentamente ao molho barbecue, com batatas rústicas.", Preco = 52.00m, Turno = Turno.Almoco, Categoria = CategoriaPrato.Bovina },
            new() { Nome = "Risoto de Camarão", Descricao = "Risoto de arroz arbóreo com camarões salteados no alho e azeite.", Preco = 54.00m, Turno = Turno.Almoco, Categoria = CategoriaPrato.Peixes },
            new() { Nome = "Salada Caesar com Frango", Descricao = "Mix de folhas, tiras de frango grelhado, parmesão, croutons e molho caesar.", Preco = 29.90m, Turno = Turno.Almoco, Categoria = CategoriaPrato.Aves },
            new() { Nome = "Baião de Dois", Descricao = "Arroz e feijão-de-corda com queijo coalho, carne seca e coentro.", Preco = 33.50m, Turno = Turno.Almoco, Categoria = CategoriaPrato.Bovina },
            new() { Nome = "Abobrinha Recheada Vegetariana", Descricao = "Abobrinhas assadas recheadas com quinoa, cogumelos e ervas frescas.", Preco = 32.00m, Turno = Turno.Almoco, Categoria = CategoriaPrato.Vegetariano },
            new() { Nome = "Contra Filé ao Molho Madeira", Descricao = "Contra filé grelhado com molho madeira e champignons, acompanha arroz e fritas.", Preco = 48.00m, Turno = Turno.Almoco, Categoria = CategoriaPrato.Bovina },
            new() { Nome = "Canja de Galinha", Descricao = "Canja caseira com frango desfiado, arroz e legumes no caldo aromático.", Preco = 22.00m, Turno = Turno.Almoco, Categoria = CategoriaPrato.Aves },
            new() { Nome = "Salada Mediterrânea", Descricao = "Mix de folhas verdes, grão-de-bico, tomate seco, azeitonas, pepino e queijo feta.", Preco = 28.00m, Turno = Turno.Almoco, Categoria = CategoriaPrato.Vegetariano },
        };

        // ============ JANTAR (20 itens, 1 sugestão do chefe) ============
        var jantar = new List<ItemCardapio>
        {
            new() { Nome = "Salmão Grelhado ao Maracujá", Descricao = "Filé de salmão grelhado com molho de maracujá e risoto de limão siciliano.", Preco = 72.00m, Turno = Turno.Jantar, Categoria = CategoriaPrato.Peixes, PratoDoDia = true },
            new() { Nome = "Filé Mignon ao Molho de Vinho", Descricao = "Medalhão de filé mignon ao molho de vinho tinto, acompanha batata gratin.", Preco = 78.00m, Turno = Turno.Jantar, Categoria = CategoriaPrato.Bovina },
            new() { Nome = "Risoto de Funghi", Descricao = "Risoto cremoso com mix de cogumelos frescos, parmesão e azeite trufado.", Preco = 56.00m, Turno = Turno.Jantar, Categoria = CategoriaPrato.Vegetariano },
            new() { Nome = "Polvo à Lagareiro", Descricao = "Polvo assado ao estilo português com batatas ao murro e azeite extra virgem.", Preco = 89.00m, Turno = Turno.Jantar, Categoria = CategoriaPrato.Peixes },
            new() { Nome = "Cordeiro ao Alecrim", Descricao = "Carré de cordeiro assado com ervas e alecrim, purê de batata doce e redução.", Preco = 82.00m, Turno = Turno.Jantar, Categoria = CategoriaPrato.Bovina },
            new() { Nome = "Bacalhau à Brás", Descricao = "Bacalhau desfiado com batata palha, ovos mexidos, cebola e azeitonas pretas.", Preco = 68.00m, Turno = Turno.Jantar, Categoria = CategoriaPrato.Peixes },
            new() { Nome = "Camarão ao Curry Tailandês", Descricao = "Camarões frescos em molho de curry vermelho com leite de coco e arroz jasmim.", Preco = 64.00m, Turno = Turno.Jantar, Categoria = CategoriaPrato.Peixes },
            new() { Nome = "Fettuccine Alfredo", Descricao = "Massa italiana com molho branco cremoso de parmesão e toque de noz-moscada.", Preco = 52.00m, Turno = Turno.Jantar, Categoria = CategoriaPrato.Vegetariano },
            new() { Nome = "Robalo ao Molho de Maracujá", Descricao = "Filé de robalo grelhado com molho agridoce de maracujá e purê de mandioquinha.", Preco = 74.00m, Turno = Turno.Jantar, Categoria = CategoriaPrato.Peixes },
            new() { Nome = "Steak Tartare", Descricao = "Carne crua temperada ao estilo francês com gema, alcaparras e torradas.", Preco = 58.00m, Turno = Turno.Jantar, Categoria = CategoriaPrato.Bovina },
            new() { Nome = "Tagliatelle com Trufas", Descricao = "Massa artesanal italiana com manteiga, lâminas de trufa negra e parmesão.", Preco = 68.00m, Turno = Turno.Jantar, Categoria = CategoriaPrato.Vegetariano },
            new() { Nome = "Lagosta Termidor", Descricao = "Cauda de lagosta gratinada com molho termidor, queijo e torradas.", Preco = 125.00m, Turno = Turno.Jantar, Categoria = CategoriaPrato.Peixes },
            new() { Nome = "Pato ao Molho de Laranja", Descricao = "Peito de pato confitado com molho agridoce de laranja e arroz de jasmim.", Preco = 78.00m, Turno = Turno.Jantar, Categoria = CategoriaPrato.Aves },
            new() { Nome = "Gnocchi ao Pesto", Descricao = "Gnocchi caseiro de batata ao molho pesto genovês com pinoli e parmesão.", Preco = 48.00m, Turno = Turno.Jantar, Categoria = CategoriaPrato.Vegetariano },
            new() { Nome = "Tilápia com Purê Roxo", Descricao = "Tilápia grelhada com purê de batata doce roxa e manteiga de sálvia.", Preco = 46.00m, Turno = Turno.Jantar, Categoria = CategoriaPrato.Peixes },
            new() { Nome = "Ossobuco à Milanesa", Descricao = "Músculo bovino cozido lentamente ao molho de tomate, acompanha risoto açafrão.", Preco = 85.00m, Turno = Turno.Jantar, Categoria = CategoriaPrato.Bovina },
            new() { Nome = "Fondue de Queijo (2 pessoas)", Descricao = "Fondue tradicional suíço com mix de queijos, pães e legumes para dois.", Preco = 95.00m, Turno = Turno.Jantar, Categoria = CategoriaPrato.Vegetariano },
            new() { Nome = "Carpaccio di Manzo", Descricao = "Finas fatias de filé mignon cru com rúcula, parmesão, alcaparras e azeite.", Preco = 42.00m, Turno = Turno.Jantar, Categoria = CategoriaPrato.Bovina },
            new() { Nome = "Frango Piccata", Descricao = "Peito de frango grelhado ao molho de limão, manteiga, alcaparras e vinho branco.", Preco = 54.00m, Turno = Turno.Jantar, Categoria = CategoriaPrato.Aves },
            new() { Nome = "Paella Valenciana", Descricao = "Paella espanhola com frutos do mar, frango, linguiça chouriço e açafrão.", Preco = 78.00m, Turno = Turno.Jantar, Categoria = CategoriaPrato.Peixes },
        };

        db.ItensCardapio.AddRange(almoco);
        db.ItensCardapio.AddRange(jantar);
        await db.SaveChangesAsync();
    }

    private static async Task SeedMesasAsync(ApplicationDbContext db)
    {
        if (await db.Mesas.AnyAsync()) return;

        db.Mesas.AddRange(
            new Mesa { Numero = 1, Capacidade = 2 },
            new Mesa { Numero = 2, Capacidade = 2 },
            new Mesa { Numero = 3, Capacidade = 4 },
            new Mesa { Numero = 4, Capacidade = 4 },
            new Mesa { Numero = 5, Capacidade = 4 },
            new Mesa { Numero = 6, Capacidade = 6 },
            new Mesa { Numero = 7, Capacidade = 6 },
            new Mesa { Numero = 8, Capacidade = 8 },
            new Mesa { Numero = 9, Capacidade = 10 },
            new Mesa { Numero = 10, Capacidade = 12 }
        );
        await db.SaveChangesAsync();
    }

    private static async Task SeedTaxasAsync(ApplicationDbContext db)
    {
        if (await db.TaxasDelivery.AnyAsync()) return;

        db.TaxasDelivery.AddRange(
            new TaxaDelivery { Modalidade = "Padrão", Turno = Turno.Almoco, Valor = 8.00m },
            new TaxaDelivery { Modalidade = "Padrão", Turno = Turno.Jantar, Valor = 10.00m },
            new TaxaDelivery { Modalidade = "Expresso (até 30 min)", Turno = Turno.Almoco, Valor = 15.00m },
            new TaxaDelivery { Modalidade = "Expresso (até 30 min)", Turno = Turno.Jantar, Valor = 18.00m },
            new TaxaDelivery { Modalidade = "Bairro vizinho", Turno = Turno.Almoco, Valor = 12.00m },
            new TaxaDelivery { Modalidade = "Bairro vizinho", Turno = Turno.Jantar, Valor = 14.00m }
        );
        await db.SaveChangesAsync();
    }

    private static async Task SeedEnderecosAsync(ApplicationDbContext db, ApplicationUser cliente)
    {
        if (await db.EnderecoClientes.AnyAsync(e => e.ClienteId == cliente.Id)) return;

        db.EnderecoClientes.AddRange(
            new EnderecoCliente
            {
                ClienteId = cliente.Id,
                Logradouro = "Rua das Flores, 123 — Centro, São Paulo/SP",
                Principal = true
            },
            new EnderecoCliente
            {
                ClienteId = cliente.Id,
                Logradouro = "Av. Paulista, 1000 — Bela Vista, São Paulo/SP",
                Principal = false
            }
        );
        await db.SaveChangesAsync();
    }

    private static async Task SeedReservasAsync(ApplicationDbContext db, ApplicationUser cliente)
    {
        if (await db.Reservas.AnyAsync(r => r.ClienteId == cliente.Id)) return;

        var mesas = await db.Mesas.OrderBy(m => m.Numero).ToListAsync();
        if (mesas.Count < 3) return;

        db.Reservas.AddRange(
            new ReservaMesa
            {
                MesaId = mesas[2].Id, // mesa 3
                ClienteId = cliente.Id,
                DataHora = DateTime.Today.AddDays(2).AddHours(19),
                QuantidadePessoas = 4,
                CriadaEm = DateTime.Now.AddDays(-1),
                CodigoConfirmacao = "ABCD2345"
            },
            new ReservaMesa
            {
                MesaId = mesas[0].Id, // mesa 1
                ClienteId = cliente.Id,
                DataHora = DateTime.Today.AddDays(-5).AddHours(20),
                QuantidadePessoas = 2,
                CriadaEm = DateTime.Now.AddDays(-10),
                CodigoConfirmacao = "EFGH6789"
            },
            new ReservaMesa
            {
                MesaId = mesas[5].Id, // mesa 6
                ClienteId = cliente.Id,
                DataHora = DateTime.Today.AddDays(-2).AddHours(21),
                QuantidadePessoas = 6,
                CriadaEm = DateTime.Now.AddDays(-8),
                Status = StatusReserva.Cancelada,
                CodigoConfirmacao = "JKLM4567"
            }
        );
        await db.SaveChangesAsync();
    }

    private static async Task SeedPedidosAsync(ApplicationDbContext db, ApplicationUser[] clientes)
    {
        if (await db.Pedidos.AnyAsync()) return;

        var itensAlmoco = await db.ItensCardapio.Where(i => i.Turno == Turno.Almoco && i.Ativo).ToListAsync();
        var itensJantar = await db.ItensCardapio.Where(i => i.Turno == Turno.Jantar && i.Ativo).ToListAsync();
        if (itensAlmoco.Count == 0 || itensJantar.Count == 0) return;

        var pratoAlmocoDia = itensAlmoco.FirstOrDefault(i => i.PratoDoDia);
        var pratoJantarDia = itensJantar.FirstOrDefault(i => i.PratoDoDia);

        var parceiros = await db.AplicativosParceiros.ToListAsync();
        var taxasProprio = await db.TaxasDelivery.ToListAsync();
        var enderecosPorCliente = await db.EnderecoClientes.ToListAsync();

        var rng = new Random(42);
        var pedidos = new List<Pedido>();

        for (int n = 1; n <= 22; n++)
        {
            var cliente = clientes[n % clientes.Length];
            var turno = n % 3 == 0 ? Turno.Almoco : Turno.Jantar;
            var itens = turno == Turno.Almoco ? itensAlmoco : itensJantar;
            var pratoDia = turno == Turno.Almoco ? pratoAlmocoDia : pratoJantarDia;

            var tipoRand = n % 3;
            var tipo = tipoRand switch
            {
                0 => TipoPedido.Local,
                1 => TipoPedido.Delivery,
                _ => TipoPedido.DeliveryAplicativo
            };

            var daysAgo = n % 30;
            var hora = turno == Turno.Almoco ? 12 + (n % 3) : 19 + (n % 3);
            var criadoEm = DateTime.Now.AddDays(-daysAgo).Date.AddHours(hora).AddMinutes(rng.Next(0, 60));

            var status = (n % 10) switch
            {
                0 => StatusPedido.Cancelado,
                1 => StatusPedido.Pendente,
                2 => StatusPedido.Preparando,
                3 => StatusPedido.Pronto,
                _ => StatusPedido.Entregue
            };

            var pedido = new Pedido
            {
                ClienteId = cliente.Id,
                Turno = turno,
                Tipo = tipo,
                CriadoEm = criadoEm,
                Status = status
            };

            var qtdItens = 1 + (n % 3);
            decimal subtotal = 0, desconto = 0;
            var usados = new HashSet<int>();
            for (int k = 0; k < qtdItens; k++)
            {
                var item = itens[rng.Next(itens.Count)];
                if (!usados.Add(item.Id)) continue;
                var qtd = 1 + (k % 2);
                var linha = item.Preco * qtd;
                var eraPratoDoDia = pratoDia != null && item.Id == pratoDia.Id && daysAgo == 0;
                if (eraPratoDoDia) desconto += linha * BusinessRules.DescontoPratoDoDia;
                subtotal += linha;

                pedido.Itens.Add(new ItemPedido
                {
                    ItemCardapioId = item.Id,
                    Quantidade = qtd,
                    PrecoUnitario = item.Preco,
                    EraPratoDoDia = eraPratoDoDia
                });
            }

            decimal taxa = 0;
            var enderecoCliente = enderecosPorCliente
                .Where(e => e.ClienteId == cliente.Id)
                .OrderByDescending(e => e.Principal)
                .FirstOrDefault()?.Logradouro;

            if (tipo == TipoPedido.Local)
            {
                pedido.Atendimento = new AtendimentoPresencial();
            }
            else if (tipo == TipoPedido.Delivery && taxasProprio.Any())
            {
                var t = taxasProprio.FirstOrDefault(x => x.Turno == turno) ?? taxasProprio.First();
                taxa = t.Valor;
                pedido.EnderecoEntrega = enderecoCliente;
                pedido.ModalidadeDelivery = t.Modalidade;
                pedido.TaxaEntrega = taxa;
                pedido.Atendimento = new AtendimentoDeliveryProprio
                {
                    EnderecoEntrega = enderecoCliente ?? "",
                    ModalidadeDescricao = t.Modalidade,
                    TaxaFixa = taxa
                };
            }
            else if (parceiros.Any())
            {
                var app = parceiros[n % parceiros.Count];
                var comissaoValor = subtotal * app.Comissao;
                taxa = app.TaxaFixa + comissaoValor;
                pedido.EnderecoEntrega = enderecoCliente;
                pedido.ModalidadeDelivery = app.Nome;
                pedido.TaxaEntrega = taxa;
                pedido.Atendimento = new AtendimentoDeliveryAplicativo
                {
                    EnderecoEntrega = enderecoCliente ?? "",
                    AplicativoParceiroId = app.Id,
                    ComissaoPercentual = app.Comissao,
                    TaxaFixa = app.TaxaFixa
                };
            }
            else
            {
                pedido.Atendimento = new AtendimentoPresencial();
            }

            pedido.Subtotal = subtotal;
            pedido.Desconto = desconto;
            pedido.Total = subtotal - desconto + taxa;

            pedidos.Add(pedido);
        }

        db.Pedidos.AddRange(pedidos);
        await db.SaveChangesAsync();
    }
}
