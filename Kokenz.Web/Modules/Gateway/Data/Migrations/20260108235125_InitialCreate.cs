using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Kokenz.Web.Modules.Gateway.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        private const string IntegerType = "integer";
        private const string TimestampTzType = "timestamp with time zone";
        private const string NpgsqlValueGenerationStrategyAnnotation = "Npgsql:ValueGenerationStrategy";
        private const string GenericAttributesTable = "GenericAttributes";
        private const string OutboxMessagesTable = "OutboxMessages";
        private static readonly string[] GenericAttributesEntityGroupColumns = new[] { "EntityId", "KeyGroup" };
        private static readonly string[] OutboxMessagesStatusNextAttemptColumns = new[] { "Status", "NextAttemptOn" };
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "planning");

            migrationBuilder.EnsureSchema(
                name: "dbo");

            migrationBuilder.CreateTable(
                name: "AuditLogs",
                columns: table => new
                {
                    Id = table.Column<int>(type: IntegerType, nullable: false)
                        .Annotation(NpgsqlValueGenerationStrategyAnnotation, NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    CorrelationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Entity = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    State = table.Column<string>(type: "text", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedOn = table.Column<DateTimeOffset>(type: TimestampTzType, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditLogs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: GenericAttributesTable,
                columns: table => new
                {
                    EntityId = table.Column<Guid>(type: "uuid", nullable: false),
                    KeyGroup = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                    Key = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                    Type = table.Column<string>(type: "text", nullable: false),
                    Value = table.Column<string>(type: "text", maxLength: 2147483647, nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedOn = table.Column<DateTimeOffset>(type: TimestampTzType, nullable: false),
                    LastModifiedBy = table.Column<Guid>(type: "uuid", nullable: false),
                    LastModifiedOn = table.Column<DateTimeOffset>(type: TimestampTzType, nullable: false),
                    InactivatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    InactivatedOn = table.Column<DateTimeOffset>(type: TimestampTzType, nullable: true),
                    DeletedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    DeletedOn = table.Column<DateTimeOffset>(type: TimestampTzType, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GenericAttributes", x => new { x.EntityId, x.KeyGroup, x.Key });
                });

            migrationBuilder.CreateTable(
                name: "Goals",
                schema: "planning",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedOn = table.Column<DateTimeOffset>(type: TimestampTzType, nullable: false),
                    LastModifiedBy = table.Column<Guid>(type: "uuid", nullable: false),
                    LastModifiedOn = table.Column<DateTimeOffset>(type: TimestampTzType, nullable: false),
                    InactivatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    InactivatedOn = table.Column<DateTimeOffset>(type: TimestampTzType, nullable: true),
                    DeletedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    DeletedOn = table.Column<DateTimeOffset>(type: TimestampTzType, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Goals", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: OutboxMessagesTable,
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation(NpgsqlValueGenerationStrategyAnnotation, NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MessageType = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    PayloadJson = table.Column<string>(type: "jsonb", nullable: false),
                    HeadersJson = table.Column<string>(type: "jsonb", nullable: true),
                    Status = table.Column<int>(type: IntegerType, nullable: false),
                    AttemptCount = table.Column<int>(type: IntegerType, nullable: false),
                    NextAttemptOn = table.Column<DateTimeOffset>(type: TimestampTzType, nullable: false),
                    LockId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    UnlockedOn = table.Column<DateTimeOffset>(type: TimestampTzType, nullable: true),
                    CreatedOn = table.Column<DateTimeOffset>(type: TimestampTzType, nullable: false),
                    LastModifiedOn = table.Column<DateTimeOffset>(type: TimestampTzType, nullable: false),
                    ProcessedOn = table.Column<DateTimeOffset>(type: TimestampTzType, nullable: true),
                    LastError = table.Column<string>(type: "text", nullable: true),
                    CorrelationId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    DedupKey = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OutboxMessages", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SeederLogs",
                columns: table => new
                {
                    Id = table.Column<int>(type: IntegerType, nullable: false)
                        .Annotation(NpgsqlValueGenerationStrategyAnnotation, NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SeederName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    RunMode = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    RunAt = table.Column<DateTime>(type: TimestampTzType, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SeederLogs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AuditLogItems",
                columns: table => new
                {
                    Id = table.Column<int>(type: IntegerType, nullable: false)
                        .Annotation(NpgsqlValueGenerationStrategyAnnotation, NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    AuditLogId = table.Column<int>(type: IntegerType, nullable: false),
                    Property = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    OldValue = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    NewValue = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditLogItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AuditLogItems_AuditLogs_AuditLogId",
                        column: x => x.AuditLogId,
                        principalTable: "AuditLogs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogItems_AuditLogId",
                table: "AuditLogItems",
                column: "AuditLogId");

            migrationBuilder.CreateIndex(
                name: "IX_GenericAttributes_Active",
                table: GenericAttributesTable,
                column: "DeletedOn",
                filter: "\"DeletedOn\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_GenericAttributes_Entity_Group",
                table: GenericAttributesTable,
                columns: GenericAttributesEntityGroupColumns);

            migrationBuilder.CreateIndex(
                name: "IX_OutboxMessages_CorrelationId",
                schema: "dbo",
                table: OutboxMessagesTable,
                column: "CorrelationId");

            migrationBuilder.CreateIndex(
                name: "IX_OutboxMessages_DedupKey",
                schema: "dbo",
                table: OutboxMessagesTable,
                column: "DedupKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OutboxMessages_Status_NextAttemptOn",
                schema: "dbo",
                table: OutboxMessagesTable,
                columns: OutboxMessagesStatusNextAttemptColumns);

            migrationBuilder.CreateIndex(
                name: "IX_OutboxMessages_UnlockedOn",
                schema: "dbo",
                table: OutboxMessagesTable,
                column: "UnlockedOn");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AuditLogItems");

            migrationBuilder.DropTable(
                name: GenericAttributesTable);

            migrationBuilder.DropTable(
                name: "Goals",
                schema: "planning");

            migrationBuilder.DropTable(
                name: OutboxMessagesTable,
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "SeederLogs");

            migrationBuilder.DropTable(
                name: "AuditLogs");
        }
    }
}
