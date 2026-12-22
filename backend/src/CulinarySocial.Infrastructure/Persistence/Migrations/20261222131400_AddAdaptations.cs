using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CulinarySocial.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAdaptations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RecipeAdaptations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    RecipeId = table.Column<Guid>(type: "uuid", nullable: false),
                    BaseRecipeVersion = table.Column<int>(type: "integer", nullable: false),
                    BaseServings = table.Column<int>(type: "integer", nullable: false),
                    Title = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Servings = table.Column<int>(type: "integer", nullable: false),
                    Notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecipeAdaptations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RecipeAdaptations_Recipes_RecipeId",
                        column: x => x.RecipeId,
                        principalTable: "Recipes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_RecipeAdaptations_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AdaptationReplacements",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AdaptationId = table.Column<Guid>(type: "uuid", nullable: false),
                    OriginalRecipeIngredientId = table.Column<Guid>(type: "uuid", nullable: true),
                    NewIngredientId = table.Column<Guid>(type: "uuid", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(12,3)", precision: 12, scale: 3, nullable: true),
                    UnitId = table.Column<Guid>(type: "uuid", nullable: true),
                    Comment = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AdaptationReplacements", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AdaptationReplacements_Ingredients_NewIngredientId",
                        column: x => x.NewIngredientId,
                        principalTable: "Ingredients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AdaptationReplacements_RecipeAdaptations_AdaptationId",
                        column: x => x.AdaptationId,
                        principalTable: "RecipeAdaptations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AdaptationReplacements_RecipeIngredients_OriginalRecipeIngr~",
                        column: x => x.OriginalRecipeIngredientId,
                        principalTable: "RecipeIngredients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_AdaptationReplacements_Units_UnitId",
                        column: x => x.UnitId,
                        principalTable: "Units",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Reviews_AdaptationId",
                table: "Reviews",
                column: "AdaptationId");

            migrationBuilder.CreateIndex(
                name: "IX_AdaptationReplacements_AdaptationId_OriginalRecipeIngredien~",
                table: "AdaptationReplacements",
                columns: new[] { "AdaptationId", "OriginalRecipeIngredientId" },
                unique: true,
                filter: "\"OriginalRecipeIngredientId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AdaptationReplacements_NewIngredientId",
                table: "AdaptationReplacements",
                column: "NewIngredientId");

            migrationBuilder.CreateIndex(
                name: "IX_AdaptationReplacements_OriginalRecipeIngredientId",
                table: "AdaptationReplacements",
                column: "OriginalRecipeIngredientId");

            migrationBuilder.CreateIndex(
                name: "IX_AdaptationReplacements_UnitId",
                table: "AdaptationReplacements",
                column: "UnitId");

            migrationBuilder.CreateIndex(
                name: "IX_RecipeAdaptations_RecipeId",
                table: "RecipeAdaptations",
                column: "RecipeId");

            migrationBuilder.CreateIndex(
                name: "IX_RecipeAdaptations_UserId_CreatedAt",
                table: "RecipeAdaptations",
                columns: new[] { "UserId", "CreatedAt" });

            migrationBuilder.AddForeignKey(
                name: "FK_Reviews_RecipeAdaptations_AdaptationId",
                table: "Reviews",
                column: "AdaptationId",
                principalTable: "RecipeAdaptations",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Reviews_RecipeAdaptations_AdaptationId",
                table: "Reviews");

            migrationBuilder.DropTable(
                name: "AdaptationReplacements");

            migrationBuilder.DropTable(
                name: "RecipeAdaptations");

            migrationBuilder.DropIndex(
                name: "IX_Reviews_AdaptationId",
                table: "Reviews");
        }
    }
}
