using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WichtelApp.Migrations
{
    public partial class UniqueGroupInviteCode : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$
                DECLARE duplicate_group RECORD;
                DECLARE replacement_code text;
                BEGIN
                    FOR duplicate_group IN
                        SELECT group_to_fix."GroupId", group_to_fix."InviteCode"
                        FROM "Groups" AS group_to_fix
                        WHERE group_to_fix."GroupId" <> (
                            SELECT MIN(existing."GroupId")
                            FROM "Groups" AS existing
                            WHERE existing."InviteCode" = group_to_fix."InviteCode"
                        )
                    LOOP
                        LOOP
                            replacement_code := UPPER(SUBSTRING(
                                MD5(RANDOM()::text || CLOCK_TIMESTAMP()::text || duplicate_group."GroupId"::text),
                                1,
                                8));

                            EXIT WHEN NOT EXISTS (
                                SELECT 1 FROM "Groups" WHERE "InviteCode" = replacement_code);
                        END LOOP;

                        UPDATE "Groups"
                        SET "InviteCode" = replacement_code
                        WHERE "GroupId" = duplicate_group."GroupId";
                    END LOOP;
                END $$;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Groups_InviteCode",
                table: "Groups",
                column: "InviteCode",
                unique: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Groups_InviteCode",
                table: "Groups");
        }
    }
}
