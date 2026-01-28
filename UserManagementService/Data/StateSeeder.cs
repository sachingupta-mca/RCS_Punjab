using Dapper;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;

public class StateSeeder
{
    private readonly IDbConnection _connection;

    public StateSeeder(IDbConnection connection)
    {
        _connection = connection;
    }

    public async Task SeedAsync()
    {
        var states = new List<StateData>
        {
            new() { Id = 1, StateCode = 1, Name = "JAMMU AND KASHMIR", HindiName = "जम्", LocalName = "JAMMU AND KASHMIR", StateOrUt = "U" },
            new() { Id = 2, StateCode = 2, Name = "HIMACHAL PRADESH", HindiName = "हिमाचल प्रदेश", LocalName = "HIMACHAL PRADESH", StateOrUt = "S" },
            new() { Id = 3, StateCode = 3, Name = "PUNJAB", HindiName = "पंजाब", LocalName = "PUNJAB", StateOrUt = "S" },
            new() { Id = 4, StateCode = 4, Name = "CHANDIGARH", HindiName = "चण्", LocalName = "CHANDIGARH", StateOrUt = "U" },
            new() { Id = 5, StateCode = 5, Name = "UTTARAKHAND", HindiName = "उत्तराखंड", LocalName = "UTTARAKHAND", StateOrUt = "S" },
            new() { Id = 6, StateCode = 6, Name = "HARYANA", HindiName = "हरियाणा", LocalName = "HARYANA", StateOrUt = "S" },
            new() { Id = 7, StateCode = 7, Name = "DELHI", HindiName = "राष्ट्रीय राजधानी क्षेत्र दिल्", LocalName = "DELHI", StateOrUt = "U" },
            new() { Id = 8, StateCode = 8, Name = "RAJASTHAN", HindiName = "राजस्थान", LocalName = "RAJASTHAN", StateOrUt = "S" },
            new() { Id = 9, StateCode = 9, Name = "UTTAR PRADESH", HindiName = "उत्", LocalName = "UTTAR PRADESH", StateOrUt = "S" },
            new() { Id = 10, StateCode = 10, Name = "BIHAR", HindiName = "बिहार", LocalName = "BIHAR", StateOrUt = "S" },
            new() { Id = 11, StateCode = 11, Name = "SIKKIM", HindiName = "सिक्किम", LocalName = "SIKKIM", StateOrUt = "S" },
            new() { Id = 12, StateCode = 12, Name = "ARUNACHAL PRADESH", HindiName = "अरुणाचल प्रदेश", LocalName = "ARUNACHAL PRADESH", StateOrUt = "S" },
            new() { Id = 13, StateCode = 13, Name = "NAGALAND", HindiName = "नागालैंड", LocalName = "NAGALAND", StateOrUt = "S" },
            new() { Id = 14, StateCode = 14, Name = "MANIPUR", HindiName = "मणिपुर", LocalName = "MANIPUR", StateOrUt = "S" },
            new() { Id = 15, StateCode = 15, Name = "MIZORAM", HindiName = "मिज़ोरम", LocalName = "MIZORAM", StateOrUt = "S" },
            new() { Id = 16, StateCode = 16, Name = "TRIPURA", HindiName = "त्रिपुरा", LocalName = "TRIPURA", StateOrUt = "S" },
            new() { Id = 17, StateCode = 17, Name = "MEGHALAYA", HindiName = "मेघालय", LocalName = "MEGHALAYA", StateOrUt = "S" },
            new() { Id = 18, StateCode = 18, Name = "ASSAM", HindiName = "असम", LocalName = "ASSAM", StateOrUt = "S" },
            new() { Id = 19, StateCode = 19, Name = "WEST BENGAL", HindiName = "पश्चिम बंगाल", LocalName = "WEST BENGAL", StateOrUt = "S" },
            new() { Id = 20, StateCode = 20, Name = "JHARKHAND", HindiName = "झारखंड", LocalName = "JHARKHAND", StateOrUt = "S" },
            new() { Id = 21, StateCode = 21, Name = "ODISHA", HindiName = "ओड़ीशा", LocalName = "ODISHA", StateOrUt = "S" },
            new() { Id = 22, StateCode = 22, Name = "CHHATTISGARH", HindiName = "छत्तीसगढ़", LocalName = "CHHATTISGARH", StateOrUt = "S" },
            new() { Id = 23, StateCode = 23, Name = "MADHYA PRADESH", HindiName = "मध्", LocalName = "MADHYA PRADESH", StateOrUt = "S" },
            new() { Id = 24, StateCode = 24, Name = "GUJARAT", HindiName = "गुजरात", LocalName = "GUJARAT", StateOrUt = "S" },
            new() { Id = 27, StateCode = 27, Name = "MAHARASHTRA", HindiName = "महाराष्", LocalName = "MAHARASHTRA", StateOrUt = "S" },
            new() { Id = 28, StateCode = 28, Name = "ANDHRA PRADESH", HindiName = "आंध्र प्रदेश", LocalName = "ANDHRA PRADESH", StateOrUt = "S" },
            new() { Id = 29, StateCode = 29, Name = "KARNATAKA", HindiName = "कर्नाटक", LocalName = "KARNATAKA", StateOrUt = "S" },
            new() { Id = 30, StateCode = 30, Name = "GOA", HindiName = "गोवा", LocalName = "GOA", StateOrUt = "S" },
            new() { Id = 31, StateCode = 31, Name = "LAKSHADWEEP", HindiName = "लक्षद्वीप", LocalName = "LAKSHADWEEP", StateOrUt = "U" },
            new() { Id = 32, StateCode = 32, Name = "KERALA", HindiName = "केरल", LocalName = "KERALA", StateOrUt = "S" },
            new() { Id = 33, StateCode = 33, Name = "TAMIL NADU", HindiName = "तमिलनाडु", LocalName = "TAMIL NADU", StateOrUt = "S" },
            new() { Id = 34, StateCode = 34, Name = "PUDUCHERRY", HindiName = "पुडुचेरी", LocalName = "PUDUCHERRY", StateOrUt = "U" },
            new() { Id = 35, StateCode = 35, Name = "ANDAMAN AND NICOBAR ISLANDS", HindiName = "अंडमान एवं निकोबार द्वीपसमूह", LocalName = "ANDAMAN AND NICOBAR ISLANDS", StateOrUt = "U" },
            new() { Id = 36, StateCode = 36, Name = "TELANGANA", HindiName = "तेलंगाना", LocalName = "TELANGANA", StateOrUt = "S" },
            new() { Id = 37, StateCode = 37, Name = "LADAKH", HindiName = "लद्दाख", LocalName = "LADAKH", StateOrUt = "U" },
            new() { Id = 38, StateCode = 38, Name = "THE DADRA AND NAGAR HAVELI AND DAMAN AND DIU", HindiName = "दादरा तथा नगर हवेली और दमन एवं दीव", LocalName = "THE DADRA AND NAGAR HAVELI AND DAMAN AND DIU", StateOrUt = "U" }
        };

        foreach (var state in states)
        {
            // Check if state exists by state_code
            var exists = await _connection.ExecuteScalarAsync<bool>(
                @"SELECT EXISTS (
                    SELECT 1
                    FROM states_master
                    WHERE state_code = @StateCode
                )",
                new { StateCode = state.StateCode });

            if (!exists)
            {
                await _connection.ExecuteAsync(
                    @"INSERT INTO states_master (id, state_code, name, hindi_name, local_name, state_or_ut, is_active)
                      VALUES (@Id, @StateCode, @Name, @HindiName, @LocalName, @StateOrUt, TRUE)",
                    state);
            }
        }
    }

    private class StateData
    {
        public int Id { get; set; }
        public int StateCode { get; set; }
        public string Name { get; set; } = string.Empty;
        public string HindiName { get; set; } = string.Empty;
        public string LocalName { get; set; } = string.Empty;
        public string StateOrUt { get; set; } = string.Empty;
    }
}
