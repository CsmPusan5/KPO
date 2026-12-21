using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PaymentsService.Infrastructure.Persistence.Migrations;

public partial class AlignSnakeCaseColumns : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        RenameColumns(migrationBuilder, "accounts", new[]
        {
            ("Id", "id"), ("UserId", "user_id"), ("Balance", "balance"),
            ("CreatedAt", "created_at"), ("UpdatedAt", "updated_at")
        });
        RenameColumns(migrationBuilder, "balance_transactions", new[]
        {
            ("Id", "id"), ("AccountId", "account_id"), ("Amount", "amount"),
            ("Type", "type"), ("OrderId", "order_id"), ("CreatedAt", "created_at")
        });
        RenameColumns(migrationBuilder, "inbox_messages", new[]
        {
            ("MessageId", "message_id"), ("Type", "type"), ("ReceivedAt", "received_at")
        });
        RenameColumns(migrationBuilder, "outbox_messages", new[]
        {
            ("Id", "id"), ("Type", "type"), ("Payload", "payload"),
            ("CreatedAt", "created_at"), ("ProcessedAt", "processed_at"),
            ("RetryCount", "retry_count")
        });
        RenameColumns(migrationBuilder, "processed_payments", new[]
        {
            ("Id", "id"), ("OrderId", "order_id"), ("AccountId", "account_id"),
            ("Amount", "amount"), ("Result", "result"),
            ("FailureReason", "failure_reason"), ("ProcessedAt", "processed_at")
        });

        migrationBuilder.Sql("ALTER TABLE accounts RENAME CONSTRAINT \"PK_accounts\" TO pk_accounts;");
        migrationBuilder.Sql("ALTER TABLE balance_transactions RENAME CONSTRAINT \"PK_balance_transactions\" TO pk_balance_transactions;");
        migrationBuilder.Sql("ALTER TABLE inbox_messages RENAME CONSTRAINT \"PK_inbox_messages\" TO pk_inbox_messages;");
        migrationBuilder.Sql("ALTER TABLE outbox_messages RENAME CONSTRAINT \"PK_outbox_messages\" TO pk_outbox_messages;");
        migrationBuilder.Sql("ALTER TABLE processed_payments RENAME CONSTRAINT \"PK_processed_payments\" TO pk_processed_payments;");

        migrationBuilder.Sql("ALTER INDEX \"IX_accounts_UserId\" RENAME TO ux_accounts_user_id;");
        migrationBuilder.Sql("ALTER INDEX \"IX_balance_transactions_AccountId\" RENAME TO ix_balance_transactions_account_id;");
        migrationBuilder.Sql("ALTER INDEX \"IX_balance_transactions_OrderId\" RENAME TO ix_balance_transactions_order_id;");
        migrationBuilder.Sql("ALTER INDEX \"IX_outbox_messages_ProcessedAt\" RENAME TO ix_outbox_messages_processed_at;");
        migrationBuilder.Sql("ALTER INDEX \"IX_processed_payments_OrderId\" RENAME TO ux_processed_payments_order_id;");

        migrationBuilder.AddColumn<string>(
            name: "last_error",
            table: "outbox_messages",
            type: "character varying(2048)",
            maxLength: 2048,
            nullable: true);

        migrationBuilder.DropIndex(
            name: "ix_outbox_messages_processed_at",
            table: "outbox_messages");

        migrationBuilder.CreateIndex(
            name: "ix_outbox_pending",
            table: "outbox_messages",
            column: "created_at",
            filter: "processed_at IS NULL");

        migrationBuilder.Sql("UPDATE outbox_messages SET type = 'payments.payment.processed' WHERE type = 'PaymentProcessed';");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("UPDATE outbox_messages SET type = 'PaymentProcessed' WHERE type = 'payments.payment.processed';");

        migrationBuilder.DropIndex(name: "ix_outbox_pending", table: "outbox_messages");
        migrationBuilder.CreateIndex(
            name: "IX_outbox_messages_ProcessedAt",
            table: "outbox_messages",
            column: "processed_at");

        migrationBuilder.DropColumn(name: "last_error", table: "outbox_messages");

        migrationBuilder.Sql("ALTER INDEX ux_accounts_user_id RENAME TO \"IX_accounts_UserId\";");
        migrationBuilder.Sql("ALTER INDEX ix_balance_transactions_account_id RENAME TO \"IX_balance_transactions_AccountId\";");
        migrationBuilder.Sql("ALTER INDEX ix_balance_transactions_order_id RENAME TO \"IX_balance_transactions_OrderId\";");
        migrationBuilder.Sql("ALTER INDEX ux_processed_payments_order_id RENAME TO \"IX_processed_payments_OrderId\";");

        migrationBuilder.Sql("ALTER TABLE accounts RENAME CONSTRAINT pk_accounts TO \"PK_accounts\";");
        migrationBuilder.Sql("ALTER TABLE balance_transactions RENAME CONSTRAINT pk_balance_transactions TO \"PK_balance_transactions\";");
        migrationBuilder.Sql("ALTER TABLE inbox_messages RENAME CONSTRAINT pk_inbox_messages TO \"PK_inbox_messages\";");
        migrationBuilder.Sql("ALTER TABLE outbox_messages RENAME CONSTRAINT pk_outbox_messages TO \"PK_outbox_messages\";");
        migrationBuilder.Sql("ALTER TABLE processed_payments RENAME CONSTRAINT pk_processed_payments TO \"PK_processed_payments\";");

        RenameColumns(migrationBuilder, "accounts", new[]
        {
            ("id", "Id"), ("user_id", "UserId"), ("balance", "Balance"),
            ("created_at", "CreatedAt"), ("updated_at", "UpdatedAt")
        });
        RenameColumns(migrationBuilder, "balance_transactions", new[]
        {
            ("id", "Id"), ("account_id", "AccountId"), ("amount", "Amount"),
            ("type", "Type"), ("order_id", "OrderId"), ("created_at", "CreatedAt")
        });
        RenameColumns(migrationBuilder, "inbox_messages", new[]
        {
            ("message_id", "MessageId"), ("type", "Type"), ("received_at", "ReceivedAt")
        });
        RenameColumns(migrationBuilder, "outbox_messages", new[]
        {
            ("id", "Id"), ("type", "Type"), ("payload", "Payload"),
            ("created_at", "CreatedAt"), ("processed_at", "ProcessedAt"),
            ("retry_count", "RetryCount")
        });
        RenameColumns(migrationBuilder, "processed_payments", new[]
        {
            ("id", "Id"), ("order_id", "OrderId"), ("account_id", "AccountId"),
            ("amount", "Amount"), ("result", "Result"),
            ("failure_reason", "FailureReason"), ("processed_at", "ProcessedAt")
        });
    }

    private static void RenameColumns(
        MigrationBuilder migrationBuilder,
        string table,
        IEnumerable<(string OldName, string NewName)> columns)
    {
        foreach (var (oldName, newName) in columns)
        {
            migrationBuilder.RenameColumn(
                name: oldName,
                table: table,
                newName: newName);
        }
    }
}
