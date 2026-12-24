using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CulinarySocial.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMenuSets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MenuSets",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AuthorId = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Slug = table.Column<string>(type: "character varying(170)", maxLength: 170, nullable: false),
                    Description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    CoverId = table.Column<Guid>(type: "uuid", nullable: true),
                    Layout = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    PublishedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    DeletedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    LikesCount = table.Column<int>(type: "integer", nullable: false),
                    SavesCount = table.Column<int>(type: "integer", nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MenuSets", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MenuSets_MediaFiles_CoverId",
                        column: x => x.CoverId,
                        principalTable: "MediaFiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_MenuSets_Users_AuthorId",
                        column: x => x.AuthorId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MenuSetLikes",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    MenuSetId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MenuSetLikes", x => new { x.UserId, x.MenuSetId });
                    table.ForeignKey(
                        name: "FK_MenuSetLikes_MenuSets_MenuSetId",
                        column: x => x.MenuSetId,
                        principalTable: "MenuSets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_MenuSetLikes_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MenuSetSections",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MenuSetId = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Order = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MenuSetSections", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MenuSetSections_MenuSets_MenuSetId",
                        column: x => x.MenuSetId,
                        principalTable: "MenuSets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MenuSetTags",
                columns: table => new
                {
                    MenuSetId = table.Column<Guid>(type: "uuid", nullable: false),
                    TagId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MenuSetTags", x => new { x.MenuSetId, x.TagId });
                    table.ForeignKey(
                        name: "FK_MenuSetTags_MenuSets_MenuSetId",
                        column: x => x.MenuSetId,
                        principalTable: "MenuSets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_MenuSetTags_Tags_TagId",
                        column: x => x.TagId,
                        principalTable: "Tags",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SavedMenuSets",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    MenuSetId = table.Column<Guid>(type: "uuid", nullable: false),
                    SavedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SavedMenuSets", x => new { x.UserId, x.MenuSetId });
                    table.ForeignKey(
                        name: "FK_SavedMenuSets_MenuSets_MenuSetId",
                        column: x => x.MenuSetId,
                        principalTable: "MenuSets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SavedMenuSets_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MenuSetItems",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SectionId = table.Column<Guid>(type: "uuid", nullable: false),
                    RecipeId = table.Column<Guid>(type: "uuid", nullable: false),
                    Order = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MenuSetItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MenuSetItems_MenuSetSections_SectionId",
                        column: x => x.SectionId,
                        principalTable: "MenuSetSections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_MenuSetItems_Recipes_RecipeId",
                        column: x => x.RecipeId,
                        principalTable: "Recipes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Comments_MenuSetId_ParentId_CreatedAt",
                table: "Comments",
                columns: new[] { "MenuSetId", "ParentId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_MenuSetItems_RecipeId",
                table: "MenuSetItems",
                column: "RecipeId");

            migrationBuilder.CreateIndex(
                name: "IX_MenuSetItems_SectionId_Order",
                table: "MenuSetItems",
                columns: new[] { "SectionId", "Order" });

            migrationBuilder.CreateIndex(
                name: "IX_MenuSetLikes_MenuSetId_CreatedAt",
                table: "MenuSetLikes",
                columns: new[] { "MenuSetId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_MenuSets_AuthorId_Status",
                table: "MenuSets",
                columns: new[] { "AuthorId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_MenuSets_CoverId",
                table: "MenuSets",
                column: "CoverId");

            migrationBuilder.CreateIndex(
                name: "IX_MenuSets_Slug",
                table: "MenuSets",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MenuSets_Status_PublishedAt",
                table: "MenuSets",
                columns: new[] { "Status", "PublishedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_MenuSetSections_MenuSetId_Order",
                table: "MenuSetSections",
                columns: new[] { "MenuSetId", "Order" });

            migrationBuilder.CreateIndex(
                name: "IX_MenuSetTags_TagId",
                table: "MenuSetTags",
                column: "TagId");

            migrationBuilder.CreateIndex(
                name: "IX_SavedMenuSets_MenuSetId",
                table: "SavedMenuSets",
                column: "MenuSetId");

            migrationBuilder.CreateIndex(
                name: "IX_SavedMenuSets_UserId_SavedAt",
                table: "SavedMenuSets",
                columns: new[] { "UserId", "SavedAt" });

            migrationBuilder.AddForeignKey(
                name: "FK_Comments_MenuSets_MenuSetId",
                table: "Comments",
                column: "MenuSetId",
                principalTable: "MenuSets",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Comments_MenuSets_MenuSetId",
                table: "Comments");

            migrationBuilder.DropTable(
                name: "MenuSetItems");

            migrationBuilder.DropTable(
                name: "MenuSetLikes");

            migrationBuilder.DropTable(
                name: "MenuSetTags");

            migrationBuilder.DropTable(
                name: "SavedMenuSets");

            migrationBuilder.DropTable(
                name: "MenuSetSections");

            migrationBuilder.DropTable(
                name: "MenuSets");

            migrationBuilder.DropIndex(
                name: "IX_Comments_MenuSetId_ParentId_CreatedAt",
                table: "Comments");
        }
    }
}
