using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace UserManagementService.Enums
{

    [JsonConverter(typeof(StringEnumConverter))]
    public enum RolesList
    {   
        applicant = 0,
        societyuseradmin = 1,
        dealinghandclerk = 2,
        accountofficer = 3,
        inspector = 4,
        auditinspector = 5,
        srauditor = 6,
        assistantregistrar = 7,
        deputyregistrar = 8,
        jointregistrar = 9,
        chiefauditor = 10,
        registrarrcs = 11,
        nodalofficer = 12,
        liquidator = 13,
        returningofficer = 14,
        systemadministratornic = 15,
        admin = 16
        
    }
}
