using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BeTre.Leads.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CRM002_WhatsAppHumanService : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "LastAcknowledgedAt",
                schema: "crm",
                table: "WhatsAppConversations",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastInboundAt",
                schema: "crm",
                table: "WhatsAppConversations",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "OptedOutAt",
                schema: "crm",
                table: "WhatsAppConversations",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Topic",
                schema: "crm",
                table: "WhatsAppConversations",
                type: "character varying(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_WhatsAppConversations_LeadId",
                schema: "crm",
                table: "WhatsAppConversations",
                column: "LeadId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_WhatsAppConversations_LeadId",
                schema: "crm",
                table: "WhatsAppConversations");

            migrationBuilder.DropColumn(
                name: "LastAcknowledgedAt",
                schema: "crm",
                table: "WhatsAppConversations");

            migrationBuilder.DropColumn(
                name: "LastInboundAt",
                schema: "crm",
                table: "WhatsAppConversations");

            migrationBuilder.DropColumn(
                name: "OptedOutAt",
                schema: "crm",
                table: "WhatsAppConversations");

            migrationBuilder.DropColumn(
                name: "Topic",
                schema: "crm",
                table: "WhatsAppConversations");
        }
    }
}
