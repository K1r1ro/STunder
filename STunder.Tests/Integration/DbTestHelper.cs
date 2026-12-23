using System.Data;
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using STunder.Data.Data;

namespace STunder.Tests.Integration;

internal static class DbTestHelper
{
    /// <summary>Сырой SQL-запрос через соединение контекста (учитывает текущую транзакцию, если она есть).</summary>
    public static async Task<List<object?[]>> QueryAsync(AppDbContext db, string sql)
    {
        var connection = db.Database.GetDbConnection();
        var wasClosed = connection.State != ConnectionState.Open;
        if (wasClosed)
            await db.Database.OpenConnectionAsync();

        try
        {
            await using var command = connection.CreateCommand();
            command.CommandText = sql;
            if (db.Database.CurrentTransaction is { } transaction)
                command.Transaction = transaction.GetDbTransaction();

            await using var reader = await command.ExecuteReaderAsync();
            var rows = new List<object?[]>();
            while (await reader.ReadAsync())
            {
                var row = new object?[reader.FieldCount];
                for (var i = 0; i < reader.FieldCount; i++)
                    row[i] = reader.IsDBNull(i) ? null : reader.GetValue(i);
                rows.Add(row);
            }

            return rows;
        }
        finally
        {
            if (wasClosed)
                await db.Database.CloseConnectionAsync();
        }
    }

    public static async Task<long> ScalarLongAsync(AppDbContext db, string sql)
    {
        var rows = await QueryAsync(db, sql);
        Assert.NotEmpty(rows);
        return Convert.ToInt64(rows[0][0], CultureInfo.InvariantCulture);
    }

    public static async Task<string> ScalarStringAsync(AppDbContext db, string sql)
    {
        var rows = await QueryAsync(db, sql);
        Assert.NotEmpty(rows);
        return Convert.ToString(rows[0][0], CultureInfo.InvariantCulture) ?? "";
    }

    public static async Task<List<string>> ScalarStringsAsync(AppDbContext db, string sql)
    {
        var rows = await QueryAsync(db, sql);
        return rows
            .Select(row => Convert.ToString(row[0], CultureInfo.InvariantCulture) ?? "")
            .ToList();
    }
}