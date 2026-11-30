using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AirlineReservation.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddReviewEntity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                IF OBJECT_ID('dbo.Reviews', 'U') IS NULL
                BEGIN
                    CREATE TABLE [Reviews] (
                        [Id] int NOT NULL IDENTITY,
                        [PassengerName] nvarchar(100) NOT NULL,
                        [FlightNumber] nvarchar(20) NULL,
                        [Rating] int NOT NULL,
                        [Comment] nvarchar(1000) NOT NULL,
                        [Status] nvarchar(20) NOT NULL,
                        [ModeratedAtUtc] datetime2 NULL,
                        [ModeratorNotes] nvarchar(500) NULL,
                        [CreatedAt] datetime2 NOT NULL,
                        [UpdatedAt] datetime2 NULL,
                        [IsDeleted] bit NOT NULL,
                        CONSTRAINT [PK_Reviews] PRIMARY KEY ([Id])
                    );

                    CREATE INDEX [IX_Reviews_CreatedAt] ON [Reviews] ([CreatedAt]);
                    CREATE INDEX [IX_Reviews_Status] ON [Reviews] ([Status]);
                END
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Reviews");
        }
    }
}
