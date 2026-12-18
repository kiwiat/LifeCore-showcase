using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LifeCore.Migrations
{
    /// <inheritdoc />
    public partial class backgroundjobinterval : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "IntervalTicks",
                table: "BackgroundJobs",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.Sql("""
                UPDATE [BackgroundJobs]
                SET [IntervalTicks] =
                    DATEDIFF_BIG(
                        NANOSECOND,
                        CAST('00:00:00' AS time),
                        [Interval]
                    ) / 100;
                """);

            migrationBuilder.DropColumn(
                name: "Interval",
                table: "BackgroundJobs");

            migrationBuilder.RenameColumn(
                name: "IntervalTicks",
                table: "BackgroundJobs",
                newName: "Interval");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<TimeSpan>(
                name: "IntervalTime",
                table: "BackgroundJobs",
                type: "time",
                nullable: false,
                defaultValue: TimeSpan.Zero);

            migrationBuilder.Sql("""
                UPDATE [BackgroundJobs]
                SET [IntervalTime] =
                    CAST(
                        DATEADD(
                            NANOSECOND,
                            [Interval] * 100,
                            CAST('00:00:00' AS datetime2)
                        ) AS time
                    );
                """);

            migrationBuilder.DropColumn(
                name: "Interval",
                table: "BackgroundJobs");

            migrationBuilder.RenameColumn(
                name: "IntervalTime",
                table: "BackgroundJobs",
                newName: "Interval");
        }
    }
}