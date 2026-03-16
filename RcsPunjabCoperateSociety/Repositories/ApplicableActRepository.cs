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

public class ApplicableActRepository : IApplicableActRepository
{
    private readonly IDbConnectionFactory _connectionFactory;
    private readonly ILogger<ApplicableActRepository> _logger;

    public ApplicableActRepository(IDbConnectionFactory connectionFactory, ILogger<ApplicableActRepository> logger)
    {
        _connectionFactory = connectionFactory;
        _logger = logger;
    }

    public async Task<IReadOnlyCollection<ApplicableAct>> GetAllAsync(CancellationToken cancellationToken)
    {
        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken);
        const string sql = @"
            SELECT act_id AS ActId,
                   act_name AS ActName,
                   description,
                   registration_fee AS RegistrationFee,
                   is_active AS IsActive
              FROM applicable_acts
             ORDER BY act_name;";
        var acts = await connection.QueryAsync<ApplicableAct>(sql);
        return acts.ToList();
    }

    public async Task<ApplicableAct?> GetByIdAsync(int actId, CancellationToken cancellationToken)
    {
        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken);
        const string sql = @"
            SELECT act_id AS ActId,
                   act_name AS ActName,
                   description,
                   registration_fee AS RegistrationFee,
                   is_active AS IsActive
              FROM applicable_acts
             WHERE act_id = @ActId;";
        return await connection.QueryFirstOrDefaultAsync<ApplicableAct>(sql, new { ActId = actId });
    }

    public async Task<ApplicableAct> CreateAsync(ApplicableAct act, CancellationToken cancellationToken)
    {
        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken);
        const string sql = @"
            INSERT INTO applicable_acts (act_name, description, registration_fee, is_active)
            VALUES (@ActName, @Description, @RegistrationFee, @IsActive)
            RETURNING act_id AS ActId,
                      act_name AS ActName,
                      description,
                      registration_fee AS RegistrationFee,
                      is_active AS IsActive;";

        try
        {
            return await connection.QuerySingleAsync<ApplicableAct>(sql, new
            {
                act.ActName,
                act.Description,
                act.RegistrationFee,
                act.IsActive
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create applicable act {ActName}", act.ActName);
            throw;
        }
    }

    public async Task<ApplicableAct?> UpdateAsync(ApplicableAct act, CancellationToken cancellationToken)
    {
        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken);
        const string sql = @"
            UPDATE applicable_acts
               SET act_name = @ActName,
                   description = @Description,
                   registration_fee = @RegistrationFee,
                   is_active = @IsActive
             WHERE act_id = @ActId
         RETURNING act_id AS ActId,
                   act_name AS ActName,
                   description,
                   registration_fee AS RegistrationFee,
                   is_active AS IsActive;";

        return await connection.QueryFirstOrDefaultAsync<ApplicableAct>(sql, new
        {
            act.ActName,
            act.Description,
            act.RegistrationFee,
            act.IsActive,
            act.ActId
        });
    }

    public async Task<bool> DeleteAsync(int actId, CancellationToken cancellationToken)
    {
        using var connection = _connectionFactory.CreateConnection();
        await OpenConnectionAsync(connection, cancellationToken);
        const string sql = @"DELETE FROM applicable_acts WHERE act_id = @ActId;";
        var rows = await connection.ExecuteAsync(sql, new { ActId = actId });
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
