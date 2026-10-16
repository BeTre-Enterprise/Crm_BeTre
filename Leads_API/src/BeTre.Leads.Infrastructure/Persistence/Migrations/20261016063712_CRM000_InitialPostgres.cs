using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace BeTre.Leads.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CRM000_InitialPostgres : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "crm");

            migrationBuilder.EnsureSchema(
                name: "dbo");

            migrationBuilder.CreateTable(
                name: "AuditLogs",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OccurredAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ActorUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ActorEmail = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: true),
                    Action = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    EntityType = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    EntityId = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    RequestId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    TraceId = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Ip = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    UserAgent = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    OldValuesJson = table.Column<string>(type: "text", nullable: true),
                    NewValuesJson = table.Column<string>(type: "text", nullable: true),
                    MetadataJson = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditLogs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AuthLoginLockouts",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EmailHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    FailedCount = table.Column<int>(type: "integer", nullable: false),
                    LockoutLevel = table.Column<int>(type: "integer", nullable: false),
                    WindowStartedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LockedUntilUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastFailedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastIpAddress = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuthLoginLockouts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CommercialSources",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    Name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    SortOrder = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "(now() AT TIME ZONE 'utc')"),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CommercialSources", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CommunicationTemplates",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    Name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Category = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Channel = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Purpose = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CurrentRevisionNumber = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "(now() AT TIME ZONE 'utc')"),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CommunicationTemplates", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "LaborRoles",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    Level = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    Description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "(now() AT TIME ZONE 'utc')"),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LaborRoles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "LeadDisqualificationReasons",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    Name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    SortOrder = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "(now() AT TIME ZONE 'utc')"),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LeadDisqualificationReasons", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "OpportunityCategories",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "(now() AT TIME ZONE 'utc')"),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OpportunityCategories", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "OpportunityLossReasons",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    Name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    SortOrder = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "(now() AT TIME ZONE 'utc')"),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OpportunityLossReasons", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "OpportunityStages",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    AttentionDays = table.Column<int>(type: "integer", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "(now() AT TIME ZONE 'utc')"),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OpportunityStages", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PricingTemplates",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false, defaultValue: "BRL"),
                    DefaultMarkupPercent = table.Column<decimal>(type: "numeric(9,4)", nullable: false, defaultValue: 0m),
                    DefaultDiscountAmount = table.Column<decimal>(type: "numeric(18,2)", nullable: false, defaultValue: 0m),
                    DefaultAdjustmentAmount = table.Column<decimal>(type: "numeric(18,2)", nullable: false, defaultValue: 0m),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "(now() AT TIME ZONE 'utc')"),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PricingTemplates", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ProposalVersions",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ProposalId = table.Column<Guid>(type: "uuid", nullable: false),
                    OpportunityId = table.Column<Guid>(type: "uuid", nullable: false),
                    VersionNumber = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ValidUntil = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    SentAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    AcceptedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RejectedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RejectedReason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    ReturnedToDraftAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ReturnToDraftReason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    DerivedFromProposalId = table.Column<Guid>(type: "uuid", nullable: true),
                    RevisionReason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    Notes = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false, defaultValue: "BRL"),
                    TotalCost = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    MarkupPercent = table.Column<decimal>(type: "numeric(9,4)", nullable: false, defaultValue: 0m),
                    GrossPrice = table.Column<decimal>(type: "numeric(18,2)", nullable: false, defaultValue: 0m),
                    DiscountAmount = table.Column<decimal>(type: "numeric(18,2)", nullable: false, defaultValue: 0m),
                    DiscountDescription = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    AdjustmentAmount = table.Column<decimal>(type: "numeric(18,2)", nullable: false, defaultValue: 0m),
                    AdjustmentDescription = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    FinalPrice = table.Column<decimal>(type: "numeric(18,2)", nullable: false, defaultValue: 0m),
                    ShowItemUnitPrices = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    ShowItemTotals = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    ShowMarkup = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    ShowInternalCosts = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "(now() AT TIME ZONE 'utc')"),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DeleteReason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    CancelledAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CancelReason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProposalVersions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Roles",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Roles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ServiceCatalogItems",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Name = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    Category = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    DefaultUnit = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    Tags = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "(now() AT TIME ZONE 'utc')"),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ServiceCatalogItems", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Users",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                    PasswordHash = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "(now() AT TIME ZONE 'utc')"),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AutomationRules",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Type = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    TemplateId = table.Column<Guid>(type: "uuid", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    SendHourLocal = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "(now() AT TIME ZONE 'utc')"),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AutomationRules", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AutomationRules_CommunicationTemplates_TemplateId",
                        column: x => x.TemplateId,
                        principalSchema: "crm",
                        principalTable: "CommunicationTemplates",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CommunicationTemplateRevisions",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TemplateId = table.Column<Guid>(type: "uuid", nullable: false),
                    Number = table.Column<int>(type: "integer", nullable: false),
                    Subject = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Body = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: false),
                    AllowedVariables = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "(now() AT TIME ZONE 'utc')"),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CommunicationTemplateRevisions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CommunicationTemplateRevisions_CommunicationTemplates_Templ~",
                        column: x => x.TemplateId,
                        principalSchema: "crm",
                        principalTable: "CommunicationTemplates",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RateCardRates",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LaborRoleId = table.Column<Guid>(type: "uuid", nullable: false),
                    HourlyRate = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false, defaultValue: "BRL"),
                    ValidFrom = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ValidTo = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "(now() AT TIME ZONE 'utc')")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RateCardRates", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RateCardRates_LaborRoles_LaborRoleId",
                        column: x => x.LaborRoleId,
                        principalSchema: "crm",
                        principalTable: "LaborRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AttachmentMetadata",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EntityType = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    EntityId = table.Column<Guid>(type: "uuid", nullable: false),
                    FileName = table.Column<string>(type: "character varying(260)", maxLength: 260, nullable: false),
                    ContentType = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    SizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    StorageKey = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ExternalReference = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    Checksum = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    UploadedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "(now() AT TIME ZONE 'utc')"),
                    Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttachmentMetadata", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AttachmentMetadata_Users_UploadedByUserId",
                        column: x => x.UploadedByUserId,
                        principalSchema: "crm",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Companies",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    TradeName = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: true),
                    Cnpj = table.Column<string>(type: "character varying(14)", maxLength: 14, nullable: true),
                    Website = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    Industry = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    SizeRange = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    Notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    OwnerUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "(now() AT TIME ZONE 'utc')"),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsArchived = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    NormalizedName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    NormalizedTradeName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    NormalizedDomain = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Companies", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Companies_Users_OwnerUserId",
                        column: x => x.OwnerUserId,
                        principalSchema: "crm",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "Notes",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EntityType = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    EntityId = table.Column<Guid>(type: "uuid", nullable: false),
                    Text = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "(now() AT TIME ZONE 'utc')"),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Notes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Notes_Users_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalSchema: "crm",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "NotificationPreferences",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Category = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    IsEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "(now() AT TIME ZONE 'utc')"),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NotificationPreferences", x => x.Id);
                    table.ForeignKey(
                        name: "FK_NotificationPreferences_Users_UserId",
                        column: x => x.UserId,
                        principalSchema: "crm",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Notifications",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Type = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    Category = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "Assignment"),
                    Severity = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "Info"),
                    Title = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    Message = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    RelatedEntityType = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    RelatedEntityId = table.Column<Guid>(type: "uuid", nullable: true),
                    ActionUrl = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: true),
                    DedupeKey = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    MetadataJson = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "(now() AT TIME ZONE 'utc')"),
                    ReadAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ResolvedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ExpiresAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Notifications", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Notifications_Users_UserId",
                        column: x => x.UserId,
                        principalSchema: "crm",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RefreshTokens",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    TokenHash = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "(now() AT TIME ZONE 'utc')"),
                    ExpiresAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    RevokedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ReplacedByTokenHash = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RefreshTokens", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RefreshTokens_Users_UserId",
                        column: x => x.UserId,
                        principalSchema: "crm",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UserRoles",
                schema: "crm",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    RoleId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserRoles", x => new { x.UserId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_UserRoles_Roles_RoleId",
                        column: x => x.RoleId,
                        principalSchema: "crm",
                        principalTable: "Roles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_UserRoles_Users_UserId",
                        column: x => x.UserId,
                        principalSchema: "crm",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TimelineEvents",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SubjectType = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    SubjectId = table.Column<Guid>(type: "uuid", nullable: false),
                    LeadId = table.Column<Guid>(type: "uuid", nullable: true),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: true),
                    ContactId = table.Column<Guid>(type: "uuid", nullable: true),
                    OpportunityId = table.Column<Guid>(type: "uuid", nullable: true),
                    Type = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Summary = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    Channel = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    OccurredAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ActorUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    AttachmentId = table.Column<Guid>(type: "uuid", nullable: true),
                    MetadataJson = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    IsSensitive = table.Column<bool>(type: "boolean", nullable: false),
                    SourceEventId = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "(now() AT TIME ZONE 'utc')")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TimelineEvents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TimelineEvents_AttachmentMetadata_AttachmentId",
                        column: x => x.AttachmentId,
                        principalSchema: "crm",
                        principalTable: "AttachmentMetadata",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_TimelineEvents_Users_ActorUserId",
                        column: x => x.ActorUserId,
                        principalSchema: "crm",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Contacts",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    Email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: true),
                    AdditionalEmailsJson = table.Column<string>(type: "text", nullable: true),
                    Phone = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    WhatsApp = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    Title = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    IsPrimary = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    Notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    OwnerUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "(now() AT TIME ZONE 'utc')"),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    NormalizedName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    NormalizedEmail = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: true),
                    NormalizedPhone = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    NormalizedWhatsApp = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Contacts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Contacts_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalSchema: "crm",
                        principalTable: "Companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Contacts_Users_OwnerUserId",
                        column: x => x.OwnerUserId,
                        principalSchema: "crm",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "CommunicationDeliveries",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RuleId = table.Column<Guid>(type: "uuid", nullable: false),
                    TemplateId = table.Column<Guid>(type: "uuid", nullable: false),
                    TemplateRevisionNumber = table.Column<int>(type: "integer", nullable: false),
                    ContactId = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: true),
                    Channel = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Purpose = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    IdempotencyKey = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    OccurrenceYear = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    SkipReason = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    FailureKind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Attempts = table.Column<int>(type: "integer", nullable: false),
                    ScheduledFor = table.Column<DateOnly>(type: "date", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "(now() AT TIME ZONE 'utc')"),
                    SentAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CommunicationDeliveries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CommunicationDeliveries_AutomationRules_RuleId",
                        column: x => x.RuleId,
                        principalSchema: "crm",
                        principalTable: "AutomationRules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CommunicationDeliveries_Contacts_ContactId",
                        column: x => x.ContactId,
                        principalSchema: "crm",
                        principalTable: "Contacts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CommunicationPreferenceChanges",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ContactId = table.Column<Guid>(type: "uuid", nullable: false),
                    Channel = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Purpose = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    PreviousState = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    State = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    LegalBasis = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    Evidence = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Source = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    ChangedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    OccurredAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "(now() AT TIME ZONE 'utc')")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CommunicationPreferenceChanges", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CommunicationPreferenceChanges_Contacts_ContactId",
                        column: x => x.ContactId,
                        principalSchema: "crm",
                        principalTable: "Contacts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CommunicationPreferences",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ContactId = table.Column<Guid>(type: "uuid", nullable: false),
                    Channel = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Purpose = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    State = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    LegalBasis = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    Evidence = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    RecordedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "(now() AT TIME ZONE 'utc')"),
                    ChangedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ChangedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CommunicationPreferences", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CommunicationPreferences_Contacts_ContactId",
                        column: x => x.ContactId,
                        principalSchema: "crm",
                        principalTable: "Contacts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ImportantDates",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ContactId = table.Column<Guid>(type: "uuid", nullable: true),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: true),
                    Type = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Day = table.Column<int>(type: "integer", nullable: false),
                    Month = table.Column<int>(type: "integer", nullable: false),
                    Year = table.Column<int>(type: "integer", nullable: true),
                    Label = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    Source = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "(now() AT TIME ZONE 'utc')"),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImportantDates", x => x.Id);
                    table.CheckConstraint("CK_ImportantDates_Day", "\"Day\" BETWEEN 1 AND 31");
                    table.CheckConstraint("CK_ImportantDates_Month", "\"Month\" BETWEEN 1 AND 12");
                    table.CheckConstraint("CK_ImportantDates_OneOwner", "(\"ContactId\" IS NOT NULL AND \"CompanyId\" IS NULL) OR (\"ContactId\" IS NULL AND \"CompanyId\" IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_ImportantDates_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalSchema: "crm",
                        principalTable: "Companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ImportantDates_Contacts_ContactId",
                        column: x => x.ContactId,
                        principalSchema: "crm",
                        principalTable: "Contacts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Opportunities",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    PrimaryContactId = table.Column<Guid>(type: "uuid", nullable: true),
                    OwnerUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    CategoryId = table.Column<Guid>(type: "uuid", nullable: true),
                    StageId = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ExpectedValue = table.Column<decimal>(type: "numeric(18,2)", nullable: true),
                    RevenueRecurrence = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "OneTime"),
                    Probability = table.Column<decimal>(type: "numeric(5,4)", nullable: true),
                    ExpectedCloseDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    EnteredCurrentStageAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    WonAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LostAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LostReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    LossReasonId = table.Column<Guid>(type: "uuid", nullable: true),
                    SourceId = table.Column<Guid>(type: "uuid", nullable: true),
                    ConvertedFromLeadId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "(now() AT TIME ZONE 'utc')"),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Opportunities", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Opportunities_CommercialSources_SourceId",
                        column: x => x.SourceId,
                        principalSchema: "crm",
                        principalTable: "CommercialSources",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_Opportunities_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalSchema: "crm",
                        principalTable: "Companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Opportunities_Contacts_PrimaryContactId",
                        column: x => x.PrimaryContactId,
                        principalSchema: "crm",
                        principalTable: "Contacts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Opportunities_OpportunityCategories_CategoryId",
                        column: x => x.CategoryId,
                        principalSchema: "crm",
                        principalTable: "OpportunityCategories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_Opportunities_OpportunityLossReasons_LossReasonId",
                        column: x => x.LossReasonId,
                        principalSchema: "crm",
                        principalTable: "OpportunityLossReasons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_Opportunities_OpportunityStages_StageId",
                        column: x => x.StageId,
                        principalSchema: "crm",
                        principalTable: "OpportunityStages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Opportunities_Users_OwnerUserId",
                        column: x => x.OwnerUserId,
                        principalSchema: "crm",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "Estimates",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OpportunityId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ValidUntil = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Notes = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    TotalHours = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    TotalCost = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false, defaultValue: "BRL"),
                    MarkupPercent = table.Column<decimal>(type: "numeric(9,4)", nullable: false, defaultValue: 0m),
                    GrossPrice = table.Column<decimal>(type: "numeric(18,2)", nullable: false, defaultValue: 0m),
                    DiscountAmount = table.Column<decimal>(type: "numeric(18,2)", nullable: false, defaultValue: 0m),
                    AdjustmentAmount = table.Column<decimal>(type: "numeric(18,2)", nullable: false, defaultValue: 0m),
                    FinalPrice = table.Column<decimal>(type: "numeric(18,2)", nullable: false, defaultValue: 0m),
                    TotalPrice = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "(now() AT TIME ZONE 'utc')"),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Estimates", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Estimates_Opportunities_OpportunityId",
                        column: x => x.OpportunityId,
                        principalSchema: "crm",
                        principalTable: "Opportunities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Leads",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                    Message = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    ConsentAccepted = table.Column<bool>(type: "boolean", nullable: false),
                    ConsentVersion = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    ConsentTimestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Phone = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    Company = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    Subject = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    Service = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    Source = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    SourceId = table.Column<Guid>(type: "uuid", nullable: true),
                    DisqualificationReasonId = table.Column<Guid>(type: "uuid", nullable: true),
                    Priority = table.Column<int>(type: "integer", nullable: false),
                    Score = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    ScoreVersion = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    ScoreUpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Lang = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    UtmSource = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    UtmMedium = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    UtmCampaign = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    UtmTerm = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    UtmContent = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    PagePath = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    PageReferrer = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ClientIp = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    ClientUserAgent = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CaptchaProvider = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    CaptchaScore = table.Column<decimal>(type: "numeric(5,2)", nullable: true),
                    SpamScore = table.Column<decimal>(type: "numeric(5,2)", nullable: true),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, defaultValue: "Created"),
                    DiscardReason = table.Column<string>(type: "text", nullable: true),
                    OwnerUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    QualifiedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    QualifiedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ConvertedCompanyId = table.Column<Guid>(type: "uuid", nullable: true),
                    ConvertedContactId = table.Column<Guid>(type: "uuid", nullable: true),
                    ConvertedOpportunityId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "(now() AT TIME ZONE 'utc')"),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    NormalizedEmail = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: true),
                    NormalizedPhone = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    NormalizedName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    NormalizedCompany = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Leads", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Leads_CommercialSources_SourceId",
                        column: x => x.SourceId,
                        principalSchema: "crm",
                        principalTable: "CommercialSources",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_Leads_Companies_ConvertedCompanyId",
                        column: x => x.ConvertedCompanyId,
                        principalSchema: "crm",
                        principalTable: "Companies",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Leads_Contacts_ConvertedContactId",
                        column: x => x.ConvertedContactId,
                        principalSchema: "crm",
                        principalTable: "Contacts",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Leads_LeadDisqualificationReasons_DisqualificationReasonId",
                        column: x => x.DisqualificationReasonId,
                        principalSchema: "crm",
                        principalTable: "LeadDisqualificationReasons",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_Leads_Opportunities_ConvertedOpportunityId",
                        column: x => x.ConvertedOpportunityId,
                        principalSchema: "crm",
                        principalTable: "Opportunities",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Leads_Users_OwnerUserId",
                        column: x => x.OwnerUserId,
                        principalSchema: "crm",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_Leads_Users_QualifiedByUserId",
                        column: x => x.QualifiedByUserId,
                        principalSchema: "crm",
                        principalTable: "Users",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "OpportunityStageHistory",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OpportunityId = table.Column<Guid>(type: "uuid", nullable: false),
                    FromStageId = table.Column<Guid>(type: "uuid", nullable: true),
                    ToStageId = table.Column<Guid>(type: "uuid", nullable: false),
                    Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ChangedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ChangedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "(now() AT TIME ZONE 'utc')")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OpportunityStageHistory", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OpportunityStageHistory_Opportunities_OpportunityId",
                        column: x => x.OpportunityId,
                        principalSchema: "crm",
                        principalTable: "Opportunities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_OpportunityStageHistory_OpportunityStages_FromStageId",
                        column: x => x.FromStageId,
                        principalSchema: "crm",
                        principalTable: "OpportunityStages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OpportunityStageHistory_OpportunityStages_ToStageId",
                        column: x => x.ToStageId,
                        principalSchema: "crm",
                        principalTable: "OpportunityStages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OpportunityStageHistory_Users_ChangedByUserId",
                        column: x => x.ChangedByUserId,
                        principalSchema: "crm",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "OpportunityStakeholders",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OpportunityId = table.Column<Guid>(type: "uuid", nullable: false),
                    ContactId = table.Column<Guid>(type: "uuid", nullable: false),
                    Role = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    IsPrimary = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    Notes = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "(now() AT TIME ZONE 'utc')"),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OpportunityStakeholders", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OpportunityStakeholders_Contacts_ContactId",
                        column: x => x.ContactId,
                        principalSchema: "crm",
                        principalTable: "Contacts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OpportunityStakeholders_Opportunities_OpportunityId",
                        column: x => x.OpportunityId,
                        principalSchema: "crm",
                        principalTable: "Opportunities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "OpportunityTerms",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OpportunityId = table.Column<Guid>(type: "uuid", nullable: false),
                    Label = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Nature = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", nullable: true),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: true),
                    Frequency = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    IntervalMonths = table.Column<int>(type: "integer", nullable: true),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: true),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: true),
                    CycleCount = table.Column<int>(type: "integer", nullable: true),
                    IsIndefinite = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    Counterpart = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    Description = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: true),
                    SortOrder = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "(now() AT TIME ZONE 'utc')"),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OpportunityTerms", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OpportunityTerms_Opportunities_OpportunityId",
                        column: x => x.OpportunityId,
                        principalSchema: "crm",
                        principalTable: "Opportunities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "OpportunityTimelineEvents",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OpportunityId = table.Column<Guid>(type: "uuid", nullable: false),
                    Type = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Title = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    Description = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    OccurredAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    AuthorUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Channel = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    AttachmentId = table.Column<Guid>(type: "uuid", nullable: true),
                    MetadataJson = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "(now() AT TIME ZONE 'utc')")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OpportunityTimelineEvents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OpportunityTimelineEvents_AttachmentMetadata_AttachmentId",
                        column: x => x.AttachmentId,
                        principalSchema: "crm",
                        principalTable: "AttachmentMetadata",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_OpportunityTimelineEvents_Opportunities_OpportunityId",
                        column: x => x.OpportunityId,
                        principalSchema: "crm",
                        principalTable: "Opportunities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_OpportunityTimelineEvents_Users_AuthorUserId",
                        column: x => x.AuthorUserId,
                        principalSchema: "crm",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Proposals",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OpportunityId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ValidUntil = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    SentAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    AcceptedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RejectedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RejectedReason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    Notes = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    TotalCost = table.Column<decimal>(type: "numeric(18,2)", nullable: false, defaultValue: 0m),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false, defaultValue: "BRL"),
                    MarkupPercent = table.Column<decimal>(type: "numeric(9,4)", nullable: false, defaultValue: 0m),
                    GrossPrice = table.Column<decimal>(type: "numeric(18,2)", nullable: false, defaultValue: 0m),
                    DiscountAmount = table.Column<decimal>(type: "numeric(18,2)", nullable: false, defaultValue: 0m),
                    DiscountDescription = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    AdjustmentAmount = table.Column<decimal>(type: "numeric(18,2)", nullable: false, defaultValue: 0m),
                    AdjustmentDescription = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ShowItemUnitPrices = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    ShowItemTotals = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    ShowMarkup = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    ShowInternalCosts = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    ReturnedToDraftAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ReturnToDraftReason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    DerivedFromProposalId = table.Column<Guid>(type: "uuid", nullable: true),
                    RevisionReason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    FinalPrice = table.Column<decimal>(type: "numeric(18,2)", nullable: false, defaultValue: 0m),
                    Total = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "(now() AT TIME ZONE 'utc')"),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DeleteReason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    CancelledAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CancelReason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Proposals", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Proposals_Opportunities_OpportunityId",
                        column: x => x.OpportunityId,
                        principalSchema: "crm",
                        principalTable: "Opportunities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EstimateAssumptions",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EstimateId = table.Column<Guid>(type: "uuid", nullable: false),
                    Text = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EstimateAssumptions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EstimateAssumptions_Estimates_EstimateId",
                        column: x => x.EstimateId,
                        principalSchema: "crm",
                        principalTable: "Estimates",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "EstimateLines",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EstimateId = table.Column<Guid>(type: "uuid", nullable: false),
                    LaborRoleId = table.Column<Guid>(type: "uuid", nullable: false),
                    LaborRoleName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    LaborRoleLevel = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    Hours = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    HourlyRateSnapshot = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    LineTotal = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false, defaultValue: 0)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EstimateLines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EstimateLines_Estimates_EstimateId",
                        column: x => x.EstimateId,
                        principalSchema: "crm",
                        principalTable: "Estimates",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_EstimateLines_LaborRoles_LaborRoleId",
                        column: x => x.LaborRoleId,
                        principalSchema: "crm",
                        principalTable: "LaborRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EstimateOutOfScope",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EstimateId = table.Column<Guid>(type: "uuid", nullable: false),
                    Text = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EstimateOutOfScope", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EstimateOutOfScope_Estimates_EstimateId",
                        column: x => x.EstimateId,
                        principalSchema: "crm",
                        principalTable: "Estimates",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Activities",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    CustomLabel = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    Subject = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                    Body = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    Priority = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "Normal"),
                    OccurredAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    StartAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DueAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    EndAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsAllDay = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    TimeZoneId = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    CompletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CompletedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    Outcome = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    OutcomeNotes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    CancelledAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CancellationReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "Open"),
                    Recurrence = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "None"),
                    RecurrenceInterval = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    RecurrenceUntil = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    SeriesId = table.Column<Guid>(type: "uuid", nullable: true),
                    SeriesSequence = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    OwnerUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: true),
                    ContactId = table.Column<Guid>(type: "uuid", nullable: true),
                    OpportunityId = table.Column<Guid>(type: "uuid", nullable: true),
                    LeadId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "(now() AT TIME ZONE 'utc')"),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "bytea", nullable: false),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Activities", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Activities_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalSchema: "crm",
                        principalTable: "Companies",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Activities_Contacts_ContactId",
                        column: x => x.ContactId,
                        principalSchema: "crm",
                        principalTable: "Contacts",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Activities_Leads_LeadId",
                        column: x => x.LeadId,
                        principalSchema: "dbo",
                        principalTable: "Leads",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Activities_Opportunities_OpportunityId",
                        column: x => x.OpportunityId,
                        principalSchema: "crm",
                        principalTable: "Opportunities",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Activities_Users_CompletedByUserId",
                        column: x => x.CompletedByUserId,
                        principalSchema: "crm",
                        principalTable: "Users",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Activities_Users_OwnerUserId",
                        column: x => x.OwnerUserId,
                        principalSchema: "crm",
                        principalTable: "Users",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "CommercialAgreements",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ProposalId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProposalIdentityId = table.Column<Guid>(type: "uuid", nullable: false),
                    VersionNumber = table.Column<int>(type: "integer", nullable: false),
                    OpportunityId = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyId = table.Column<Guid>(type: "uuid", nullable: false),
                    CompanyName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    OwnerUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    OwnerName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false, defaultValue: "BRL"),
                    TotalCost = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    MarkupPercent = table.Column<decimal>(type: "numeric(9,4)", nullable: false),
                    GrossPrice = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    DiscountAmount = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    DiscountDescription = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    AdjustmentAmount = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    AdjustmentDescription = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    FinalPrice = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    ValidUntil = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Notes = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    AcceptedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    AcceptanceMethod = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    AcceptanceContext = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    LegalDocumentAttachmentId = table.Column<Guid>(type: "uuid", nullable: true),
                    LegalDocumentAttachedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "(now() AT TIME ZONE 'utc')")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CommercialAgreements", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CommercialAgreements_Opportunities_OpportunityId",
                        column: x => x.OpportunityId,
                        principalSchema: "crm",
                        principalTable: "Opportunities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CommercialAgreements_Proposals_ProposalId",
                        column: x => x.ProposalId,
                        principalSchema: "crm",
                        principalTable: "Proposals",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProposalItems",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ProposalId = table.Column<Guid>(type: "uuid", nullable: false),
                    ServiceCatalogItemId = table.Column<Guid>(type: "uuid", nullable: true),
                    ServiceCatalogCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    ServiceCatalogName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Title = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    Description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    Nature = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "OneTime"),
                    Quantity = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    UnitPrice = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    Total = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    RecurrenceFrequency = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    RecurrenceInterval = table.Column<int>(type: "integer", nullable: true),
                    RecurrenceStartAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RecurrenceEndAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RecurrenceCycleCount = table.Column<int>(type: "integer", nullable: true),
                    Consideration = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    SortOrder = table.Column<int>(type: "integer", nullable: false, defaultValue: 0)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProposalItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProposalItems_Proposals_ProposalId",
                        column: x => x.ProposalId,
                        principalSchema: "crm",
                        principalTable: "Proposals",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ProposalItems_ServiceCatalogItems_ServiceCatalogItemId",
                        column: x => x.ServiceCatalogItemId,
                        principalSchema: "crm",
                        principalTable: "ServiceCatalogItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProposalSections",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ProposalId = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    Content = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: false),
                    Type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "Text"),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProposalSections", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProposalSections_Proposals_ProposalId",
                        column: x => x.ProposalId,
                        principalSchema: "crm",
                        principalTable: "Proposals",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ProposalShareLinks",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ProposalId = table.Column<Guid>(type: "uuid", nullable: false),
                    TokenHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "(now() AT TIME ZONE 'utc')"),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ExpiresAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    RevokedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RevokedReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ViewCount = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    LastViewedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Decision = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    DecidedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DecidedByName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    DecidedByEmail = table.Column<string>(type: "character varying(320)", maxLength: 320, nullable: true),
                    DecisionComment = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProposalShareLinks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProposalShareLinks_Proposals_ProposalId",
                        column: x => x.ProposalId,
                        principalSchema: "crm",
                        principalTable: "Proposals",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CommercialAgreementItems",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AgreementId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProposalItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    Nature = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Quantity = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    UnitPrice = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    Total = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    RecurrenceFrequency = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    RecurrenceInterval = table.Column<int>(type: "integer", nullable: true),
                    RecurrenceStartAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RecurrenceEndAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RecurrenceCycleCount = table.Column<int>(type: "integer", nullable: true),
                    IsIndefinite = table.Column<bool>(type: "boolean", nullable: false),
                    Consideration = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    ServiceCatalogCode = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    ServiceCatalogName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CommercialAgreementItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CommercialAgreementItems_CommercialAgreements_AgreementId",
                        column: x => x.AgreementId,
                        principalSchema: "crm",
                        principalTable: "CommercialAgreements",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CommercialAgreementParties",
                schema: "crm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AgreementId = table.Column<Guid>(type: "uuid", nullable: false),
                    ContactId = table.Column<Guid>(type: "uuid", nullable: false),
                    ContactName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Role = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    IsPrimary = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CommercialAgreementParties", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CommercialAgreementParties_CommercialAgreements_AgreementId",
                        column: x => x.AgreementId,
                        principalSchema: "crm",
                        principalTable: "CommercialAgreements",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                schema: "crm",
                table: "CommercialSources",
                columns: new[] { "Id", "Code", "CreatedAt", "Description", "IsActive", "Name", "SortOrder", "UpdatedAt" },
                values: new object[,]
                {
                    { new Guid("0bc42e95-b1b1-9230-0346-f58ee157312e"), "site", new DateTime(2026, 8, 27, 0, 0, 0, 0, DateTimeKind.Utc), "Formulario do site institucional.", true, "Site", 10, null },
                    { new Guid("1655d627-fb90-8571-3b3e-2114f31a7602"), "cliente", new DateTime(2026, 8, 27, 0, 0, 0, 0, DateTimeKind.Utc), "Nova demanda de cliente ja atendido.", true, "Cliente atual", 120, null },
                    { new Guid("24d6f0d2-f863-90c8-12ea-c43f8ea6f8ab"), "email", new DateTime(2026, 8, 27, 0, 0, 0, 0, DateTimeKind.Utc), "Contato direto por e-mail.", true, "E-mail", 100, null },
                    { new Guid("2ebf689a-9abd-a175-c6e4-a90d67d1e478"), "outbound", new DateTime(2026, 8, 27, 0, 0, 0, 0, DateTimeKind.Utc), "Prospeccao ativa do time comercial.", true, "Outbound", 90, null },
                    { new Guid("4950739a-07ae-1d2b-e28a-cf0750e91eb6"), "networking", new DateTime(2026, 8, 27, 0, 0, 0, 0, DateTimeKind.Utc), "Relacionamento e rede pessoal.", true, "Networking", 130, null },
                    { new Guid("64c1abd6-66f2-dc9e-577f-63bfb9297f9e"), "instagram", new DateTime(2026, 8, 27, 0, 0, 0, 0, DateTimeKind.Utc), "Contato vindo do Instagram.", true, "Instagram", 80, null },
                    { new Guid("8420c408-4489-6559-6bab-4ca17cb14bbb"), "outro", new DateTime(2026, 8, 27, 0, 0, 0, 0, DateTimeKind.Utc), "Origem que ainda nao tem classificacao propria.", true, "Outro", 999, null },
                    { new Guid("8f26fe01-2bba-45fd-0a4e-05cb13c3bdc3"), "inbound", new DateTime(2026, 8, 27, 0, 0, 0, 0, DateTimeKind.Utc), "Conteudo, busca organica e campanhas de atracao.", true, "Inbound", 20, null },
                    { new Guid("9656101e-c08f-2af0-e8f9-7f6f3a388317"), "conectapr", new DateTime(2026, 8, 27, 0, 0, 0, 0, DateTimeKind.Utc), "Programa ConectaPR.", true, "ConectaPR", 40, null },
                    { new Guid("9d6f1dc8-e8a8-b683-c8c6-7cc88619d681"), "linkedin", new DateTime(2026, 8, 27, 0, 0, 0, 0, DateTimeKind.Utc), "Prospeccao ou contato via LinkedIn.", true, "LinkedIn", 70, null },
                    { new Guid("9f176ff1-0ff6-73f3-5a2b-c228bc6a6944"), "whatsapp", new DateTime(2026, 8, 27, 0, 0, 0, 0, DateTimeKind.Utc), "Contato iniciado por WhatsApp.", true, "WhatsApp", 60, null },
                    { new Guid("a2527af3-b51b-5de9-c0f7-aae8a8ebe9cf"), "indicacao", new DateTime(2026, 8, 27, 0, 0, 0, 0, DateTimeKind.Utc), "Cliente ou parceiro que indicou.", true, "Indicacao", 30, null },
                    { new Guid("bfbbff60-de05-6ad8-88e7-b647a42fdee5"), "parceiro", new DateTime(2026, 8, 27, 0, 0, 0, 0, DateTimeKind.Utc), "Encaminhado por parceiro comercial.", true, "Parceiro", 110, null },
                    { new Guid("e51012d7-cecf-522b-feb4-ef7250385a02"), "evento", new DateTime(2026, 8, 27, 0, 0, 0, 0, DateTimeKind.Utc), "Feira, palestra ou evento presencial.", true, "Evento", 50, null }
                });

            migrationBuilder.InsertData(
                schema: "crm",
                table: "LeadDisqualificationReasons",
                columns: new[] { "Id", "Code", "CreatedAt", "Description", "IsActive", "Name", "SortOrder", "UpdatedAt" },
                values: new object[,]
                {
                    { new Guid("1f11920e-cc31-6586-6353-1c39962971a6"), "sem-retorno", new DateTime(2026, 8, 27, 0, 0, 0, 0, DateTimeKind.Utc), "Nao respondeu as tentativas de contato.", true, "Sem retorno", 30, null },
                    { new Guid("26bf01f8-70c1-3d39-ac81-5b73d8a593a4"), "duplicado", new DateTime(2026, 8, 27, 0, 0, 0, 0, DateTimeKind.Utc), "Ja existe registro do mesmo contato.", true, "Duplicado", 60, null },
                    { new Guid("3039e76e-1726-00b6-ddef-cb4c22da2738"), "spam", new DateTime(2026, 8, 27, 0, 0, 0, 0, DateTimeKind.Utc), "Envio automatizado ou conteudo sem relacao comercial.", true, "Spam", 50, null },
                    { new Guid("36b2ca56-6ce2-4980-99ca-21ff7a4f339d"), "sem-fit", new DateTime(2026, 8, 27, 0, 0, 0, 0, DateTimeKind.Utc), "Demanda fora do que a BeTre entrega.", true, "Sem fit", 10, null },
                    { new Guid("3b97718f-41ed-9e4d-0a3a-a767f4fef26b"), "outro", new DateTime(2026, 8, 27, 0, 0, 0, 0, DateTimeKind.Utc), "Motivo que ainda nao tem classificacao propria.", true, "Outro", 999, null },
                    { new Guid("7849795a-870f-f4d1-d80a-cb0b7138ea67"), "contato-invalido", new DateTime(2026, 8, 27, 0, 0, 0, 0, DateTimeKind.Utc), "Telefone ou e-mail inexistente.", true, "Contato inválido", 40, null },
                    { new Guid("a015be95-b4ac-8011-71dc-19b7d8463fce"), "timing", new DateTime(2026, 8, 27, 0, 0, 0, 0, DateTimeKind.Utc), "Interesse futuro, sem demanda agora.", true, "Timing", 80, null },
                    { new Guid("dd12b3bc-40ba-7ae1-3cf8-7a12e3678a8f"), "sem-orcamento", new DateTime(2026, 8, 27, 0, 0, 0, 0, DateTimeKind.Utc), "Sem verba para o tipo de projeto.", true, "Sem orçamento", 20, null },
                    { new Guid("ef425265-9063-bcb7-31f6-0da0643a2c50"), "concorrente", new DateTime(2026, 8, 27, 0, 0, 0, 0, DateTimeKind.Utc), "Contato de concorrente, nao de cliente.", true, "Concorrente", 70, null }
                });

            migrationBuilder.InsertData(
                schema: "crm",
                table: "OpportunityCategories",
                columns: new[] { "Id", "CreatedAt", "Description", "IsActive", "Name", "UpdatedAt" },
                values: new object[,]
                {
                    { new Guid("20000000-0000-0000-0000-000000000001"), new DateTime(2026, 6, 9, 0, 0, 0, 0, DateTimeKind.Utc), "Aplicativos web, mobile e soluções digitais.", true, "Aplicativo", null },
                    { new Guid("20000000-0000-0000-0000-000000000002"), new DateTime(2026, 6, 9, 0, 0, 0, 0, DateTimeKind.Utc), "Dashboards, indicadores e inteligência de dados.", true, "Power BI", null },
                    { new Guid("20000000-0000-0000-0000-000000000003"), new DateTime(2026, 6, 9, 0, 0, 0, 0, DateTimeKind.Utc), "Desenvolvimento de software e integrações sob medida.", true, "Desenvolvimento", null }
                });

            migrationBuilder.InsertData(
                schema: "crm",
                table: "OpportunityLossReasons",
                columns: new[] { "Id", "Code", "CreatedAt", "Description", "IsActive", "Name", "SortOrder", "UpdatedAt" },
                values: new object[,]
                {
                    { new Guid("07914302-3c10-b9fa-2e9d-44fec37942f6"), "sem-fit", new DateTime(2026, 8, 27, 0, 0, 0, 0, DateTimeKind.Utc), "Necessidade fora do que a BeTre entrega.", true, "Sem fit", 50, null },
                    { new Guid("50227dd3-2d22-e993-33b0-5d42e017ce17"), "timing", new DateTime(2026, 8, 27, 0, 0, 0, 0, DateTimeKind.Utc), "Projeto adiado para outro momento.", true, "Timing", 40, null },
                    { new Guid("61cb7d18-3ba5-6b50-b97f-f5f9fe8d4b4e"), "concorrente", new DateTime(2026, 8, 27, 0, 0, 0, 0, DateTimeKind.Utc), "Cliente fechou com outro fornecedor.", true, "Concorrente", 20, null },
                    { new Guid("6439e8a5-fad0-1b08-b16f-abc9a9c3fba8"), "proposta-recusada", new DateTime(2026, 8, 27, 0, 0, 0, 0, DateTimeKind.Utc), "Cliente recusou a proposta enviada.", true, "Proposta recusada", 80, null },
                    { new Guid("724666d1-f700-adb7-3478-1213a4d281ec"), "sem-orcamento", new DateTime(2026, 8, 27, 0, 0, 0, 0, DateTimeKind.Utc), "Cliente nao tinha verba aprovada.", true, "Sem orçamento", 30, null },
                    { new Guid("72a4cc8c-d141-fad6-aa00-bd2f97180f3b"), "preco", new DateTime(2026, 8, 27, 0, 0, 0, 0, DateTimeKind.Utc), "Valor acima do que o cliente aceitou pagar.", true, "Preço", 10, null },
                    { new Guid("ab1d3d25-1cb8-c85c-e464-cc2a47972b80"), "sem-retorno", new DateTime(2026, 8, 27, 0, 0, 0, 0, DateTimeKind.Utc), "Cliente parou de responder.", true, "Sem retorno", 70, null },
                    { new Guid("b066aef3-3800-7cd0-04e6-72668b4a46c7"), "prioridade-alterada", new DateTime(2026, 8, 27, 0, 0, 0, 0, DateTimeKind.Utc), "Cliente mudou a prioridade interna.", true, "Prioridade alterada", 60, null },
                    { new Guid("d7396b83-6d05-7a8e-f418-02cc1b6c78e7"), "outro", new DateTime(2026, 8, 27, 0, 0, 0, 0, DateTimeKind.Utc), "Motivo que ainda nao tem classificacao propria.", true, "Outro", 999, null }
                });

            migrationBuilder.InsertData(
                schema: "crm",
                table: "OpportunityStages",
                columns: new[] { "Id", "AttentionDays", "CreatedAt", "Description", "IsActive", "Name", "SortOrder", "UpdatedAt" },
                values: new object[,]
                {
                    { new Guid("10000000-0000-0000-0000-000000000001"), null, new DateTime(2026, 4, 24, 0, 0, 0, 0, DateTimeKind.Utc), "Primeiro contato e validação inicial da oportunidade.", true, "Prospecting", 1, null },
                    { new Guid("10000000-0000-0000-0000-000000000002"), null, new DateTime(2026, 4, 24, 0, 0, 0, 0, DateTimeKind.Utc), "Diagnóstico de contexto, necessidade e aderência.", true, "Discovery", 2, null },
                    { new Guid("10000000-0000-0000-0000-000000000003"), null, new DateTime(2026, 4, 24, 0, 0, 0, 0, DateTimeKind.Utc), "Definição da solução, escopo e composição comercial.", true, "Solution", 3, null },
                    { new Guid("10000000-0000-0000-0000-000000000004"), null, new DateTime(2026, 4, 24, 0, 0, 0, 0, DateTimeKind.Utc), "Proposta comercial em preparação ou apresentada.", true, "Proposal", 4, null },
                    { new Guid("10000000-0000-0000-0000-000000000005"), null, new DateTime(2026, 4, 24, 0, 0, 0, 0, DateTimeKind.Utc), "Negociação de valores, prazos e condições.", true, "Negotiation", 5, null },
                    { new Guid("10000000-0000-0000-0000-000000000006"), null, new DateTime(2026, 4, 24, 0, 0, 0, 0, DateTimeKind.Utc), "Formalização contratual e preparação do início.", true, "Contracting", 6, null }
                });

            migrationBuilder.InsertData(
                schema: "crm",
                table: "Roles",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { new Guid("42ebd966-a4d2-43cf-bcc1-026239e3fbe3"), "Leitura" },
                    { new Guid("8d8ab66d-b0e8-4ec8-b27b-f0efac8f05b1"), "Admin" },
                    { new Guid("cb9d631f-9bb1-459a-8770-ec8b49021f00"), "Comercial" },
                    { new Guid("f950088b-3c78-40fc-90a1-bb912c971a9c"), "GestorComercial" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Activities_CompanyId",
                schema: "crm",
                table: "Activities",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_Activities_CompletedByUserId",
                schema: "crm",
                table: "Activities",
                column: "CompletedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Activities_ContactId",
                schema: "crm",
                table: "Activities",
                column: "ContactId");

            migrationBuilder.CreateIndex(
                name: "IX_Activities_IsDeleted",
                schema: "crm",
                table: "Activities",
                column: "IsDeleted");

            migrationBuilder.CreateIndex(
                name: "IX_Activities_LeadId",
                schema: "crm",
                table: "Activities",
                column: "LeadId");

            migrationBuilder.CreateIndex(
                name: "IX_Activities_OpportunityId",
                schema: "crm",
                table: "Activities",
                column: "OpportunityId");

            migrationBuilder.CreateIndex(
                name: "IX_Activities_Owner_Status_DueAt",
                schema: "crm",
                table: "Activities",
                columns: new[] { "OwnerUserId", "Status", "DueAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Activities_Owner_Status_StartAt",
                schema: "crm",
                table: "Activities",
                columns: new[] { "OwnerUserId", "Status", "StartAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Activities_OwnerUserId",
                schema: "crm",
                table: "Activities",
                column: "OwnerUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Activities_Priority",
                schema: "crm",
                table: "Activities",
                column: "Priority");

            migrationBuilder.CreateIndex(
                name: "IX_Activities_Status",
                schema: "crm",
                table: "Activities",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_Activities_Status_DueAt",
                schema: "crm",
                table: "Activities",
                columns: new[] { "Status", "DueAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Activities_Type",
                schema: "crm",
                table: "Activities",
                column: "Type");

            migrationBuilder.CreateIndex(
                name: "UX_Activities_SeriesId_SeriesSequence",
                schema: "crm",
                table: "Activities",
                columns: new[] { "SeriesId", "SeriesSequence" },
                unique: true,
                filter: "\"SeriesId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AttachmentMetadata_Entity_CreatedAt",
                schema: "crm",
                table: "AttachmentMetadata",
                columns: new[] { "EntityType", "EntityId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_AttachmentMetadata_UploadedByUserId",
                schema: "crm",
                table: "AttachmentMetadata",
                column: "UploadedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_Action",
                schema: "crm",
                table: "AuditLogs",
                column: "Action");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_ActorUserId",
                schema: "crm",
                table: "AuditLogs",
                column: "ActorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_Entity",
                schema: "crm",
                table: "AuditLogs",
                columns: new[] { "EntityType", "EntityId" });

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_OccurredAt",
                schema: "crm",
                table: "AuditLogs",
                column: "OccurredAt");

            migrationBuilder.CreateIndex(
                name: "IX_AuthLoginLockouts_LockedUntilUtc",
                schema: "crm",
                table: "AuthLoginLockouts",
                column: "LockedUntilUtc");

            migrationBuilder.CreateIndex(
                name: "UX_AuthLoginLockouts_EmailHash",
                schema: "crm",
                table: "AuthLoginLockouts",
                column: "EmailHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AutomationRules_IsActive",
                schema: "crm",
                table: "AutomationRules",
                column: "IsActive");

            migrationBuilder.CreateIndex(
                name: "IX_AutomationRules_TemplateId",
                schema: "crm",
                table: "AutomationRules",
                column: "TemplateId");

            migrationBuilder.CreateIndex(
                name: "IX_CommercialAgreementItems_Agreement_Order",
                schema: "crm",
                table: "CommercialAgreementItems",
                columns: new[] { "AgreementId", "SortOrder" });

            migrationBuilder.CreateIndex(
                name: "UX_CommercialAgreementParties_Agreement_Contact",
                schema: "crm",
                table: "CommercialAgreementParties",
                columns: new[] { "AgreementId", "ContactId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CommercialAgreements_AcceptedAt",
                schema: "crm",
                table: "CommercialAgreements",
                column: "AcceptedAt");

            migrationBuilder.CreateIndex(
                name: "IX_CommercialAgreements_CompanyId",
                schema: "crm",
                table: "CommercialAgreements",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_CommercialAgreements_OpportunityId",
                schema: "crm",
                table: "CommercialAgreements",
                column: "OpportunityId");

            migrationBuilder.CreateIndex(
                name: "UX_CommercialAgreements_ProposalId",
                schema: "crm",
                table: "CommercialAgreements",
                column: "ProposalId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CommercialSources_Code",
                schema: "crm",
                table: "CommercialSources",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CommercialSources_IsActive_SortOrder",
                schema: "crm",
                table: "CommercialSources",
                columns: new[] { "IsActive", "SortOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_CommercialSources_Name",
                schema: "crm",
                table: "CommercialSources",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CommunicationDeliveries_ContactId",
                schema: "crm",
                table: "CommunicationDeliveries",
                column: "ContactId");

            migrationBuilder.CreateIndex(
                name: "IX_CommunicationDeliveries_RuleId",
                schema: "crm",
                table: "CommunicationDeliveries",
                column: "RuleId");

            migrationBuilder.CreateIndex(
                name: "IX_CommunicationDeliveries_Status_ScheduledFor",
                schema: "crm",
                table: "CommunicationDeliveries",
                columns: new[] { "Status", "ScheduledFor" });

            migrationBuilder.CreateIndex(
                name: "UX_CommunicationDeliveries_IdempotencyKey",
                schema: "crm",
                table: "CommunicationDeliveries",
                column: "IdempotencyKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CommunicationPreferenceChanges_Contact_OccurredAt",
                schema: "crm",
                table: "CommunicationPreferenceChanges",
                columns: new[] { "ContactId", "OccurredAt" });

            migrationBuilder.CreateIndex(
                name: "UX_CommunicationPreferences_Contact_Channel_Purpose",
                schema: "crm",
                table: "CommunicationPreferences",
                columns: new[] { "ContactId", "Channel", "Purpose" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_CommunicationTemplateRevisions_Template_Number",
                schema: "crm",
                table: "CommunicationTemplateRevisions",
                columns: new[] { "TemplateId", "Number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CommunicationTemplates_Channel_IsActive",
                schema: "crm",
                table: "CommunicationTemplates",
                columns: new[] { "Channel", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "UX_CommunicationTemplates_Code",
                schema: "crm",
                table: "CommunicationTemplates",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Companies_IsArchived",
                schema: "crm",
                table: "Companies",
                column: "IsArchived");

            migrationBuilder.CreateIndex(
                name: "IX_Companies_IsDeleted",
                schema: "crm",
                table: "Companies",
                column: "IsDeleted");

            migrationBuilder.CreateIndex(
                name: "IX_Companies_Name",
                schema: "crm",
                table: "Companies",
                column: "Name");

            migrationBuilder.CreateIndex(
                name: "IX_Companies_NormalizedDomain",
                schema: "crm",
                table: "Companies",
                column: "NormalizedDomain");

            migrationBuilder.CreateIndex(
                name: "IX_Companies_NormalizedName",
                schema: "crm",
                table: "Companies",
                column: "NormalizedName");

            migrationBuilder.CreateIndex(
                name: "IX_Companies_NormalizedTradeName",
                schema: "crm",
                table: "Companies",
                column: "NormalizedTradeName");

            migrationBuilder.CreateIndex(
                name: "IX_Companies_OwnerUserId",
                schema: "crm",
                table: "Companies",
                column: "OwnerUserId");

            migrationBuilder.CreateIndex(
                name: "UX_Companies_Cnpj",
                schema: "crm",
                table: "Companies",
                column: "Cnpj",
                unique: true,
                filter: "\"Cnpj\" IS NOT NULL AND \"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_Contacts_CompanyId",
                schema: "crm",
                table: "Contacts",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_Contacts_CompanyId_NormalizedEmail",
                schema: "crm",
                table: "Contacts",
                columns: new[] { "CompanyId", "NormalizedEmail" });

            migrationBuilder.CreateIndex(
                name: "IX_Contacts_CompanyId_NormalizedPhone",
                schema: "crm",
                table: "Contacts",
                columns: new[] { "CompanyId", "NormalizedPhone" });

            migrationBuilder.CreateIndex(
                name: "IX_Contacts_IsDeleted",
                schema: "crm",
                table: "Contacts",
                column: "IsDeleted");

            migrationBuilder.CreateIndex(
                name: "IX_Contacts_NormalizedEmail",
                schema: "crm",
                table: "Contacts",
                column: "NormalizedEmail");

            migrationBuilder.CreateIndex(
                name: "IX_Contacts_OwnerUserId",
                schema: "crm",
                table: "Contacts",
                column: "OwnerUserId");

            migrationBuilder.CreateIndex(
                name: "UX_Contacts_CompanyId_Email",
                schema: "crm",
                table: "Contacts",
                columns: new[] { "CompanyId", "Email" },
                unique: true,
                filter: "\"Email\" IS NOT NULL AND \"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_EstimateAssumptions_EstimateId",
                schema: "crm",
                table: "EstimateAssumptions",
                column: "EstimateId");

            migrationBuilder.CreateIndex(
                name: "IX_EstimateLines_Estimate_SortOrder",
                schema: "crm",
                table: "EstimateLines",
                columns: new[] { "EstimateId", "SortOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_EstimateLines_EstimateId",
                schema: "crm",
                table: "EstimateLines",
                column: "EstimateId");

            migrationBuilder.CreateIndex(
                name: "IX_EstimateLines_LaborRoleId",
                schema: "crm",
                table: "EstimateLines",
                column: "LaborRoleId");

            migrationBuilder.CreateIndex(
                name: "IX_EstimateOutOfScope_EstimateId",
                schema: "crm",
                table: "EstimateOutOfScope",
                column: "EstimateId");

            migrationBuilder.CreateIndex(
                name: "IX_Estimates_IsDeleted",
                schema: "crm",
                table: "Estimates",
                column: "IsDeleted");

            migrationBuilder.CreateIndex(
                name: "IX_Estimates_OpportunityId",
                schema: "crm",
                table: "Estimates",
                column: "OpportunityId");

            migrationBuilder.CreateIndex(
                name: "IX_Estimates_Status",
                schema: "crm",
                table: "Estimates",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "UX_Estimates_OpportunityId_Version",
                schema: "crm",
                table: "Estimates",
                columns: new[] { "OpportunityId", "Version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ImportantDates_CompanyId",
                schema: "crm",
                table: "ImportantDates",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_ImportantDates_ContactId",
                schema: "crm",
                table: "ImportantDates",
                column: "ContactId");

            migrationBuilder.CreateIndex(
                name: "IX_ImportantDates_Month_Day",
                schema: "crm",
                table: "ImportantDates",
                columns: new[] { "Month", "Day" },
                filter: "\"IsActive\" = true");

            migrationBuilder.CreateIndex(
                name: "IX_LaborRoles_IsActive",
                schema: "crm",
                table: "LaborRoles",
                column: "IsActive");

            migrationBuilder.CreateIndex(
                name: "UX_LaborRoles_Name",
                schema: "crm",
                table: "LaborRoles",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LeadDisqualificationReasons_Code",
                schema: "crm",
                table: "LeadDisqualificationReasons",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LeadDisqualificationReasons_IsActive_SortOrder",
                schema: "crm",
                table: "LeadDisqualificationReasons",
                columns: new[] { "IsActive", "SortOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_LeadDisqualificationReasons_Name",
                schema: "crm",
                table: "LeadDisqualificationReasons",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Leads_ConvertedCompanyId",
                schema: "dbo",
                table: "Leads",
                column: "ConvertedCompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_Leads_ConvertedContactId",
                schema: "dbo",
                table: "Leads",
                column: "ConvertedContactId");

            migrationBuilder.CreateIndex(
                name: "IX_Leads_ConvertedOpportunityId",
                schema: "dbo",
                table: "Leads",
                column: "ConvertedOpportunityId");

            migrationBuilder.CreateIndex(
                name: "IX_Leads_CreatedAt_IsDeleted",
                schema: "dbo",
                table: "Leads",
                columns: new[] { "CreatedAt", "IsDeleted" });

            migrationBuilder.CreateIndex(
                name: "IX_Leads_DisqualificationReasonId_CreatedAt",
                schema: "dbo",
                table: "Leads",
                columns: new[] { "DisqualificationReasonId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Leads_Email_CreatedAt",
                schema: "dbo",
                table: "Leads",
                columns: new[] { "Email", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Leads_NormalizedEmail",
                schema: "dbo",
                table: "Leads",
                column: "NormalizedEmail");

            migrationBuilder.CreateIndex(
                name: "IX_Leads_NormalizedName_NormalizedCompany",
                schema: "dbo",
                table: "Leads",
                columns: new[] { "NormalizedName", "NormalizedCompany" });

            migrationBuilder.CreateIndex(
                name: "IX_Leads_NormalizedPhone",
                schema: "dbo",
                table: "Leads",
                column: "NormalizedPhone");

            migrationBuilder.CreateIndex(
                name: "IX_Leads_OwnerUserId_CreatedAt",
                schema: "dbo",
                table: "Leads",
                columns: new[] { "OwnerUserId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Leads_Priority_Score_CreatedAt",
                schema: "dbo",
                table: "Leads",
                columns: new[] { "Priority", "Score", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Leads_QualifiedByUserId",
                schema: "dbo",
                table: "Leads",
                column: "QualifiedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Leads_SourceId_CreatedAt",
                schema: "dbo",
                table: "Leads",
                columns: new[] { "SourceId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Notes_CreatedByUserId",
                schema: "crm",
                table: "Notes",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Notes_Entity_CreatedAt",
                schema: "crm",
                table: "Notes",
                columns: new[] { "EntityType", "EntityId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "UX_NotificationPreferences_User_Category",
                schema: "crm",
                table: "NotificationPreferences",
                columns: new[] { "UserId", "Category" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_ExpiresAt",
                schema: "crm",
                table: "Notifications",
                column: "ExpiresAt");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_User_ReadAt_CreatedAt",
                schema: "crm",
                table: "Notifications",
                columns: new[] { "UserId", "ReadAt", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_User_ResolvedAt_ReadAt",
                schema: "crm",
                table: "Notifications",
                columns: new[] { "UserId", "ResolvedAt", "ReadAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_User_Type_Related",
                schema: "crm",
                table: "Notifications",
                columns: new[] { "UserId", "Type", "RelatedEntityType", "RelatedEntityId" });

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_UserId",
                schema: "crm",
                table: "Notifications",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "UX_Notifications_User_DedupeKey",
                schema: "crm",
                table: "Notifications",
                columns: new[] { "UserId", "DedupeKey" },
                unique: true,
                filter: "\"DedupeKey\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Opportunities_CategoryId",
                schema: "crm",
                table: "Opportunities",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_Opportunities_CompanyId",
                schema: "crm",
                table: "Opportunities",
                column: "CompanyId");

            migrationBuilder.CreateIndex(
                name: "IX_Opportunities_ConvertedFromLeadId",
                schema: "crm",
                table: "Opportunities",
                column: "ConvertedFromLeadId");

            migrationBuilder.CreateIndex(
                name: "IX_Opportunities_IsDeleted",
                schema: "crm",
                table: "Opportunities",
                column: "IsDeleted");

            migrationBuilder.CreateIndex(
                name: "IX_Opportunities_LossReasonId_LostAt",
                schema: "crm",
                table: "Opportunities",
                columns: new[] { "LossReasonId", "LostAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Opportunities_OwnerUserId",
                schema: "crm",
                table: "Opportunities",
                column: "OwnerUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Opportunities_PrimaryContactId",
                schema: "crm",
                table: "Opportunities",
                column: "PrimaryContactId");

            migrationBuilder.CreateIndex(
                name: "IX_Opportunities_SourceId_CreatedAt",
                schema: "crm",
                table: "Opportunities",
                columns: new[] { "SourceId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Opportunities_StageId",
                schema: "crm",
                table: "Opportunities",
                column: "StageId");

            migrationBuilder.CreateIndex(
                name: "IX_Opportunities_Status",
                schema: "crm",
                table: "Opportunities",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_Opportunities_Status_ExpectedCloseDate",
                schema: "crm",
                table: "Opportunities",
                columns: new[] { "Status", "ExpectedCloseDate" });

            migrationBuilder.CreateIndex(
                name: "IX_Opportunities_Status_OwnerUserId",
                schema: "crm",
                table: "Opportunities",
                columns: new[] { "Status", "OwnerUserId" });

            migrationBuilder.CreateIndex(
                name: "IX_Opportunities_Status_StageId_CreatedAt",
                schema: "crm",
                table: "Opportunities",
                columns: new[] { "Status", "StageId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Opportunities_Status_StageId_EnteredCurrentStageAt",
                schema: "crm",
                table: "Opportunities",
                columns: new[] { "Status", "StageId", "EnteredCurrentStageAt" });

            migrationBuilder.CreateIndex(
                name: "IX_OpportunityCategories_IsActive",
                schema: "crm",
                table: "OpportunityCategories",
                column: "IsActive");

            migrationBuilder.CreateIndex(
                name: "IX_OpportunityCategories_Name",
                schema: "crm",
                table: "OpportunityCategories",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OpportunityLossReasons_Code",
                schema: "crm",
                table: "OpportunityLossReasons",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OpportunityLossReasons_IsActive_SortOrder",
                schema: "crm",
                table: "OpportunityLossReasons",
                columns: new[] { "IsActive", "SortOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_OpportunityLossReasons_Name",
                schema: "crm",
                table: "OpportunityLossReasons",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OpportunityStageHistory_ChangedByUserId",
                schema: "crm",
                table: "OpportunityStageHistory",
                column: "ChangedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_OpportunityStageHistory_FromStageId",
                schema: "crm",
                table: "OpportunityStageHistory",
                column: "FromStageId");

            migrationBuilder.CreateIndex(
                name: "IX_OpportunityStageHistory_OpportunityId",
                schema: "crm",
                table: "OpportunityStageHistory",
                column: "OpportunityId");

            migrationBuilder.CreateIndex(
                name: "IX_OpportunityStageHistory_OpportunityId_ChangedAt",
                schema: "crm",
                table: "OpportunityStageHistory",
                columns: new[] { "OpportunityId", "ChangedAt" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_OpportunityStageHistory_ToStageId",
                schema: "crm",
                table: "OpportunityStageHistory",
                column: "ToStageId");

            migrationBuilder.CreateIndex(
                name: "IX_OpportunityStages_SortOrder",
                schema: "crm",
                table: "OpportunityStages",
                column: "SortOrder",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OpportunityStakeholders_ContactId",
                schema: "crm",
                table: "OpportunityStakeholders",
                column: "ContactId");

            migrationBuilder.CreateIndex(
                name: "UX_OpportunityStakeholders_Opportunity_Contact",
                schema: "crm",
                table: "OpportunityStakeholders",
                columns: new[] { "OpportunityId", "ContactId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_OpportunityStakeholders_Primary",
                schema: "crm",
                table: "OpportunityStakeholders",
                column: "OpportunityId",
                unique: true,
                filter: "\"IsPrimary\" = true");

            migrationBuilder.CreateIndex(
                name: "IX_OpportunityTerms_OpportunityId_SortOrder",
                schema: "crm",
                table: "OpportunityTerms",
                columns: new[] { "OpportunityId", "SortOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_OpportunityTimelineEvents_AttachmentId",
                schema: "crm",
                table: "OpportunityTimelineEvents",
                column: "AttachmentId");

            migrationBuilder.CreateIndex(
                name: "IX_OpportunityTimelineEvents_AuthorUserId",
                schema: "crm",
                table: "OpportunityTimelineEvents",
                column: "AuthorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_OpportunityTimelineEvents_Opportunity_OccurredAt",
                schema: "crm",
                table: "OpportunityTimelineEvents",
                columns: new[] { "OpportunityId", "OccurredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_PricingTemplates_IsActive",
                schema: "crm",
                table: "PricingTemplates",
                column: "IsActive");

            migrationBuilder.CreateIndex(
                name: "IX_PricingTemplates_Name",
                schema: "crm",
                table: "PricingTemplates",
                column: "Name");

            migrationBuilder.CreateIndex(
                name: "IX_ProposalItems_Proposal_SortOrder",
                schema: "crm",
                table: "ProposalItems",
                columns: new[] { "ProposalId", "SortOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_ProposalItems_ProposalId",
                schema: "crm",
                table: "ProposalItems",
                column: "ProposalId");

            migrationBuilder.CreateIndex(
                name: "IX_ProposalItems_ServiceCatalogItemId",
                schema: "crm",
                table: "ProposalItems",
                column: "ServiceCatalogItemId");

            migrationBuilder.CreateIndex(
                name: "IX_Proposals_DerivedFromProposalId",
                schema: "crm",
                table: "Proposals",
                column: "DerivedFromProposalId",
                filter: "\"DerivedFromProposalId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Proposals_IsDeleted",
                schema: "crm",
                table: "Proposals",
                column: "IsDeleted");

            migrationBuilder.CreateIndex(
                name: "IX_Proposals_OpportunityId",
                schema: "crm",
                table: "Proposals",
                column: "OpportunityId");

            migrationBuilder.CreateIndex(
                name: "IX_Proposals_Status",
                schema: "crm",
                table: "Proposals",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "UX_Proposals_OpportunityId_Version",
                schema: "crm",
                table: "Proposals",
                columns: new[] { "OpportunityId", "Version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_ProposalSections_ProposalId_SortOrder",
                schema: "crm",
                table: "ProposalSections",
                columns: new[] { "ProposalId", "SortOrder" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProposalShareLinks_ProposalId",
                schema: "crm",
                table: "ProposalShareLinks",
                column: "ProposalId");

            migrationBuilder.CreateIndex(
                name: "UX_ProposalShareLinks_TokenHash",
                schema: "crm",
                table: "ProposalShareLinks",
                column: "TokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProposalVersions_OpportunityId",
                schema: "crm",
                table: "ProposalVersions",
                column: "OpportunityId");

            migrationBuilder.CreateIndex(
                name: "IX_ProposalVersions_Status",
                schema: "crm",
                table: "ProposalVersions",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "UX_ProposalVersions_Proposal_Version",
                schema: "crm",
                table: "ProposalVersions",
                columns: new[] { "ProposalId", "VersionNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RateCardRates_Currency_ValidFrom",
                schema: "crm",
                table: "RateCardRates",
                columns: new[] { "Currency", "ValidFrom" });

            migrationBuilder.CreateIndex(
                name: "IX_RateCardRates_LaborRole_Validity",
                schema: "crm",
                table: "RateCardRates",
                columns: new[] { "LaborRoleId", "ValidFrom", "ValidTo" });

            migrationBuilder.CreateIndex(
                name: "IX_RateCardRates_LaborRoleId",
                schema: "crm",
                table: "RateCardRates",
                column: "LaborRoleId");

            migrationBuilder.CreateIndex(
                name: "UX_RateCardRates_OpenPeriod",
                schema: "crm",
                table: "RateCardRates",
                columns: new[] { "LaborRoleId", "Currency" },
                unique: true,
                filter: "\"ValidTo\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "UX_RateCardRates_Start",
                schema: "crm",
                table: "RateCardRates",
                columns: new[] { "LaborRoleId", "Currency", "ValidFrom" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RefreshTokens_User_ExpiresAt",
                schema: "crm",
                table: "RefreshTokens",
                columns: new[] { "UserId", "ExpiresAt" });

            migrationBuilder.CreateIndex(
                name: "UX_RefreshTokens_TokenHash",
                schema: "crm",
                table: "RefreshTokens",
                column: "TokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_Roles_Name",
                schema: "crm",
                table: "Roles",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ServiceCatalogItems_Category",
                schema: "crm",
                table: "ServiceCatalogItems",
                column: "Category");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceCatalogItems_Category_IsActive",
                schema: "crm",
                table: "ServiceCatalogItems",
                columns: new[] { "Category", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_ServiceCatalogItems_IsActive",
                schema: "crm",
                table: "ServiceCatalogItems",
                column: "IsActive");

            migrationBuilder.CreateIndex(
                name: "UX_ServiceCatalogItems_Code",
                schema: "crm",
                table: "ServiceCatalogItems",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TimelineEvents_ActorUserId",
                schema: "crm",
                table: "TimelineEvents",
                column: "ActorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_TimelineEvents_AttachmentId",
                schema: "crm",
                table: "TimelineEvents",
                column: "AttachmentId");

            migrationBuilder.CreateIndex(
                name: "IX_TimelineEvents_Company_OccurredAt",
                schema: "crm",
                table: "TimelineEvents",
                columns: new[] { "CompanyId", "OccurredAt" },
                filter: "\"CompanyId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_TimelineEvents_Contact_OccurredAt",
                schema: "crm",
                table: "TimelineEvents",
                columns: new[] { "ContactId", "OccurredAt" },
                filter: "\"ContactId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_TimelineEvents_Lead_OccurredAt",
                schema: "crm",
                table: "TimelineEvents",
                columns: new[] { "LeadId", "OccurredAt" },
                filter: "\"LeadId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_TimelineEvents_Opportunity_OccurredAt",
                schema: "crm",
                table: "TimelineEvents",
                columns: new[] { "OpportunityId", "OccurredAt" },
                filter: "\"OpportunityId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_TimelineEvents_Subject_OccurredAt",
                schema: "crm",
                table: "TimelineEvents",
                columns: new[] { "SubjectType", "SubjectId", "OccurredAt" });

            migrationBuilder.CreateIndex(
                name: "UX_TimelineEvents_SourceEventId",
                schema: "crm",
                table: "TimelineEvents",
                column: "SourceEventId",
                unique: true,
                filter: "\"SourceEventId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_UserRoles_RoleId",
                schema: "crm",
                table: "UserRoles",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "UX_Users_Email",
                schema: "crm",
                table: "Users",
                column: "Email",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Activities",
                schema: "crm");

            migrationBuilder.DropTable(
                name: "AuditLogs",
                schema: "crm");

            migrationBuilder.DropTable(
                name: "AuthLoginLockouts",
                schema: "crm");

            migrationBuilder.DropTable(
                name: "CommercialAgreementItems",
                schema: "crm");

            migrationBuilder.DropTable(
                name: "CommercialAgreementParties",
                schema: "crm");

            migrationBuilder.DropTable(
                name: "CommunicationDeliveries",
                schema: "crm");

            migrationBuilder.DropTable(
                name: "CommunicationPreferenceChanges",
                schema: "crm");

            migrationBuilder.DropTable(
                name: "CommunicationPreferences",
                schema: "crm");

            migrationBuilder.DropTable(
                name: "CommunicationTemplateRevisions",
                schema: "crm");

            migrationBuilder.DropTable(
                name: "EstimateAssumptions",
                schema: "crm");

            migrationBuilder.DropTable(
                name: "EstimateLines",
                schema: "crm");

            migrationBuilder.DropTable(
                name: "EstimateOutOfScope",
                schema: "crm");

            migrationBuilder.DropTable(
                name: "ImportantDates",
                schema: "crm");

            migrationBuilder.DropTable(
                name: "Notes",
                schema: "crm");

            migrationBuilder.DropTable(
                name: "NotificationPreferences",
                schema: "crm");

            migrationBuilder.DropTable(
                name: "Notifications",
                schema: "crm");

            migrationBuilder.DropTable(
                name: "OpportunityStageHistory",
                schema: "crm");

            migrationBuilder.DropTable(
                name: "OpportunityStakeholders",
                schema: "crm");

            migrationBuilder.DropTable(
                name: "OpportunityTerms",
                schema: "crm");

            migrationBuilder.DropTable(
                name: "OpportunityTimelineEvents",
                schema: "crm");

            migrationBuilder.DropTable(
                name: "PricingTemplates",
                schema: "crm");

            migrationBuilder.DropTable(
                name: "ProposalItems",
                schema: "crm");

            migrationBuilder.DropTable(
                name: "ProposalSections",
                schema: "crm");

            migrationBuilder.DropTable(
                name: "ProposalShareLinks",
                schema: "crm");

            migrationBuilder.DropTable(
                name: "ProposalVersions",
                schema: "crm");

            migrationBuilder.DropTable(
                name: "RateCardRates",
                schema: "crm");

            migrationBuilder.DropTable(
                name: "RefreshTokens",
                schema: "crm");

            migrationBuilder.DropTable(
                name: "TimelineEvents",
                schema: "crm");

            migrationBuilder.DropTable(
                name: "UserRoles",
                schema: "crm");

            migrationBuilder.DropTable(
                name: "Leads",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "CommercialAgreements",
                schema: "crm");

            migrationBuilder.DropTable(
                name: "AutomationRules",
                schema: "crm");

            migrationBuilder.DropTable(
                name: "Estimates",
                schema: "crm");

            migrationBuilder.DropTable(
                name: "ServiceCatalogItems",
                schema: "crm");

            migrationBuilder.DropTable(
                name: "LaborRoles",
                schema: "crm");

            migrationBuilder.DropTable(
                name: "AttachmentMetadata",
                schema: "crm");

            migrationBuilder.DropTable(
                name: "Roles",
                schema: "crm");

            migrationBuilder.DropTable(
                name: "LeadDisqualificationReasons",
                schema: "crm");

            migrationBuilder.DropTable(
                name: "Proposals",
                schema: "crm");

            migrationBuilder.DropTable(
                name: "CommunicationTemplates",
                schema: "crm");

            migrationBuilder.DropTable(
                name: "Opportunities",
                schema: "crm");

            migrationBuilder.DropTable(
                name: "CommercialSources",
                schema: "crm");

            migrationBuilder.DropTable(
                name: "Contacts",
                schema: "crm");

            migrationBuilder.DropTable(
                name: "OpportunityCategories",
                schema: "crm");

            migrationBuilder.DropTable(
                name: "OpportunityLossReasons",
                schema: "crm");

            migrationBuilder.DropTable(
                name: "OpportunityStages",
                schema: "crm");

            migrationBuilder.DropTable(
                name: "Companies",
                schema: "crm");

            migrationBuilder.DropTable(
                name: "Users",
                schema: "crm");
        }
    }
}
