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

public class TypeOfSocietyRepository : ITypeOfSocietyRepository
{
    private readonly IDbConnectionFactory _connectionFactory;
    private readonly ILogger<TypeOfSocietyRepository> _logger;

    public TypeOfSocietyRepository(IDbConnectionFactory connectionFactory, ILogger<TypeOfSocietyRepository> logger)
    {
        _connectionFactory = connectionFactory;
        _logger = logger;
    }

    public async Task<IReadOnlyCollection<TypeOfSociety>> GetAllAsync(CancellationToken cancellationToken)
    {
        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken);
        const string sql = @"
            SELECT 
                s.type_id AS TypeId,          
                s.type_name AS TypeName,  
                s.description,                
                s.is_active AS IsActive,      
                s.audit_type AS AuditTypeId,
                a.type_name AS AuditTypeName    
            FROM type_of_society s
            LEFT JOIN type_of_audit a ON s.audit_type = a.type_id
            ORDER BY s.type_name;";

        var types = await connection.QueryAsync<TypeOfSociety>(sql);
        return types.ToList();
    }

    public async Task<TypeOfSociety?> GetByIdAsync(int typeId, CancellationToken cancellationToken)
    {
        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken);
        const string sql = @"
            SELECT type_id AS TypeId,
                   type_name AS TypeName,
                   description,
                   is_active AS IsActive,
                   audit_type AS AuditTypeId
              FROM type_of_society
             WHERE type_id = @TypeId;";
        return await connection.QueryFirstOrDefaultAsync<TypeOfSociety>(sql, new { TypeId = typeId });
    }

    public async Task<TypeOfSociety> CreateAsync(TypeOfSociety typeOfSociety, CancellationToken cancellationToken)
    {
        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken);
        const string sql = @"
            INSERT INTO type_of_society (type_name, description, is_active, audit_type)
            VALUES (@TypeName, @Description, @IsActive, @AuditTypeId)
            RETURNING type_id AS TypeId,
                      type_name AS TypeName,
                      description,
                      is_active AS IsActive,
                      audit_type AS AuditTypeId;";

        try
        {
            return await connection.QuerySingleAsync<TypeOfSociety>(sql, new
            {
                typeOfSociety.TypeName,
                typeOfSociety.Description,
                typeOfSociety.IsActive,
                typeOfSociety.AuditTypeId
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create type of society {TypeName}", typeOfSociety.TypeName);
            throw;
        }
    }

    public async Task<TypeOfSociety?> UpdateAsync(TypeOfSociety typeOfSociety, CancellationToken cancellationToken)
    {
        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken);
        const string sql = @"
            UPDATE type_of_society
               SET type_name = @TypeName,
                   description = @Description,
                   is_active = @IsActive,
                   audit_type = @AuditTypeId
             WHERE type_id = @TypeId
         RETURNING type_id AS TypeId,
                   type_name AS TypeName,
                   description,
                   is_active AS IsActive,
                   audit_type AS AuditTypeId;";

        var result = await connection.QueryFirstOrDefaultAsync<TypeOfSociety>(sql, new
        {
            typeOfSociety.TypeName,
            typeOfSociety.Description,
            typeOfSociety.IsActive,
            typeOfSociety.AuditTypeId,
            typeOfSociety.TypeId
        });

        return result;
    }

    public async Task<bool> DeleteAsync(int typeId, CancellationToken cancellationToken)
    {
        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken);
        const string sql = @"DELETE FROM type_of_society WHERE type_id = @TypeId;";
        var rows = await connection.ExecuteAsync(sql, new { TypeId = typeId });
        return rows > 0;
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
