using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MediaWatchlist.Data.Migrations;

/// <inheritdoc />
public partial class _20261220083647_SplitWatchlistItemProviderId : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_WatchlistItems_UserId_ProviderId_MediaType",
            table: "WatchlistItems"
        );

        migrationBuilder.RenameColumn(
            name: "ProviderId",
            table: "WatchlistItems",
            newName: "ExternalId"
        );

        migrationBuilder.AddColumn<string>(
            name: "Source",
            table: "WatchlistItems",
            type: "character varying(50)",
            maxLength: 50,
            nullable: false,
            defaultValue: ""
        );

        migrationBuilder.Sql(
            """
            UPDATE "WatchlistItems"
            SET "Source" = split_part("ExternalId", ':', 1),
                "ExternalId" = substr("ExternalId", strpos("ExternalId", ':') + 1)
            WHERE "ExternalId" ~ '^[^:]{1,50}:.+';
            """
        );

        migrationBuilder.CreateIndex(
            name: "IX_WatchlistItems_UserId_Source_ExternalId_MediaType",
            table: "WatchlistItems",
            columns: new[] { "UserId", "Source", "ExternalId", "MediaType" },
            unique: true
        );
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_WatchlistItems_UserId_Source_ExternalId_MediaType",
            table: "WatchlistItems"
        );

        migrationBuilder.Sql(
            """
            UPDATE "WatchlistItems"
            SET "ExternalId" = "Source" || ':' || "ExternalId"
            WHERE "Source" <> '';
            """
        );

        migrationBuilder.DropColumn(name: "Source", table: "WatchlistItems");

        migrationBuilder.RenameColumn(
            name: "ExternalId",
            table: "WatchlistItems",
            newName: "ProviderId"
        );

        migrationBuilder.CreateIndex(
            name: "IX_WatchlistItems_UserId_ProviderId_MediaType",
            table: "WatchlistItems",
            columns: new[] { "UserId", "ProviderId", "MediaType" },
            unique: true
        );
    }
}
