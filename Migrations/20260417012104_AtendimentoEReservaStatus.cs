using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Restaurante.Migrations
{
    /// <inheritdoc />
    public partial class AtendimentoEReservaStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Reservas_MesaId",
                table: "Reservas");

            migrationBuilder.DropColumn(
                name: "Cancelada",
                table: "Reservas");

            migrationBuilder.RenameColumn(
                name: "HorarioInicioHoras",
                table: "ConfiguracoesReserva",
                newName: "HorarioInicioMinutos");

            migrationBuilder.RenameColumn(
                name: "HorarioFimHoras",
                table: "ConfiguracoesReserva",
                newName: "HorarioFimMinutos");

            migrationBuilder.RenameColumn(
                name: "AntecedenciaMinimaHoras",
                table: "ConfiguracoesReserva",
                newName: "AntecedenciaMinimaMinutos");

            migrationBuilder.AddColumn<DateTime>(
                name: "DataReserva",
                table: "Reservas",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<string>(
                name: "ObservacaoGestor",
                table: "Reservas",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Status",
                table: "Reservas",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "AplicativosParceiros",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nome = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Comissao = table.Column<decimal>(type: "decimal(5,4)", nullable: false),
                    TaxaFixa = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                    Ativo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AplicativosParceiros", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Atendimentos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PedidoId = table.Column<int>(type: "int", nullable: false),
                    TipoAtendimento = table.Column<string>(type: "nvarchar(21)", maxLength: 21, nullable: false),
                    EnderecoEntrega = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    AplicativoParceiroId = table.Column<int>(type: "int", nullable: true),
                    ComissaoPercentual = table.Column<decimal>(type: "decimal(5,4)", nullable: true),
                    TaxaFixa = table.Column<decimal>(type: "decimal(10,2)", nullable: true),
                    AtendimentoDeliveryProprio_EnderecoEntrega = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    AtendimentoDeliveryProprio_TaxaFixa = table.Column<decimal>(type: "decimal(10,2)", nullable: true),
                    ModalidadeDescricao = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    MesaId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Atendimentos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Atendimentos_AplicativosParceiros_AplicativoParceiroId",
                        column: x => x.AplicativoParceiroId,
                        principalTable: "AplicativosParceiros",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Atendimentos_Mesas_MesaId",
                        column: x => x.MesaId,
                        principalTable: "Mesas",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Atendimentos_Pedidos_PedidoId",
                        column: x => x.PedidoId,
                        principalTable: "Pedidos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Reservas_MesaId_DataReserva",
                table: "Reservas",
                columns: new[] { "MesaId", "DataReserva" },
                unique: true,
                filter: "[Status] IN (1, 2)");

            migrationBuilder.CreateIndex(
                name: "IX_Atendimentos_AplicativoParceiroId",
                table: "Atendimentos",
                column: "AplicativoParceiroId");

            migrationBuilder.CreateIndex(
                name: "IX_Atendimentos_MesaId",
                table: "Atendimentos",
                column: "MesaId");

            migrationBuilder.CreateIndex(
                name: "IX_Atendimentos_PedidoId",
                table: "Atendimentos",
                column: "PedidoId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Atendimentos");

            migrationBuilder.DropTable(
                name: "AplicativosParceiros");

            migrationBuilder.DropIndex(
                name: "IX_Reservas_MesaId_DataReserva",
                table: "Reservas");

            migrationBuilder.DropColumn(
                name: "DataReserva",
                table: "Reservas");

            migrationBuilder.DropColumn(
                name: "ObservacaoGestor",
                table: "Reservas");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "Reservas");

            migrationBuilder.RenameColumn(
                name: "HorarioInicioMinutos",
                table: "ConfiguracoesReserva",
                newName: "HorarioInicioHoras");

            migrationBuilder.RenameColumn(
                name: "HorarioFimMinutos",
                table: "ConfiguracoesReserva",
                newName: "HorarioFimHoras");

            migrationBuilder.RenameColumn(
                name: "AntecedenciaMinimaMinutos",
                table: "ConfiguracoesReserva",
                newName: "AntecedenciaMinimaHoras");

            migrationBuilder.AddColumn<bool>(
                name: "Cancelada",
                table: "Reservas",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "IX_Reservas_MesaId",
                table: "Reservas",
                column: "MesaId");
        }
    }
}
