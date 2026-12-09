using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PaymentSystem.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddDailyPaymentReport : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Covering index for the report: seek on the date range, everything else is included.
            migrationBuilder.Sql(@"
CREATE NONCLUSTERED INDEX [IX_Payments_CreationTime_Report]
    ON [dbo].[Payments] ([CreationTime])
    INCLUDE ([ProviderId], [Status], [Amount], [Currency]);");

            migrationBuilder.Sql(@"
CREATE OR ALTER PROCEDURE [dbo].[usp_GetDailyPaymentReport]
    @From DATE,
    @To   DATE
AS
BEGIN
    SET NOCOUNT ON;

    -- [From, To + 1 day) keeps the filter index friendly (no function on CreationTime).
    DECLARE @FromTime DATETIMEOFFSET(7) = CAST(@From AS DATETIMEOFFSET(7));
    DECLARE @ToTime   DATETIMEOFFSET(7) = CAST(DATEADD(DAY, 1, @To) AS DATETIMEOFFSET(7));

    SELECT
        CAST(p.[CreationTime] AS DATE)  AS [Date],
        p.[ProviderId]                  AS [ProviderId],
        pp.[Name]                       AS [ProviderName],
        p.[Status]                      AS [Status],
        p.[Currency]                    AS [Currency],
        COUNT_BIG(*)                    AS [PaymentCount],
        SUM(p.[Amount])                 AS [TotalAmount]
    FROM [dbo].[Payments] AS p
    INNER JOIN [dbo].[PaymentProviders] AS pp ON pp.[Id] = p.[ProviderId]
    WHERE p.[CreationTime] >= @FromTime
      AND p.[CreationTime] <  @ToTime
    GROUP BY CAST(p.[CreationTime] AS DATE), p.[ProviderId], pp.[Name], p.[Status], p.[Currency]
    ORDER BY [Date], [ProviderName], [Status], [Currency];
END");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS [dbo].[usp_GetDailyPaymentReport];");
            migrationBuilder.Sql("DROP INDEX IF EXISTS [IX_Payments_CreationTime_Report] ON [dbo].[Payments];");
        }
    }
}
