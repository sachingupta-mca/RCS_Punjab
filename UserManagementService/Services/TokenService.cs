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
            var accessToken = GenerateToken(tokenRecord.UserId);
            var newRefreshToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(Convert.ToByte(_config["Jwt:RefreshTokenExpiryInDays"]?? "64")));

            await InvalidateAsync(tokenRecord.Id);
            await AddAsync(new RefreshToken
            {
                Id = Guid.NewGuid(),
                UserId = tokenRecord.UserId,
                Token = newRefreshToken,
                JwtId = accessToken.JwtId,
                ExpiresAt = DateTime.UtcNow.AddDays(Convert.ToDouble(_config["Jwt:RefreshTokenExpiryInDays"])),
                CreatedByIp = ipAddress,
                CreatedAt = DateTime.UtcNow
            });

            return new AuthResponse
            {
                AccessToken = accessToken.Token,
                RefreshToken = newRefreshToken
            };
        }

        public async Task<AuthResponse> GenerateJwtAndRefreshToken(Guid userId, string ipAddress)
        {
            var accessToken = GenerateToken(userId);
            var newRefreshToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(Convert.ToByte(_config["Jwt:RefreshTokenExpiryInDays"] ?? "64")));

            await AddAsync(new RefreshToken
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                Token = newRefreshToken,
                JwtId = accessToken.JwtId,
                ExpiresAt = DateTime.UtcNow.AddDays(Convert.ToDouble(_config["Jwt:RefreshTokenExpiryInDays"])),
                CreatedByIp = ipAddress,
                CreatedAt = DateTime.UtcNow
            });

            return new AuthResponse
            {
                AccessToken = accessToken.Token,
                RefreshToken = newRefreshToken
            };
        }

        private GeneratedToken GenerateToken(Guid userId)
        {
            var jwtId = Guid.NewGuid();
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                new Claim(JwtRegisteredClaimNames.Jti, jwtId.ToString())
            };

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Secret"]!));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: _config["Jwt:ValidIssuer"],
                audience: _config["Jwt:ValidAudience"],
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(Convert.ToDouble(_config["Jwt:AccessTokenExpiryInMinutes"])),
                signingCredentials: creds);

            var tokenValue = new JwtSecurityTokenHandler().WriteToken(token);
            return new GeneratedToken(tokenValue, jwtId);
        }

        public Task<RefreshToken?> GetByTokenAsync(string token)
        {
            return _refreshTokenRepository.GetByTokenAsync(token);
        }

        public async Task InvalidateAsync(Guid tokenId)
        {
            await _refreshTokenRepository.InvalidateAsync(tokenId);
        }

        public async Task InvalidateByUserAndJtiAsync(Guid userId, Guid jti)
        {
            await _refreshTokenRepository.InvalidateByUserAndJtiAsync(userId, jti);
        }

        public async Task InvalidateAllForUserAsync(Guid userId)
        {
            await _refreshTokenRepository.InvalidateAllForUserAsync(userId);
        }
        private sealed record GeneratedToken(string Token, Guid JwtId);
    }
}
