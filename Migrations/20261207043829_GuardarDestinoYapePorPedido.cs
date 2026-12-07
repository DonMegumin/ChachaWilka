using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ChachaWilka.Migrations
{
    /// <inheritdoc />
    public partial class GuardarDestinoYapePorPedido : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "TitularYapeDestino",
                table: "pedidos",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "YapeDestino",
                table: "pedidos",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TitularYapeDestino",
                table: "pedidos");

            migrationBuilder.DropColumn(
                name: "YapeDestino",
                table: "pedidos");
        }
    }
}
