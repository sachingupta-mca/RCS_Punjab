using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Linq;
using Dapper;
using Microsoft.Extensions.Logging;
using RcsPunjabCoperateSociety.Helpers;
using RcsPunjabCoperateSociety.Models;
using RcsPunjabCoperateSociety.Repositories.Interfaces;

namespace RcsPunjabCoperateSociety.Repositories;

public class TypeOfAuditRepository : ITypeOfAuditRepository
{
    private readonly IDbConnectionFactory _connectionFactory;
    private readonly ILogger<TypeOfAuditRepository> _logger;

    public TypeOfAuditRepository(IDbConnectionFactory connectionFactory, ILogger<TypeOfAuditRepository> logger)
    {
        _connectionFactory = connectionFactory;
        _logger = logger;
    }

    public async Task<IReadOnlyCollection<TypeOfAudit>> GetAllAsync(CancellationToken cancellationToken)
    {
        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken);
        const string sql = @"
            SELECT type_id AS TypeId,
                   type_name AS TypeName,
                   description,
                   is_active AS IsActive
              FROM type_of_audit
             ORDER BY type_name;";
        var types = await connection.QueryAsync<TypeOfAudit>(sql);
        return types.ToList();
    }

    public async Task<TypeOfAudit> CreateAsync(TypeOfAudit typeOfAudit, CancellationToken cancellationToken)
    {
        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken);
        const string sql = @"
            INSERT INTO type_of_audit (type_name, description, is_active)
            VALUES (@TypeName, @Description, @IsActive)
            RETURNING type_id AS TypeId,
                      type_name AS TypeName,
                      description,
                      is_active AS IsActive;";

        try
        {
            return await connection.QuerySingleAsync<TypeOfAudit>(sql, new
            {
                typeOfAudit.TypeName,
                typeOfAudit.Description,
                typeOfAudit.IsActive
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create type of society {TypeName}", typeOfAudit.TypeName);
            throw;
        }
    }

    private static async Task OpenConnectionAsync(IDbConnection connection, CancellationToken cancellationToken)
    {
        if (connection is DbConnection dbConnection)
        {
            await dbConnection.OpenAsync(cancellationToken);
        }
        else
        {
            connection.Open();
        }
    }

}
