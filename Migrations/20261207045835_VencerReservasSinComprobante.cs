using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ChachaWilka.Migrations
{
    /// <inheritdoc />
    public partial class VencerReservasSinComprobante : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ReservaHasta",
                table: "pedidos",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_pedidos_Situacion_ReservaHasta",
                table: "pedidos",
                columns: new[] { "Situacion", "ReservaHasta" },
                filter: "[ReservaHasta] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_pedidos_Situacion_ReservaHasta",
                table: "pedidos");

            migrationBuilder.DropColumn(
                name: "ReservaHasta",
                table: "pedidos");
        }
    }
}
