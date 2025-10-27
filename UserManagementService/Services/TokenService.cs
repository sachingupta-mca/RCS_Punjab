using AutoMapper;
using UserManagementService.ViewModels;
using UserManagementService.Repositories.Interface;
using UserManagementService.DTOs;
using UserManagementService.Entities;
using UserManagementService.Services.Interface;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace UserManagementService.Services
{
    public class TokenService : ITokenService
    {
        private readonly IConfiguration _config;
        private readonly IRefreshTokenRepository _refreshTokenRepository;

        public TokenService(IConfiguration config, IRefreshTokenRepository refreshTokenRepository)
        {
            _config = config;
            _refreshTokenRepository = refreshTokenRepository;
        }

        public Task AddAsync(RefreshToken token)
        {
            return _refreshTokenRepository.AddAsync(token);
        }

        public async Task<AuthResponse> GenerateJwtAndRefreshToken(RefreshToken tokenRecord, string ipAddress)
        {
            var newAccessToken = GenerateToken(tokenRecord.UserId);
            var newRefreshToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(Convert.ToByte(_config["Jwt:RefreshTokenExpiryInDays"]?? "64")));

            await InvalidateAsync(tokenRecord.Id);
            await AddAsync(new RefreshToken
            {
                Id = Guid.NewGuid(),
                UserId = tokenRecord.UserId,
                Token = newRefreshToken,
                ExpiresAt = DateTime.UtcNow.AddDays(Convert.ToDouble(_config["Jwt:RefreshTokenExpiryInDays"])),
                CreatedByIp = ipAddress
            });

            return new AuthResponse
            {
                AccessToken = newAccessToken,
                RefreshToken = newRefreshToken
            };
        }

        public async Task<AuthResponse> GenerateJwtAndRefreshToken(Guid userId, string ipAddress)
        {
            var newAccessToken = GenerateToken(userId);
            var newRefreshToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(Convert.ToByte(_config["Jwt:RefreshTokenExpiryInDays"] ?? "64")));

            await AddAsync(new RefreshToken
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                Token = newRefreshToken,
                ExpiresAt = DateTime.UtcNow.AddDays(Convert.ToDouble(_config["Jwt:RefreshTokenExpiryInDays"])),
                CreatedByIp = ipAddress
            });

            return new AuthResponse
            {
                AccessToken = newAccessToken,
                RefreshToken = newRefreshToken
            };
        }

        public string GenerateToken(Guid userId)
        {
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Secret"]!));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: _config["Jwt:Issuer"],
                audience: _config["Jwt:Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(Convert.ToDouble(_config["Jwt:AccessTokenExpiryInMinutes"])),
                signingCredentials: creds);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        public Task<RefreshToken?> GetByTokenAsync(string token)
        {
            return _refreshTokenRepository.GetByTokenAsync(token);
        }

        public async Task InvalidateAsync(Guid tokenId)
        {
            await _refreshTokenRepository.InvalidateAsync(tokenId);
        }

        public async Task InvalidateByUserAndJtiAsync(Guid userId, string jti)
        {
            await _refreshTokenRepository.InvalidateByUserAndJtiAsync(userId, jti);
        }

        public async Task InvalidateAllForUserAsync(Guid userId)
        {
            await _refreshTokenRepository.InvalidateAllForUserAsync(userId);
        }
    }
}
