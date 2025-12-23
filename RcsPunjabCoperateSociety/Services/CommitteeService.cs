//using RcsPunjabCoperateSociety.DTOs;
//using RcsPunjabCoperateSociety.Models;
//using RcsPunjabCoperateSociety.Repositories.Interfaces;
//using RcsPunjabCoperateSociety.Services.Interfaces;
//using System.Net.Sockets;

//namespace RcsPunjabCoperateSociety.Services
//{
//    public class CommitteeService : ICommitteeService
//    {
//        private readonly ICommitteeRepository _committeeRepo;

//        public CommitteeService(ICommitteeRepository committeeRepo)
//        {
//            _committeeRepo = committeeRepo;
//        }

//        public async Task<CommitteeResponseDto> GenerateCommittee(CommitteeDto cdt)
//        {
//            //var society = await _committeeRepo.GetByIdAsync(societyId);
//            //if (society == null)
//            //    throw new Exception("Society not found");

//            //var committee = new Committee
//            //{
//            //    SocietyId = society.Id,
//            //    CreatedOn = DateTime.UtcNow
//            //};

//            if (cdt.SocietyType == "Primary")
//            {
//                if (cdt.AnnualIncome < 1500000)
//                {
//                    await Add("Chairman", "AR");
//                    await Add("Convenor", "Inspector Audit");
//                    await Add("Member", "Inspector General Line");
//                }
//                else
//                {
//                    await Add("Chairman", "DR");
//                    await Add("Convenor", "Audit Officer");
//                    await Add("Member", "Inspector Audit");
//                }
//            }
//            else if (cdt.SocietyType == "Central")
//            {
//                await Add("Chairman", "JR");
//                await Add("Convenor", "Audit Officer");
//                await Add("Member", "Sr.Auditor");
//                await Add("Member", "GM/DM Society");
//            }
//            else if (cdt.SocietyType == "Apex")
//            {
//                await Add("Chairman", "ARCS");
//                await Add("Convenor", "Audit Officer");
//                await Add("Member", "GM/DM Society");
//                await Add("Member", "Joint/Deputy/Additional Chief Auditor");
//            }

//            async Task Add(string role, string designation)
//            {
//                var officerId = await _committeeRepo
//                    .GetOfficerId(designation);

//                committee.Members.Add(new CommitteeMember
//                {
//                    Role = role,
//                    Designation = designation,
//                    OfficerId = officerId
//                });
//            }

//            var committeeId = await _committeeRepo.SaveAsync(committee);

//            return new CommitteeResponseDto
//            {
//                CommitteeId = committeeId,
//                SocietyId = society.Id,
//                Members = committee.Members.Select(m => new CommitteeMemberDto
//                {
//                    Role = m.Role,
//                    Designation = m.Designation,
//                    OfficerId = m.OfficerId
//                }).ToList()
//            };
//        }
//    }
//}
